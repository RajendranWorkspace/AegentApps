using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;
using LibVLCSharp.Shared;
using LibVLCSharp.WPF;
using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using static System.Net.Mime.MediaTypeNames;
using VlcPlayer = LibVLCSharp.Shared.MediaPlayer;

namespace AegentVMS.WPF.Views
{
    public partial class ReviewVideoView : UserControl
    {
        // ── VLC ──────────────────────────────────────────────────────────────
        private LibVLC? _libVLC;
        private List<VlcPlayer> _mediaPlayers = new();
        private List<VideoView> _videoViews = new();
        private List<TextBlock> _videoLabels = new();
        private List<Border> _noRecordPanels = new();
        private List<Border> _tileBorders = new();
        private List<Grid> _contentOverlays = new();   // saved per-tile ForegroundWindow content
        private List<Border> _resizeMasks = new();      // per-tile black mask, routed via ForegroundWindow

        // ── Playback state (mirrors WinForms) ────────────────────────────────
        private readonly AegentBusinessAccess _biz;
        private readonly List<ComboItem> _selectedDevices = new();
        private DispatcherTimer _playbackTimer = new();
        private bool _isPlaying = false;
        private bool _isLoaded = false;
        private bool _isDraggingSlider = false;
        private bool _isUpdatingSlider = false;
        private double _globalTimelineSeconds;
        private DateTime _globalStart;
        private DateTime _playbackCursor;
        private Dictionary<string, List<(DateTime start, DateTime end, string file)>> _cameraTimeline = new();

        // ── Fullscreen ───────────────────────────────────────────────────────
        private int _expandedIndex = -1;
        private bool _isExpanded = false;
        private bool _sidebarWasVisibleBeforeExpand = true;

        // ── Fullscreen resize masking ─────────────────────────────────────────
        private int _pendingRevealTileIndex = -1;
        private DispatcherTimer? _resizeSettleTimer;

        // ── Minimize/restore repaint guard ──────────────────────────────────────
        private Window? _hostWindow;
        private WindowState _lastWindowState;

        // ── WM_CTLCOLORSTATIC black-brush hook ──────────────────────────────────
        private HwndSource? _hwndSource;
        private readonly HashSet<IntPtr> _videoSurfaceHandles = new();

        public ReviewVideoView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        // ── Load / Unload ────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Use the shared LibVLC instance created once in App.xaml.cs
                _libVLC = App.VLC;

                if (dtpDateFrom != null) dtpDateFrom.SelectedDateTime = DateTime.Today;
                if (dtpDateTo != null) dtpDateTo.SelectedDateTime = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);

                BuildVideoTiles();
                LoadCaptions();

                _playbackTimer.Interval = TimeSpan.FromSeconds(1);
                _playbackTimer.Tick += PlaybackTimer_Tick;

                videoGrid.SizeChanged += videoGrid_SizeChanged;

                // Minimizing/restoring the host window can force LibVLC's native
                // video surfaces to lose and recreate their rendering resources
                // (e.g. a Direct3D device-lost/reset cycle) — repeatedly doing so
                // can leave a surface erased to its WNDCLASS background brush
                // (which we override to black) but not yet repainted with a real
                // frame. Force an explicit black repaint on every restore so
                // there's no window where a stale erase is left on screen.
                _hostWindow = Window.GetWindow(this);
                if (_hostWindow != null)
                {
                    _lastWindowState = _hostWindow.WindowState;
                    _hostWindow.StateChanged += HostWindow_StateChanged;
                }

