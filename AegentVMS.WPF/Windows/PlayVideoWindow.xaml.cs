using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using LibVLCSharp.Shared;
using LibVLCSharp.WPF;
using NAudio.Wave;
using OpenCvSharp;
using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;


namespace AegentVMS.WPF.Windows
{
    public partial class PlayVideoWindow : System.Windows.Window
    {
        // ── VLC ────────────────────────────────────────────────────────────────
        private LibVLC? _libVLC;
        private MediaPlayer? _mediaPlayer;

        // ── State ──────────────────────────────────────────────────────────────
        private readonly AegentBusinessAccess _biz;
        private DataTable? _fullResults;
        private int _currentRowIndex;
        private string _videoFilePath;
        private string _reserveDate;
        private int _fileID;
        private int _deviceTypeID;
        private bool _isFullscreen;
        private bool _isDragging;
        private bool _isUpdatingSlider;  // guard against feedback loop

        // ── Fullscreen resize masking ─────────────────────────────────────────
        private bool _resizeMasked;
        private DispatcherTimer? _resizeSettleTimer;

        // ── Minimize/restore repaint guard ──────────────────────────────────────
        private WindowState _lastWindowState = WindowState.Normal;

        // Video dimensions (for crop/angle buttons)
        public int VideoWidth { get; private set; }
        public int VideoHeight { get; private set; }

        // ── Timer ─────────────────────────────────────────────────────────────
        private DispatcherTimer? _progressTimer;

        // ── Constructor ───────────────────────────────────────────────────────
        public PlayVideoWindow(
            string videoFilePath, int fileID, int deviceTypeID,
            string reserveDate, DataTable results, int rowIndex)
        {
            InitializeComponent();

            _biz = new AegentBusinessAccess(
                                 UserSession.isLocalServer,
                                 UserSession.isRemoteServer,
                                 UserSession.isHybridServer);
            _videoFilePath = videoFilePath;
            _fileID = fileID;
            _deviceTypeID = deviceTypeID;
            _reserveDate = reserveDate;
            _fullResults = results;
            _currentRowIndex = rowIndex;

            SizeChanged += Window_SizeChanged;
            StateChanged += Window_StateChanged;
        }

        // Minimizing/restoring can force LibVLC's native video surface to lose and
        // recreate its rendering resources (e.g. a Direct3D device-lost/reset
        // cycle) — repeatedly doing so can leave the surface erased to its
        // WNDCLASS background brush (overridden to black — see
        // SetBlackClassBackground below) but not yet repainted with a real frame.
        // Force an explicit black repaint on every restore so there's no window
        // where a stale erase is left on screen.
        private void Window_StateChanged(object? sender, EventArgs e)
        {
            bool restoredFromMinimized = _lastWindowState == WindowState.Minimized &&
                                          WindowState != WindowState.Minimized;
            _lastWindowState = WindowState;
            if (restoredFromMinimized) ForceBlackRepaint(videoView);
        }

        // ── Window Load ───────────────────────────────────────────────────────
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Load captions / tooltips (mirrors WinForms PlayVideo constructor)
                LoadCaptions();

                // Use the shared LibVLC instance created once in App.xaml.cs
                _libVLC = App.VLC;

                // Bind the list grid
                if (_fullResults != null)
                {
                    videoListGrid.ItemsSource = _fullResults.DefaultView;
                    SelectRow(_currentRowIndex);
                }

                // Show/hide FITT360 angle buttons
                ApplyDeviceTypeButtons(_deviceTypeID);

                // Start playing
                await PlayVideoProcessAsync();

