using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using LibVLCSharp.Shared;
using LibVLCSharp.WPF;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// Live View popup used by the Device Discovery window's per-profile "Play"
    /// button. Plays the stream over RTSP/TCP with the shared <see cref="App.VLC"/>
    /// instance (falling back to a private LibVLC if the shared one is unavailable).
    ///
    /// Beyond basic playback it offers: Pause / Stop / Reconnect, volume + mute,
    /// a Low Latency toggle, Snapshot-to-Pictures, Fullscreen, an ONVIF profile
    /// selector, and — for PTZ-capable cameras — a hold-to-move direction pad,
    /// zoom, movement speed and preset Go/Save (all via ONVIF PTZ SOAP calls).
    /// </summary>
    public partial class StreamPreviewWindow : Window
    {
        private readonly OnvifDiscoveredDevice? _dev;   // null → plain-URI mode (no PTZ/profiles)
        private readonly string _user;
        private readonly string _password;

        private OnvifStreamProfile? _profile;   // currently playing profile (rich mode)
        private string _streamUri;

        private LibVLC? _ownLibVlc;   // only set when App.VLC was unavailable
        private MediaPlayer? _player;
        private Media? _media;

        private bool _paused;
        private bool _stopped;
        private bool _fullscreen;
        private WindowStyle _prevStyle;
        private WindowState _prevState;
        private ResizeMode _prevResize;

        private bool _ptzMoving;
        private bool _suppressProfileChange;
        private List<OnvifPtzPreset> _presets = new();

        // fps: displayed-picture delta sampled once per second
        private System.Windows.Threading.DispatcherTimer? _fpsTimer;
        private int _lastDisplayedPictures;
        private readonly AegentBusinessAccess _biz;
        // ── Constructors ──────────────────────────────────────────────────────

        /// <summary>Rich mode — full Live View with profile selector and PTZ.</summary>
        public StreamPreviewWindow(OnvifDiscoveredDevice dev, OnvifStreamProfile profile,
                                   string? user, string? password)
            : this(profile?.StreamUri ?? string.Empty,
                   dev?.DisplayName ?? "Camera",
                   user, password)
        {
            _dev = dev;
            _profile = profile;

            txtUri.Text = string.IsNullOrWhiteSpace(dev?.IPAddress)
                ? _streamUri
                : $"{dev!.IPAddress}   •   {_streamUri}";

            // Profile dropdown — every profile of the device, current one selected.
            var playable = dev?.Profiles?.ToList() ?? new List<OnvifStreamProfile>();
            _suppressProfileChange = true;
            cbProfile.ItemsSource = playable;
            cbProfile.SelectedItem = playable.FirstOrDefault(p => p.Token == profile?.Token)
                                     ?? (object?)profile;
            _suppressProfileChange = false;
            cbProfile.IsEnabled = playable.Count > 1;
        }

        /// <summary>Plain-URI mode — kept for callers that only have an RTSP address.</summary>
        public StreamPreviewWindow(string streamUri, string title, string? user, string? password)
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            _streamUri = streamUri ?? string.Empty;
            _user = user ?? string.Empty;
            _password = password ?? string.Empty;
            string LiveView = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "LiveView", UserSession.UserCaptions);
            string t = string.IsNullOrWhiteSpace(title) ? "Live View" : title;
            Title = LiveView + t;
            lblTitle.Text = t;
            txtUri.Text = _streamUri;
        }

        // ── Startup ───────────────────────────────────────────────────────────

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();
                LibVLC? vlc = App.VLC;
                if (vlc == null)
                {
                    try { Core.Initialize(); } catch { }
                    _ownLibVlc = new LibVLC("--no-video-title-show");
                    vlc = _ownLibVlc;
                }

                var player = new MediaPlayer(vlc) { Mute = true };   // muted preview by default
                player.Playing += Player_Playing;
                player.EncounteredError += Player_Error;
                _player = player;
                videoView.MediaPlayer = player;

                await StartPlaybackAsync();

                // The native video surface's WNDCLASS is registered with the OS
                // default background brush (white). Any erase of a pixel LibVLC has
                // not yet painted shows that white brush — override it to black.
                await Dispatcher.InvokeAsync(() => { },
                    System.Windows.Threading.DispatcherPriority.Render);
                ForceBlackRepaint(videoView);

                // fps counter — displayed-frame delta per second
                _fpsTimer = new System.Windows.Threading.DispatcherTimer
                { Interval = TimeSpan.FromSeconds(1) };
                _fpsTimer.Tick += FpsTimer_Tick;
                _fpsTimer.Start();

                // PTZ panel + presets for PTZ-capable ONVIF devices
                if (_dev != null && _dev.HasPtz && _profile != null)
                {
                    pnlPtz.Visibility = Visibility.Visible;
                    await LoadPresetsAsync();
                }
            }

            catch (Exception ex)
            {
                string CouldNotStart = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "CouldNotStart", UserSession.UserCaptions);
                string Error = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Error", UserSession.UserCaptions);

                lblOverlay.Text = CouldNotStart;
                lblStatus.Text = Error + ex.Message;
            }
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "StreamPreview");
                string ZoomIn = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "btnZoomIn", UserSession.UserCaptions);
                string ZoomOut = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "btnZoomOut", UserSession.UserCaptions);
                btnZoomIn.ToolTip = ZoomIn;
                btnZoomOut.ToolTip = ZoomOut;
            }
            catch (Exception ex)
            {
                _biz.LogError("ImportVideosView LoadCaptions: " + ex.Message);
            }
        }
        /// <summary>(Re)builds the Media for the current URI/options and plays it.</summary>
        private async Task StartPlaybackAsync()
        {
            MediaPlayer? player = _player;
            if (player == null || string.IsNullOrWhiteSpace(_streamUri)) return;
            string Connecting = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Connecting", UserSession.UserCaptions);

            lblOverlay.Text = Connecting;
            lblOverlay.Visibility = Visibility.Visible;
            lblStatus.Text = Connecting;

            bool lowLatency = tglLowLatency.IsChecked == true;

            // Media() + AddOption() can do small amounts of I/O — keep them off
            // the UI thread (same pattern as LiveDetailsView).
            string uri = _streamUri, user = _user, pwd = _password;
            LibVLC? vlcCapture = _ownLibVlc ?? App.VLC;
            if (vlcCapture == null) return;
            LibVLC vlcLocal = vlcCapture;

            Media media = await Task.Run(() =>
            {
                var m = new Media(vlcLocal, uri, FromType.FromLocation);
                m.AddOption(":rtsp-tcp");                 // TCP survives VPN/NAT far better than UDP RTP
                m.AddOption(lowLatency ? ":network-caching=100" : ":network-caching=300");
                m.AddOption(":clock-jitter=0");
                m.AddOption(":clock-synchro=0");

                // ONVIF GetStreamUri usually returns a URI without credentials —
                // pass the ones from the discovery window unless already embedded.
                bool uriHasCreds = false;
                try { uriHasCreds = !string.IsNullOrEmpty(new Uri(uri).UserInfo); } catch { }
                if (!uriHasCreds && user.Length > 0)
                {
                    m.AddOption(":rtsp-user=" + user);
                    m.AddOption(":rtsp-pwd=" + pwd);
                }
                return m;
            });

            // The window may have been closed while the media was being built.
            if (_player != player) { try { media.Dispose(); } catch { } return; }

            Media? old = _media;
            _media = media;
            player.Play(media);
            try { old?.Dispose(); } catch { }

            _paused = false;
            _stopped = false;
            string Pause = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Pause", UserSession.UserCaptions);

            btnPause.Content = Pause;
            btnPause.IsEnabled = true;
        }

        // ── Player events (raised on LibVLC threads) ──────────────────────────

        private void Player_Playing(object? sender, EventArgs e)
            => Dispatcher.BeginInvoke(new Action(() =>
            {
                lblOverlay.Visibility = Visibility.Collapsed;
                string Playing = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Playing", UserSession.UserCaptions);

                lblStatus.Text = Playing;
                try { if (_player != null) _player.Volume = (int)sldVolume.Value; } catch { }
                ShowLiveSurface();              // drop the paused freeze-frame, if any
                ForceBlackRepaint(videoView);   // re-assert black letterbox padding
            }));

        private void Player_Error(object? sender, EventArgs e)
            => Dispatcher.BeginInvoke(new Action(() =>
            {
                string CouldNotPlay = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "CouldNotPlay", UserSession.UserCaptions);
                string CheckCredentials = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "CheckCredentials", UserSession.UserCaptions);
                string VPNConnected = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "VPNConnected", UserSession.UserCaptions);
                string PlaybackFailed = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PlaybackFailed", UserSession.UserCaptions);

                ShowLiveSurface();   // overlay lives in the VideoView — make it visible again
                lblOverlay.Text = CouldNotPlay +
                                 CheckCredentials +
                                  VPNConnected;
                lblOverlay.Visibility = Visibility.Visible;
                lblStatus.Text = PlaybackFailed;
            }));

        private void FpsTimer_Tick(object? sender, EventArgs e)
        {
            int fps = 0;
            try
            {
                var media = _media;
                if (media != null && _player != null && _player.IsPlaying)
                {
                    int displayed = media.Statistics.DisplayedPictures;
                    fps = Math.Max(0, displayed - _lastDisplayedPictures);
                    _lastDisplayedPictures = displayed;
                }
                else _lastDisplayedPictures = 0;
            }
            catch { }
            string ONVIFProfile = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "ONVIFProfile", UserSession.UserCaptions);

            lblStreamInfo.Text = $"{fps} {ONVIFProfile}";
        }

        // ── Playback controls ─────────────────────────────────────────────────

        private async void btnPause_Click(object sender, RoutedEventArgs e)
        {
            string Resume = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Resume", UserSession.UserCaptions);
            string Pause = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Pause", UserSession.UserCaptions);
            string Paused = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Paused", UserSession.UserCaptions);

            var player = _player;
            if (player == null || _stopped) return;

            if (!_paused)
            {
                // ── Pause ────────────────────────────────────────────────────
                _paused = true;
                btnPause.Content = Resume;
                lblStatus.Text = Paused;

                // Freeze-frame: grab the current picture into the WPF Image that
                // covers the video area. Pausing/stopping a live RTSP pipeline
                // releases the native vout, whose surface then erases to WHITE —
                // the captured frame (or the black backdrop) hides that.
                await ShowPausedFrameAsync(player);
                if (!_paused || _stopped || !ReferenceEquals(_player, player)) return;

                try { player.SetPause(true); } catch { }

                // Some cameras' live streams report "not pausable" and LibVLC
                // silently ignores set_pause — the pipeline keeps running while
                // the button says Resume. Fall back to stopping it; the frozen
                // frame stays on screen and Resume reconnects either way.
                // (Stop() can block on RTSP teardown over a slow VPN — off the UI thread.)
                await Task.Delay(400);
                if (_paused && !_stopped && ReferenceEquals(_player, player)
                    && player.State == VLCState.Playing)
                    await Task.Run(() => { try { player.Stop(); } catch { } });
            }
            else
            {
                // ── Resume ───────────────────────────────────────────────────
                // Resuming a paused live stream with SetPause(false) plays the
                // stale buffered picture, or stalls entirely once the camera's
                // RTSP session has timed out (status said "Playing" at 0 fps).
                // Rebuild the connection instead so Resume always rejoins live.
                _paused = false;
                btnPause.IsEnabled = false;
                try { await StartPlaybackAsync(); }
                finally { btnPause.IsEnabled = true; }
            }
        }

        /// <summary>
        /// Captures the currently displayed picture and shows it in
        /// <c>imgPausedFrame</c>, hiding the native video surface underneath.
        /// If the capture fails the surface is still hidden, so the paused
        /// window shows the black backdrop rather than an erased white HWND.
        /// </summary>
        private async Task ShowPausedFrameAsync(MediaPlayer player)
        {
            System.Windows.Media.Imaging.BitmapImage? bmp = null;
            string file = Path.Combine(Path.GetTempPath(),
                $"AegentVMS_PauseFrame_{Guid.NewGuid():N}.png");
            try
            {
                if (player.TakeSnapshot(0, file, 0, 0))
                {
                    // TakeSnapshot writes the PNG asynchronously — wait for it.
                    for (int i = 0; i < 20; i++)
                    {
                        await Task.Delay(75);
                        try
                        {
                            var fi = new FileInfo(file);
                            if (fi.Exists && fi.Length > 0) break;
                        }
                        catch { }
                    }

                    var b = new System.Windows.Media.Imaging.BitmapImage();
                    b.BeginInit();
                    b.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    b.UriSource = new Uri(file);
                    b.EndInit();          // OnLoad → decoded now, file no longer needed
                    b.Freeze();
                    bmp = b;
                }
            }
            catch { bmp = null; }
            finally
            {
                try { File.Delete(file); } catch { }
            }

            imgPausedFrame.Source = bmp;
            imgPausedFrame.Visibility = bmp != null ? Visibility.Visible : Visibility.Collapsed;
            videoView.Visibility = Visibility.Hidden;   // native surface erases white once paused/stopped
        }

        /// <summary>Restores the live video surface and drops the frozen frame.</summary>
        private void ShowLiveSurface()
        {
            videoView.Visibility = Visibility.Visible;
            imgPausedFrame.Visibility = Visibility.Collapsed;
            imgPausedFrame.Source = null;
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            var player = _player;
            if (player == null) return;

            _stopped = true;
            _paused = false;
            string Pause = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Pause", UserSession.UserCaptions);
            string Stopped = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Stopped", UserSession.UserCaptions);
            string Reconnect = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Reconnect", UserSession.UserCaptions);

            btnPause.Content = Pause;
            btnPause.IsEnabled = false;
            ShowLiveSurface();   // drop any paused freeze-frame so the overlay is visible
            lblOverlay.Text = Reconnect;
            lblOverlay.Visibility = Visibility.Visible;
            lblStatus.Text = Stopped;

            // Stop() can block on RTSP teardown over a slow VPN — off the UI thread.
            _ = Task.Run(() => { try { player.Stop(); } catch { } });
        }

        private async void btnReconnect_Click(object sender, RoutedEventArgs e)
        {
            btnReconnect.IsEnabled = false;
            try { await StartPlaybackAsync(); }
            finally { btnReconnect.IsEnabled = true; }
        }

        private void btnMute_Click(object sender, RoutedEventArgs e)
        {
            var player = _player;
            if (player == null) return;
            try
            {
                player.Mute = !player.Mute;
                btnMute.Content = player.Mute ? "🔇" : "🔊";
            }
            catch { }
        }

        private void sldVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            try { if (_player != null) _player.Volume = (int)e.NewValue; } catch { }
        }

        private async void tglLowLatency_Changed(object sender, RoutedEventArgs e)
        {
            // Buffering is a media option — takes effect on the next connection.
            if (_player == null || _media == null) return;   // still starting up
            string LowLatencyOn = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "LowLatencyOn", UserSession.UserCaptions);

            string LowLatencyOff = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "LowLatencyOff", UserSession.UserCaptions);

            lblStatus.Text = tglLowLatency.IsChecked == true
                ? LowLatencyOn
                : LowLatencyOff;
            await StartPlaybackAsync();
        }

        private void btnSnapshot_Click(object sender, RoutedEventArgs e)
        {
            var player = _player;
            if (player == null || !player.IsPlaying)
            {
                string SnapshotNeed = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "SnapshotNeed", UserSession.UserCaptions);
                lblStatus.Text = SnapshotNeed;
                return;
            }
            string SnapshotFailed = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "SnapshotFailed", UserSession.UserCaptions);

            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                    "AegentVMS Snapshots");
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, $"Snapshot_{DateTime.Now:yyyyMMdd_HHmmss}.png");

                bool ok = player.TakeSnapshot(0, file, 0, 0);   // 0×0 → native resolution
                string SnapshotSaved = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "SnapshotSaved", UserSession.UserCaptions);

                lblStatus.Text = ok ? $"{SnapshotSaved} {file}" : SnapshotFailed;
            }
            catch (Exception ex)
            {
                lblStatus.Text = SnapshotFailed + ex.Message;
            }
        }

        private void btnFullscreen_Click(object sender, RoutedEventArgs e) => ToggleFullscreen();

        private void ToggleFullscreen()
        {
            string ExitFullscreen = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "ExitFullscreen", UserSession.UserCaptions);
            string FullscreenPress = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "FullscreenPress", UserSession.UserCaptions);
            string Fullscreen = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Fullscreen", UserSession.UserCaptions);

            if (!_fullscreen)
            {
                _prevStyle = WindowStyle;
                _prevState = WindowState;
                _prevResize = ResizeMode;
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                WindowState = WindowState.Normal;      // force a state change so Maximized covers the taskbar
                WindowState = WindowState.Maximized;
                pnlHeader.Visibility = Visibility.Collapsed;
                btnFullscreen.Content = ExitFullscreen;
                _fullscreen = true;
                lblStatus.Text = FullscreenPress;
            }
            else
            {
                WindowStyle = _prevStyle;
                ResizeMode = _prevResize;
                WindowState = _prevState;
                pnlHeader.Visibility = Visibility.Visible;
                btnFullscreen.Content = Fullscreen;
                _fullscreen = false;
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _fullscreen)
            {
                e.Handled = true;
                ToggleFullscreen();
            }
        }

        private void btnClosePreview_Click(object sender, RoutedEventArgs e) => Close();

        // ── Profile switching ─────────────────────────────────────────────────

        private async void cbProfile_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressProfileChange) return;
            if (cbProfile.SelectedItem is not OnvifStreamProfile profile || profile == _profile)
                return;
            string Profile = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Profile", UserSession.UserCaptions);
            string NostreamURI = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "NostreamURI", UserSession.UserCaptions);

            if (string.IsNullOrWhiteSpace(profile.StreamUri))
            {
                lblStatus.Text = $"{Profile} “{profile.Name}” {NostreamURI}";
                _suppressProfileChange = true;
                cbProfile.SelectedItem = _profile;
                _suppressProfileChange = false;
                return;
            }
            string SwitchingTo = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "SwitchingTo", UserSession.UserCaptions);

            _profile = profile;
            _streamUri = profile.StreamUri;
            txtUri.Text = string.IsNullOrWhiteSpace(_dev?.IPAddress)
                ? _streamUri
                : $"{_dev!.IPAddress}   •   {_streamUri}";
            lblStatus.Text = $"{SwitchingTo} {profile.Name}…";
            await StartPlaybackAsync();
        }

        // ── PTZ ───────────────────────────────────────────────────────────────

        private async void Ptz_Down(object sender, MouseButtonEventArgs e)
        {
            if (_dev == null || _profile == null) return;
            string[] parts = ((sender as FrameworkElement)?.Tag as string ?? "").Split(',');
            if (parts.Length != 3) return;

            double spd = sldPtzSpeed.Value;
            double pan = int.Parse(parts[0], CultureInfo.InvariantCulture) * spd;
            double tilt = int.Parse(parts[1], CultureInfo.InvariantCulture) * spd;
            double zoom = int.Parse(parts[2], CultureInfo.InvariantCulture) * spd;

            _ptzMoving = true;
            try
            {
                await OnvifDiscoveryService.PtzContinuousMoveAsync(
                    _dev, _profile.Token, _user, _password, pan, tilt, zoom);
            }

            catch (Exception ex)
            {
                string PTZ = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZ", UserSession.UserCaptions);

                _ptzMoving = false;
                lblPtzStatus.Text = PTZ + ex.Message;
            }
        }

        private void Ptz_Up(object sender, MouseButtonEventArgs e) => StopPtzMove();
        private void Ptz_Leave(object sender, MouseEventArgs e) => StopPtzMove();
        private void PtzStop_Click(object sender, RoutedEventArgs e) { _ptzMoving = true; StopPtzMove(); }

        private async void StopPtzMove()
        {
            if (!_ptzMoving || _dev == null || _profile == null) return;
            _ptzMoving = false;
            try
            {
                await OnvifDiscoveryService.PtzStopAsync(_dev, _profile.Token, _user, _password);
            }
            catch (Exception ex)
            {
                string PTZ = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZ", UserSession.UserCaptions);

                lblPtzStatus.Text = PTZ + ex.Message;
            }
        }

        // ── PTZ presets ───────────────────────────────────────────────────────

        private async Task LoadPresetsAsync()
        {
            if (_dev == null || _profile == null) return;
            string PTZLoaded = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZLoaded", UserSession.UserCaptions);
            string PTZPresets = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZPresets", UserSession.UserCaptions);
            string PTZCouldNot = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZCouldNot", UserSession.UserCaptions);

            try
            {
                _presets = await OnvifDiscoveryService.PtzGetPresetsAsync(
                    _dev, _profile.Token, _user, _password);
                cbPreset.ItemsSource = _presets;
                lblPtzStatus.Text = $"{PTZLoaded} {_presets.Count} {PTZPresets}";
            }
            catch (Exception ex)
            {
                lblPtzStatus.Text = PTZCouldNot + ex.Message;
            }
        }

        private async void btnPresetGo_Click(object sender, RoutedEventArgs e)
        {
            if (_dev == null || _profile == null) return;

            // Selected item, or a typed name that matches an existing preset.
            OnvifPtzPreset? preset = cbPreset.SelectedItem as OnvifPtzPreset
                ?? _presets.FirstOrDefault(p =>
                       string.Equals(p.Name, cbPreset.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (preset == null)
            {
                string PTZSelect = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZSelect", UserSession.UserCaptions);

                lblPtzStatus.Text = PTZSelect;
                return;
            }
            try
            {
                string PTZMoving = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZMoving", UserSession.UserCaptions);

                await OnvifDiscoveryService.PtzGotoPresetAsync(
                    _dev, _profile.Token, preset.Token, _user, _password);
                lblPtzStatus.Text = $"{PTZMoving} “{preset.Name}”…";
            }
            catch (Exception ex)
            {
                string PTZGo = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZGo", UserSession.UserCaptions);

                lblPtzStatus.Text = PTZGo + ex.Message;
            }
        }

        private async void btnPresetSave_Click(object sender, RoutedEventArgs e)
        {
            if (_dev == null || _profile == null) return;

            string name = cbPreset.Text?.Trim() ?? string.Empty;
            string Preset = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "Preset", UserSession.UserCaptions);

            if (name.Length == 0) name = $"{Preset} {_presets.Count + 1}";

            try
            {
                await OnvifDiscoveryService.PtzSetPresetAsync(
                    _dev, _profile.Token, name, _user, _password);
                await LoadPresetsAsync();
                string PTZPreset = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZPreset", UserSession.UserCaptions);
                string SavedLoaded = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "SavedLoaded", UserSession.UserCaptions);
                string PTZPresets = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZPresets", UserSession.UserCaptions);

                lblPtzStatus.Text = $"{PTZPreset} “{name}” {SavedLoaded} {_presets.Count} {PTZPresets}";
            }
            catch (Exception ex)
            {
                string PTZSavefailed = ClsCommon.LoadDropDownDefaultValue("StreamPreview", 38, "PTZSavefailed", UserSession.UserCaptions);

                lblPtzStatus.Text = PTZSavefailed + ex.Message;
            }
        }

        // ── Native video surface: black background (ported from PlayVideoWindow) ──
        //
        // The video HWND's WNDCLASS background brush is COLOR_WINDOW (white/light);
        // overriding it to the stock black brush makes every erase — creation,
        // resize, letterbox padding — paint black instead of white.

        private const int GCLP_HBRBACKGROUND = -10;
        private const int BLACK_BRUSH = 4;

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern IntPtr GetStockObject(int fnObject);

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetClassLongPtr")]
        private static extern IntPtr SetClassLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetClassLong")]
        private static extern int SetClassLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_ERASE = 0x0004;
        private const uint RDW_ALLCHILDREN = 0x0080;
        private const uint RDW_UPDATENOW = 0x0100;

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

        /// <summary>Applies the black class brush and forces an immediate re-erase,
        /// so any region already erased to white is repainted black right away.</summary>
        private static void ForceBlackRepaint(VideoView view)
        {
            IntPtr h = GetVideoSurfaceHandle(view);   // also re-applies the black brush
            if (h != IntPtr.Zero)
                RedrawWindow(h, IntPtr.Zero, IntPtr.Zero,
                    RDW_INVALIDATE | RDW_ERASE | RDW_UPDATENOW | RDW_ALLCHILDREN);
        }

        private static IntPtr GetVideoSurfaceHandle(VideoView view)
        {
            try
            {
                foreach (FieldInfo f in typeof(VideoView).GetFields(
                    BindingFlags.NonPublic | BindingFlags.Instance))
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

        // ── Teardown ──────────────────────────────────────────────────────────

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try { _fpsTimer?.Stop(); } catch { }
            _fpsTimer = null;

            // Best-effort PTZ stop so the camera never keeps panning after close.
            if (_ptzMoving && _dev != null && _profile != null)
            {
                var dev = _dev; var token = _profile.Token; var u = _user; var p = _password;
                _ = Task.Run(() =>
                {
                    try { OnvifDiscoveryService.PtzStopAsync(dev, token, u, p).Wait(3000); } catch { }
                });
                _ptzMoving = false;
            }

            MediaPlayer? player = _player;
            Media? media = _media;
            LibVLC? own = _ownLibVlc;
            _player = null;
            _media = null;
            _ownLibVlc = null;

            if (player != null)
            {
                try { player.Playing -= Player_Playing; } catch { }
                try { player.EncounteredError -= Player_Error; } catch { }
            }
            try { videoView.MediaPlayer = null; } catch { }

            // Stop() can block on RTSP teardown over a slow VPN — keep it off the UI thread.
            _ = Task.Run(() =>
            {
                try { player?.Stop(); } catch { }
                try { player?.Dispose(); } catch { }
                try { media?.Dispose(); } catch { }
                try { own?.Dispose(); } catch { }
            });
        }
    }
}