                // LibVLC's video surface is a Win32 "Static"-class child window whose
                // WNDCLASS background brush is NULL. A Static control does NOT paint
                // its background from the class brush: on WM_PAINT it asks its parent
                // (this WPF window) for a brush via WM_CTLCOLORSTATIC and fills its
                // client area with whatever comes back. WPF doesn't handle that
                // message, so DefWindowProc answers with the default COLOR_BTNFACE
                // brush — the white/light-gray that shows through wherever LibVLC
                // hasn't painted video pixels (letterbox bars, newly exposed areas
                // after an expand/restore resize). SetBlackClassBackground below only
                // covers the WM_ERASEBKGND path; which of the two paths paints last
                // is message-timing dependent, which is why the white background
                // showed up in the standalone EXE but not under the VS debugger.
                // Answering WM_CTLCOLORSTATIC with a black brush for our video
                // surfaces makes every background fill black, deterministically.
                _hwndSource = HwndSource.FromVisual(this) as HwndSource;
                _hwndSource?.AddHook(VideoSurfaceCtlColorHook);
            }
            catch (Exception ex) { _biz.LogError("ReviewVideoView Load: " + ex.Message); }
        }

        private void HostWindow_StateChanged(object? sender, EventArgs e)
        {
            if (_hostWindow == null) return;
            bool restoredFromMinimized = _lastWindowState == WindowState.Minimized &&
                                          _hostWindow.WindowState != WindowState.Minimized;
            _lastWindowState = _hostWindow.WindowState;
            if (!restoredFromMinimized) return;

            foreach (var v in _videoViews)
                ForceBlackRepaint(v);
        }

        private void UserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Safety net: if navigating away while a tile is expanded (sidebar
                // hidden), make sure the sidebar isn't left hidden behind whatever
                // view replaces this one.
                if (_isExpanded && Window.GetWindow(this) is AegentVMS.WPF.Windows.MainWindow mwUnload)
                    mwUnload.SetSidebarVisible(_sidebarWasVisibleBeforeExpand);

                if (_hostWindow != null)
                {
                    _hostWindow.StateChanged -= HostWindow_StateChanged;
                    _hostWindow = null;
                }

                try { _hwndSource?.RemoveHook(VideoSurfaceCtlColorHook); } catch { }
                _hwndSource = null;
                _videoSurfaceHandles.Clear();

                _playbackTimer.Stop();
                videoGrid.SizeChanged -= videoGrid_SizeChanged;
                _resizeSettleTimer?.Stop();
                _resizeSettleTimer = null;

                // VideoView owns a native Win32 child window (via HwndHost) that is
                // only destroyed by calling VideoView.Dispose() — removing it from
                // videoGrid.Children (or just dropping the C# reference) does NOT
                // tear down the native window. Without this, the leaked native
                // window keeps rendering at whatever position/size it was last
                // arranged to, indefinitely, independent of any later layout —
                // exactly the "leftover panel" that stayed fixed in place no matter
                // which tile was expanded or how the app window was resized.
                foreach (var v in _videoViews)
                    try { v.Dispose(); } catch { }
                foreach (var p in _mediaPlayers)
                    try { p.Stop(); p.Dispose(); } catch { }
                _libVLC = null; // shared singleton — disposed by App.OnExit
            }
            catch { }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ReviewVideo");
                string objPlay = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Play", UserSession.UserCaptions);
                btnPlayPause.Content = objPlay;
                string objSelected = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Selected", UserSession.UserCaptions);
                lblSelectedTime.Text = objSelected + ": 00:00:00";
            }
            catch (Exception ex) { _biz.LogError("LoadCaptions: " + ex.Message); }
        }

        // ── Build 2×2 video tiles (mirrors WinForms BuildLayout) ─────────────

        private void BuildVideoTiles()
        {
            if (videoGrid == null || _libVLC == null) return;

            // Dispose any tiles from a prior BuildVideoTiles() call (e.g. re-navigating
            // to this page) before discarding them — VideoView.Dispose() is what
            // actually destroys its native video HWND; just clearing the collections
            // below would orphan those native windows on screen indefinitely.
            foreach (var v in _videoViews)
                try { v.Dispose(); } catch { }
            foreach (var p in _mediaPlayers)
                try { p.Stop(); p.Dispose(); } catch { }

            videoGrid.Children.Clear();
            _mediaPlayers.Clear();
            _videoViews.Clear();
            _videoLabels.Clear();
            _noRecordPanels.Clear();
            _tileBorders.Clear();
            _contentOverlays.Clear();
            _resizeMasks.Clear();

            for (int i = 0; i < 4; i++)
            {
                int idx = i;

                // VLC VideoView — always visible (black when idle).
                // Overlays are placed in vlcView.Content so they render inside
                // LibVLC's ForegroundWindow, which sits above the video surface.
                // This fixes the airspace issue where the Win32 video window
                // would swallow mouse events on WPF children stacked on top.
                var vlcView = new VideoView
                {
                    Background = Brushes.Black,
                    Visibility = Visibility.Visible,
                    UseLayoutRounding = true,
                    SnapsToDevicePixels = true
                };
                _videoViews.Add(vlcView);

                var player = new VlcPlayer(_libVLC) { Mute = true };
                vlcView.MediaPlayer = player;
                _mediaPlayers.Add(player);
                string Camera = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Camera", UserSession.UserCaptions);

                // Camera label (top-left)
                var camLbl = new TextBlock
                {
                    Text = Camera + $" {i + 1}",
                    Foreground = Brushes.White,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Background = new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)),
                    Padding = new Thickness(8, 4, 8, 4),
                    VerticalAlignment = VerticalAlignment.Top,
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                _videoLabels.Add(camLbl);
                string objNoRecording = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "NoRecording", UserSession.UserCaptions);

                // No-recording overlay (centred, visible by default)
                var noRecordLbl = new TextBlock
                {
                    Text = objNoRecording,
                    Foreground = Brushes.White,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var noRecordPanel = new Border
                {
                    Background = Brushes.Black,
                    Child = noRecordLbl,
                    Visibility = Visibility.Visible,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };
                _noRecordPanels.Add(noRecordPanel);

                // Expand / Restore button (top-right)
                var expandBtn = new Button
                {
                    Content = MakeExpandIcon(isExit: false),
                    Width = 28,
                    Height = 28,
                    FontSize = 13,
                    Background = new SolidColorBrush(Color.FromArgb(160, 40, 40, 40)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 4, 4, 0),
                    Tag = idx,
                    FocusVisualStyle = null
                };
                expandBtn.Template = MakeRoundBtnTemplate();
                expandBtn.Click += ExpandBtn_Click;

                // Place all overlays inside vlcView.Content so they live in the
                // LibVLC ForegroundWindow and receive mouse events during playback.
                //
                // CRITICAL: Background must have alpha > 0 (not Transparent / null).
                // The ForegroundWindow uses AllowsTransparency=True. Windows layered-
                // window hit-testing routes a click to the ForegroundWindow only when
                // the rendered pixel at that position has alpha > 0.  With alpha=0
                // (Transparent), clicks on the playing-video tile pass straight through
                // to the LibVLC Win32 window below and the expand button never fires.
                // Color.FromArgb(1,0,0,0) = alpha 1/255 — visually invisible but
                // non-zero, so the entire tile area is always intercepted by the
                // ForegroundWindow regardless of whether video is playing or not.
                var contentOverlay = new Grid
                {
                    Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0))
                };
                contentOverlay.Children.Add(noRecordPanel);
                contentOverlay.Children.Add(camLbl);
                contentOverlay.Children.Add(expandBtn);

                // Resize mask — added LAST so it paints on top of everything else
                // in this ForegroundWindow-routed content, including the raw video
                // surface underneath. Unlike a plain WPF sibling Border (which the
                // native HWND's airspace paints over regardless of Panel.ZIndex),
                // this lives inside VideoView.Content, so it reliably covers the
                // native surface's default-white repaint while the UniformGrid
                // resizes the tile from a quarter-cell to a full 1×1 cell (or back).
                // Toggled by ExpandBtn_Click/RevealTileAfterLayout — the VideoView
                // itself is intentionally kept visible (never Collapsed) during that
                // resize, since Collapsed elements are excluded from layout and the
                // underlying HwndHost only actually resizes the native window once
                // it becomes visible again — which would put the real resize (and
                // its flash) AFTER the reveal instead of safely hidden before it.
                var resizeMask = new Border
                {
                    Background = Brushes.Black,
                    Visibility = Visibility.Collapsed,
                    IsHitTestVisible = false
                };
                contentOverlay.Children.Add(resizeMask);
                _resizeMasks.Add(resizeMask);

                // VideoView.Content routes through OnContentChanged → ForegroundWindow.OverlayContent
                // so it is rendered above the Win32 video surface and receives mouse events.
                vlcView.Content = contentOverlay;
                _contentOverlays.Add(contentOverlay);   // saved for restore

                // Tile overlay grid — only the VideoView; overlays are now inside it.
                var overlay = new Grid
                {
                    Background = Brushes.Black,
                    UseLayoutRounding = true,
                    SnapsToDevicePixels = true
                };
                overlay.Children.Add(vlcView);

                var tileBorder = new Border
                {
                    Background = Brushes.Black,
                    BorderBrush = new SolidColorBrush(Color.FromArgb(255, 40, 40, 40)),
                    BorderThickness = new Thickness(1),
                    Child = overlay,
                    Tag = idx,
                    UseLayoutRounding = true,
                    SnapsToDevicePixels = true
                };
                _tileBorders.Add(tileBorder);
                videoGrid.Children.Add(tileBorder);
            }

            // Expand/restore is handled in ExpandBtn_Click via tile Visibility toggling.

            // Apply the black-class-background fix to all 4 tiles as soon as their
            // native windows exist — not just the ones that happen to go through
            // HideVideoSurface/ShowVideoSurface via an expand/restore. Templates
            // (and the native HwndHost they create) apply on the first layout pass
            // after being added to the visual tree, which hasn't happened yet at
            // this point in the same synchronous call, so defer past it.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                // Applies SetBlackClassBackground per surface and records the
                // handles the WM_CTLCOLORSTATIC hook answers for.
                RefreshVideoSurfaceHandles();
            }), DispatcherPriority.Loaded);
        }

        private static ControlTemplate MakeRoundBtnTemplate()
        {
            var tpl = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(Border), "bd");
            bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            // ContentPresenter has no Foreground of its own, so the "⛶" glyph otherwise
            // inherits the ambient (theme-dependent) TextElement.Foreground instead of
            // the Button's explicitly-set White — making it invisible/black in Light mode.
            cp.SetBinding(System.Windows.Documents.TextElement.ForegroundProperty, new System.Windows.Data.Binding("Foreground")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
            });
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            return tpl;
        }

        // Vector icon (not a font glyph) so its color never depends on font-fallback
        // or ambient/theme Foreground inheritance — always visible on the dark tile.
        private const string FullscreenIconData     = "M7,14H5v5h5v-2H7V14z M5,10h2V7h3V5H5V10z M17,17h-3v2h5v-5h-2V17z M14,5v2h3v3h2V5H14z";
        private const string FullscreenExitIconData = "M5,16h3v3h2v-5H5V16z M8,8H5v2h5V5H8V8z M14,19h2v-3h3v-2h-5V19z M16,8V5h-2v5h5V8H16z";

        private static System.Windows.Shapes.Path MakeExpandIcon(bool isExit)
        {
            return new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(isExit ? FullscreenExitIconData : FullscreenIconData),
                Fill = Brushes.White,
                Stretch = Stretch.Uniform,
                Width = 14,
                Height = 14,
                SnapsToDevicePixels = true
            };
        }

        // ── Select Device popup ───────────────────────────────────────────────

        private void btnSelectDevice_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var popup = new SelectDevicePopup { Owner = Window.GetWindow(this) };
                if (popup.ShowDialog() == true && popup.SelectedDeviceNames.Any())
                {
                    _selectedDevices.Clear();
                    foreach (var name in popup.SelectedDeviceNames)
                        _selectedDevices.Add(new ComboItem { Id = 0, Name = name });
                    UpdateSelectedDeviceText();
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("btnSelectDevice: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateSelectedDeviceText()
        {
            if (txtSelectedDevice != null)
                txtSelectedDevice.Text = string.Join(", ", _selectedDevices.Select(d => d.Name));
        }

        // ── Play (load & start synchronized playback) ─────────────────────────

        private async void btnPlay_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = "", alertMsg = "";
            string objSelected = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Selected", UserSession.UserCaptions);

            try
            {
                _isLoaded = false;
                _isPlaying = false;
                _playbackTimer.Stop();

                // If a tile is still expanded (e.g. Play clicked without exiting
                // Full Screen, or clicked right after restoring), get back to a
                // clean 2×2 grid with all 4 tiles first — otherwise the other 3
                // tiles are left Collapsed/Content=null from the expand, and only
                // one of the four selected cameras ends up loading below.
                RestoreGridIfExpanded();

                foreach (var mp in _mediaPlayers) try { mp.Stop(); } catch { }
                foreach (var lbl in _videoLabels) lbl.Text = "";
                foreach (var p in _noRecordPanels) p.Visibility = Visibility.Visible;

                if (timeSlider != null) timeSlider.Value = 0;

                if (lblSelectedTime != null) lblSelectedTime.Text = objSelected+ " : 00:00:00";

                // Validate
                var devices = _selectedDevices.Select(d => d.Name).ToList();
                if (!devices.Any())
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReviewVideo", 28, "ValidateDevice",
                                   UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please select at least one device.";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                string objPreparingSync = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "PreparingSync", UserSession.UserCaptions);

                // Show loader
                ShowLoader(objPreparingSync);

                // Extract UI values on the UI thread BEFORE entering Task.Run
                DateTime dateFrom = dtpDateFrom?.SelectedDateTime ?? DateTime.Today;
                DateTime dateTo   = dtpDateTo?.SelectedDateTime  ?? DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);
                string devicesCsv = string.Join(", ", devices);
                int customerId = UserSession.CustomerID;
                string rootFolder = UserSession.RootFolderPath;

                // Fetch recordings from DB
                DataTable results = await Task.Run(() =>
                    _biz.GetReviewVideoDetails(dateFrom, dateTo, devicesCsv, customerId));

                if (results == null || results.Rows.Count == 0)
                {
                    HideLoader();
                    alertMsg = ClsCommon.LoadAlertMessage("ReviewVideo", 28, "NoVideoFound",
                                   UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "No video found for the selected criteria.";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Build timeline using FFmpeg durations
                string ffmpeg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");

                _globalStart = results.AsEnumerable().Min(r => r.Field<DateTime>("FileDate"));

                DateTime globalEnd = await Task.Run(() =>
                    results.AsEnumerable().Select(r =>
                    {
                        string fp = NormalizePath(r["FilePath"].ToString() ?? "");
                        string fn = r["FileName"].ToString() ?? "";
                        string full = Path.Combine(rootFolder, fp, fn);
                        return r.Field<DateTime>("FileDate").AddSeconds(GetDuration(ffmpeg, full));
                    }).Max());

                _globalTimelineSeconds = (globalEnd - _globalStart).TotalSeconds;

                _isUpdatingSlider = true;
                if (timeSlider != null)
                {
                    timeSlider.Maximum = Math.Max(1, _globalTimelineSeconds);
                    timeSlider.Value = 0;
                }
                if (lblStartTime != null) lblStartTime.Text = _globalStart.ToString("hh:mm:ss tt");
                if (lblEndTime != null) lblEndTime.Text = globalEnd.ToString("hh:mm:ss tt");
                
                if (lblSelectedTime != null) lblSelectedTime.Text = objSelected + ": " + _globalStart.ToString("hh:mm:ss tt");
                _isUpdatingSlider = false;

                // Build per-device clip timelines
                _cameraTimeline = new Dictionary<string, List<(DateTime, DateTime, string)>>();
                foreach (string device in devices)
                {
                    var clips = await Task.Run(() =>
                        results.AsEnumerable()
                            .Where(r => string.Equals(
                                r.Field<string>("DeviceName")?.Trim(), device,
                                StringComparison.OrdinalIgnoreCase))
                            .OrderBy(r => r.Field<DateTime>("FileDate"))
                            .Select(r =>
                            {
                                string fp = NormalizePath(r["FilePath"].ToString() ?? "");
                                string fn = r["FileName"].ToString() ?? "";
                                string full = Path.Combine(rootFolder, fp, fn);
                                double dur = GetDuration(ffmpeg, full);
                                return (r.Field<DateTime>("FileDate"),
                                        r.Field<DateTime>("FileDate").AddSeconds(dur),
                                        full);
                            })
                            .Where(x => File.Exists(x.full))
                            .ToList());

                    _cameraTimeline[device] = clips;
                }

                // Update camera tile labels
                for (int i = 0; i < Math.Min(devices.Count, _videoLabels.Count); i++)
                    _videoLabels[i].Text = devices[i];

                _playbackCursor = _globalStart;
                _isLoaded = true;
                _isPlaying = true;
                HideLoader();

                _playbackTimer.Start();
                SetPlayPauseBtn(playing: true);
            }
            catch (Exception ex)
            {
                HideLoader();
                _biz.LogError("ReviewVideo btnPlay: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Playback timer tick (mirrors WinForms PlaybackTimer_Tick) ─────────

        private async void PlaybackTimer_Tick(object? sender, EventArgs e)
        {
            if (!_isLoaded || !_isPlaying || _isDraggingSlider) return;
            string NoRecording = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "NoRecording", UserSession.UserCaptions);

            _playbackCursor = _playbackCursor.AddSeconds(1);
            double elapsed = (_playbackCursor - _globalStart).TotalSeconds;
            if (elapsed > _globalTimelineSeconds) _playbackCursor = _globalStart;
            string objSelected = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Selected", UserSession.UserCaptions);

            if (lblSelectedTime != null)
                lblSelectedTime.Text = objSelected+": " + _playbackCursor.ToString("hh:mm:ss tt");

            _isUpdatingSlider = true;
            if (timeSlider != null)
                timeSlider.Value = Math.Min(elapsed, timeSlider.Maximum);
            _isUpdatingSlider = false;

            var devices = _selectedDevices.Select(d => d.Name).ToList();

            await Task.Run(() =>
            {
                for (int i = 0; i < devices.Count && i < _mediaPlayers.Count; i++)
                {
                    string device = devices[i];
                    var player = _mediaPlayers[i];
                    var lbl = _videoLabels[i];
                    var nrp = _noRecordPanels[i];
                  
                    if (!_cameraTimeline.ContainsKey(device))
                    {
                        Dispatcher.Invoke(() =>
                        {
                            lbl.Text = $"{device} — "+ NoRecording;
                            nrp.Visibility = Visibility.Visible;
                        });
                        continue;
                    }

                    var clip = _cameraTimeline[device]
                        .FirstOrDefault(c => _playbackCursor >= c.start && _playbackCursor < c.end);

                    if (clip.file != null)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            nrp.Visibility = Visibility.Collapsed;
                        });

                        string? curMrl = player.Media?.Mrl?.Replace("file:///", "")?.Replace("/", "\\");
                        bool shouldSwitch = string.IsNullOrEmpty(curMrl) ||
                            !string.Equals(Path.GetFileName(curMrl), Path.GetFileName(clip.file),
                                           StringComparison.OrdinalIgnoreCase);

                        if (shouldSwitch)
                        {
                            try
                            {
                                Dispatcher.Invoke(() => lbl.Text = $"{device} — Switching…");
                                player.Stop();
                                var media = new Media(_libVLC!, new Uri(clip.file),
                                    ":input-fast-seek", ":network-caching=200");
                                player.Play(media);
                                long seekMs = (long)((_playbackCursor - clip.start).TotalMilliseconds);
                                Task.Delay(300).ContinueWith(_ => player.Time = seekMs);
                                string Playing = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Playing", UserSession.UserCaptions);

                                Dispatcher.Invoke(() => lbl.Text = $"{device} — " + Playing);
                            }
                            catch { Dispatcher.Invoke(() => lbl.Text = $"{device} — Error"); }
                        }
                    }
                    else
                    {
                        if (player.IsPlaying) player.Stop();
                        Dispatcher.Invoke(() =>
                        {
                            lbl.Text = $"{device} — "+ NoRecording;
                            nrp.Visibility = Visibility.Visible;
                        });
                    }
                }
            });
        }

        // ── Timeline slider ───────────────────────────────────────────────────

        private void timeSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
            => _isDraggingSlider = true;

        private async void timeSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            string Playing = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Playing", UserSession.UserCaptions);
            string objSelected = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Selected", UserSession.UserCaptions);

            _isDraggingSlider = false;
            if (!_isLoaded || _cameraTimeline == null) return;

            double secs = timeSlider?.Value ?? 0;
            _playbackCursor = _globalStart.AddSeconds(secs);
            if (lblSelectedTime != null)
                lblSelectedTime.Text = objSelected+": " + _playbackCursor.ToString("hh:mm:ss tt");

            _playbackTimer.Stop();
            _isPlaying = false;

            var devices = _selectedDevices.Select(d => d.Name).ToList();
            for (int i = 0; i < devices.Count && i < _mediaPlayers.Count; i++)
            {
                string device = devices[i];
                var player = _mediaPlayers[i];
                if (!_cameraTimeline.ContainsKey(device)) continue;

                var clip = _cameraTimeline[device]
                    .FirstOrDefault(c => _playbackCursor >= c.start && _playbackCursor < c.end);

                if (clip.file == null || !File.Exists(clip.file))
                {
                    try { player.Stop(); } catch { }
                    _noRecordPanels[i].Visibility = Visibility.Visible;
                    continue;
                }

                try
                {
                    string? curMrl = player.Media?.Mrl?.Replace("file:///", "")?.Replace("/", "\\");
                    bool sameFile = !string.IsNullOrEmpty(curMrl) &&
                        string.Equals(Path.GetFileName(curMrl), Path.GetFileName(clip.file),
                                      StringComparison.OrdinalIgnoreCase);
                    if (sameFile)
                    {
                        player.Time = (long)((_playbackCursor - clip.start).TotalMilliseconds);
                    }
                    else
                    {
                        player.Stop();
                        var media = new Media(_libVLC!, new Uri(clip.file), ":input-fast-seek", ":network-caching=200");
                        player.Play(media);
                        await Task.Delay(300);
                        player.Time = (long)((_playbackCursor - clip.start).TotalMilliseconds);
                    }
                    _noRecordPanels[i].Visibility = Visibility.Collapsed;
                    _videoLabels[i].Text = $"{device} — "+ Playing;
                }
                catch (Exception ex) { _biz.LogError($"Seek {device}: " + ex.Message); }
            }

            _isPlaying = true;
            await Task.Delay(600);
            _playbackTimer.Start();
        }

        private void timeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            string objSelected = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Selected", UserSession.UserCaptions);

            if (_isUpdatingSlider || !_isLoaded) return;
            // Live label update while dragging
            if (_isDraggingSlider && lblSelectedTime != null)
            {
                DateTime t = _globalStart.AddSeconds(e.NewValue);
                lblSelectedTime.Text = objSelected+": " + t.ToString("hh:mm:ss tt");
            }
        }

        // ── Play / Pause toggle ───────────────────────────────────────────────

        private void btnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded) return;

            if (_isPlaying)
            {
                _isPlaying = false;
                _playbackTimer.Stop();
                foreach (var p in _mediaPlayers) try { p.SetPause(true); } catch { }
                SetPlayPauseBtn(playing: false);
            }
            else
            {
                _isPlaying = true;
                foreach (var p in _mediaPlayers) try { p.SetPause(false); } catch { }
                _playbackTimer.Start();
                SetPlayPauseBtn(playing: true);
            }
        }

        private void SetPlayPauseBtn(bool playing)
        {
            string objPause = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Pause", UserSession.UserCaptions);
            string objPlay = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Play", UserSession.UserCaptions);

            if (btnPlayPause == null) return;
            if (playing)
            {
                btnPlayPause.Content = "⏸ "+ objPause;
                btnPlayPause.Background = new SolidColorBrush(Color.FromRgb(220, 38, 38));
            }
            else
            {
                btnPlayPause.Content = "▶ "+ objPlay;
                btnPlayPause.Background = new SolidColorBrush(Color.FromRgb(22, 163, 74));
            }
        }

        // ── Expand / Restore ─────────────────────────────────────────────────

        // ── Expand strategy ──────────────────────────────────────────────────────
        // Tiles are NEVER reparented anymore. Reparenting a tile's Border (which
        // hosts LibVLC's VideoView/HwndHost) between two different panels destroys
        // and recreates the underlying native Win32 window — and a freshly created
        // Win32 window paints with the OS's default white background brush for a
        // frame or two before LibVLC's video surface re-attaches and paints over
        // it. That white flash, mixed with the surrounding black letterbox, is
        // what produced the black/white "checkerboard" background in full-screen.
        //
        // Fix: keep every tile in place inside the UniformGrid (same pattern used
        // by LiveDetailsView's Enter/ExitFullscreen). Collapse the other 3 tiles
        // and resize the grid to 1×1 — UniformGrid only advances to the next cell
        // for non-collapsed children, so the single visible tile's Border
        // (Background=Black) is arranged to fill the entire area with no
        // reparenting and no native window recreation.
        private void ExpandBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn) return;
                if (btn.Tag == null || !int.TryParse(btn.Tag.ToString(), out int idx)) return;
                e.Handled = true;

                if (!_isExpanded)
                {
                    // ── EXPAND ─────────────────────────────────────────────
                    // Hide the app's left nav sidebar while a tile is expanded —
                    // otherwise it stays visible alongside the "fullscreen" video,
                    // which looks like a leftover panel behind it. Remember its
                    // prior state so restoring doesn't force it open if the user
                    // had already collapsed it themselves before expanding.
                    if (Window.GetWindow(this) is AegentVMS.WPF.Windows.MainWindow mw)
                    {
                        _sidebarWasVisibleBeforeExpand = mw.IsSidebarVisible;
                        mw.SetSidebarVisible(false);
                    }

                    // LibVLC video surfaces are Win32 HWNDs — they paint above WPF
                    // regardless of ZIndex. Collapsing the tile Border calls
                    // ShowWindow(SW_HIDE) on the inner HwndHost, suppressing the
                    // Win32 video surface so it can't bleed through the expanded tile.
                    for (int i = 0; i < _videoViews.Count; i++)
                    {
                        if (i != idx)
                        {
                            _videoViews[i].Content = null;
                            HideForegroundWindow(_videoViews[i]);
                            _tileBorders[i].Visibility = Visibility.Collapsed;
                        }
                    }

                    // The EXPANDING tile's own native video HWND was never guarded.
                    // UniformGrid resizing it from a quarter-cell up to the full 1×1
                    // cell resizes the native surface in place — Windows paints the
                    // newly-exposed area with the OS default white brush for a frame
                    // or two before LibVLC repaints the video at the new size.
                    // Two layers of masking: (1) resizeMask, routed via
                    // VideoView.Content/ForegroundWindow so it paints above the video
                    // surface, and (2) hiding the raw native HWND directly via
                    // ShowWindow(SW_HIDE) — belt-and-suspenders, since (1) alone can
                    // lag a frame behind the underlying surface's own resize (the
                    // overlay window repositions reactively to track it), which was
                    // exposing exactly the newly-grown area unmasked for one frame.
                    // The VideoView itself is deliberately left visible in WPF terms —
                    // collapsing it would pull it out of layout entirely, so the
                    // native window wouldn't actually resize until it's made visible
                    // again, moving the real resize (and its flash) to AFTER the
                    // reveal instead of safely hidden before it.
                    _resizeMasks[idx].Visibility = Visibility.Visible;
                    HideVideoSurface(_videoViews[idx]);

                    videoGrid.Rows = 1;
                    videoGrid.Columns = 1;

                    btn.Content = MakeExpandIcon(isExit: true);
                    _expandedIndex = idx;
                    _isExpanded = true;
                    try { _mediaPlayers[idx].Mute = false; } catch { }

                    RevealTileAfterLayout(idx);
                }
                else
                {
                    // ── RESTORE ────────────────────────────────────────────
                    int ri = _expandedIndex;

                    if (Window.GetWindow(this) is AegentVMS.WPF.Windows.MainWindow mwRestore)
                        mwRestore.SetSidebarVisible(_sidebarWasVisibleBeforeExpand);

                    // Same resize-flash guard on the way back down to a quarter-cell.
                    _resizeMasks[ri].Visibility = Visibility.Visible;
                    HideVideoSurface(_videoViews[ri]);

                    videoGrid.Rows = 2;
                    videoGrid.Columns = 2;

                    // Restore other tiles: show their Border, content overlay, and FW
                    for (int i = 0; i < _videoViews.Count; i++)
                    {
                        if (i != ri)
                        {
                            _tileBorders[i].Visibility = Visibility.Visible;
                            _videoViews[i].Content = _contentOverlays[i];
                            ShowForegroundWindow(_videoViews[i]);
                        }
                    }

                    btn.Content = MakeExpandIcon(isExit: false);
                    foreach (var p in _mediaPlayers) try { p.Mute = true; } catch { }
                    _isExpanded = false;
                    _expandedIndex = -1;

                    RevealTileAfterLayout(ri);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ExpandBtn_Click: " + ex.Message);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // NATIVE VIDEO SURFACE HIDE/SHOW (Win32-level, not WPF Visibility)
        //
        // VideoView's private "ForegroundWindow" field (below) is a *separate*
        // WPF overlay window LibVLCSharp uses to host click-catching content
        // above the video — hiding/showing it does NOT affect the raw video
        // surface at all. The actual video pixels are written to a different
        // private field, "_videoHwndHost" (a System.Windows.Interop.HwndHost),
        // whose public .Handle is the real native child HWND LibVLC paints into.
        //
        // Toggling that HWND directly via user32 ShowWindow (not WPF Visibility)
        // hides the raw native surface at the OS compositing level — reliably,
        // with no airspace/ZIndex caveats — while leaving the VideoView fully
        // participating in WPF layout, so HwndHost still resizes it normally
        // during the UniformGrid Rows/Columns transition (unlike collapsing the
        // VideoView, which would pull it out of layout and defer the resize
        // until it's made visible again).
        // ─────────────────────────────────────────────────────────────────────
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        private const int SW_HIDE = 0;
        private const int SW_SHOWNA = 8; // show without stealing activation/focus

        // ─────────────────────────────────────────────────────────────────────
        // ROOT-CAUSE FIX: the native video surface's own WNDCLASS is registered
        // with the OS default background brush (COLOR_WINDOW, i.e. white/light).
        // ANY time Windows erases/repaints a pixel of that HWND that LibVLC
        // hasn't (yet) written a video frame over — during a resize, right after
        // creation before the first frame arrives, or in any letterboxed padding
        // — it uses that class brush, which is why a white (not black) region
        // could show through independently of the resize-transition timing that
        // HideVideoSurface/ShowVideoSurface above guards against. Overriding the
        // class background brush to solid black via SetClassLong(Ptr) fixes this
        // at the source: it's a WNDCLASS-level change, not per-repaint, so it
        // covers every future erase for that HWND for as long as it lives, no
        // matter what triggers it.
        // ─────────────────────────────────────────────────────────────────────
        private const int GCLP_HBRBACKGROUND = -10;
        private const int BLACK_BRUSH = 4;

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern IntPtr GetStockObject(int fnObject);

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetClassLongPtr")]
        private static extern IntPtr SetClassLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetClassLong")]
        private static extern int SetClassLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        private static void SetBlackClassBackground(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;
            try
            {
                IntPtr blackBrush = GetStockObject(BLACK_BRUSH);
                if (IntPtr.Size == 8)
                    SetClassLongPtr64(hWnd, GCLP_HBRBACKGROUND, blackBrush);
                else
                    SetClassLong32(hWnd, GCLP_HBRBACKGROUND, blackBrush.ToInt32());
            }
            catch { }
        }

        // Setting the class brush (above) only affects FUTURE erases — it does not
        // retroactively repaint a region the OS already erased to white before the
        // brush was overridden (e.g. right after a minimize/restore cycle, if the
        // native video surface lost/recreated its rendering resources and the OS
        // erased it before LibVLC's next frame arrived). RedrawWindow with
        // RDW_ERASE forces an immediate synchronous erase — now using our black
        // brush — rather than waiting for the next real video frame to overwrite it.
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_ERASE = 0x0004;
        private const uint RDW_UPDATENOW = 0x0100;
        private const uint RDW_ALLCHILDREN = 0x0080;

        private static void ForceBlackRepaint(VideoView view)
        {
            var h = GetVideoSurfaceHandle(view); // also re-applies SetBlackClassBackground
            if (h != IntPtr.Zero)
                RedrawWindow(h, IntPtr.Zero, IntPtr.Zero,
                    RDW_INVALIDATE | RDW_ERASE | RDW_UPDATENOW | RDW_ALLCHILDREN);
        }

        private static IntPtr GetVideoSurfaceHandle(VideoView view)
        {
            try
            {
                foreach (var f in typeof(VideoView).GetFields(
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance))
                {
                    if (typeof(HwndHost).IsAssignableFrom(f.FieldType) &&
                        f.GetValue(view) is HwndHost host && host.Handle != IntPtr.Zero)
                    {
                        SetBlackClassBackground(host.Handle);
                        return host.Handle;
                    }
                }
            }
            catch { }
            return IntPtr.Zero;
        }

        // See the comment at the AddHook call in UserControl_Loaded: Static
        // controls fill their background with the brush their parent returns
        // for WM_CTLCOLORSTATIC (default: COLOR_BTNFACE, white-ish), ignoring
        // the class brush. Return a black stock brush for our video surfaces.
        private const int WM_CTLCOLORSTATIC = 0x0138;

        private IntPtr VideoSurfaceCtlColorHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_CTLCOLORSTATIC)
            {
                // lParam = HWND of the Static control being painted. Handles are
                // created lazily (after template apply), so refresh on a miss.
                if (!_videoSurfaceHandles.Contains(lParam))
                    RefreshVideoSurfaceHandles();
                if (_videoSurfaceHandles.Contains(lParam))
                {
                    handled = true;
                    return GetStockObject(BLACK_BRUSH);
                }
            }
            return IntPtr.Zero;
        }

        private void RefreshVideoSurfaceHandles()
        {
            _videoSurfaceHandles.Clear();
            foreach (var v in _videoViews)
            {
                var h = GetVideoSurfaceHandle(v);
                if (h != IntPtr.Zero) _videoSurfaceHandles.Add(h);
            }
        }

        private static void HideVideoSurface(VideoView view)
        {
            var h = GetVideoSurfaceHandle(view);
            if (h != IntPtr.Zero) ShowWindow(h, SW_HIDE);
        }

        private static void ShowVideoSurface(VideoView view)
        {
            var h = GetVideoSurfaceHandle(view);
            if (h != IntPtr.Zero) ShowWindow(h, SW_SHOWNA);
        }

        // Find LibVLC's private ForegroundWindow field via reflection and Hide()/Show() it.
        private static void HideForegroundWindow(VideoView view)
        {
            try
            {
                foreach (var f in typeof(VideoView).GetFields(
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance))
                {
                    if (f.GetValue(view) is Window w) { w.Hide(); return; }
                }
            }
            catch { }
        }

        private static void ShowForegroundWindow(VideoView view)
        {
            try
            {
                foreach (var f in typeof(VideoView).GetFields(
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance))
                {
                    if (f.GetValue(view) is Window w) { w.Show(); return; }
                }
            }
            catch { }
        }

        // Waits for the resize/relayout triggered by the Rows/Columns change
        // (2×2 ↔ 1×1) to actually settle before lifting the given tile's
        // resizeMask. A single ContextIdle dispatch only guarantees WPF's own
        // layout pass has finished — it does NOT guarantee the native Win32
        // video surface has finished resizing/repainting, which can still be in
        // flight (e.g. under GPU/CPU load), letting its default white repaint
        // bleed through before unmasking. Debounce off videoGrid's SizeChanged
        // instead and only unmask once the size has been stable for the settle
        // interval, keeping the resize hidden behind the mask (rendered above
        // the native surface via VideoView.Content/ForegroundWindow) for the
        // entire duration of the transition.
        private void RevealTileAfterLayout(int tileIndex)
        {
            _pendingRevealTileIndex = tileIndex;
            RestartResizeSettleTimer();
        }

        private void RestartResizeSettleTimer()
        {
            if (_resizeSettleTimer == null)
            {
                _resizeSettleTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                _resizeSettleTimer.Tick += (s, args) =>
                {
                    _resizeSettleTimer!.Stop();
                    int tileIndex = _pendingRevealTileIndex;
                    _pendingRevealTileIndex = -1;
                    if (tileIndex >= 0 && tileIndex < _resizeMasks.Count)
                    {
                        ShowVideoSurface(_videoViews[tileIndex]);
                        _resizeMasks[tileIndex].Visibility = Visibility.Collapsed;
                    }
                };
            }
            _resizeSettleTimer.Stop();
            _resizeSettleTimer.Start();
        }

        // videoGrid's SizeChanged keeps firing while the UniformGrid's Rows/
        // Columns-driven relayout (and any parent window resize during it) is
        // still settling. Restart the settle timer on every tick so the pending
        // tile is never revealed mid-resize.
        private void videoGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_pendingRevealTileIndex >= 0)
                RestartResizeSettleTimer();
        }

        // Fully restores the 2×2 grid state if a tile is currently expanded —
        // shared by btnCancel_Click and btnPlay_Click. btnPlay_Click previously
        // didn't call this at all: if a tile was expanded when Play was clicked,
        // the other 3 tiles stayed Collapsed/Content=null (as ExpandBtn_Click had
        // left them) for the entire new playback session, so only one of the four
        // selected cameras ever loaded. Any in-flight expand/restore resize-settle
        // timer is also cancelled and the previously-expanded tile's own mask/
        // native-surface visibility explicitly restored, since the ordinary
        // restore path (RevealTileAfterLayout, on a timer) might not have fired
        // yet if this runs mid-transition.
        private void RestoreGridIfExpanded()
        {
            if (!_isExpanded) return;

            int ri = _expandedIndex;

            if (Window.GetWindow(this) is AegentVMS.WPF.Windows.MainWindow mw)
                mw.SetSidebarVisible(_sidebarWasVisibleBeforeExpand);

            _resizeSettleTimer?.Stop();
            _pendingRevealTileIndex = -1;
            if (ri >= 0 && ri < _resizeMasks.Count)
            {
                ShowVideoSurface(_videoViews[ri]);
                _resizeMasks[ri].Visibility = Visibility.Collapsed;
            }

            videoGrid.Rows = 2;
            videoGrid.Columns = 2;
            for (int i = 0; i < _videoViews.Count; i++)
            {
                if (i != ri)
                {
                    _tileBorders[i].Visibility = Visibility.Visible;
                    _videoViews[i].Content = _contentOverlays[i];
                    ShowForegroundWindow(_videoViews[i]);
                }
            }
            // Reset the expand button back to its collapsed-state icon
            if (ri >= 0 && ri < _contentOverlays.Count &&
                _contentOverlays[ri].Children.OfType<Button>().FirstOrDefault() is Button expandBtn)
            {
                expandBtn.Content = MakeExpandIcon(isExit: false);
            }
            _isExpanded = false;
            _expandedIndex = -1;
        }

        // ── Cancel / Clear ────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            _playbackTimer.Stop();
            _isPlaying = _isLoaded = false;
            foreach (var mp in _mediaPlayers) try { mp.Stop(); } catch { }
            foreach (var lbl in _videoLabels) lbl.Text = $"Camera {_videoLabels.IndexOf(lbl) + 1}";
            foreach (var nr in _noRecordPanels) nr.Visibility = Visibility.Collapsed;

            RestoreGridIfExpanded();

            _selectedDevices.Clear();
            UpdateSelectedDeviceText();
            _cameraTimeline.Clear();

            if (timeSlider != null) timeSlider.Value = 0;
            string objSelected = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Selected", UserSession.UserCaptions);

            if (lblSelectedTime != null) lblSelectedTime.Text = objSelected +": 00:00:00";
            if (lblStartTime != null) lblStartTime.Text = "00:00:00";
            if (lblEndTime != null) lblEndTime.Text = "23:59:59";
            SetPlayPauseBtn(playing: false);

            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void ShowLoader(string msg)
        {
            if (pnlLoader != null) pnlLoader.Visibility = Visibility.Visible;
            if (lblLoading != null) lblLoading.Text = msg;
            // Win32 HWNDs (LibVLC) always paint above WPF ZIndex.
            // Collapse tiles + hide ForegroundWindows so they don't bleed over the overlay.
            foreach (var tb in _tileBorders) tb.Visibility = Visibility.Collapsed;
            foreach (var v  in _videoViews)  HideForegroundWindow(v);
        }

        private void HideLoader()
        {
            if (pnlLoader != null) pnlLoader.Visibility = Visibility.Collapsed;
            // Restore tiles (unless we're in expanded mode — those are managed by ExpandBtn_Click)
            if (!_isExpanded)
            {
                foreach (var tb in _tileBorders) tb.Visibility = Visibility.Visible;
                foreach (var v  in _videoViews)  ShowForegroundWindow(v);
            }
        }

        private static string NormalizePath(string p)
        {
            if (string.IsNullOrWhiteSpace(p)) return "";
            p = p.Replace("/", "\\").Trim();
            if (p.StartsWith("\\")) p = p.TrimStart('\\');
            return p;
        }

        private double GetDuration(string ffmpeg, string path)
        {
            if (!File.Exists(path)) return 0;
            var psi = new ProcessStartInfo
            {
                FileName = ffmpeg,
                Arguments = $"-i \"{path}\"",
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var proc = Process.Start(psi))
            {
                string o = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                var m = Regex.Match(o, @"Duration:\s(\d+):(\d+):(\d+\.\d+)");
                if (!m.Success) return 0;
                return int.Parse(m.Groups[1].Value) * 3600 +
                       int.Parse(m.Groups[2].Value) * 60 +
                       double.Parse(m.Groups[3].Value);
            }
        }
    }
}