                // Background: delete stale AVI downloads, then pre-process rows
                _ = Task.Run(() => DeleteExistingAVIVideos())
                        .ContinueWith(_ => ProcessGridRowsAVIAsync(), TaskScheduler.Default);
            }
            catch (Exception ex)
            {
                _biz.LogError("PlayVideoWindow Load: " + ex.Message);
            }
        }

        // ── Caption loading (WPF equivalent of WinForms LoadCaption calls) ────
        private void LoadCaptions()
        {
            if (UserSession.UserCaptions == null) return;

            // Apply all named-element captions (CaptionType 27 labels)
            ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "PlayVideo");

            //// Window header (CaptionType 39)
            string header = ClsCommon.LoadFormHeaderValueWPF("PlayVideo", "FormPlayVideo", UserSession.UserCaptions);
            if (!string.IsNullOrWhiteSpace(header))
            {
                Title = header;
            }

            // Load grid column captions via the WPF helper (matches by SortMemberPath).
            // HeadersVisibility="Column" on the DataGrid so the localized headers show directly.
            ClsCommon.LoadDataGridViewHeadersWPF(videoListGrid, "PlayVideo", 32, "PlayVideo", UserSession.UserCaptions);

            // Button tooltips (CaptionType 38) — mirrors WinForms toolTip1.SetToolTip calls
            SetButtonTip(btnPause,        "btnPlay");      // Pause reuses the Play key (same as WinForms)
            SetButtonTip(btnPlay,         "btnPlay");
            SetButtonTip(btnDownload,     "btnDownload");
            SetButtonTip(btnFullScreen,   "btnFullScreen");
            SetButtonTip(btnNormal,       "btnNormal");
            SetButtonTip(btnAll,          "btnAll");
            SetButtonTip(btnLeftVideo,    "btnLeftVideo");
            SetButtonTip(btnCenterVideo,  "btnCenterVideo");
            SetButtonTip(btnRightVideo,   "btnRightVideo");
            SetButtonTip(btnReplay,       "btnReplay");
            SetButtonTip(btnPrev,         "btnPrev");
            SetButtonTip(btnNext,         "btnNext");
            SetButtonTip(btnZoom,         "btn_Zoom");
            SetButtonTip(btnZoomOut,      "btn_ZoomOut");
        }

        private void SetButtonTip(System.Windows.Controls.Button btn, string captionName)
        {
            string tip = ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, captionName, UserSession.UserCaptions);
            if (!string.IsNullOrWhiteSpace(tip))
                btn.ToolTip = tip;
        }

        // ── Window Closing ────────────────────────────────────────────────────
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            StopAndDisposePlayer();

            // Restore fullscreen state before closing so the OS doesn't minimise the owner
            if (_isFullscreen)
            {
                WindowStyle = WindowStyle.SingleBorderWindow;
                WindowState = WindowState.Normal;
            }

            // Explicitly bring the owner window back to the foreground
            if (Owner != null)
            {
                if (Owner.WindowState == WindowState.Minimized)
                    Owner.WindowState = WindowState.Normal;
                Owner.Activate();
                Owner.Focus();
            }
        }

        private void StopAndDisposePlayer()
        {
            _progressTimer?.Stop();
            _progressTimer = null;

            SizeChanged -= Window_SizeChanged;
            StateChanged -= Window_StateChanged;
            _resizeSettleTimer?.Stop();
            _resizeSettleTimer = null;

            try
            {
                if (_mediaPlayer != null)
                {
                    _mediaPlayer.Stop();
                    _mediaPlayer.Dispose();
                    _mediaPlayer = null;
                }
                _libVLC = null; // shared singleton — disposed by App.OnExit
            }
            catch { /* non-fatal on close */ }
        }

        // ── Keyboard: Escape exits fullscreen ─────────────────────────────────
        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _isFullscreen)
                btnNormal_Click(sender, new RoutedEventArgs());
        }

        // ── Row selection helper ──────────────────────────────────────────────
        private void SelectRow(int index)
        {
            if (_fullResults == null || index < 0 || index >= _fullResults.Rows.Count) return;
            videoListGrid.SelectedIndex = index;
            // Force layout so the container exists before ScrollIntoView
            videoListGrid.UpdateLayout();
            if (videoListGrid.Items.Count > index)
                videoListGrid.ScrollIntoView(videoListGrid.Items[index]);
        }

        // ── Device-type button visibility ─────────────────────────────────────
        private void ApplyDeviceTypeButtons(int deviceTypeID)
        {
            bool isFitt = deviceTypeID == 11;
            var vis = isFitt ? Visibility.Visible : Visibility.Collapsed;
            btnAll.Visibility = vis;
            btnLeftVideo.Visibility = vis;
            btnCenterVideo.Visibility = vis;
            btnRightVideo.Visibility = vis;
            if (fittSep != null) fittSep.Visibility = vis;
        }

        // ─────────────────────────────────────────────────────────────────────
        // PLAY LOGIC  (mirrors WinForms PlayVideoProcess)
        // ─────────────────────────────────────────────────────────────────────
        private async Task PlayVideoProcessAsync()
        {
            try
            {
                ApplyDeviceTypeButtons(_deviceTypeID);

                if (UserSession.isLocalServer)
                {
                    if (!File.Exists(_videoFilePath))
                    {
                        string alertCap = string.Empty;
                        string alertMsg = string.Empty;
                        alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "FileNotExist", UserSession.UserCaptions, ref alertCap);
                        ModernAlert.Show(alertMsg + " " + _videoFilePath, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string ext = Path.GetExtension(_videoFilePath).ToLower();
                    string name = Path.GetFileNameWithoutExtension(_videoFilePath);

                    if (ext == ".avi" && _deviceTypeID == 12)
                    {
                        if (name.StartsWith("L_", StringComparison.OrdinalIgnoreCase))
                            await PlayLocalVideoAsync(_videoFilePath);
                        else
                            await ExtractAndPlayAVIAsync(_videoFilePath);
                    }
                    else
                    {
                        await PlayLocalVideoAsync(_videoFilePath);
                    }
                }
                else if (UserSession.isRemoteServer || UserSession.isHybridServer)
                {
                    if (string.IsNullOrWhiteSpace(_reserveDate))
                    {
                        if (!File.Exists(_videoFilePath))
                        {
                            string alertCap = string.Empty;
                            string alertMsg = string.Empty;
                            alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "VideoFilePathError", UserSession.UserCaptions, ref alertCap);
                            ModernAlert.Show(alertMsg + " " + _videoFilePath, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                            return; 
                        }
                        string ext = Path.GetExtension(_videoFilePath).ToLower();
                        string name = Path.GetFileNameWithoutExtension(_videoFilePath);

                        if (ext == ".avi" && _deviceTypeID == 12)
                        {
                            if (name.StartsWith("L_", StringComparison.OrdinalIgnoreCase))
                                await PlayLocalVideoAsync(_videoFilePath);
                            else
                                await ExtractAndPlayAVIAsync(_videoFilePath);
                        }
                        else
                            await PlayLocalVideoAsync(_videoFilePath);
                    }
                    else
                    {
                        string ext = Path.GetExtension(_videoFilePath).ToLower();
                        if (ext == ".avi" && _deviceTypeID == 12)
                            await ExtractAndPlayAVIAsync(_videoFilePath);
                        else
                            PlayServerStream(_videoFilePath);
                    }
                }

                // Log play action
                try
                {
                    _biz.InsertDeviceLog(new DeviceLog
                    {
                        UserID = UserSession.UserID,
                        LogType = 7,
                        LogDate = DateTime.Now,
                        LogNotes = $"FileID:{_fileID} | File Path:{_videoFilePath}",
                        LogAction = "Video played",
                        FilePath = _videoFilePath,
                        FileID = _fileID
                    });
                }
                catch { /* non-fatal */ }
            }
            catch (Exception ex)
            {
                _biz.LogError("PlayVideoProcessAsync: " + ex.Message);
                //ShowMsg("Error playing video: " + ex.Message);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // LOCAL VIDEO PLAYBACK
        // ─────────────────────────────────────────────────────────────────────
        private async Task PlayLocalVideoAsync(string filePath, bool withMagnify = false)
        {
            try
            {
                // Stop existing
                await StopCurrentPlayerAsync();

                if (withMagnify)
                {
                    _libVLC = new LibVLC(
                        "--vout=direct3d11", "--no-video-title-show",
                        "--avcodec-hw=none", "--video-filter=magnify");
                }
                else
                {
                    _libVLC = App.VLC;
                }

                _mediaPlayer = new MediaPlayer(_libVLC);
                _mediaPlayer.Mute   = false;
                _mediaPlayer.Volume = 100;

                // Assigning MediaPlayer tears down and recreates the VideoView's
                // native Win32 surface. Keep it hidden (not just covered by the
                // WPF overlay, which a native HWND paints over regardless of
                // ZIndex) until the player actually reports a rendered frame.
                HideForegroundWindow(videoView);
                videoView.MediaPlayer = _mediaPlayer;
                // Native HwndHost is (re)created by the MediaPlayer assignment above,
                // but not synchronously — defer past the next layout pass so the
                // handle exists, then override its WNDCLASS background to black.
                Dispatcher.BeginInvoke(new Action(() => GetVideoSurfaceHandle(videoView)),
                    DispatcherPriority.Loaded);

                var media = new Media(_libVLC, new Uri(filePath));

                if (withMagnify)
                {
                    media.AddOption(":video-filter=magnify");
                    media.AddOption(":magnify-x=0.5");
                    media.AddOption(":magnify-y=0.5");
                    media.AddOption(":magnify-radius=0.2");
                    media.AddOption(":magnify-factor=2.0");
                }

                media.Parse(MediaParseOptions.ParseLocal);
                media.ParsedChanged += (s, a) =>
                {
                    if (a.ParsedStatus == MediaParsedStatus.Done)
                    {
                        var vt = media.Tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                        VideoWidth = (int)vt.Data.Video.Width;
                        VideoHeight = (int)vt.Data.Video.Height;
                    }
                };

                StartProgressTimer();
                _mediaPlayer.Play(media);
                _mediaPlayer.EndReached += OnMediaEndReached;
                // Reveal the native video window and drop the black overlay only
                // once the video frame is actually rendering.
                // Playing fires on a LibVLC callback thread, not the UI thread —
                // both calls touch WPF/Window objects, so marshal via Dispatcher.
                _mediaPlayer.Playing += (s, a) => Dispatcher.Invoke(() =>
                {
                    ShowForegroundWindow(videoView);
                    HideTransitionOverlay();
                });

                Dispatcher.Invoke(() =>
                {
                    btnPlay.Visibility = Visibility.Collapsed;
                    btnPause.Visibility = Visibility.Visible;
                });
            }
            catch (Exception ex)
            {
                _biz.LogError("PlayLocalVideoAsync: " + ex.Message);
                ShowForegroundWindow(videoView); // ensure the video window doesn't get stuck hidden on error
                HideTransitionOverlay();          // ensure overlay doesn't get stuck on error
            }
        }

        private async Task StopCurrentPlayerAsync()
        {
            _progressTimer?.Stop();
            if (_mediaPlayer != null)
            {
                if (_mediaPlayer.IsPlaying) _mediaPlayer.Stop();
                await Task.Delay(80);
                _mediaPlayer.Dispose();
                _mediaPlayer = null;
            }
            _libVLC = null; // shared singleton — disposed by App.OnExit
        }

        // ─────────────────────────────────────────────────────────────────────
        // SERVER STREAM
        // ─────────────────────────────────────────────────────────────────────
        private void PlayServerStream(string videoUrl)
        {
            try
            {
                string streamUrl;
                if (UserSession.ApiUrl?.Contains("aws") == true || IsAWSSetup())
                    streamUrl = $"{UserSession.ApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(videoUrl)}&customerId={UserSession.CustomerID}&userId={UserSession.UserID}";
                else
                    streamUrl = $"{UserSession.ApiUrl}/File/DownloadNetworkVideo?filePath={Uri.EscapeDataString(videoUrl)}";

                _libVLC = App.VLC;
                _mediaPlayer = new MediaPlayer(_libVLC);
                _mediaPlayer.Mute   = false;
                _mediaPlayer.Volume = 100;

                HideForegroundWindow(videoView);
                videoView.MediaPlayer = _mediaPlayer;
                Dispatcher.BeginInvoke(new Action(() => GetVideoSurfaceHandle(videoView)),
                    DispatcherPriority.Loaded);

                var media = new Media(_libVLC, new Uri(streamUrl));
                media.ParsedChanged += (s, a) =>
                {
                    if (a.ParsedStatus == MediaParsedStatus.Done)
                    {
                        var vt = media.Tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                        VideoWidth = (int)vt.Data.Video.Width;
                        VideoHeight = (int)vt.Data.Video.Height;
                    }
                };

                StartProgressTimer();
                _mediaPlayer.Play(media);
                _mediaPlayer.EndReached += OnMediaEndReached;
                // Reveal the native video window and drop the black overlay only
                // once the video frame is actually rendering.
                // Playing fires on a LibVLC callback thread, not the UI thread —
                // both calls touch WPF/Window objects, so marshal via Dispatcher.
                _mediaPlayer.Playing += (s, a) => Dispatcher.Invoke(() =>
                {
                    ShowForegroundWindow(videoView);
                    HideTransitionOverlay();
                });

                Dispatcher.Invoke(() =>
                {
                    btnPlay.Visibility = Visibility.Collapsed;
                    btnPause.Visibility = Visibility.Visible;
                });
            }
            catch (Exception ex)
            {
                _biz.LogError("PlayServerStream: " + ex.Message);
                ShowForegroundWindow(videoView); // ensure the video window doesn't get stuck hidden on error
                HideTransitionOverlay();          // ensure overlay doesn't get stuck on error
                string alertCap = string.Empty;
                string alertMsg = string.Empty;
                alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlayServerStream", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool IsAWSSetup()
        {
            try
            {
                var dt = _biz.GetUserSettingsByID(UserSession.CustomerID, UserSession.UserID);
                return dt?.Rows.Count > 0 && !string.IsNullOrEmpty(Convert.ToString(dt.Rows[0]["Data1"]));
            }
            catch { return false; }
        }

        // ─────────────────────────────────────────────────────────────────────
        // PROGRESS TIMER
        // ─────────────────────────────────────────────────────────────────────
        private void StartProgressTimer()
        {
            _progressTimer?.Stop();
            _progressTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _progressTimer.Tick += UpdateProgressBar;
            _progressTimer.Start();
        }

        private void UpdateProgressBar(object? sender, EventArgs e)
        {
            if (_mediaPlayer == null || !_mediaPlayer.IsPlaying || _isDragging) return;
            if (_mediaPlayer.Length <= 0) return;

            _isUpdatingSlider = true;
            progressSlider.Value = (double)_mediaPlayer.Time / _mediaPlayer.Length * 100;
            _isUpdatingSlider = false;

            long cur = _mediaPlayer.Time;
            long total = _mediaPlayer.Length;
            lblTime.Text = $"{TimeSpan.FromMilliseconds(cur):mm\\:ss} / {TimeSpan.FromMilliseconds(total):mm\\:ss}";
        }

        // ─────────────────────────────────────────────────────────────────────
        // PROGRESS SLIDER  (drag-to-seek)
        // ─────────────────────────────────────────────────────────────────────
        private void progressSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
            => _isDragging = true;

        private void progressSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            _isDragging = false;
            if (_mediaPlayer != null && _mediaPlayer.Length > 0)
                _mediaPlayer.Time = (long)(progressSlider.Value / 100.0 * _mediaPlayer.Length);
        }

        private void progressSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingSlider || !_isDragging) return;
            if (_mediaPlayer == null || _mediaPlayer.Length <= 0) return;
            long seekMs = (long)(progressSlider.Value / 100.0 * _mediaPlayer.Length);
            lblTime.Text = $"{TimeSpan.FromMilliseconds(seekMs):mm\\:ss} / {TimeSpan.FromMilliseconds(_mediaPlayer.Length):mm\\:ss}";
        }

        // ─────────────────────────────────────────────────────────────────────
        // AUTO-ADVANCE: when video ends, play next row
        // ─────────────────────────────────────────────────────────────────────
        private void OnMediaEndReached(object? sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(PlayNextRowVideo));
        }

        private void PlayNextRowVideo()
        {
            if (_fullResults == null) return;
            if (_currentRowIndex < _fullResults.Rows.Count - 1)
            {
                _currentRowIndex++;
                SelectRow(_currentRowIndex);
                LoadRowAndPlay(_currentRowIndex);
            }
            else
            {
                string alertCap = string.Empty;
                string alertMsg = string.Empty;
                alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "NoMoreVideos", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void LoadRowAndPlay(int rowIndex)
        {
            if (_fullResults == null || rowIndex < 0 || rowIndex >= _fullResults.Rows.Count) return;
            var row = _fullResults.Rows[rowIndex];

            // Show black overlay immediately, and hide the native video HWND too —
            // the overlay alone can't mask it since a hosted native window always
            // paints on top of WPF content regardless of ZIndex. Both are needed
            // to cover the gap while the old player is disposed and a new one is
            // attached in PlayLocalVideoAsync/PlayServerStream.
            ShowTransitionOverlay();
            HideForegroundWindow(videoView);

            _reserveDate = Convert.ToString(row["RestoreDate"] ?? "");
            _fileID = Convert.ToInt32(row["FileID"]);
            _deviceTypeID = _fullResults.Columns.Contains("DeviceTypeID")
                            ? Convert.ToInt32(row["DeviceTypeID"] ?? 0) : 0;

            string filePath = Convert.ToString(row["FilePath"] ?? "") ?? "";
            string fileName = Convert.ToString(row["FileName"] ?? "") ?? "";

            string shareRoot;
            if (!string.IsNullOrEmpty(_reserveDate))
                shareRoot = UserSession.RootFolderPath;
            else
                shareRoot = UserSession.isLocalServer ? UserSession.RootFolderPath : UserSession.LocalPath;

            _videoFilePath = UserSession.isLocalServer
                ? Path.Combine(shareRoot, filePath, fileName)
                : Path.Combine(shareRoot, filePath, fileName);

            ApplyDeviceTypeButtons(_deviceTypeID);
            _ = PlayVideoProcessAsync();
        }

        // ─────────────────────────────────────────────────────────────────────
        // LIST DOUBLE-CLICK — play the clicked row
        // Walk the visual tree to find the exact DataGridRow so UI
        // virtualisation never selects the wrong row.
        // ─────────────────────────────────────────────────────────────────────
        private void videoListGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            DependencyObject? dep = e.OriginalSource as DependencyObject;
            while (dep != null && dep is not DataGridRow)
                dep = System.Windows.Media.VisualTreeHelper.GetParent(dep);

            if (dep is not DataGridRow clickedRow) return;

            int idx = videoListGrid.ItemContainerGenerator.IndexFromContainer(clickedRow);
            if (idx < 0) return;

            _currentRowIndex = idx;
            videoListGrid.SelectedIndex = idx;
            LoadRowAndPlay(idx);
        }

        // ─────────────────────────────────────────────────────────────────────
        // PLAY / PAUSE buttons
        // ─────────────────────────────────────────────────────────────────────
        private void btnPlay_Click(object sender, RoutedEventArgs e)
        {
            _mediaPlayer?.SetPause(false);
            btnPlay.Visibility = Visibility.Collapsed;
            btnPause.Visibility = Visibility.Visible;
        }

        private void btnPause_Click(object sender, RoutedEventArgs e)
        {
            _mediaPlayer?.SetPause(true);
            btnPlay.Visibility = Visibility.Visible;
            btnPause.Visibility = Visibility.Collapsed;
        }

        // ─────────────────────────────────────────────────────────────────────
        // DOWNLOAD
        // ─────────────────────────────────────────────────────────────────────
        private async void btnDownload_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string filePath = _videoFilePath;
                string fileName = "DownloadVideo_" + Guid.NewGuid().ToString() + ".mp4";

                string selectedPath = "";
                using (var folderDialog = new System.Windows.Forms.FolderBrowserDialog())
                {
                    folderDialog.Description = "Select download location";
                    if (folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        selectedPath = folderDialog.SelectedPath;
                    }
                    else
                    {
                        // User cancelled or closed the dialog — stop the process
                        return;
                    }
                }

                if (UserSession.isLocalServer)
                {
                    DownloadVideoFromLocalPath(filePath, fileName, selectedPath);
                }
                else if (UserSession.isRemoteServer || UserSession.isHybridServer)
                {
                    if (string.IsNullOrWhiteSpace(_reserveDate))
                    {
                        if (!string.IsNullOrWhiteSpace(_videoFilePath) && File.Exists(_videoFilePath))
                        {
                            DownloadVideoFromLocalPath(filePath, fileName, selectedPath);
                        }
                        else
                        {
                            string alertCaption = string.Empty;
                            string alertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "btnDownload", UserSession.UserCaptions, ref alertCaption);
                            ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                    else
                    {
                        await DownloadVideoForWindowsAsync(filePath, fileName, selectedPath);
                    }
                }

                _biz.InsertDeviceLog(new DeviceLog
                {
                    UserID = UserSession.UserID,
                    LogType = 10,
                    LogDate = DateTime.Now,
                    LogNotes = "Video downloaded",
                    LogAction = $"FileID:{_fileID} | File Path:{filePath}",
                    FilePath = filePath,
                    FileID = _fileID
                });
            }
            catch (Exception ex)
            {
                _biz.LogError("Error occurred " + ex.Message);
            }
        }

        private void DownloadVideoFromLocalPath(string sourcePath, string fileName, string selectedPath)
        {
            try
            {
                string alertCaption = string.Empty;
                string alertMessage;

                // Ensure the source file exists
                if (!File.Exists(sourcePath))
                {
                    alertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "DownloadVideo", UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string destinationPath = Path.Combine(selectedPath, fileName);

                // Copy the file to the destination
                File.Copy(sourcePath, destinationPath, overwrite: true);

                alertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "DownloadVideoDirectory", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show($"{alertMessage} {destinationPath}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _biz.LogError("Error occurred while DownloadVideoFromLocalPath: " + ex.Message);
            }
        }

        private async Task DownloadVideoForWindowsAsync(string videoUrl, string fileName, string selectedPath)
        {
            try
            {
                int customerId = UserSession.CustomerID;
                int userId = UserSession.UserID;
                string baseApiUrl = UserSession.ApiUrl;
                string serverVideoUrl = $"{baseApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(videoUrl)}&customerId={customerId}&userId={userId}";

                string downloadFileName = Path.GetFileName(videoUrl);
                string videoDirectory = selectedPath;

                if (!Directory.Exists(videoDirectory))
                {
                    Directory.CreateDirectory(videoDirectory);
                }

                string tempFilePath = Path.Combine(videoDirectory, downloadFileName);

                using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
                {
                    var response = await client.GetAsync(serverVideoUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception("Failed to download video from server.");
                    }

                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }

                string alertCaption = string.Empty;
                string alertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "DownloadVideoDirectory", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show($"{alertMessage} {videoDirectory}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _biz.LogError("Error occurred " + ex.Message);
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // FULLSCREEN
        // ─────────────────────────────────────────────────────────────────────
        private void btnFullScreen_Click(object sender, RoutedEventArgs e)
        {
            // Suppress the LibVLC native video HWND and drop the black overlay in
            // front of it *before* triggering the Maximize/relayout. Otherwise the
            // native window repaints with the OS default white brush for a frame
            // or two during the resize, which bleeds through as a white flash.
            ShowTransitionOverlay();
            HideForegroundWindow(videoView);
            HideVideoSurface(videoView);

            _isFullscreen = true;
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
            colList.Width = new GridLength(0);
            btnFullScreen.Visibility = Visibility.Collapsed;
            btnNormal.Visibility = Visibility.Visible;

            RestoreVideoAfterLayout();
        }

        private void btnNormal_Click(object sender, RoutedEventArgs e)
        {
            ShowTransitionOverlay();
            HideForegroundWindow(videoView);
            HideVideoSurface(videoView);

            _isFullscreen = false;
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = WindowState.Normal;
            colList.Width = new GridLength(280);
            btnFullScreen.Visibility = Visibility.Visible;
            btnNormal.Visibility = Visibility.Collapsed;

            RestoreVideoAfterLayout();
        }

        // Waits for the resize/relayout triggered by the WindowState/WindowStyle
        // change to actually settle before re-showing the LibVLC HWND. A single
        // ContextIdle dispatch only guarantees WPF's own layout pass has
        // finished — it does NOT guarantee the native Win32 video surface has
        // finished resizing/repainting (that happens on LibVLC's own thread,
        // and the Maximize/Restore animation keeps raising SizeChanged after
        // layout completes). Revealing the HWND before that settles is what let
        // the native window's default white repaint bleed through intermittently.
        // Instead, debounce off Window_SizeChanged and only reveal once the size
        // has been stable for the settle interval.
        private void RestoreVideoAfterLayout()
        {
            _resizeMasked = true;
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
                    _resizeMasked = false;
                    ShowVideoSurface(videoView);
                    ShowForegroundWindow(videoView);
                    HideTransitionOverlay();
                };
            }
            _resizeSettleTimer.Stop();
            _resizeSettleTimer.Start();
        }

        // SizeChanged keeps firing while the OS Maximize/Restore animation (and
        // any drag-resize) is still in progress. Restarting the settle timer on
        // every tick — and masking immediately if a resize starts outside an
        // explicit fullscreen toggle — ensures the video is never revealed mid-resize.
        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!_resizeMasked)
            {
                _resizeMasked = true;
                ShowTransitionOverlay();
                HideForegroundWindow(videoView);
                HideVideoSurface(videoView);
            }
            RestartResizeSettleTimer();
        }

        // ─────────────────────────────────────────────────────────────────────
        // FITT360 ANGLE BUTTONS
        // ─────────────────────────────────────────────────────────────────────
        private void btnAll_Click(object sender, RoutedEventArgs e)
        {
            if (_mediaPlayer == null) return;
            _mediaPlayer.CropGeometry = $"{VideoWidth}x{VideoHeight}+0+0";
        }

        private void btnLeftVideo_Click(object sender, RoutedEventArgs e)
        {
            if (_mediaPlayer == null) return;
            int w = VideoWidth / 3;
            _mediaPlayer.CropGeometry = $"{w}x{VideoHeight}+0+0";
        }

        private void btnCenterVideo_Click(object sender, RoutedEventArgs e)
        {
            if (_mediaPlayer == null) return;
            int w = VideoWidth / 3;
            _mediaPlayer.CropGeometry = $"{w * 2}x{VideoHeight}+{w}+0";
        }

        private void btnRightVideo_Click(object sender, RoutedEventArgs e)
        {
            if (_mediaPlayer == null) return;
            int w = VideoWidth / 3;
            _mediaPlayer.CropGeometry = $"{w * 3}x{VideoHeight}+{w * 2}+0";
        }

        // ─────────────────────────────────────────────────────────────────────
        // REPLAY / PREV / NEXT
        // ─────────────────────────────────────────────────────────────────────
        private void btnReplay_Click(object sender, RoutedEventArgs e)
        {
            ShowTransitionOverlay();
            HideForegroundWindow(videoView);
            _ = PlayVideoProcessAsync();
        }

        private void btnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRowIndex > 0)
            {
                _currentRowIndex--;
                SelectRow(_currentRowIndex);
                LoadRowAndPlay(_currentRowIndex);
            }
            else
            {
                string alertCap = string.Empty;
                string alertMsg = string.Empty;
                alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlaybackFinished", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
            }
              
        }

        private void btnNext_Click(object sender, RoutedEventArgs e)
        {
            if (_fullResults != null && _currentRowIndex < _fullResults.Rows.Count - 1)
            {
                _currentRowIndex++;
                SelectRow(_currentRowIndex);
                LoadRowAndPlay(_currentRowIndex);
            }
            else {
                string alertCap = string.Empty;
                string alertMsg = string.Empty;
                alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "btnNext", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
            }
             
        }

        // ─────────────────────────────────────────────────────────────────────
        // ZOOM IN / OUT
        // ─────────────────────────────────────────────────────────────────────
        private async void btnZoom_Click(object sender, RoutedEventArgs e)
        {
            btnZoom.Visibility = Visibility.Collapsed;
            btnZoomOut.Visibility = Visibility.Visible;
            long pos = _mediaPlayer?.Time ?? 0;
            await PlayLocalVideoAsync(_videoFilePath, withMagnify: true);
            if (_mediaPlayer != null && pos > 0)
                await Task.Delay(300).ContinueWith(_ => _mediaPlayer.Time = pos);
        }

        private async void btnZoomOut_Click(object sender, RoutedEventArgs e)
        {
            btnZoom.Visibility = Visibility.Visible;
            btnZoomOut.Visibility = Visibility.Collapsed;
            long pos = _mediaPlayer?.Time ?? 0;
            await PlayLocalVideoAsync(_videoFilePath, withMagnify: false);
            if (_mediaPlayer != null && pos > 0)
                await Task.Delay(300).ContinueWith(_ => _mediaPlayer.Time = pos);
        }

        // ─────────────────────────────────────────────────────────────────────
        // SPLIT VIDEO (crop)
        // ─────────────────────────────────────────────────────────────────────
        // ── Stamp current playback position into Start / End textboxes ─────────
        private void btnSetStart_Click(object sender, RoutedEventArgs e)
        {
            if (_mediaPlayer != null && _mediaPlayer.Length > 0)
                txtStartTime.Text = (_mediaPlayer.Time / 1000).ToString();
        }

        private void btnSetEnd_Click(object sender, RoutedEventArgs e)
        {
            if (_mediaPlayer != null && _mediaPlayer.Length > 0)
                txtEndTime.Text = (_mediaPlayer.Time / 1000).ToString();
        }

        // ─────────────────────────────────────────────────────────────────────
        // SPLIT VIDEO
        // ─────────────────────────────────────────────────────────────────────
        private async void btnSplitVideo_Click(object sender, RoutedEventArgs e)
        {
            string outputFilePath  = "";
            string outputAudioPath = "";
            string alertCap        = string.Empty;
            string alertMsg        = string.Empty;
            try
            {
                // ── Validate Start ────────────────────────────────────────────
                if (string.IsNullOrWhiteSpace(txtStartTime.Text) ||
                    !int.TryParse(txtStartTime.Text, out int startTime))
                {
                    alertMsg = ClsCommon.LoadAlertMessage(
                        "PlayVideo", 28, "ValidStartTime", UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please enter a valid Start Time (seconds).";
                    if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Validation";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // ── Validate End ──────────────────────────────────────────────
                if (string.IsNullOrWhiteSpace(txtEndTime.Text) ||
                    !int.TryParse(txtEndTime.Text, out int endTime))
                {
                    alertMsg = ClsCommon.LoadAlertMessage(
                        "PlayVideo", 28, "ValidEndTime", UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please enter a valid End Time (seconds).";
                    if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Validation";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // ── Validate range ────────────────────────────────────────────
                if (startTime < 0 || startTime >= endTime)
                {
                    alertMsg = ClsCommon.LoadAlertMessage(
                        "PlayVideo", 28, "InvalidInputError", UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Start Time must be ≥ 0 and less than End Time.";
                    if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Validation";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // ── Resolve input file (download from server if needed) ────────
                string inputFile = _videoFilePath;
                if ((UserSession.isHybridServer || UserSession.isRemoteServer)
                    && !string.IsNullOrWhiteSpace(_reserveDate))
                {
                    inputFile = await DownloadVideoForSplitAsync(_videoFilePath);
                    if (string.IsNullOrEmpty(inputFile))
                    {
                        alertMsg = ClsCommon.LoadAlertMessage(
                            "PlayVideo", 28, "DownloadVideoFailed", UserSession.UserCaptions, ref alertCap);
                        if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Could not download video from server.";
                        if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Error";
                        ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                // ── Choose output folder ──────────────────────────────────────
                var dlg = new System.Windows.Forms.FolderBrowserDialog
                    { Description = "Select output folder" };
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                string selectedPath = dlg.SelectedPath;

                // ── Pause playback ────────────────────────────────────────────
                _mediaPlayer?.SetPause(true);
                btnPlay.Visibility  = Visibility.Visible;
                btnPause.Visibility = Visibility.Collapsed;
                IsEnabled = false;

                // ── Build paths ───────────────────────────────────────────────
                string baseName    = Path.GetFileNameWithoutExtension(inputFile);
                outputFilePath     = Path.Combine(selectedPath, $"{baseName}_{Guid.NewGuid()}.mp4");
                outputAudioPath    = Path.Combine(selectedPath, "Audio.wav");
                string finalPath   = Path.Combine(selectedPath, $"{baseName}_{Guid.NewGuid()}.mp4");

                // ── Process ───────────────────────────────────────────────────
                await Task.Run(() => CropVideoWithoutAngles(inputFile, outputFilePath, startTime, endTime));
                await Task.Run(() => CropAudio(inputFile, outputAudioPath, startTime, endTime));
                await Task.Run(() => CombineVideoAndAudio(outputFilePath, outputAudioPath, finalPath));

                // ── Success alert ─────────────────────────────────────────────
                alertMsg = ClsCommon.LoadAlertMessage(
                    "PlayVideo", 28, "CroppedVideo", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Split video saved to:";
                if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Split Video";
                ModernAlert.Show($"{alertMsg}\n{finalPath}", alertCap,
                    MessageBoxButton.OK, MessageBoxImage.Information);

                // ── Log ───────────────────────────────────────────────────────
                _biz.InsertDeviceLog(new DeviceLog
                {
                    UserID    = UserSession.UserID,
                    LogType   = 9,
                    LogDate   = DateTime.Now,
                    LogNotes  = "Video split",
                    LogAction = $"FileID:{_fileID} | {_videoFilePath}",
                    FilePath  = _videoFilePath,
                    FileID    = _fileID
                });

                // ── Resume playback ───────────────────────────────────────────
                _mediaPlayer?.SetPause(false);
                btnPlay.Visibility  = Visibility.Collapsed;
                btnPause.Visibility = Visibility.Visible;
                txtStartTime.Text   = string.Empty;
                txtEndTime.Text     = string.Empty;
            }
            catch (Exception ex)
            {
                _biz.LogError("SplitVideo: " + ex.Message);
                ModernAlert.Show("Split error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                CleanupFiles(outputFilePath, outputAudioPath);
                IsEnabled = true;
            }
        }

        /// <summary>
        /// Downloads a remote server video to a local temp file for split processing.
        /// Returns the local path, or empty string on failure.
        /// </summary>
        private async Task<string> DownloadVideoForSplitAsync(string videoUrl)
        {
            try
            {
                string tempFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
                Directory.CreateDirectory(tempFolder);
                string destPath = Path.Combine(tempFolder,
                    Path.GetFileNameWithoutExtension(videoUrl) + "_split_tmp" +
                    Path.GetExtension(videoUrl));

                if (File.Exists(destPath)) return destPath;   // already cached

                string serverUrl = $"{UserSession.ApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(videoUrl)}&customerId={UserSession.CustomerID}&userId={UserSession.UserID}";
                using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
                {
                    var resp = await client.GetAsync(serverUrl);
                    resp.EnsureSuccessStatusCode();
                    using var fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None);
                    await resp.Content.CopyToAsync(fs);
                }
                return File.Exists(destPath) ? destPath : "";
            }
            catch (Exception ex) { _biz.LogError("DownloadVideoForSplitAsync: " + ex.Message); return ""; }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            _progressTimer?.Stop();
            Close();
        }

        // ─────────────────────────────────────────────────────────────────────
        // AVI  / NEXX360 processing
        // ─────────────────────────────────────────────────────────────────────
        private async Task ExtractAndPlayAVIAsync(string aviFilePath)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            if (!File.Exists(aviFilePath))
            {
                alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "ExtractAndPlayTracksError", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string sourceDbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
            Directory.CreateDirectory(sourceDbPath);
            string baseName = Path.GetFileNameWithoutExtension(aviFilePath);
            string outputCombinedPath = Path.Combine(sourceDbPath, $"{baseName}_combined.mp4");

            if (File.Exists(outputCombinedPath))
            {
                _videoFilePath = outputCombinedPath;
                await PlayLocalVideoAsync(outputCombinedPath);
                return;
            }

            // Show a simple overlay while processing
            Dispatcher.Invoke(() => Title = "Play Video - Processing…");
            await Task.Run(() => CombineAVIVideoTracks(aviFilePath, outputCombinedPath));
            Dispatcher.Invoke(() => Title = "Play Video - AegentVMS");

            if (File.Exists(outputCombinedPath))
            {
                _videoFilePath = outputCombinedPath;
                await PlayLocalVideoAsync(outputCombinedPath);
            }
            else
            {
                alertMsg = ClsCommon.LoadAlertMessage("PlayVideo", 28, "FFmpegcombinefailed", UserSession.UserCaptions, ref alertMsg);
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
               
        }

        private void DeleteExistingAVIVideos()
        {
            try
            {
                if (_fullResults == null || _fullResults.Rows.Count == 0) return;
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
                if (!Directory.Exists(folder)) return;

                var existingNames = _fullResults.AsEnumerable()
                    .Select(r => r.Field<string>("FileName") ?? "")
                    .Where(n => !string.IsNullOrEmpty(n))
                    .ToList();

                foreach (var file in Directory.GetFiles(folder))
                {
                    string fn = Path.GetFileName(file).Replace("_combined.mp4", ".avi");
                    bool keep = existingNames.Any(n =>
                        fn.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!keep) try { File.Delete(file); } catch { }
                }
            }
            catch (Exception ex) { _biz.LogError("DeleteExistingAVI: " + ex.Message); }
        }

        private async Task ProcessGridRowsAVIAsync()
        {
            if (_fullResults == null) return;
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
            Directory.CreateDirectory(folder);

            foreach (DataRow row in _fullResults.Rows)
            {
                try
                {
                    string reserveDate = Convert.ToString(row["RestoreDate"] ?? "");
                    string filePath = Convert.ToString(row["FilePath"] ?? "");
                    string fileName = Convert.ToString(row["FileName"] ?? "");
                    int dtype = _fullResults.Columns.Contains("DeviceTypeID")
                                        ? Convert.ToInt32(row["DeviceTypeID"] ?? 0) : 0;

                    string shareRoot = !string.IsNullOrEmpty(reserveDate)
                        ? (UserSession.isLocalServer ? UserSession.RootFolderPath : filePath)
                        : (UserSession.isLocalServer ? UserSession.RootFolderPath : UserSession.LocalPath);

                    string fullPath = UserSession.isLocalServer
                        ? Path.Combine(shareRoot, filePath, fileName)
                        : Path.Combine(shareRoot, filePath, fileName);

                    if (!File.Exists(fullPath)) continue;
                    string ext = Path.GetExtension(fullPath).ToLower();
                    if (ext != ".avi" || dtype != 12) continue;

                    string baseName = Path.GetFileNameWithoutExtension(fileName);
                    string combined = Path.Combine(folder, $"{baseName}_combined.mp4");
                    if (!File.Exists(combined))
                        await Task.Run(() => CombineAVIVideoTracks(fullPath, combined));
                }
                catch { /* skip row */ }
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // VIDEO PROCESSING HELPERS (FFmpeg / OpenCV / NAudio)
        // ─────────────────────────────────────────────────────────────────────
        private void CombineAVIVideoTracks(string inputFile, string outputFile)
        {
            string ffmpeg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");
            if (!File.Exists(ffmpeg)) return;

            string filter =
                "[0:v:0]scale=640:360[v0];" +
                "[0:v:1]scale=640:360[v1];" +
                "[0:v:2]scale=640:360[v2];" +
                "[0:v:3]scale=640:360[v3];" +
                "[v0][v1][v2][v3]xstack=inputs=4:layout=0_0|w0_0|0_h0|w0_h0[v]";

            string args = $"-i \"{inputFile}\" -filter_complex \"{filter}\" -map \"[v]\" -map 0:a " +
                          $"-c:v libx264 -preset ultrafast -crf 28 -threads 16 -c:a aac -b:a 192k \"{outputFile}\"";

            RunFFmpeg(ffmpeg, args);
        }

        private void CropVideoWithoutAngles(string input, string output, int startSec, int endSec)
        {
            using var cap = new VideoCapture(input);
            if (!cap.IsOpened()) return;
            double fps = cap.Fps;
            int fw = cap.FrameWidth, fh = cap.FrameHeight;
            using var wr = new VideoWriter(output, FourCC.MP4V, fps, new OpenCvSharp.Size(fw, fh));
            if (!wr.IsOpened()) return;
            cap.Set(VideoCaptureProperties.PosFrames, (int)(fps * startSec));
            using var frame = new Mat();
            for (int i = (int)(fps * startSec); i < (int)(fps * endSec); i++)
            {
                if (!cap.Read(frame) || frame.Empty()) break;
                wr.Write(frame);
            }
        }

        private void CropAudio(string input, string outputWav, int startSec, int endSec)
        {
            try
            {
                using var reader = new AudioFileReader(input);
                using var writer = new WaveFileWriter(outputWav, reader.WaveFormat);
                reader.CurrentTime = TimeSpan.FromSeconds(startSec);
                float[] buf = new float[reader.WaveFormat.SampleRate];
                int read;
                while ((read = reader.Read(buf, 0, buf.Length)) > 0)
                {
                    if (reader.CurrentTime.TotalSeconds >= endSec) break;
                    writer.WriteSamples(buf, 0, read);
                }
            }
            catch (Exception ex) { _biz.LogError("CropAudio: " + ex.Message); }
        }

        private void CombineVideoAndAudio(string videoPath, string audioPath, string outputPath)
        {
            string ffmpeg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");
            if (!File.Exists(ffmpeg)) return;
            string args = $"-i \"{videoPath}\" -i \"{audioPath}\" -c:v copy -c:a aac -strict experimental \"{outputPath}\"";
            RunFFmpeg(ffmpeg, args);
        }

        private void RunFFmpeg(string exePath, string arguments)
        {
            try
            {
                KillExistingFfmpegProcesses();
                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                };
                using var proc = Process.Start(psi)!;
                proc.StandardError.ReadToEnd(); // consume to prevent deadlock
                proc.WaitForExit();
            }
            catch (Exception ex) { _biz.LogError("RunFFmpeg: " + ex.Message); }
        }

        private static void KillExistingFfmpegProcesses()
        {
            foreach (var p in Process.GetProcessesByName("ffmpeg"))
                try { p.Kill(); p.WaitForExit(); } catch { }
        }

        private static void CleanupFiles(params string[] paths)
        {
            foreach (var p in paths)
                for (int i = 0; i < 3; i++)
                    try { if (File.Exists(p)) File.Delete(p); break; }
                    catch { Task.Delay(400).Wait(); }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Helper
        // ─────────────────────────────────────────────────────────────────────
        private void ShowMsg(string msg)
            => Dispatcher.Invoke(() =>
               ModernAlert.Show(msg, "Play Video", MessageBoxButton.OK, MessageBoxImage.Information));

        // ─────────────────────────────────────────────────────────────────────
        // TRANSITION OVERLAY  (prevents background bleed during player swap)
        // ─────────────────────────────────────────────────────────────────────
        private void ShowTransitionOverlay()
            => Dispatcher.Invoke(() => videoTransitionOverlay.Visibility = Visibility.Visible);

        private void HideTransitionOverlay()
            => Dispatcher.Invoke(() => videoTransitionOverlay.Visibility = Visibility.Collapsed);

        // ─────────────────────────────────────────────────────────────────────
        // Find LibVLC's private "ForegroundWindow" field via reflection and
        // Hide()/Show() it. NOTE: this is a *separate* WPF overlay window
        // LibVLCSharp uses to host click-catching content above the video — it
        // does NOT hide the actual video surface. Kept for the overlay-content
        // behaviour it does provide; see HideVideoSurface/ShowVideoSurface below
        // for the real native-HWND hide that actually prevents the white flash.
        // ─────────────────────────────────────────────────────────────────────
        private static void HideForegroundWindow(VideoView view)
        {
            try
            {
                foreach (var f in typeof(VideoView).GetFields(
                    BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    // Fully qualified: this file also has "using OpenCvSharp;",
                    // which defines its own Window type — plain "Window" is
                    // ambiguous (CS0104) between that and System.Windows.Window.
                    if (f.GetValue(view) is System.Windows.Window w) { w.Hide(); return; }
                }
            }
            catch { }
        }

        private static void ShowForegroundWindow(VideoView view)
        {
            try
            {
                foreach (var f in typeof(VideoView).GetFields(
                    BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    if (f.GetValue(view) is System.Windows.Window w) { w.Show(); return; }
                }
            }
            catch { }
        }

        // ─────────────────────────────────────────────────────────────────────
        // NATIVE VIDEO SURFACE HIDE/SHOW (Win32-level, not WPF Visibility)
        //
        // The actual video pixels are written to a different private field,
        // "_videoHwndHost" (a System.Windows.Interop.HwndHost), whose public
        // .Handle is the real native child HWND LibVLC paints into. Toggling
        // that HWND directly via user32 ShowWindow hides the raw native surface
        // at the OS compositing level — reliably, with no airspace/ZIndex
        // caveats — while leaving the VideoView fully participating in WPF
        // layout, so it still resizes normally during the Maximize/Restore
        // transition.
        // ─────────────────────────────────────────────────────────────────────
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        private const int SW_HIDE = 0;
        private const int SW_SHOWNA = 8; // show without stealing activation/focus

        // ROOT-CAUSE FIX: the native video surface's own WNDCLASS is registered
        // with the OS default background brush (COLOR_WINDOW, white/light). Any
        // erase/repaint of a pixel LibVLC hasn't yet written a frame over — on
        // creation before the first frame, or any letterboxed padding — uses
        // that class brush. Overriding it to solid black via SetClassLong(Ptr)
        // fixes this at the WNDCLASS level, covering every future erase for that
        // HWND regardless of what triggers it, independent of resize timing.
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
    }
}