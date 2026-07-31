using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;
using LibVLCSharp.Shared;
using LibVLCSharp.WPF;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using OpenCvSharp;
using VlcMediaPlayer = LibVLCSharp.Shared.MediaPlayer;
using Window = System.Windows.Window;       // disambiguate from OpenCvSharp.Window

namespace AegentVMS.WPF.Views
{
    // ── YOLO detection result ────────────────────────────────────────────────
    internal class Detection
    {
        public OpenCvSharp.Rect Rect;
        public float Confidence;
        public int ClassId;
    }

    // ── Per-slot runtime state ───────────────────────────────────────────────
    internal class VideoSlot
    {
        public int Index { get; set; }
        public string Label { get; set; } = "";
        public string RtspUrl { get; set; } = "";
        /// <summary>RTSP transport from the device's LiveDetails ("TCP" or "UDP"); TCP when unset.</summary>
        public string RtspTransport { get; set; } = "TCP";
        public int DeviceItemID { get; set; }
        public int DeviceTypeID { get; set; }
        public bool IsStreaming { get; set; }
        public bool IsRecording { get; set; }
        public bool DetectEnabled { get; set; }
        public bool IsWebSlot { get; set; }
        public string WebUrl { get; set; } = "";

        // VLC
        public VideoView? VlcView { get; set; }
        public VlcMediaPlayer? Player { get; set; }

        // WebView2 (FITT360 / DeviceTypeID == 11)
        public WebView2? WebView { get; set; }
        public bool WebReady { get; set; }

        // Taskbar references
        public TextBlock? TaskbarLabel { get; set; }
        public TextBlock? TitleLabel { get; set; }

        // ── "No Signal" overlay ──────────────────────────────────────────────
        // Shown over the feed area when an assigned stream stops, fails to
        // connect or stalls. Hidden again automatically as soon as a decoded
        // frame reaches the UI (see SetSlotSignalState).
        public TextBlock? NoSignalLabel { get; set; }
        /// <summary>True while the slot holds a camera but no live picture is arriving.</summary>
        public bool IsNoSignal { get; set; }

        public Button? BtnExpand { get; set; }
        public Button? BtnRecord { get; set; }
        public Button? BtnStopRecord { get; set; }
        public Button? BtnObjectDetect { get; set; }
        public Button? BtnMute { get; set; }
        public bool IsMuted { get; set; }

        // PTZ — from the device's LiveDetails <PTZ> element (saved at registration)
        /// <summary>True when the registered device supports PTZ (&lt;PTZ&gt;true&lt;/PTZ&gt; in LiveDetails).</summary>
        public bool PtzEnabled { get; set; }
        public Button? BtnPtz { get; set; }
        /// <summary>Open PTZ control panel for this slot (one per slot; re-activated on repeat clicks).</summary>
        public PtzControlWindow? PtzWindow { get; set; }

        // Watchdog
        public long LastTimestamp { get; set; }
        public int FreezeCount { get; set; }
        /// <summary>True once a frame-render failure has been logged for this slot
        /// (prevents one exception per frame from flooding the log).</summary>
        public bool RenderErrorLogged { get; set; }
        public long StreamStartTicks { get; set; }   // set when stream begins; used for grace period

        // Feed container (used for lazy WebView2 insertion)
        public Grid? FeedGrid { get; set; }

        // ── AI raw-frame pipeline ────────────────────────────────────────────
        // VLC writes BGRA frames into AiBuffer via LockCb.
        // AiDisplayBuf is a working copy used for drawing overlays before WriteableBitmap update.
        public byte[]? AiBuffer = null;
        public byte[]? AiDisplayBuf = null;
        public GCHandle AiHandle;                 // pins AiBuffer
        public IntPtr AiPtr = IntPtr.Zero;
        public System.Windows.Controls.Image? AiImage = null;
        public WriteableBitmap? AiBitmap = null;
        public volatile bool AiIsDisposing = false;
        public int AiRenderPending = 0;      // Interlocked flag (coalesces UI updates)
        public long LastUiRenderTicks = 0;
        public float AiZoom = 1.0f;   // zoom factor: 1.0 = 100%, 2.0 = 2x, etc.
        public float AiCenterX = 0f;    // pan center X in video pixels (0 = use frame center)
        public float AiCenterY = 0f;    // pan center Y in video pixels (0 = use frame center)

        // YOLO inference state
        public long LastInferMs = 0;
        public List<Detection> LastDets = new();
        // VLC callback delegates stored here to prevent GC collection
        public VlcMediaPlayer.LibVLCVideoLockCb? AiLockCb = null;
        public VlcMediaPlayer.LibVLCVideoUnlockCb? AiUnlockCb = null;
        public VlcMediaPlayer.LibVLCVideoDisplayCb? AiDisplayCb = null;
    }

    // ── TreeView node model ──────────────────────────────────────────────────
    internal class LiveDeviceNode
    {
        public string DeviceName { get; set; } = "";
        public int DeviceItemID { get; set; }
        public int DeviceTypeID { get; set; }
        public bool IsLive { get; set; }
        public string RtspUrl { get; set; } = "";
        public string WebUrl { get; set; } = "";   // FITT360
    }

    public partial class LiveDetailsView : UserControl
    {
        // ── Core ──────────────────────────────────────────────────────────────
        private readonly AegentBusinessAccess _biz;
        private readonly List<VideoSlot> _slots = new();
        private readonly List<(LiveDeviceNode node, TreeViewItem item)> _nodeItems = new();
        private LibVLC? _libVLC;
        private int _gridRows = 1;
        private int _gridCols = 1;
        private bool _sidebarVisible = true;
        private bool _aiEnabled = false;   // true when IsObjectDetection is true
        private bool _objectDetectEnabled = false;   // App.config: IsObjectDetection
        private int _fullscreenSlot = -1;
        private volatile bool _isChangingGrid;
        // Tracks DeviceItemIDs already alerted as offline so the "Device does not exist."
        // popup fires once per offline transition instead of on every 10s poll.
        private readonly HashSet<int> _offlineAlertedDevices = new();

        // ── AI / YOLO ─────────────────────────────────────────────────────────
        private InferenceSession? _yolo;
        private string[] _labels = Array.Empty<string>();
        private const int OUT_W = 1280;   // VLC raw frame width
        private const int OUT_H = 720;    // VLC raw frame height
        private const int YoloW = 640;
        private const int YoloH = 640;
        private const float ConfTh = 0.30f;
        private const float NmsTh = 0.45f;
        private const long InferIntervalMs = 120;    // ms between YOLO inference calls
        // Watchdog & live-check timers
        private System.Windows.Threading.DispatcherTimer? _watchdog;
        private System.Windows.Threading.DispatcherTimer? _streamCheckTimer;
        private CancellationTokenSource _cts = new();

        // ── Cached caption strings (populated once per grid build) ────────────
        private string _cachedNoStreamingText = "No Streaming";
        private string _cachedStreamingText = "Streaming";
        private string _cachedNoSignalText = "No Signal";

        // ── Mouse-drag pan state (only one slot can be dragged at a time) ─────
        private VideoSlot? _dragSlot = null;
        private System.Windows.Point _dragLastPos = default;

        // ── WM_CLOSE / WM_QUIT guard — prevents stray VLC messages from closing the app ──
        private bool _isVlcStopping = false;
        private System.Windows.Interop.HwndSource? _hwndSource = null;
        // ComponentDispatcher hook intercepts WM_QUIT at message-pump level (WndProc can't)
        private System.Windows.Interop.ThreadMessageEventHandler? _threadMsgFilter = null;

        // ── FFmpeg recording ──────────────────────────────────────────────────
        private readonly Dictionary<int, Process> _ffmpegProcesses = new();
        private readonly Dictionary<int, string> _cameraOutputFolders = new();
        private readonly Dictionary<int, FileSystemWatcher> _tempWatchers = new();
        private readonly object _ffmpegLock = new();
        private readonly object _ffmpegLogLock = new();

        // ── WebView2 / FITT360 recording ──────────────────────────────────────
        private readonly Dictionary<int, bool> _webIsRecording = new();
        private readonly Dictionary<int, FileStream> _webRecFs = new();
        private readonly Dictionary<int, string> _webRecPath = new();
        private readonly Dictionary<int, bool> _webAutoArmed = new();
        private readonly Dictionary<int, DateTime> _webRecStartedAt = new();
        private readonly HashSet<int> _webHookedSlots = new();
        private readonly object _webRecLock = new();

        // ── Constructor ───────────────────────────────────────────────────────
        public LiveDetailsView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        // ── Load / Unload ─────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();
                // Read per-feature AI flags from App.config
                try { _objectDetectEnabled = Convert.ToBoolean(ConfigurationManager.AppSettings["IsObjectDetection"]); } catch { _objectDetectEnabled = false; }

                _aiEnabled = _objectDetectEnabled;

                if (_aiEnabled) InitAI();

                // Use the shared LibVLC instance created once in App.xaml.cs
                _libVLC = App.VLC;
                if (_libVLC == null)
                    _biz.LogError("[LiveStream] LibVLC engine unavailable (App.VLC is null) — " +
                                  "the libvlc native libraries did not load on this machine " +
                                  "(see [VLC-Init] entries earlier in this log). " +
                                  @"Verify libvlc\win-x64 was deployed beside the EXE. " +
                                  "No live stream can start.");
                else
                    AttachVlcEngineLog();

                // Apply caption-system labels to toolbar buttons
                try
                {
                    string startAll = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "StartAll", UserSession.UserCaptions);
                    string stopAll = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "StopAll", UserSession.UserCaptions);
                    string stopAllRec = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "StopAllRecording", UserSession.UserCaptions);
                    string editLabel = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Edit", UserSession.UserCaptions);

                    if (btnStartAll != null && !string.IsNullOrEmpty(startAll)) btnStartAll.Content = startAll;
                    if (btnStopAll != null && !string.IsNullOrEmpty(stopAll)) btnStopAll.Content = stopAll;
                    if (btnStopAllRecording != null && !string.IsNullOrEmpty(stopAllRec)) btnStopAllRecording.Content = stopAllRec;
                    if (menuEdit != null && !string.IsNullOrEmpty(editLabel)) menuEdit.Header = editLabel;
                }
                catch { /* non-fatal: captions fall back to XAML defaults */ }

                // Attach WndProc hook + ComponentDispatcher to swallow stray VLC WM_CLOSE / WM_QUIT
                try
                {
                    var helper = new System.Windows.Interop.WindowInteropHelper(Window.GetWindow(this));
                    _hwndSource = System.Windows.Interop.HwndSource.FromHwnd(helper.Handle);
                    _hwndSource?.AddHook(WndProcHook);
                }
                catch { /* non-fatal */ }
                try
                {
                    _threadMsgFilter = FilterVlcMessages;
                    System.Windows.Interop.ComponentDispatcher.ThreadPreprocessMessage += _threadMsgFilter;
                }
                catch { /* non-fatal */ }

                LoadTreeView(UserSession.CustomerID);
                _ = BuildVideoGridAsync(_gridRows, _gridCols);
                SetActiveGridButton(_gridRows, _gridCols);
                StartWatchdog();
                StartStreamCheckTimer();
                //SetStatus("Ready — double-click a device to stream.");
            }
            catch (Exception ex)
            {
                _biz.LogError("LiveDetailsView Loaded: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "LiveDetails");

            }
            catch (Exception ex)
            {
                _biz.LogError("Livedetails LoadCaptions: " + ex.Message);
            }
        }
        private async void UserControl_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _cts.Cancel();
                StopWatchdog();
                StopStreamCheckTimer();
                await StopAllRecordingsAsyncInCloseForm();
                await CleanupAllSlotsAsync();
                KillAllFFmpeg();   // safety net — terminate any orphaned FFmpeg processes
                DetachVlcEngineLog();
                _libVLC = null; // shared singleton — disposed by App.OnExit, not here
                try { _yolo?.Dispose(); _yolo = null; } catch { }
                try { _hwndSource?.RemoveHook(WndProcHook); } catch { }
                try { if (_threadMsgFilter != null) System.Windows.Interop.ComponentDispatcher.ThreadPreprocessMessage -= _threadMsgFilter; } catch { }
            }
            catch { }
        }

        /// <summary>
        /// Win32 message hook — swallows WM_CLOSE while VLC players are being stopped.
        /// VLC sends WM_CLOSE to its rendering HWND during Stop(); without this guard
        /// that message can propagate through WPF's HwndHost and close the application.
        /// </summary>
        private IntPtr WndProcHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_CLOSE = 0x0010;
            if (msg == WM_CLOSE && _isVlcStopping)
            {
                handled = true;   // swallow — do not let WPF process this close
                return IntPtr.Zero;
            }
            return IntPtr.Zero;
        }

        /// <summary>
        /// Message-pump level filter. WM_QUIT (0x0012) bypasses WndProc entirely —
        /// it is retrieved by GetMessage which returns 0, exiting the pump. Intercepting
        /// it here via ComponentDispatcher prevents VLC's deferred PostQuitMessage from
        /// terminating the application while players are being stopped.
        /// </summary>
        private void FilterVlcMessages(ref System.Windows.Interop.MSG msg, ref bool handled)
        {
            const int WM_QUIT = 0x0012;
            if (msg.message == WM_QUIT && _isVlcStopping)
                handled = true;   // swallow — prevent message pump from terminating
        }

        // ── TreeView ──────────────────────────────────────────────────────────

        private void LoadTreeView(int customerID)
        {
            try
            {
                treeView1?.Items.Clear();
                _nodeItems.Clear();

                int deviceGroup = Convert.ToInt32(AegentConstants.DeviceGroup);
                var groups = _biz.GetGroupsByType(deviceGroup, customerID) ?? new List<Groups>();
                var devices = _biz.GetLiveDevices(customerID, UserSession.UserID) ?? new List<DeviceDetails>();

                foreach (var grp in groups.OrderBy(g => g.GroupName))
                {
                    var groupDevices = devices.Where(d => d.GroupID == grp.GroupID).ToList();
                    if (!groupDevices.Any()) continue;

                    var groupItem = new TreeViewItem
                    {
                        Header = grp.GroupName ?? $"Group {grp.GroupID}",
                        FontWeight = FontWeights.SemiBold,
                        Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"],
                        IsExpanded = true,
                        Tag = -grp.GroupID
                    };

                    foreach (var dev in groupDevices.OrderBy(d => d.DeviceName))
                    {
                        var info = _biz.GetDeviceItemInfo(dev.DeviceItemID);
                        int dtId = info?.DeviceTypeID ?? 0;

                        string rtsp = dtId != 11 ? ExtractRtspUrl(info?.LiveDetails) : "";
                        string webUrl = dtId == 11 ? ExtractFitt360Url(info?.LiveDetails) : "";

                        var node = new LiveDeviceNode
                        {
                            DeviceName = dev.DeviceName ?? dev.DeviceID ?? "",
                            DeviceItemID = dev.DeviceItemID,
                            DeviceTypeID = dtId,
                            RtspUrl = rtsp,
                            WebUrl = webUrl,
                            IsLive = false
                        };

                        var leaf = new TreeViewItem
                        {
                            Header = BuildDeviceHeader(node),
                            Tag = node,
                            Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"],
                            Padding = new Thickness(2, 3, 2, 3)
                        };
                        groupItem.Items.Add(leaf);
                        _nodeItems.Add((node, leaf));
                    }

                    treeView1?.Items.Add(groupItem);
                }

                _ = CheckAllLiveStatusAsync();
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadTreeView: " + ex.Message);
                //SetStatus("Tree load error: " + ex.Message);
            }
        }

        private static StackPanel BuildDeviceHeader(LiveDeviceNode node)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };

            sp.Children.Add(new TextBlock
            {
                Text = node.DeviceName,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"]
            });

            var badge = new Border
            {
                Background = (Brush)Application.Current.Resources["ErrorBrush"],
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = node.IsLive ? Visibility.Visible : Visibility.Collapsed,
                Tag = "LiveBadge"
            };
            string Live = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Live", UserSession.UserCaptions);

            badge.Child = new TextBlock
            {
                Text = Live,
                Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"],
                FontSize = 9,
                FontWeight = FontWeights.Bold
            };
            sp.Children.Add(badge);

            var offlineBadge = new Border
            {
                Background = (Brush)Application.Current.Resources["TextMutedBrush"],
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = node.IsLive ? Visibility.Collapsed : Visibility.Visible,
                Tag = "OfflineBadge"
            };
            string Offline = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Offline", UserSession.UserCaptions);

            offlineBadge.Child = new TextBlock
            {
                Text = Offline,
                Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"],
                FontSize = 9,
                FontWeight = FontWeights.Bold
            };
            sp.Children.Add(offlineBadge);

            sp.Tag = node;
            return sp;
        }

        private void UpdateNodeBadge(LiveDeviceNode node)
        {
            Dispatcher.Invoke(() =>
            {
                foreach (var (n, item) in _nodeItems)
                {
                    if (n != node) continue;
                    if (item.Header is StackPanel sp)
                        foreach (var child in sp.Children.OfType<Border>())
                        {
                            if (child.Tag?.ToString() == "LiveBadge")
                                child.Visibility = node.IsLive ? Visibility.Visible : Visibility.Collapsed;
                            else if (child.Tag?.ToString() == "OfflineBadge")
                                child.Visibility = node.IsLive ? Visibility.Collapsed : Visibility.Visible;
                        }
                }
            });
        }

        private async Task CheckAllLiveStatusAsync()
        {
            var token = _cts.Token;
            if (token.IsCancellationRequested) return;

            // Run all pings in parallel — sequential checks with 2 s timeouts each
            // meant 10+ seconds of blocking for 5 devices. Parallel caps total at ~3 s.
            var tasks = _nodeItems.ToList().Select(async pair =>
            {
                var (node, _) = pair;
                try
                {
                    bool live = node.DeviceTypeID == 11
                        ? await CheckWebStreamIsLive(node.WebUrl, token)
                        : await CheckRtspPingAsync(node.RtspUrl, token);

                    if (live != node.IsLive)
                    {
                        node.IsLive = live;
                        UpdateNodeBadge(node);

                        // Keep the tiles showing this device in step with its reachability.
                        // Going offline switches them to "No Signal" straight away.
                        // Coming back online only restores WEB (WebRTC) tiles here — an RTSP
                        // tile waits for a real decoded frame (NotifyFrameRendered) before it
                        // claims to be streaming again.
                        foreach (var s in _slots.ToList())
                        {
                            if (!s.IsStreaming || s.DeviceItemID != node.DeviceItemID) continue;

                            if (live)
                            {
                                if (s.IsWebSlot) SetSlotSignalState(s, true);
                                continue;
                            }

                            // The reachability probe is an ICMP ping — a camera that blocks
                            // ICMP can read "offline" while its RTSP stream is perfectly fine.
                            // For RTSP tiles trust the frames: only flag "No Signal" when the
                            // picture has actually stopped arriving.
                            if (!s.IsWebSlot &&
                                s.LastUiRenderTicks != 0 &&
                                Environment.TickCount64 - s.LastUiRenderTicks < NoSignalStallMs)
                                continue;

                            SetSlotSignalState(s, false);
                        }

                        if (!live)
                        {
                            // Device just went offline — if it's currently occupying a live slot,
                            // surface this immediately instead of letting the tile silently freeze.
                            bool isActivelyStreamed = _slots.Any(s => s.IsStreaming && s.DeviceItemID == node.DeviceItemID);
                            if (isActivelyStreamed && _offlineAlertedDevices.Add(node.DeviceItemID))
                            {
                                Dispatcher.InvokeAsync(() =>
                                {
                                    //string alertCap = string.Empty;
                                    //string offlineMsg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "DeviceNotExist",
                                    //    UserSession.UserCaptions, ref alertCap);
                                    //if (string.IsNullOrWhiteSpace(offlineMsg)) offlineMsg = "Device does not exist.";
                                    //if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Device Offline";
                                    //ModernAlert.Show($"{node.DeviceName}: {offlineMsg}", alertCap,
                                    //    MessageBoxButton.OK, MessageBoxImage.Warning);
                                });
                            }
                        }
                        else
                        {
                            _offlineAlertedDevices.Remove(node.DeviceItemID);
                        }
                    }
                }
                catch { }
            });

            try { await Task.WhenAll(tasks); } catch { }
        }

        private static async Task<bool> CheckRtspPingAsync(string rtspUrl, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(rtspUrl)) return false;
            try
            {
                string raw = rtspUrl.ToUpper().StartsWith("RTSP://") ? rtspUrl : "rtsp://" + rtspUrl;
                var uri = new Uri(raw);
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(uri.Host, 2000);
                return reply.Status == IPStatus.Success;
            }
            catch { return false; }
        }

        private static async Task<bool> CheckWebStreamIsLive(string url, CancellationToken token)
        {
            // Parse SignalServer / StreamId / Password out of the index.html URL we built.
            // The URL looks like: file:///...index.html?serverUrl=wss%3A...&streamId=...&password=...
            if (string.IsNullOrWhiteSpace(url)) return false;
            try
            {
                var uri = new Uri(url);
                // Parse query string manually (avoids System.Web dependency)
                var qs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrEmpty(uri.Query))
                {
                    foreach (var pair in uri.Query.TrimStart('?').Split('&'))
                    {
                        var idx2 = pair.IndexOf('=');
                        if (idx2 > 0)
                            qs[Uri.UnescapeDataString(pair[..idx2])] = Uri.UnescapeDataString(pair[(idx2 + 1)..]);
                    }
                }
                string wsUrl = qs.TryGetValue("serverUrl", out var sv) ? sv : "";
                string streamId = qs.TryGetValue("streamId", out var si) ? si : "";
                string password = qs.TryGetValue("password", out var pw) ? pw : "";

                if (string.IsNullOrEmpty(wsUrl) || string.IsNullOrEmpty(streamId)) return false;

                using var cts2 = CancellationTokenSource.CreateLinkedTokenSource(token);
                cts2.CancelAfter(3000);

                using var ws = new ClientWebSocket();
                await ws.ConnectAsync(new Uri(wsUrl), cts2.Token);

                var reg = System.Text.Json.JsonSerializer.Serialize(new
                {
                    type = "register",
                    role = "viewer",
                    streamId = streamId,
                    password = password
                });
                var sendBytes = Encoding.UTF8.GetBytes(reg);
                await ws.SendAsync(new ArraySegment<byte>(sendBytes), WebSocketMessageType.Text, true, cts2.Token);

                var buffer = new byte[8192];
                var sb = new StringBuilder();

                while (!cts2.IsCancellationRequested)
                {
                    sb.Clear();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts2.Token);
                        if (result.MessageType == WebSocketMessageType.Close) return false;
                        sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    }
                    while (!result.EndOfMessage);

                    using var doc = System.Text.Json.JsonDocument.Parse(sb.ToString());
                    var root = doc.RootElement;
                    string msgType = root.GetProperty("type").GetString() ?? "";

                    if (msgType == "registered")
                    {
                        int pub = root.TryGetProperty("publisherCount", out var pc) ? pc.GetInt32() : 0;
                        return pub > 0;
                    }
                    if (msgType == "stream-available") return true;
                    if (msgType == "error") return false;
                }
            }
            catch { }
            return false;
        }

        private void TreeView1_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e) { }

        private async void TreeView1_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            string alertCaption = string.Empty;
            try
            {
                if (treeView1?.SelectedItem is not TreeViewItem item) return;
                if (item.Tag is not LiveDeviceNode node) return;

                // Real-time liveness check (ping for RTSP / websocket handshake for FITT360) —
                // catches a device that has been turned off since the last periodic tree refresh.
                bool isLiveNow = node.DeviceTypeID == 11
                    ? await CheckWebStreamIsLive(node.WebUrl, _cts.Token)
                    : await CheckRtspPingAsync(node.RtspUrl, _cts.Token);
                if (isLiveNow != node.IsLive) { node.IsLive = isLiveNow; UpdateNodeBadge(node); }

                //if (!isLiveNow)
                //{
                //    string offlineMsg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "DeviceNotExist",
                //        UserSession.UserCaptions, ref alertCaption);
                //    if (string.IsNullOrWhiteSpace(offlineMsg)) offlineMsg = "Device does not exist.";
                //    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Device Offline";
                //    ModernAlert.Show(offlineMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                //    return;
                //}

                // Load device info on a background thread — synchronous DB call must not
                // block the UI thread (causes perceptible delay before stream starts).
                var info = await Task.Run(() => _biz.GetDeviceItemInfo(node.DeviceItemID));
                if (info == null) { /*SetStatus("Could not load device info.");*/ return; }

                // Prevent duplicates
                if (_slots.Any(s => s.DeviceItemID == node.DeviceItemID && s.IsStreaming))
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "DeviceAlreadyAdd",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                int freeSlot = FindFreeSlot();
                if (freeSlot < 0)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoEmptySlot",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // ── FITT360 / WebRTC (DeviceTypeID == 11) ──────────────────────
                if (node.DeviceTypeID == 11)
                {
                    string webUrl = node.WebUrl;
                    if (string.IsNullOrEmpty(webUrl)) webUrl = ExtractFitt360Url(info.LiveDetails);

                    // Validate SignalServer / StreamId / Password
                    if (string.IsNullOrEmpty(webUrl))
                    {
                        string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ValidateFittServer",
                            UserSession.UserCaptions, ref alertCaption);
                        ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    await SwitchSlotToWebAsync(freeSlot, webUrl, node.DeviceName, node.DeviceItemID, node.DeviceTypeID);
                    //SetStatus($"Slot {freeSlot + 1}: streaming {node.DeviceName} (WebRTC)");
                    return;
                }

                // ── VLC / RTSP devices ──────────────────────────────────────────
                // isLiveFeed check
                bool isLiveFeed = info.IsLiveFeed ?? false;
                if (!isLiveFeed)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "Nolivedetails",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string rtsp = node.RtspUrl;
                if (string.IsNullOrEmpty(rtsp)) rtsp = ExtractRtspUrl(info.LiveDetails);

                if (string.IsNullOrEmpty(rtsp))
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "LivestreamNotFound",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // P3000 — configure RTSP before streaming
                if (node.DeviceTypeID == 13 || node.DeviceTypeID == 83)
                {
                    try
                    {
                        string ip = ExtractIpFromRtsp(rtsp);
                        if (!string.IsNullOrEmpty(ip))
                            await Task.Run(() => ConfigureRtsp(ip));
                    }
                    catch { /* non-fatal */ }
                }

                await StartVlcStream(freeSlot, rtsp, node.DeviceName, node.DeviceItemID, node.DeviceTypeID);
                //SetStatus($"Slot {freeSlot + 1}: streaming {node.DeviceName}");
            }
            catch (Exception ex)
            {
                _biz.LogError("TreeView MouseDoubleClick: " + ex.Message);
                //SetStatus("Error: " + ex.Message);
            }
        }

        /// <summary>
        /// Right-clicking a TreeViewItem does NOT select it in WPF by default.
        /// Walk up the hit-test visual tree to find the TreeViewItem under the cursor
        /// and select it so SelectedItem is correct when MenuEdit_Click fires.
        /// </summary>
        private void TreeView1_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var hit = e.OriginalSource as DependencyObject;
            while (hit != null && hit is not TreeViewItem)
                hit = System.Windows.Media.VisualTreeHelper.GetParent(hit);

            if (hit is TreeViewItem tvi)
            {
                tvi.IsSelected = true;
                tvi.Focus();
                e.Handled = false;   // still let the context menu open
            }
        }

        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            string alertCaption = string.Empty;
            try
            {
                if (treeView1?.SelectedItem is not TreeViewItem item) return;

                // Group node
                if (item.Tag is int groupId)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "SelectDevice",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (item.Tag is not LiveDeviceNode node) return;

                // Role-based: per the role spec, the Edit Device popup itself is
                // reachable with Read (you're already inside Live Devices to get
                // here) — only its Submit button is gated on Update, via the
                // "LiveDetails" permission module passed through below.
                var win = new DeviceRegistrationWindow("EditDevice", node.DeviceItemID, "LiveDetails")
                {
                    Owner = Window.GetWindow(this)
                };
                win.ShowDialog();

                // Reload tree to reflect any changes
                LoadTreeView(UserSession.CustomerID);
            }
            catch (Exception ex)
            {
                _biz.LogError("MenuEdit_Click: " + ex.Message);
                //SetStatus("Error opening edit: " + ex.Message);
            }
        }

        // ── Video Grid ────────────────────────────────────────────────────────

        private async Task BuildVideoGridAsync(int rows, int cols)
        {
            // Guard against concurrent grid-change calls (e.g. rapid button clicks).
            // Without this, two concurrent BuildVideoGridAsync runs both clear/rebuild
            // _slots and videoGrid.Children simultaneously, causing slot "stacking."
            if (_isChangingGrid) return;
            try
            {
                _isChangingGrid = true;
                _gridRows = rows;
                _gridCols = cols;
                int total = rows * cols;

                var snapshot = _slots
                    .Where(s => s.IsStreaming)
                    .Select(s => (s.Index, s.RtspUrl, s.WebUrl, s.Label, s.DeviceItemID, s.DeviceTypeID, s.IsWebSlot))
                    .ToList();

                // Awaiting keeps the UI thread free (no freeze/loading hang)
                await CleanupAllSlotsAsync();

                if (videoGrid == null) { _isChangingGrid = false; return; }

                // Pre-load caption strings once — BuildSlotBorder reads them per-slot
                // so caching here avoids N × repeated dictionary/DB lookups on the UI thread.
                _cachedNoStreamingText = "No Streaming";
                _cachedStreamingText = "Streaming";
                _cachedNoSignalText = "No Signal";
                try { _cachedNoStreamingText = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "NoStreaming", UserSession.UserCaptions); } catch { }
                try { _cachedStreamingText = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Streaming", UserSession.UserCaptions); } catch { }
                try { _cachedNoSignalText = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "NoSignal", UserSession.UserCaptions); } catch { }
                // Caption is optional in the DB — fall back to the literal when it is missing.
                try
                {
                    string cap = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "NoSignal", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(cap)) _cachedNoSignalText = cap;
                }
                catch { }

                videoGrid.Rows = rows;
                videoGrid.Columns = cols;
                videoGrid.Children.Clear();
                // _slots already cleared by CleanupAllSlotsAsync

                for (int i = 0; i < total; i++)
                {
                    var slot = new VideoSlot { Index = i };
                    _slots.Add(slot);
                    videoGrid.Children.Add(BuildSlotBorder(slot));
                }

                _isChangingGrid = false;

                // Restore streams
                foreach (var (oldIdx, url, webUrl, label, devId, devTypeId, isWeb) in snapshot)
                {
                    if (oldIdx >= total) continue;
                    if (isWeb && !string.IsNullOrEmpty(webUrl))
                        _ = SwitchSlotToWebAsync(oldIdx, webUrl, label, devId, devTypeId);
                    else if (!string.IsNullOrEmpty(url))
                        _ = StartVlcStream(oldIdx, url, label, devId, devTypeId);
                }

                //SetStatus($"Grid: {rows}×{cols}");
            }
            catch (Exception ex)
            {
                _isChangingGrid = false;
                _biz.LogError("BuildVideoGrid: " + ex.Message);
            }
        }

        private Border BuildSlotBorder(VideoSlot slot)
        {
            int idx = slot.Index;

            var rowGrid = new Grid();
            rowGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rowGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // VLC VideoView — collapsed until stream is active (avoids airspace issue)
            var videoView = new VideoView
            {
                Visibility = Visibility.Collapsed
            };
            videoView.SetResourceReference(Control.BackgroundProperty, "PrimaryBgBrush");
            slot.VlcView = videoView;

            // WebView2 is NOT pre-created here — it is created lazily in SwitchSlotToWebAsync
            // only when a FITT360/WebRTC device is actually assigned to this slot.
            // Pre-creating 9 WebView2 instances for a 3×3 grid wastes significant memory and
            // slows down the entire grid load even when no WebRTC devices are present.
            slot.WebView = null;

            // Frame display image (WriteableBitmap) — required in BOTH AI and non-AI
            // modes: StartVlcStream always renders VLC frames through AiImage (VlcView
            // stays collapsed). Creating it only when _aiEnabled caused black tiles on
            // machines with IsObjectDetection=false — frames were written to a bitmap
            // no element displayed.
            System.Windows.Controls.Image? aiImage = new System.Windows.Controls.Image
            {
                Stretch = Stretch.Uniform,
                Visibility = Visibility.Collapsed,
                Tag = idx     // used by mouse handlers to look up the slot
            };
            RenderOptions.SetBitmapScalingMode(aiImage, BitmapScalingMode.LowQuality);

            // Mouse-drag pan — active only when AiZoom > 1
            aiImage.MouseLeftButtonDown += AiImage_MouseDown;
            aiImage.MouseMove += AiImage_MouseMove;
            aiImage.MouseLeftButtonUp += AiImage_MouseUp;
            aiImage.MouseLeave += AiImage_MouseLeave;

            slot.AiImage = aiImage;

            // "No Streaming" placeholder — use pre-cached caption (avoids per-slot DB hit)
            //string noStreamText = _cachedNoStreamingText;
            string CameraNotSelected = "Camera Not Selected";
            CameraNotSelected = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "CameraNotSelected", UserSession.UserCaptions);

            string noStreamText = CameraNotSelected;
            var noStreamLbl = new TextBlock
            {
                Text = noStreamText,
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            noStreamLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            slot.TitleLabel = noStreamLbl;

            // "No Signal" overlay — a camera IS assigned to this slot but no picture is
            // arriving (stream stopped, connection failed, or frames stalled). Sits on
            // top of the feed so the user never sees a frozen or black tile without an
            // explanation. Toggled exclusively through SetSlotSignalState().
            var noSignalLbl = new TextBlock
            {
                Text = _cachedNoSignalText,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            noSignalLbl.SetResourceReference(TextBlock.ForegroundProperty, "ErrorBrush");
            slot.NoSignalLabel = noSignalLbl;

            var feedGrid = new Grid();
            feedGrid.SetResourceReference(Grid.BackgroundProperty, "CardBgBrush");
            feedGrid.Children.Add(noStreamLbl);   // z=0 placeholder
            feedGrid.Children.Add(videoView);      // z=1 VLC
            // WebView2 added lazily at z=2 in SwitchSlotToWebAsync when a WebRTC slot is assigned
            if (aiImage != null)
                feedGrid.Children.Add(aiImage);    // z=2/3 AI WriteableBitmap render
            feedGrid.Children.Add(noSignalLbl);    // topmost — must cover the frozen frame
            Grid.SetRow(feedGrid, 0);

            // Store reference so SwitchSlotToWebAsync can inject the WebView2 lazily
            slot.FeedGrid = feedGrid;

            // Taskbar label — use pre-cached caption
            var taskLbl = new TextBlock
            {
                //Text              = _cachedNoStreamingText,
                Text = "",
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 10, 0),
                MinWidth = 80
            };
            taskLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            slot.TaskbarLabel = taskLbl;

            // Icon buttons
            var btnExpand = MakeIconBtn("⛶", idx, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Fullscreen", UserSession.UserCaptions));
            var btnRefresh = MakeIconBtn("🔄", idx, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnRefresh", UserSession.UserCaptions));
            var btnObjectDetect = MakeIconBtn("🔍", idx, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnDetect", UserSession.UserCaptions));
            var btnMute = MakeIconBtn("🔊", idx, "Mute");
            var btnZoomIn = MakeIconBtn("➕", idx, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnZoomPlus", UserSession.UserCaptions));
            var btnZoomOut = MakeIconBtn("➖", idx, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnZoomMinus", UserSession.UserCaptions));
            string ptzTip = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnPtz", UserSession.UserCaptions);
            if (string.IsNullOrWhiteSpace(ptzTip)) ptzTip = "PTZ Control";
            var btnPtz = MakeIconBtn("🕹", idx, ptzTip);
            var btnRecord = MakeIconBtn("⏺", idx, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnRecord", UserSession.UserCaptions));
            string stopRecordTip = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnStopRecord", UserSession.UserCaptions);
            if (string.IsNullOrWhiteSpace(stopRecordTip)) stopRecordTip = "Stop Record";
            var btnStopRecord = MakeIconBtn("⏹", idx, stopRecordTip);
            var btnClose = MakeIconBtn("✖", idx, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "CloseStream", UserSession.UserCaptions));

            btnRecord.SetResourceReference(Control.ForegroundProperty, "ErrorBrush");
            btnStopRecord.SetResourceReference(Control.ForegroundProperty, "ErrorBrush");
            btnStopRecord.Visibility = Visibility.Collapsed;

            // AI button visible only when object detection config flag is true
            btnObjectDetect.Visibility = (_aiEnabled && _objectDetectEnabled) ? Visibility.Visible : Visibility.Collapsed;

            // Mute button is hidden by default — only shown when the slot is in fullscreen
            btnMute.Visibility = Visibility.Collapsed;

            // PTZ button is hidden until a stream starts on this slot AND the device's
            // LiveDetails XML carries <PTZ>true</PTZ> (see StartVlcStream).
            btnPtz.Visibility = Visibility.Collapsed;

            slot.BtnExpand = btnExpand;
            slot.BtnRecord = btnRecord;
            slot.BtnStopRecord = btnStopRecord;
            slot.BtnObjectDetect = btnObjectDetect;
            slot.BtnMute = btnMute;
            slot.BtnPtz = btnPtz;

            btnExpand.Click += BtnExpand_Click;
            btnRefresh.Click += BtnRefresh_Click;
            btnObjectDetect.Click += BtnObjectDetect_Click;
            btnMute.Click += BtnMute_Click;
            btnPtz.Click += BtnPtz_Click;
            btnZoomIn.Click += BtnZoomIn_Click;
            btnZoomOut.Click += BtnZoomOut_Click;
            btnRecord.Click += BtnRecord_Click;
            btnStopRecord.Click += BtnStopRecord_Click;
            btnClose.Click += BtnClose_Click;

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            btnPanel.Children.Add(taskLbl);
            foreach (var b in new[] { btnExpand, btnRefresh, btnObjectDetect, btnMute, btnPtz, btnZoomIn, btnZoomOut, btnRecord, btnStopRecord, btnClose })
                btnPanel.Children.Add(b);

            var taskbar = new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(6, 5, 6, 5),
                Child = btnPanel
            };
            taskbar.SetResourceReference(Border.BackgroundProperty, "SidebarBgBrush");
            taskbar.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            Grid.SetRow(taskbar, 1);

            rowGrid.Children.Add(feedGrid);
            rowGrid.Children.Add(taskbar);

            var slotBorder = new Border
            {
                BorderThickness = new Thickness(1),
                Child = rowGrid
            };
            slotBorder.SetResourceReference(Border.BackgroundProperty, "PrimaryBgBrush");
            slotBorder.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            return slotBorder;
        }

        private Button MakeIconBtn(string content, int tag, string tooltip)
        {
            var btn = new Button { Content = content, Tag = tag, ToolTip = tooltip };
            try
            {
                btn.Style = (Style)FindResource("IconBtn");
            }
            catch
            {
                btn.Width = 32;
                btn.Height = 32;
                btn.Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));
                btn.SetResourceReference(Control.ForegroundProperty, "TextPrimaryBrush");
                btn.BorderThickness = new Thickness(0);
                btn.FontSize = 14;
                btn.Margin = new Thickness(2, 0, 2, 0);
                btn.Cursor = System.Windows.Input.Cursors.Hand;
            }
            return btn;
        }

        // ── Stream signal state ("Streaming" ⇄ "No Signal") ───────────────────
        // Single entry point for every signal-state transition so the overlay, the
        // taskbar caption and the per-tile icons can never drift out of sync.
        //
        //   hasSignal = true   → frames are arriving: hide the overlay, show the
        //                        picture, taskbar reads "<camera> | Streaming |".
        //   hasSignal = false  → stream stopped / failed / stalled: show the
        //                        "No Signal" overlay, hide the frozen last frame,
        //                        taskbar reads "<camera> | No Signal |" and the
        //                        stream-only icons are disabled.
        //
        // Empty slots are untouched — they keep the "Camera Not Selected" placeholder.
        private void SetSlotSignalState(VideoSlot slot, bool hasSignal)
        {
            if (slot == null) return;

            // Callable from VLC's decode thread / async continuations.
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => SetSlotSignalState(slot, hasSignal)));
                return;
            }

            try
            {
                // No camera assigned → "Camera Not Selected" stays; nothing to do.
                if (!slot.IsStreaming)
                {
                    slot.IsNoSignal = false;
                    if (slot.NoSignalLabel != null) slot.NoSignalLabel.Visibility = Visibility.Collapsed;
                    return;
                }

                bool noSignal = !hasSignal;
                if (slot.IsNoSignal == noSignal) return;   // already in this state
                slot.IsNoSignal = noSignal;

                if (slot.NoSignalLabel != null)
                {
                    slot.NoSignalLabel.Text = _cachedNoSignalText;
                    slot.NoSignalLabel.Visibility = noSignal ? Visibility.Visible : Visibility.Collapsed;
                }

                // Hide the last decoded frame while the stream is down — otherwise the
                // tile keeps showing a frozen picture behind the message.
                if (slot.IsWebSlot)
                {
                    if (slot.WebView != null)
                        slot.WebView.Visibility = noSignal ? Visibility.Collapsed : Visibility.Visible;
                }
                else if (slot.AiImage != null)
                {
                    slot.AiImage.Visibility = noSignal ? Visibility.Collapsed : Visibility.Visible;
                }

                if (slot.TaskbarLabel != null)
                    slot.TaskbarLabel.Text = $"{slot.Label} | " +
                                             (noSignal ? _cachedNoSignalText : _cachedStreamingText) + " |";

                SetStreamIconsEnabled(slot, hasSignal);

                _biz.LogError($"[LiveStream] Slot {slot.Index + 1}: '{slot.Label}' — UI switched to " +
                              (noSignal ? _cachedNoSignalText : _cachedStreamingText) + ".");
            }
            catch { }
        }

        // Stream-only tile icons: meaningless while there is no picture, so they are
        // disabled (the IconBtn style renders disabled buttons transparent/greyed, so
        // they visually disappear without the taskbar layout shifting).
        private void SetStreamIconsEnabled(VideoSlot slot, bool enabled)
        {
            try
            {
                if (slot.BtnRecord != null) slot.BtnRecord.IsEnabled = enabled;
                if (slot.BtnStopRecord != null) slot.BtnStopRecord.IsEnabled = enabled;
                if (slot.BtnObjectDetect != null) slot.BtnObjectDetect.IsEnabled = enabled;
                if (slot.BtnMute != null) slot.BtnMute.IsEnabled = enabled;
                if (slot.BtnPtz != null) slot.BtnPtz.IsEnabled = enabled;
            }
            catch { }
        }

        // Called from the frame-render path: the first frame after an outage restores
        // the "Streaming" state automatically — no user interaction required.
        private void NotifyFrameRendered(VideoSlot slot)
        {
            if (slot.IsNoSignal) SetSlotSignalState(slot, true);
        }

        // ── VLC engine diagnostics ────────────────────────────────────────────
        // libvlc reports the real failure reason (auth rejected, connection refused,
        // missing codec/plugin, demux error…) only through its log callback — the
        // MediaPlayer.EncounteredError event carries no detail. Errors are always
        // written to Logs\ErrorLog.txt; set App.config key "VlcVerboseLog"=true to
        // capture every libvlc message when diagnosing a deployment.

        private bool _vlcLogAttached;
        private bool _vlcVerboseLog;
        private string _lastVlcLogMsg = "";
        private long _lastVlcLogTicks;

        private void AttachVlcEngineLog()
        {
            if (_vlcLogAttached || _libVLC == null) return;
            try { _vlcVerboseLog = Convert.ToBoolean(ConfigurationManager.AppSettings["VlcVerboseLog"]); }
            catch { _vlcVerboseLog = false; }
            try
            {
                _libVLC.Log += OnVlcEngineLog;
                _vlcLogAttached = true;
            }
            catch (Exception ex) { _biz.LogError("[LiveStream] AttachVlcEngineLog: " + ex.Message); }
        }

        private void DetachVlcEngineLog()
        {
            try
            {
                if (_vlcLogAttached && _libVLC != null) _libVLC.Log -= OnVlcEngineLog;
            }
            catch { }
            _vlcLogAttached = false;
        }

        private void OnVlcEngineLog(object? sender, LogEventArgs e)
        {
            try
            {
                if (e.Level != LibVLCSharp.Shared.LogLevel.Error && !_vlcVerboseLog) return;

                // VLC repeats the same error for every frame/retry — de-dup within 5 s
                // so the log stays readable.
                string msg = $"[VLC-{e.Level}] {e.Module}: {e.Message}";
                long now = Environment.TickCount64;
                if (msg == _lastVlcLogMsg && now - _lastVlcLogTicks < 5000) return;
                _lastVlcLogMsg = msg;
                _lastVlcLogTicks = now;

                _biz.LogError(msg);
            }
            catch { /* logging must never break streaming */ }
        }

        /// <summary>Masks user:password in "rtsp://user:pass@host/…" before logging.</summary>
        private static string MaskRtspCredentials(string url)
        {
            try
            {
                int scheme = url.IndexOf("://", StringComparison.Ordinal);
                int at = url.IndexOf('@');
                if (scheme > 0 && at > scheme)
                    return url.Substring(0, scheme + 3) + "***:***" + url.Substring(at);
            }
            catch { }
            return url;
        }

        // ── VLC Streaming ─────────────────────────────────────────────────────

        private async Task StartVlcStream(int idx, string rtspUrl, string label, int deviceItemID, int deviceTypeID)
        {
            if (idx < 0 || idx >= _slots.Count) return;
            if (_libVLC == null)
            {
                _biz.LogError($"[LiveStream] Cannot start '{label}' — LibVLC engine is not " +
                              "available on this machine (native libvlc failed to load; " +
                              "see [VLC-Init] entries).");
                return;
            }
            var slot = _slots[idx];

            // Stop and dispose previous player on a background thread — VLC Player.Stop() can
            // block for hundreds of milliseconds and must not run on the UI thread.
            var prevPlayer = slot.Player;
            slot.Player = null;
            if (prevPlayer != null)
            {
                await Task.Run(() =>
                {
                    try { prevPlayer.Stop(); } catch { }
                    try { prevPlayer.Dispose(); } catch { }
                });
            }

            slot.RtspUrl = rtspUrl;
            slot.Label = label;
            slot.DeviceItemID = deviceItemID;
            slot.DeviceTypeID = deviceTypeID;
            slot.IsStreaming = !string.IsNullOrEmpty(rtspUrl);
            slot.IsRecording = false;
            slot.IsWebSlot = false;
            slot.FreezeCount = 0;
            slot.LastTimestamp = 0;
            slot.RenderErrorLogged = false;
            slot.StreamStartTicks = Environment.TickCount64;  // reset grace period on every stream start
            slot.LastUiRenderTicks = 0;                       // no frame from THIS attempt yet
            slot.AiZoom = 1.0f;                     // reset zoom on every new stream
            slot.AiCenterX = OUT_W / 2f;
            slot.AiCenterY = OUT_H / 2f;

            bool hasStream = !string.IsNullOrEmpty(rtspUrl);

            // A watchdog-driven reconnect must NOT flip the caption back to "Streaming"
            // before a real frame arrives — the tile keeps reading "No Signal" until
            // NotifyFrameRendered() clears it.
            bool keepNoSignal = hasStream && slot.IsNoSignal;
            string statusText = keepNoSignal ? _cachedNoSignalText : _cachedStreamingText;
            string display = hasStream ? $"{label} | {statusText} |" : _cachedNoStreamingText;
            if (slot.TaskbarLabel != null) slot.TaskbarLabel.Text = display;

            if (!hasStream)
            {
                // Slot no longer holds a camera — drop any "No Signal" overlay so the
                // "Camera Not Selected" placeholder shows instead.
                slot.IsNoSignal = false;
                if (slot.NoSignalLabel != null) slot.NoSignalLabel.Visibility = Visibility.Collapsed;
                SetStreamIconsEnabled(slot, true);
            }
            else if (slot.NoSignalLabel != null)
            {
                slot.NoSignalLabel.Visibility = keepNoSignal ? Visibility.Visible : Visibility.Collapsed;
            }

            // PTZ button stays hidden until the device's LiveDetails confirms
            // <PTZ>true</PTZ> (checked on the background thread below).
            slot.PtzEnabled = false;
            if (slot.BtnPtz != null) slot.BtnPtz.Visibility = Visibility.Collapsed;

            if (slot.WebView != null) slot.WebView.Visibility = Visibility.Collapsed;
            if (slot.AiImage != null)
            {
                slot.AiImage.Visibility = Visibility.Collapsed;
                slot.AiImage.RenderTransform = System.Windows.Media.Transform.Identity;  // clear any prior zoom
                slot.AiImage.LayoutTransform = System.Windows.Media.Transform.Identity;
                slot.AiImage.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
            }
            // Both AI and non-AI modes use raw frame callbacks → AiImage.
            // VlcView is always collapsed (kept attached so VLC has a window handle,
            // but the user sees AiImage which supports crop-based zoom + pan).
            if (slot.VlcView != null) slot.VlcView.Visibility = Visibility.Collapsed;
            if (slot.TitleLabel != null) slot.TitleLabel.Visibility = hasStream ? Visibility.Collapsed : Visibility.Visible;

            if (!hasStream) return;

            // Wait for WPF to render before LibVLC tries to embed (needed for non-AI VlcView mode).
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);

            // Re-check after the yield — slot or libVLC may have been disposed
            if (idx >= _slots.Count || _libVLC == null) return;

            // Release any previous AI resources on this slot
            ReleaseSlotAiResources(slot);

            var player = new VlcMediaPlayer(_libVLC);
            slot.Player = player;

            // ── Build Media on a background thread ────────────────────────────
            // Media() + AddOption() can do small amounts of I/O; keeping them off
            // the UI thread prevents the brief "freeze" seen before Play() fires.
            bool aiEnabledLocal = _aiEnabled;
            var libVlcCapture = _libVLC;
            var media = await Task.Run(() =>
            {
                // Transport chosen on the Device Registration screen (TCP when unset),
                // plus the PTZ capability saved at registration. Looked up here
                // (background thread) so every StartVlcStream caller — double-click,
                // refresh, freeze-recovery, start-all — honours them.
                string transport = "TCP";
                bool ptzEnabled = false;
                try
                {
                    string? liveDetails = _biz.GetDeviceItemInfo(deviceItemID)?.LiveDetails;
                    transport = ExtractRtspTransport(liveDetails);
                    ptzEnabled = ExtractPtzEnabled(liveDetails);
                }
                catch { /* keep TCP / no PTZ */ }
                slot.RtspTransport = transport;
                slot.PtzEnabled = ptzEnabled;

                var m = new Media(libVlcCapture, rtspUrl, FromType.FromLocation);
                // live555's default frame buffer is too small for multi-megapixel
                // I-frames (e.g. 2560×1920 HEVC): the first I-frame gets truncated
                // ("lost NNNNNN bytes" in the log), VLC discards it and waits a full
                // GOP for the next one — adding seconds of black tile at startup.
                // Pre-sizing the buffer lets the first I-frame through intact.
                m.AddOption(":rtsp-frame-buffer-size=1000000");
                if (deviceTypeID == 12)  // NEXX360
                {
                    m.AddOption(":network-caching=2000");
                    m.AddOption(":clock-jitter=500");
                }
                else
                {
                    if (!transport.Equals("UDP", StringComparison.OrdinalIgnoreCase))
                        m.AddOption(":rtsp-tcp");          // TCP (default); UDP → VLC negotiates RTP/UDP
                    m.AddOption(":network-caching=300");   // reduced from 1000ms — lower latency for live streams
                    m.AddOption(":clock-jitter=0");
                    m.AddOption(":clock-synchro=0");
                }
                // Always use software decode — hardware (D3D11/DXVA2) decoders
                // store frames in GPU memory and bypass SetVideoCallbacks, which would
                // cause VLC to open a separate D3D11 window. Software decode is required
                // for raw frame capture (both AI mode and basic zoom mode).
                m.AddOption(":avcodec-hw=none");
                m.AddOption(":no-dxva2");
                m.AddOption(":no-d3d11va");
                return m;
            });

            // Guard: slot may have been closed while media was being created
            if (idx >= _slots.Count || slot.Player != player || _libVLC == null)
            { try { media.Dispose(); } catch { } return; }

            // Back on the UI thread — show the PTZ button when the device supports it
            // (<PTZ>true</PTZ> in the LiveDetails XML saved during Device Registration).
            if (slot.BtnPtz != null)
                slot.BtnPtz.Visibility = slot.PtzEnabled ? Visibility.Visible : Visibility.Collapsed;

            if (_aiEnabled)
            {
                // Force software decode: D3D11/DXVA2 hardware decoders produce frames in GPU
                // memory and bypass SetVideoCallbacks, causing a separate VLC window to appear.
                // (options already added in Task.Run above)

                // ── AI mode: raw VLC callback → WriteableBitmap ──────────────
                slot.AiBuffer = new byte[OUT_W * OUT_H * 4];
                slot.AiDisplayBuf = new byte[OUT_W * OUT_H * 4];
                slot.AiHandle = GCHandle.Alloc(slot.AiBuffer, GCHandleType.Pinned);
                slot.AiPtr = slot.AiHandle.AddrOfPinnedObject();
                slot.AiIsDisposing = false;
                slot.LastDets = new List<Detection>();
                slot.LastInferMs = 0;

                var wbm = new WriteableBitmap(OUT_W, OUT_H, 96, 96, PixelFormats.Bgra32, null);
                slot.AiBitmap = wbm;
                if (slot.AiImage != null)
                {
                    slot.AiImage.Source = wbm;
                    // Stay hidden while reconnecting under "No Signal" — the first
                    // rendered frame makes it visible again (NotifyFrameRendered).
                    slot.AiImage.Visibility = keepNoSignal ? Visibility.Collapsed : Visibility.Visible;
                }

                // LockCb — VLC asks for a buffer pointer before decoding a frame
                slot.AiLockCb = (opaque, planes) =>
                {
                    if (planes != IntPtr.Zero && slot.AiPtr != IntPtr.Zero)
                        Marshal.WriteIntPtr(planes, slot.AiPtr);
                    return IntPtr.Zero;
                };

                // UnlockCb — must NOT be null; a null unlock callback causes VLC to silently
                // fall back to its default renderer and open a separate D3D11 window.
                slot.AiUnlockCb = (opaque, picture, planes) => { };

                // DisplayCb — frame is ready in AiBuffer; run AI inference then queue a UI render
                slot.AiDisplayCb = (opaque, picture) =>
                {
                    try
                    {
                        if (_isChangingGrid || slot.AiIsDisposing) return;
                        long now = Environment.TickCount64;

                        // Object detection (only when IsObjectDetection=true in config)
                        if (_objectDetectEnabled && slot.DetectEnabled && _yolo != null && now - slot.LastInferMs >= InferIntervalMs)
                        {
                            slot.LastInferMs = now;
                            try { slot.LastDets = RunYoloOnBuffer(slot.AiBuffer!, OUT_W, OUT_H); } catch { }
                        }
                        else if (!slot.DetectEnabled)
                        {
                            slot.LastDets = new List<Detection>();
                        }

                        // Coalesce UI renders — only queue one at a time
                        if (Interlocked.Exchange(ref slot.AiRenderPending, 1) == 1) return;

                        // Background priority (4) < Input (5): button clicks always preempt renders
                        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() =>
                        {
                            try
                            {
                                if (_isChangingGrid || slot.AiIsDisposing) return;
                                if (slot.AiBitmap == null || slot.AiBuffer == null) return;

                                long tnow = Environment.TickCount64;
                                if (slot.LastUiRenderTicks != 0 && (tnow - slot.LastUiRenderTicks) < 33) return;
                                slot.LastUiRenderTicks = tnow;

                                // A frame arrived → clear "No Signal" if it was showing.
                                NotifyFrameRendered(slot);

                                RenderBufferWithAI_UI(slot, OUT_W, OUT_H);
                            }
                            catch (Exception rex)
                            {
                                if (!slot.RenderErrorLogged)
                                {
                                    slot.RenderErrorLogged = true;
                                    _biz.LogError($"[LiveStream] Slot {slot.Index + 1}: frame render failed — " +
                                                  "tile will stay black. " + rex);
                                }
                            }
                            finally { Interlocked.Exchange(ref slot.AiRenderPending, 0); }
                        }));
                    }
                    catch { }
                };

                // Register callbacks BEFORE Play() so VLC uses memory output from the start
                player.SetVideoFormat("RV32", (uint)OUT_W, (uint)OUT_H, (uint)(OUT_W * 4));
                player.SetVideoCallbacks(slot.AiLockCb, slot.AiUnlockCb, slot.AiDisplayCb);

                // Do NOT attach the player to VideoView.
                // Hardware decode is always disabled (":avcodec-hw=none" above), so VLC uses
                // pure software decode → raw frame callbacks.  In this mode VLC delivers
                // every frame via LockCb/DisplayCb to our byte buffer and never needs a
                // rendering HWND.  Attaching it to VideoView creates an unnecessary HWND
                // that VLC sends WM_CLOSE to during Stop(), which propagates through WPF's
                // HwndHost and can close the application.  Leaving Hwnd = IntPtr.Zero is safe.
            }
            else
            {
                // ── Non-AI mode: raw VLC callbacks → WriteableBitmap (matches WinForms) ──
                // No detection/redaction runs, but zoom+pan works identically to AI mode
                // because RenderBufferWithAI_UI skips those steps when flags are false.
                slot.AiBuffer = new byte[OUT_W * OUT_H * 4];
                slot.AiDisplayBuf = new byte[OUT_W * OUT_H * 4];
                slot.AiHandle = GCHandle.Alloc(slot.AiBuffer, GCHandleType.Pinned);
                slot.AiPtr = slot.AiHandle.AddrOfPinnedObject();
                slot.AiIsDisposing = false;
                slot.LastDets = new List<Detection>();

                var wbmNonAi = new WriteableBitmap(OUT_W, OUT_H, 96, 96, PixelFormats.Bgra32, null);
                slot.AiBitmap = wbmNonAi;
                if (slot.AiImage != null)
                {
                    slot.AiImage.Source = wbmNonAi;
                    // Stay hidden while reconnecting under "No Signal" — the first
                    // rendered frame makes it visible again (NotifyFrameRendered).
                    slot.AiImage.Visibility = keepNoSignal ? Visibility.Collapsed : Visibility.Visible;
                }

                slot.AiLockCb = (opaque, planes) =>
                {
                    if (planes != IntPtr.Zero && slot.AiPtr != IntPtr.Zero)
                        Marshal.WriteIntPtr(planes, slot.AiPtr);
                    return IntPtr.Zero;
                };
                slot.AiUnlockCb = (opaque, picture, planes) => { };
                slot.AiDisplayCb = (opaque, picture) =>
                {
                    try
                    {
                        if (_isChangingGrid || slot.AiIsDisposing) return;
                        if (Interlocked.Exchange(ref slot.AiRenderPending, 1) == 1) return;

                        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() =>
                        {
                            try
                            {
                                if (_isChangingGrid || slot.AiIsDisposing) return;
                                if (slot.AiBitmap == null || slot.AiBuffer == null) return;
                                long tnow = Environment.TickCount64;
                                if (slot.LastUiRenderTicks != 0 && (tnow - slot.LastUiRenderTicks) < 33) return;
                                slot.LastUiRenderTicks = tnow;

                                // A frame arrived → clear "No Signal" if it was showing.
                                NotifyFrameRendered(slot);

                                RenderBufferWithAI_UI(slot, OUT_W, OUT_H); // applies zoom+pan; skips AI steps
                            }
                            catch (Exception rex)
                            {
                                if (!slot.RenderErrorLogged)
                                {
                                    slot.RenderErrorLogged = true;
                                    _biz.LogError($"[LiveStream] Slot {slot.Index + 1}: frame render failed — " +
                                                  "tile will stay black. " + rex);
                                }
                            }
                            finally { Interlocked.Exchange(ref slot.AiRenderPending, 0); }
                        }));
                    }
                    catch { }
                };

                player.SetVideoFormat("RV32", (uint)OUT_W, (uint)OUT_H, (uint)(OUT_W * 4));
                player.SetVideoCallbacks(slot.AiLockCb, slot.AiUnlockCb, slot.AiDisplayCb);

                // Same as AI mode: no VideoView attachment — sw decode + raw callbacks
                // deliver frames directly to AiImage without any HWND.
            }

            // ── Diagnostics: log the attempt and every VLC-side failure ───────
            _biz.LogError($"[LiveStream] Slot {idx + 1}: starting '{label}' → " +
                          $"{MaskRtspCredentials(rtspUrl)} (transport={slot.RtspTransport}, " +
                          $"deviceTypeID={deviceTypeID}, AI={_aiEnabled}).");
            player.EncounteredError += (_, __) =>
            {
                _biz.LogError($"[LiveStream] Slot {idx + 1}: '{label}' — VLC encountered an " +
                              "error (connection refused, wrong credentials, codec missing, " +
                              "or stream unreachable). See [VLC-Error] entries for detail.");
                // Surface it immediately instead of waiting for the watchdog stall timeout.
                if (slot.Player == player) SetSlotSignalState(slot, false);
            };
            // Stream ended from the far side (camera stopped publishing / RTSP teardown).
            player.EndReached += (_, __) =>
            {
                _biz.LogError($"[LiveStream] Slot {idx + 1}: '{label}' — stream ended by the source.");
                if (slot.Player == player) SetSlotSignalState(slot, false);
            };
            player.Vout += (_, args) =>
                _biz.LogError($"[LiveStream] Slot {idx + 1}: '{label}' — video output " +
                              $"started ({args.Count} vout).");

            bool playAccepted = player.Play(media);
            if (!playAccepted)
                _biz.LogError($"[LiveStream] Slot {idx + 1}: player.Play() returned FALSE " +
                              $"for '{label}' — media could not be queued.");

            // Mute by default — audio is only enabled for the slot currently in fullscreen
            try { player.Mute = true; } catch { }

            // Auto-start recording if configured
            bool isLiveRecord = false;
            try { isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }
            if (isLiveRecord)
                StartCameraRecording(idx);
        }

        // Synchronous close (kept for internal callers that cannot await, e.g. grid cleanup).
        // Prefer CloseStreamAsync for UI-triggered actions so the UI stays responsive.
        private void CloseStream(int idx)
        {
            if (idx < 0 || idx >= _slots.Count) return;
            var slot = _slots[idx];

            // Stop recording first
            if (slot.IsWebSlot)
                StopWebStream(idx);
            else if (slot.IsRecording)
                _ = StopCameraRecordingProcess(idx);

            // Signal AI callbacks to bail out early — stops new frames from being processed.
            slot.AiIsDisposing = true;

            // Disconnect VLC callbacks so VLC stops delivering new frames.
            // ⚠ Do NOT free the pinned GCHandle here — VLC's decode thread may still be
            //   inside AiLockCb. The buffer must stay pinned until player.Stop() returns.
            try { if (slot.AiLockCb != null) slot.Player?.SetVideoCallbacks(null, null, null); } catch { }

            // Hide VlcView before detaching
            if (slot.VlcView != null) slot.VlcView.Visibility = Visibility.Collapsed;

            // Stop and dispose player on background thread; free GCHandle only after Stop().
            var player = slot.Player;
            slot.Player = null;
            try { if (slot.VlcView != null) slot.VlcView.MediaPlayer = null; } catch { }
            try { if (player != null) player.Hwnd = IntPtr.Zero; } catch { }
            if (player != null)
            {
                _ = Task.Run(() =>
                {
                    try { player.Stop(); } catch { }
                    try { player.Dispose(); } catch { }
                }).ContinueWith(_ => Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() => ReleaseSlotAiResources(slot))));
            }
            else
            {
                // No player to stop — safe to release immediately
                ReleaseSlotAiResources(slot);
            }

            // Clear WebView
            try
            {
                if (slot.WebView?.CoreWebView2 != null)
                    slot.WebView.CoreWebView2.Navigate("about:blank");
                if (slot.WebView != null) slot.WebView.Visibility = Visibility.Collapsed;
            }
            catch { }

            slot.RtspUrl = "";
            slot.WebUrl = "";
            slot.Label = "";
            slot.IsStreaming = false;
            slot.IsRecording = false;
            slot.IsWebSlot = false;
            slot.FreezeCount = 0;
            slot.DetectEnabled = false;
            slot.PtzEnabled = false;
            slot.AiZoom = 1.0f;
            slot.AiCenterX = OUT_W / 2f;
            slot.AiCenterY = OUT_H / 2f;

            ClosePtzWindow(slot);

            // Slot is empty again: "Camera Not Selected" replaces any "No Signal" overlay.
            slot.IsNoSignal = false;
            if (slot.NoSignalLabel != null) slot.NoSignalLabel.Visibility = Visibility.Collapsed;
            SetStreamIconsEnabled(slot, true);

            if (slot.TaskbarLabel != null) slot.TaskbarLabel.Text = _cachedNoStreamingText;
            if (slot.VlcView != null) slot.VlcView.Visibility = Visibility.Collapsed;
            if (slot.AiImage != null) slot.AiImage.Visibility = Visibility.Collapsed;
            if (slot.TitleLabel != null) slot.TitleLabel.Visibility = Visibility.Visible;
            if (slot.BtnRecord != null) slot.BtnRecord.Visibility = Visibility.Visible;
            if (slot.BtnStopRecord != null) slot.BtnStopRecord.Visibility = Visibility.Collapsed;
            if (slot.BtnPtz != null) slot.BtnPtz.Visibility = Visibility.Collapsed;

            // Reset zoom transforms — clear both Layout and Render transforms
            if (slot.AiImage != null)
            {
                slot.AiImage.LayoutTransform = System.Windows.Media.Transform.Identity;
                slot.AiImage.RenderTransform = System.Windows.Media.Transform.Identity;
            }

            // Reset AI button visuals back to OFF state
            SetAiBtnActive(slot.BtnObjectDetect, false, _detectOnBg, "Object Detection On", "Object Detection Off");

            //SetStatus($"Slot {idx + 1} closed.");
        }

        // Async version of CloseStream used by UI button handlers so the UI thread
        // is never blocked by VLC's Player.Stop().
        private async Task CloseStreamAsync(int idx)
        {
            if (idx < 0 || idx >= _slots.Count) return;
            var slot = _slots[idx];

            // Stop recording first
            if (slot.IsWebSlot)
                StopWebStream(idx);
            else if (slot.IsRecording)
                await StopCameraRecordingProcess(idx);

            // Signal AI callbacks to bail out early so no new frames are processed.
            slot.AiIsDisposing = true;

            // Disconnect VLC callbacks NOW so VLC stops delivering new frames.
            // ⚠ Do NOT free the pinned GCHandle buffer yet. VLC's internal decode thread
            //   may still be executing inside AiLockCb at this moment. Freeing the handle
            //   before player.Stop() returns causes a native access-violation crash because
            //   VLC writes into the now-freed memory. player.Stop() guarantees all VLC
            //   threads have exited every callback before it returns.
            try { if (slot.AiLockCb != null) slot.Player?.SetVideoCallbacks(null, null, null); } catch { }

            // ── CRITICAL ORDER ────────────────────────────────────────────────
            // 1. Hide VlcView FIRST
            if (slot.VlcView != null) slot.VlcView.Visibility = Visibility.Collapsed;

            // 2. Detach MediaPlayer from VideoView and zero the HWND
            var player = slot.Player;
            slot.Player = null;
            try { if (slot.VlcView != null) slot.VlcView.MediaPlayer = null; } catch { }
            try { if (player != null) player.Hwnd = IntPtr.Zero; } catch { }

            // 3. Stop/Dispose on background thread.
            //    player.Stop() BLOCKS until VLC has fully exited every callback.
            //    Only after it returns is it safe to release the pinned frame buffer.
            if (player != null)
            {
                await Task.Run(() =>
                {
                    try { player.Stop(); } catch { }
                    try { player.Dispose(); } catch { }
                });
            }

            // 4. Release AI resources (GCHandle free + bitmap clear) — safe now because
            //    player.Stop() has guaranteed no VLC thread is inside AiLockCb any more.
            ReleaseSlotAiResources(slot);

            // Clear WebView
            try
            {
                if (slot.WebView?.CoreWebView2 != null)
                    slot.WebView.CoreWebView2.Navigate("about:blank");
                if (slot.WebView != null) slot.WebView.Visibility = Visibility.Collapsed;
            }
            catch { }

            slot.RtspUrl = "";
            slot.WebUrl = "";
            slot.Label = "";
            slot.IsStreaming = false;
            slot.IsRecording = false;
            slot.IsWebSlot = false;
            slot.FreezeCount = 0;
            slot.DetectEnabled = false;
            slot.IsMuted = false;
            slot.PtzEnabled = false;
            slot.AiZoom = 1.0f;
            slot.AiCenterX = OUT_W / 2f;
            slot.AiCenterY = OUT_H / 2f;

            ClosePtzWindow(slot);

            // Slot is empty again: "Camera Not Selected" replaces any "No Signal" overlay.
            slot.IsNoSignal = false;
            if (slot.NoSignalLabel != null) slot.NoSignalLabel.Visibility = Visibility.Collapsed;
            SetStreamIconsEnabled(slot, true);

            if (slot.TaskbarLabel != null) slot.TaskbarLabel.Text = _cachedNoStreamingText;
            if (slot.VlcView != null) slot.VlcView.Visibility = Visibility.Collapsed;
            if (slot.AiImage != null) slot.AiImage.Visibility = Visibility.Collapsed;
            if (slot.TitleLabel != null) slot.TitleLabel.Visibility = Visibility.Visible;
            if (slot.BtnRecord != null) slot.BtnRecord.Visibility = Visibility.Visible;
            if (slot.BtnStopRecord != null) slot.BtnStopRecord.Visibility = Visibility.Collapsed;
            if (slot.BtnMute != null) { slot.BtnMute.Content = "🔊"; slot.BtnMute.Visibility = Visibility.Collapsed; }
            if (slot.BtnPtz != null) slot.BtnPtz.Visibility = Visibility.Collapsed;

            // Reset zoom transforms — clear both Layout and Render transforms
            if (slot.AiImage != null)
            {
                slot.AiImage.LayoutTransform = System.Windows.Media.Transform.Identity;
                slot.AiImage.RenderTransform = System.Windows.Media.Transform.Identity;
            }

            SetAiBtnActive(slot.BtnObjectDetect, false, _detectOnBg, "Object Detection On", "Object Detection Off");

            //SetStatus($"Slot {idx + 1} closed.");
        }

        private async Task CleanupAllSlotsAsync()
        {
            // 1. Signal all slots to bail out of callbacks immediately (before any Stop)
            foreach (var s in _slots)
                s.AiIsDisposing = true;

            // 2. Stop all players IN PARALLEL — off the UI thread so clicks remain responsive.
            //    After Stop() VLC guarantees no more callbacks fire, so GCHandle is safe to free.
            var stopTasks = _slots
                .Where(s => s.Player != null)
                .Select(s => Task.Run(() =>
                {
                    try { s.Player?.Stop(); } catch { }
                    try { s.Player?.Dispose(); s.Player = null; } catch { }
                }))
                .ToArray();

            if (stopTasks.Length > 0)
            {
                try { await Task.WhenAll(stopTasks).ConfigureAwait(true); } catch { }
            }

            // 3. UI-thread cleanup (VlcView, AI resources, WebView, PTZ panels)
            foreach (var s in _slots)
            {
                try { if (s.VlcView != null) s.VlcView.MediaPlayer = null; } catch { }
                ReleaseSlotAiResources(s); // always release — both AI and non-AI modes use raw frame buffers
                try
                {
                    if (s.WebView?.CoreWebView2 != null)
                        s.WebView.CoreWebView2.Navigate("about:blank");
                }
                catch { }
                ClosePtzWindow(s);   // slot objects are discarded below — orphaned panels must close
            }

            _slots.Clear();
            _webHookedSlots.Clear();
        }

        private int FindFreeSlot()
        {
            for (int i = 0; i < _slots.Count; i++)
                if (!_slots[i].IsStreaming) return i;
            return -1;
        }

        // ── WebView2 / FITT360 streaming ──────────────────────────────────────

        private async Task SwitchSlotToWebAsync(int idx, string url, string label, int deviceItemID, int deviceTypeID)
        {
            if (idx < 0 || idx >= _slots.Count) return;
            var slot = _slots[idx];

            // Stop any VLC stream on this slot — move Stop/Dispose to background thread
            var prevVlcPlayer = slot.Player;
            slot.Player = null;
            try { if (slot.VlcView != null) slot.VlcView.MediaPlayer = null; } catch { }
            if (slot.VlcView != null) slot.VlcView.Visibility = Visibility.Collapsed;
            if (prevVlcPlayer != null)
            {
                await Task.Run(() =>
                {
                    try { prevVlcPlayer.Stop(); } catch { }
                    try { prevVlcPlayer.Dispose(); } catch { }
                });
            }

            slot.IsWebSlot = true;
            slot.WebUrl = url;
            slot.Label = label;
            slot.DeviceItemID = deviceItemID;
            slot.DeviceTypeID = deviceTypeID;
            slot.IsStreaming = true;
            slot.IsRecording = false;

            // PTZ applies only to ONVIF/RTSP devices — hide it for web (FITT360/WebRTC) slots.
            slot.PtzEnabled = false;
            ClosePtzWindow(slot);
            if (slot.BtnPtz != null) slot.BtnPtz.Visibility = Visibility.Collapsed;

            // Fresh (re)start of a web stream — clear any leftover "No Signal" overlay.
            slot.IsNoSignal = false;
            if (slot.NoSignalLabel != null) slot.NoSignalLabel.Visibility = Visibility.Collapsed;
            SetStreamIconsEnabled(slot, true);

            if (slot.TaskbarLabel != null) slot.TaskbarLabel.Text = $"{label} | {_cachedStreamingText} |";
            if (slot.TitleLabel != null) slot.TitleLabel.Visibility = Visibility.Collapsed;

            // Lazily create WebView2 the first time a WebRTC device is assigned to this slot.
            // This avoids pre-creating 9 heavyweight WebView2 instances when the grid is built.
            if (slot.WebView == null && slot.FeedGrid != null)
            {
                var newWv = new WebView2 { Visibility = Visibility.Collapsed };
                slot.WebView = newWv;
                // Insert directly beneath the "No Signal" label so the overlay stays topmost.
                int noSignalIdx = slot.NoSignalLabel != null
                                ? slot.FeedGrid.Children.IndexOf(slot.NoSignalLabel)
                                : -1;
                if (noSignalIdx >= 0) slot.FeedGrid.Children.Insert(noSignalIdx, newWv);
                else slot.FeedGrid.Children.Add(newWv);  // z above videoView and AI image
            }

            var wv = slot.WebView;
            if (wv == null) return;
            wv.Visibility = Visibility.Visible;

            // Ensure WebView2 ready
            await EnsureWebViewReadyAsync(slot);

            // Hook events once
            HookWebViewRecordingForSlot(idx, wv);
            InjectFrameClickDetector(idx, wv);

            // Check if already recording (don't reset)
            bool alreadyRecording;
            lock (_webRecLock)
                alreadyRecording = _webIsRecording.TryGetValue(idx, out bool wr) && wr;

            if (alreadyRecording)
            {
                SetRecordButtonsUi(idx, true);
                return;
            }

            StopWebRecordingInternal(idx);
            lock (_webRecLock) _webIsRecording[idx] = false;

            // Arm auto-record
            bool isLiveRecord = false;
            try { isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }
            lock (_webRecLock) _webAutoArmed[idx] = isLiveRecord;

            // Navigate with cache-buster
            try
            {
                string webUrl = url;
                if (!string.IsNullOrWhiteSpace(webUrl))
                {
                    string sep = webUrl.Contains("?") ? "&" : "?";
                    webUrl += sep + "t=" + DateTime.UtcNow.Ticks;
                }
                if (wv.CoreWebView2 != null)
                    wv.CoreWebView2.Navigate("about:blank");

                wv.Source = new Uri(webUrl);
            }
            catch { }

            SetRecordButtonsUi(idx, false);
        }

        private static async Task EnsureWebViewReadyAsync(VideoSlot slot)
        {
            var wv = slot.WebView;
            if (wv == null || slot.WebReady) return;
            try { await wv.EnsureCoreWebView2Async(); slot.WebReady = true; }
            catch { }
        }

        private void HookWebViewRecordingForSlot(int slotIdx, WebView2 wv)
        {
            if (_webHookedSlots.Contains(slotIdx)) return;
            if (wv.CoreWebView2 == null) return;
            _webHookedSlots.Add(slotIdx);

            wv.CoreWebView2.WebMessageReceived += (s, e) =>
            {
                if (_isChangingGrid) return;
                try
                {
                    using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                    var root = doc.RootElement;
                    string type = root.GetProperty("type").GetString() ?? "";

                    if (type == "stream_playing")
                    {
                        bool live = false;
                        try { live = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }
                        if (live)
                        {
                            if (!_webAutoArmed.ContainsKey(slotIdx)) _webAutoArmed[slotIdx] = true;
                            if (_webAutoArmed.TryGetValue(slotIdx, out bool armed) && armed)
                            { _webAutoArmed[slotIdx] = false; wv.CoreWebView2.PostWebMessageAsJson("{\"type\":\"START_RECORD\"}"); }
                        }
                        return;
                    }

                    if (type == "rec_start")
                    {
                        string camName = GetOnlyDeviceName(slotIdx < _slots.Count ? _slots[slotIdx].Label : null, slotIdx);
                        string camFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Videos",
                            "Live_Recordings", DateTime.Now.ToString("yyyyMMdd"), camName);
                        Directory.CreateDirectory(camFolder);
                        string fp = Path.Combine(camFolder, $"R_{DateTime.Now:yyyyMMdd_HHmmss}_{camName}.webm");
                        lock (_webRecLock)
                        {
                            if (_webRecFs.TryGetValue(slotIdx, out var old)) { try { old.Dispose(); } catch { } _webRecFs.Remove(slotIdx); }
                            _webRecFs[slotIdx] = new FileStream(fp, FileMode.Create, FileAccess.Write, FileShare.Read);
                            _webRecPath[slotIdx] = fp;
                            _webIsRecording[slotIdx] = true;
                            if (slotIdx < _slots.Count) _slots[slotIdx].IsRecording = true;
                        }
                        SetRecordButtonsUi(slotIdx, true);
                        return;
                    }

                    if (type == "rec_chunk")
                    {
                        if (_isChangingGrid) return;
                        var arr = root.GetProperty("data");
                        var bytes = new byte[arr.GetArrayLength()]; int bi = 0;
                        foreach (var b in arr.EnumerateArray()) bytes[bi++] = (byte)b.GetInt32();
                        lock (_webRecLock)
                        { if (!_isChangingGrid && _webRecFs.TryGetValue(slotIdx, out var fs)) fs.Write(bytes, 0, bytes.Length); }
                        return;
                    }

                    if (type == "rec_stop" || type == "stream_ended")
                    {
                        StopWebRecordingInternal(slotIdx);
                        lock (_webRecLock)
                        {
                            _webIsRecording[slotIdx] = false;
                            if (slotIdx < _slots.Count) _slots[slotIdx].IsRecording = false;
                            bool live2 = false;
                            try { live2 = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }
                            _webAutoArmed[slotIdx] = live2;
                        }
                        SetRecordButtonsUi(slotIdx, false);
                        return;
                    }

                    if (type == "frame_click")
                    {
                        int subStream = 0;
                        try { subStream = root.GetProperty("subStream").GetInt32(); } catch { }

                        string tileUrl = (slotIdx < _slots.Count) ? _slots[slotIdx].WebUrl : null;
                        string deviceLabel = (slotIdx < _slots.Count) ? _slots[slotIdx].Label : $"Camera {slotIdx + 1}";

                        if (!string.IsNullOrWhiteSpace(tileUrl))
                        {
                            Dispatcher.Invoke(() =>
                            {
                                try { OpenWebSubStreamPopup(tileUrl, subStream, deviceLabel); } catch { }
                            });
                        }
                        return;
                    }
                }
                catch { }
            };
        }

        private void OpenWebSubStreamPopup(string tileUrl, int subStream, string deviceLabel)
        {
            // Build sub-stream URL: append subStream index as query param so the viewer page
            // can select the correct channel (matches WinForms SubStreamPopup behaviour).
            string sep = tileUrl.Contains("?") ? "&" : "?";
            string subUrl = tileUrl + sep + "subStream=" + subStream;

            var popupWv = new WebView2 { Width = 960, Height = 540 };
            var win = new Window
            {
                Title = $"{deviceLabel}  –  Channel {subStream + 1}",
                Width = 980,
                Height = 580,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                Content = popupWv
            };

            win.Loaded += async (_, _) =>
            {
                try
                {
                    await popupWv.EnsureCoreWebView2Async();
                    popupWv.Source = new Uri(subUrl);
                }
                catch { }
            };
            win.Closed += (_, _) => { try { popupWv.Dispose(); } catch { } };
            win.Show();
        }

        private async void InjectFrameClickDetector(int slotIdx, WebView2 wv)
        {
            if (wv?.CoreWebView2 == null) return;
            try
            {
                const string script = "(function(){function a(){document.body.addEventListener('click',function(e){var t=e.target.tagName;if(t==='BUTTON'||t==='INPUT'||t==='SELECT')return;var r=document.documentElement.getBoundingClientRect();var mx=r.left+r.width/2,my=r.top+r.height/2;var q=(e.clientX<mx&&e.clientY<my)?0:(e.clientX>=mx&&e.clientY<my)?1:(e.clientX<mx)?2:3;window.chrome.webview.postMessage(JSON.stringify({type:'frame_click',subStream:q}));},false);}if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',a);else a();})();";
                await wv.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(script);
            }
            catch { }
        }

        private void StopWebRecording(int slotIdx)
        {
            try { if (slotIdx < _slots.Count) _slots[slotIdx].WebView?.CoreWebView2?.PostWebMessageAsJson("{\"type\":\"STOP_RECORD\"}"); } catch { }
            StopWebRecordingInternal(slotIdx);
            lock (_webRecLock) { _webIsRecording[slotIdx] = false; if (slotIdx < _slots.Count) _slots[slotIdx].IsRecording = false; }
            SetRecordButtonsUi(slotIdx, false);
        }

        private void StopWebStream(int slotIdx)
        {
            try
            {
                if (slotIdx < _slots.Count)
                {
                    var wv2 = _slots[slotIdx].WebView;
                    if (wv2?.CoreWebView2 != null)
                    {
                        try { wv2.CoreWebView2.PostWebMessageAsJson("{\"type\":\"STOP_STREAM\"}"); } catch { }
                        try { wv2.CoreWebView2.Navigate("about:blank"); } catch { }
                    }
                    if (wv2 != null) wv2.Visibility = Visibility.Collapsed;
                }
            }
            catch { }
            bool liveR = false;
            try { liveR = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }
            lock (_webRecLock) { _webIsRecording[slotIdx] = false; _webAutoArmed[slotIdx] = liveR; _webRecStartedAt.Remove(slotIdx); }
            if (slotIdx < _slots.Count) _slots[slotIdx].IsRecording = false;
            SetRecordButtonsUi(slotIdx, false);
        }

        private void StopWebRecordingInternal(int slotIdx)
        {
            lock (_webRecLock)
            {
                if (_webRecFs.TryGetValue(slotIdx, out var fs))
                { try { fs.Flush(); } catch { } try { fs.Dispose(); } catch { } _webRecFs.Remove(slotIdx); }
                _webRecPath.Remove(slotIdx);
                _webIsRecording[slotIdx] = false;
            }
        }

        // Highlight brush for the Stop Record button while a slot is actively recording —
        // gives a clear visual indicator (red glow) that recording is in progress.
        private static readonly SolidColorBrush _recordActiveBg = new SolidColorBrush(Color.FromArgb(220, 220, 30, 30));
        private static readonly SolidColorBrush _recordIdleBg = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));

        private void SetRecordButtonsUi(int slotIdx, bool isRec)
        {
            Dispatcher.InvokeAsync(() =>
            {
                if (slotIdx < 0 || slotIdx >= _slots.Count) return;
                var sl = _slots[slotIdx];
                if (sl.BtnRecord != null) sl.BtnRecord.Visibility = isRec ? Visibility.Collapsed : Visibility.Visible;
                if (sl.BtnStopRecord != null)
                {
                    sl.BtnStopRecord.Visibility = isRec ? Visibility.Visible : Visibility.Collapsed;
                    sl.BtnStopRecord.Background = isRec ? _recordActiveBg : _recordIdleBg;
                    sl.BtnStopRecord.BorderBrush = isRec ? _recordActiveBg : Brushes.Transparent;
                    sl.BtnStopRecord.BorderThickness = isRec ? new Thickness(1) : new Thickness(0);
                }
                sl.IsRecording = isRec;
            });
        }

        // ── FFmpeg Recording ──────────────────────────────────────────────────

        private void StartCameraRecording(int idx)
        {
            string alertCaption = string.Empty;
            if (idx < 0 || idx >= _slots.Count) return;
            var slot = _slots[idx];
            if (slot.IsRecording) return;

            if (!slot.IsStreaming || string.IsNullOrEmpty(slot.RtspUrl))
            {
                string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "RTSPURLMissing",
                    UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string camName = GetOnlyDeviceName(slot.Label, idx);
            string camFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Videos",
                "Live_Recordings", DateTime.Now.ToString("yyyyMMdd"), camName);
            try { Directory.CreateDirectory(camFolder); } catch { return; }
            _cameraOutputFolders[idx] = camFolder;

            // Segment duration from app settings (default 60 s), matching WinForms LiveRecordTime
            string segSec = ConfigurationManager.AppSettings["LiveRecordTime"] ?? "60";

            // FFmpeg path: base directory first, fall back to PATH
            string ffmpegExe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");
            if (!File.Exists(ffmpegExe)) ffmpegExe = "ffmpeg";

            // Output pattern — strftime-based so each segment gets a timestamp in its name
            string ext = slot.DeviceTypeID == 12 ? "avi" : "mp4";
            string outPat = Path.Combine(camFolder, $"Temp_L_%Y%m%d_%H%M%S_{camName}.{ext}");

            // Honour the device's configured RTSP transport (TCP unless set to UDP)
            string rtspTransportArgs = slot.RtspTransport.Equals("UDP", StringComparison.OrdinalIgnoreCase)
                ? "-rtsp_transport udp "
                : "-rtsp_transport tcp -rtsp_flags prefer_tcp ";

            string ffmpegArgs;
            if (slot.DeviceTypeID == 12)  // NEXX360 — mpeg4 + AVI segments
            {
                ffmpegArgs =
                    rtspTransportArgs +
                    $"-fflags +genpts -use_wallclock_as_timestamps 0 -avoid_negative_ts make_zero " +
                    $"-i \"{slot.RtspUrl}\" " +
                    // Re-encode audio to PCM instead of "copy" — many IP cameras send
                    // G.711 (PCMA/PCMU) over RTSP which AVI can carry, but a raw
                    // "copy" can end up tagged in a way LibVLC won't decode on
                    // playback, leaving Live Recording videos silent.
                    $"-vcodec mpeg4 -b:v 2M -r 25 -acodec pcm_s16le -ar 44100 " +
                    $"-f segment -segment_time {segSec} -reset_timestamps 1 -strftime 1 " +
                    $"\"{outPat}\"";
            }
            else  // All others — libx264 + MP4 segments
            {
                ffmpegArgs =
                    rtspTransportArgs +
                    $"-fflags +genpts -use_wallclock_as_timestamps 1 -avoid_negative_ts make_zero " +
                    $"-i \"{slot.RtspUrl}\" " +
                    $"-vcodec libx264 -pix_fmt yuv420p -preset ultrafast -tune zerolatency " +
                    // Re-encode audio to AAC instead of "copy" — RTSP cameras commonly send
                    // G.711 (PCMA/PCMU) audio, which MP4 cannot reliably carry when copied
                    // as-is, causing Live Recording videos to play back with no audio.
                    $"-b:v 2M -r 25 -acodec aac -b:a 128k -ar 44100 -movflags +faststart " +
                    $"-f segment -segment_time {segSec} -reset_timestamps 1 -strftime 1 " +
                    $"\"{outPat}\"";
            }

            try
            {
                var proc = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = ffmpegExe,
                        Arguments = ffmpegArgs,
                        UseShellExecute = false,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true,
                        RedirectStandardInput = true,
                        CreateNoWindow = true
                    }
                };

                proc.ErrorDataReceived += (s, ev) =>
                {
                    if (!string.IsNullOrEmpty(ev.Data))
                        try
                        {
                            string logPath = Path.Combine(camFolder, "ffmpeg_output.log");
                            lock (_ffmpegLogLock)
                                File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss}] {ev.Data}\n");
                        }
                        catch { }
                };

                if (!proc.Start())
                {
                    string failMsg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "FailedStartRecord",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(failMsg + camName, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                proc.BeginErrorReadLine();
                lock (_ffmpegLock) _ffmpegProcesses[idx] = proc;

                slot.IsRecording = true;
                SetRecordButtonsUi(idx, true);
                MonitorTempRecordings(idx, camFolder);

                _ = Task.Run(() =>
                {
                    try { proc.WaitForExit(); }
                    catch { }
                    finally
                    {
                        lock (_ffmpegLock) _ffmpegProcesses.Remove(idx);
                        try { proc.Dispose(); } catch { }
                        Dispatcher.InvokeAsync(() =>
                        {
                            if (idx < _slots.Count) _slots[idx].IsRecording = false;
                            SetRecordButtonsUi(idx, false);
                        });
                    }
                });
            }
            catch (Exception ex)
            {
                _biz.LogError("StartCameraRecording: " + ex.Message);
                string errMsg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ErrorStarting",
                    UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(errMsg + " " + ex.Message, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task<bool> StopCameraRecordingProcess(int idx)
        {
            string alertCaption = string.Empty;
            Process? ffmpeg;
            lock (_ffmpegLock) _ffmpegProcesses.TryGetValue(idx, out ffmpeg);
            if (ffmpeg == null)
            {
                // Only show alert when user explicitly requests stop (slot is marked recording)
                if (idx < _slots.Count && _slots[idx].IsRecording)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveRecording",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg + $" {idx + 1}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                }
                return false;
            }
            if (idx < _slots.Count) _slots[idx].IsRecording = false;
            try
            {
                if (!ffmpeg.HasExited)
                {
                    try
                    {
                        if (ffmpeg.StartInfo.RedirectStandardInput && ffmpeg.StandardInput != null)
                        { ffmpeg.StandardInput.WriteLine("q"); ffmpeg.StandardInput.Flush(); }
                        bool exited = await Task.Run(() => ffmpeg.WaitForExit(5000));
                        if (!exited && !ffmpeg.HasExited) { ffmpeg.Kill(); await Task.Run(() => ffmpeg.WaitForExit(2000)); }
                        await Task.Delay(500);  // reduced from 1000ms — just enough for FFmpeg to flush
                    }
                    catch { try { ffmpeg.Kill(); } catch { } }
                }
            }
            finally
            {
                lock (_ffmpegLock) _ffmpegProcesses.Remove(idx);
                try { ffmpeg.Dispose(); } catch { }
                lock (_tempWatchers)
                {
                    if (_tempWatchers.TryGetValue(idx, out var tw)) { try { tw.Dispose(); } catch { } _tempWatchers.Remove(idx); }
                }
            }
            SetRecordButtonsUi(idx, false);
            return true;
        }

        /// <summary>
        /// Safety net called when leaving the Live View screen — force-kills every
        /// running ffmpeg.exe process so no orphaned background recorders survive
        /// after graceful shutdown (StopAllRecordings/StopCameraRecordingProcess)
        /// has already run.
        /// </summary>
        private void KillAllFFmpeg()
        {
            try
            {
                var processes = Process.GetProcessesByName("ffmpeg");
                foreach (var process in processes)
                {
                    try
                    {
                        if (!process.HasExited)
                            process.Kill();  // force kill
                    }
                    catch (Exception ex)
                    {
                        _biz.LogError($"KillAllFFmpeg: error killing ffmpeg PID {process.Id}: {ex.Message}");
                    }
                    finally
                    {
                        try { process.Dispose(); } catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("KillAllFFmpeg: " + ex.Message);
            }
        }

        private void MonitorTempRecordings(int idx, string camFolder)
        {
            // Dispose any previous watcher for this camera slot
            lock (_tempWatchers)
            {
                if (_tempWatchers.TryGetValue(idx, out var old)) { try { old.Dispose(); } catch { } }
            }

            var w = new FileSystemWatcher(camFolder, "Temp_L_*.*")
            {
                IncludeSubdirectories = false,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };

            // Store the watcher so it is not garbage-collected while recording is active
            lock (_tempWatchers) { _tempWatchers[idx] = w; }

            async Task TryFinalizeAsync(string fullPath)
            {
                try
                {
                    await Task.Delay(2000);
                    var fi = new FileInfo(fullPath);
                    if (!fi.Exists) return;

                    // Wait until file size stops growing (FFmpeg finished writing this segment)
                    long prev = -1;
                    while (true)
                    {
                        fi.Refresh();
                        long c = fi.Length;
                        if (c == prev) break;
                        prev = c;
                        await Task.Delay(1000);
                    }

                    // Wait until FFmpeg releases the file handle
                    for (int i = 0; i < 30; i++) { if (!IsFileLocked(fi)) break; await Task.Delay(500); }
                    if (IsFileLocked(fi)) return;

                    // FFmpeg's segment muxer strftime cannot emit sub-second tokens
                    // (%f is left literally in the name), so milliseconds are injected
                    // here at rename time from the segment file's creation timestamp:
                    // Temp_L_yyyyMMdd_HHmmss_Cam.ext  →  L_yyyyMMdd_HHmmssfff_Cam.ext.
                    // The 9-digit time field matches the "yyyyMMdd HHmmssfff" format the
                    // playback/upload parsers (ClsCommon / BackgroundServices) expect.
                    string final = BuildFinalSegmentPath(fullPath, fi);
                    if (fi.Length > 200 * 1024)
                    {
                        if (File.Exists(final)) File.Delete(final);
                        File.Move(fullPath, final);
                    }
                    else
                    {
                        File.Delete(fullPath);
                    }
                }
                catch { }
            }

            // Changed: fires while FFmpeg flushes the last bytes of a segment
            w.Changed += async (s, ev) => await TryFinalizeAsync(ev.FullPath);

            // Created: a new segment starting means the previous segment file is complete —
            // scan for any remaining Temp_L_ files that were not yet renamed
            w.Created += async (s, ev) =>
            {
                await Task.Delay(500);
                try
                {
                    foreach (var f in Directory.GetFiles(camFolder, "Temp_L_*.*"))
                    {
                        if (f == ev.FullPath) continue; // skip the brand-new file
                        _ = TryFinalizeAsync(f);
                    }
                }
                catch { }
            };
        }

        /// <summary>
        /// Builds the final Live-Recording segment path from a Temp_L_ file, appending
        /// milliseconds to the time field. FFmpeg's -strftime naming is limited to whole
        /// seconds, so the ms component is taken from the file's creation time (set by
        /// FFmpeg at the instant the segment is opened, i.e. the same moment the strftime
        /// name is stamped). Temp_L_20260710_134501_Cam.mp4 → L_20260710_134501123_Cam.mp4.
        /// If the name is not in the expected shape (or already carries ms), it falls back
        /// to the plain Temp_L_ → L_ rename.
        /// </summary>
        private static string BuildFinalSegmentPath(string tempPath, FileInfo fi)
        {
            try
            {
                string dir = Path.GetDirectoryName(tempPath) ?? string.Empty;
                string name = Path.GetFileName(tempPath);

                const string tempPrefix = "Temp_L_";
                if (name.StartsWith(tempPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    // parts: [0]=yyyyMMdd  [1]=HHmmss  [2..]=camera name (may contain '_') + ext
                    string[] parts = name.Substring(tempPrefix.Length).Split('_');
                    if (parts.Length >= 3 && parts[0].Length == 8 && parts[1].Length == 6)
                    {
                        parts[1] += fi.CreationTime.Millisecond.ToString("D3");
                        return Path.Combine(dir, "L_" + string.Join("_", parts));
                    }
                }
            }
            catch { }
            return tempPath.Replace("Temp_L_", "L_");
        }

        private static bool IsFileLocked(FileInfo file)
        { try { using var s = file.Open(FileMode.Open, FileAccess.ReadWrite, FileShare.None); return false; } catch { return true; } }

        /// <summary>
        /// Returns true while at least one slot is actively recording (FFmpeg RTSP capture
        /// or WebView2/FITT360 recording). Used by the host window to warn the user before
        /// navigating away from the Live Stream screen.
        /// </summary>
        public bool HasActiveRecording()
        {
            try
            {
                return _slots.Any(s => s.IsRecording) || _ffmpegProcesses.Count > 0 || _webIsRecording.Any(k => k.Value);
            }
            catch { return false; }
        }

        /// <summary>
        /// Public entry point for the host window to call before swapping this view out for
        /// another module. Shows the same "recording in progress" confirmation already used
        /// internally (StopAllRecordingsAsync) and stops active recordings if the user confirms.
        /// Returns false if the user cancelled — the caller should abort navigation in that case.
        /// </summary>
        public async Task<bool> ConfirmCanNavigateAwayAsync()
        {
            try { return await StopAllRecordingsAsync(); }
            catch { return true; }
        }

        private async Task<bool> StopAllRecordingsAsync()
        {
            string alertCaption = string.Empty;
            List<int> vk, wk;
            lock (_ffmpegLock) vk = _ffmpegProcesses.Keys.ToList();
            lock (_webRecLock) wk = _webIsRecording.Where(k => k.Value).Select(k => k.Key).ToList();
            if (vk.Count + wk.Count == 0) return true;

            string str1 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr1", UserSession.UserCaptions, ref alertCaption);
            string str2 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr2", UserSession.UserCaptions, ref alertCaption);
            string str3 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr3", UserSession.UserCaptions, ref alertCaption);
            str1 = str1.Replace("{activeIndexes.Count}", (vk.Count + wk.Count).ToString());

            var r = ModernAlert.Show(str1 + "\n\n" + str2, str3, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return false;
            foreach (int i in vk) await StopCameraRecordingProcess(i);
            foreach (int i in wk) StopWebRecording(i);
            return true;
        }

        private async Task StopAllRecordingsAsyncInCloseForm()
        {
            List<int> vk, wk;
            lock (_ffmpegLock) vk = _ffmpegProcesses.Keys.ToList();
            lock (_webRecLock) wk = _webIsRecording.Where(k => k.Value).Select(k => k.Key).ToList();
            foreach (int i in vk) await StopCameraRecordingProcess(i);
            foreach (int i in wk) StopWebRecordingInternal(i);
        }

        // ── Watchdog ─────────────────────────────────────────────────────────

        private void StartWatchdog()
        {
            _watchdog = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _watchdog.Tick += Watchdog_Tick;
            _watchdog.Start();
        }

        private void StopWatchdog() { _watchdog?.Stop(); _watchdog = null; }

        // No new decoded frame rendered for this long => treat the stream as stuck.
        // Measured against LastUiRenderTicks (set in AiDisplayCb on every real frame),
        // not Player.Time — libvlc's internal clock can keep advancing off system time
        // even when the RTSP socket has died silently (no error, no state change, no
        // new frames), which made the old Time-based check unreliable for this exact
        // failure mode.
        private const long FrameStallMs = 8000;

        // "No Signal" is shown well before the reconnect kicks in, so the tile never sits
        // on a frozen picture while the watchdog is still waiting out FrameStallMs.
        //   NoSignalStallMs  — a stream that WAS delivering frames and went quiet.
        //   NoSignalStartMs  — a stream that has not produced its first frame yet; a bit
        //                      longer, because RTSP connect + network caching legitimately
        //                      takes a few seconds before the first picture appears.
        private const long NoSignalStallMs = 3000;
        private const long NoSignalStartMs = 5000;

        private void Watchdog_Tick(object? sender, EventArgs e)
        {
            long nowTicks = Environment.TickCount64;

            foreach (var slot in _slots.ToList())
            {
                try
                {
                    if (!slot.IsStreaming || slot.IsWebSlot || slot.Player == null) continue;

                    var state = slot.Player.State;

                    // ── 1. Signal state (UI only) ────────────────────────────────
                    // "No frame yet" is measured from the stream start, otherwise from
                    // the last frame that actually reached the screen.
                    bool noFrameYet = slot.LastUiRenderTicks == 0 ||
                                      slot.LastUiRenderTicks < slot.StreamStartTicks;
                    long lastFrameTick = noFrameYet ? slot.StreamStartTicks : slot.LastUiRenderTicks;
                    long sinceLastFrame = nowTicks - lastFrameTick;
                    long noSignalAfter = noFrameYet ? NoSignalStartMs : NoSignalStallMs;

                    if (state == VLCState.Error || state == VLCState.Ended ||
                        sinceLastFrame >= noSignalAfter)
                        SetSlotSignalState(slot, false);

                    // ── 2. Reconnect decision ────────────────────────────────────
                    // Grace period: skip freeze detection for the first 8 s after a stream
                    // starts. Without this, no frame has rendered yet at startup, triggering
                    // a false "frozen" detection and an immediate restart loop.
                    if (nowTicks - slot.StreamStartTicks < 8000) continue;

                    string? stuckReason = null;

                    if (state == VLCState.Error || state == VLCState.Ended)
                    {
                        slot.FreezeCount++;
                        if (slot.FreezeCount >= 2) stuckReason = $"VLC state = {state}";
                    }
                    else
                    {
                        // Primary signal: wall-clock time since a frame was actually decoded
                        // and rendered. Direct and immune to libvlc clock quirks.
                        if (sinceLastFrame >= FrameStallMs)
                            stuckReason = $"no frame rendered for {sinceLastFrame}ms";

                        slot.FreezeCount = 0;             // state-based counter unused on this path
                        slot.LastTimestamp = slot.Player.Time; // kept for diagnostics only
                    }

                    if (stuckReason != null && !string.IsNullOrEmpty(slot.RtspUrl))
                    {
                        slot.FreezeCount = 0;
                        slot.StreamStartTicks = nowTicks; // reset grace on restart
                        _biz.LogError($"[LiveStream] Slot {slot.Index + 1}: '{slot.Label}' — {stuckReason} — reconnecting.");
                        // StartVlcStream keeps the "No Signal" overlay up until a real
                        // frame arrives, so the reconnect attempt is invisible to the user.
                        _ = StartVlcStream(slot.Index, slot.RtspUrl, slot.Label, slot.DeviceItemID, slot.DeviceTypeID);
                    }
                }
                catch { }
            }
        }

        // ── Stream live-check timer ───────────────────────────────────────────

        private void StartStreamCheckTimer()
        {
            _streamCheckTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            _streamCheckTimer.Tick += async (s, e) => { try { await CheckAllLiveStatusAsync(); } catch { } };
            _streamCheckTimer.Start();
        }

        private void StopStreamCheckTimer() { _streamCheckTimer?.Stop(); _streamCheckTimer = null; }

        // ── Toolbar handlers ──────────────────────────────────────────────────

        private void btnToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            _sidebarVisible = !_sidebarVisible;
            if (colSidebar != null) colSidebar.Width = _sidebarVisible ? new GridLength(210) : new GridLength(0);
            if (btnToggleSidebar != null) btnToggleSidebar.Content = _sidebarVisible ? "☰" : "☰";
            //SetStatus(_sidebarVisible ? "Devices panel shown." : "Devices panel hidden.");
        }

        private void SetActiveGridButton(int rows, int cols)
        {
            var active = (Style)FindResource("GridToggleBtnActive");
            var inactive = (Style)FindResource("GridToggleBtn");
            if (btn1x1 != null) btn1x1.Style = (rows == 1 && cols == 1) ? active : inactive;
            if (btn2x2 != null) btn2x2.Style = (rows == 2 && cols == 2) ? active : inactive;
            if (btn3x3 != null) btn3x3.Style = (rows == 3 && cols == 3) ? active : inactive;
            //if (lblGridInfo != null) lblGridInfo.Text = $"Grid: {rows}x{cols}";
        }

        private async void btn1x1_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            _isVlcStopping = true;
            var w = Window.GetWindow(this);
            System.ComponentModel.CancelEventHandler g = (s2, ce) => ce.Cancel = true;
            if (w != null) w.Closing += g;
            try { await BuildVideoGridAsync(1, 1); await Task.Delay(1000); SetActiveGridButton(1, 1); }
            catch (Exception ex) { _biz.LogError("btn1x1_Click: " + ex.Message); }
            finally { _isVlcStopping = false; if (w != null) w.Closing -= g; }
        }
        private async void btn2x2_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            _isVlcStopping = true;
            var w = Window.GetWindow(this);
            System.ComponentModel.CancelEventHandler g = (s2, ce) => ce.Cancel = true;
            if (w != null) w.Closing += g;
            try { await BuildVideoGridAsync(2, 2); await Task.Delay(1000); SetActiveGridButton(2, 2); }
            catch (Exception ex) { _biz.LogError("btn2x2_Click: " + ex.Message); }
            finally { _isVlcStopping = false; if (w != null) w.Closing -= g; }
        }
        private async void btn3x3_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            _isVlcStopping = true;
            var w = Window.GetWindow(this);
            System.ComponentModel.CancelEventHandler g = (s2, ce) => ce.Cancel = true;
            if (w != null) w.Closing += g;
            try { await BuildVideoGridAsync(3, 3); await Task.Delay(1000); SetActiveGridButton(3, 3); }
            catch (Exception ex) { _biz.LogError("btn3x3_Click: " + ex.Message); }
            finally { _isVlcStopping = false; if (w != null) w.Closing -= g; }
        }

        private async void btnStartAll_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            string alertCaption = string.Empty;
            try
            {
                // Check at least one slot has a stream configured
                bool anyStream = _slots.Any(s => !string.IsNullOrEmpty(s.RtspUrl) || !string.IsNullOrEmpty(s.WebUrl));
                if (!anyStream)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoCameraFound",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // If recordings are active, confirm before restarting all
                var activeRec = _slots.Where(s => s.IsRecording).Select(s => s.Index).ToList();
                var activeWebRec = _webIsRecording.Where(k => k.Value).Select(k => k.Key).ToList();
                var allActive = activeRec.Union(activeWebRec).Distinct().ToList();

                if (allActive.Count > 0)
                {
                    string str1 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr1", UserSession.UserCaptions, ref alertCaption);
                    string str2 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr2", UserSession.UserCaptions, ref alertCaption);
                    string str3 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr3", UserSession.UserCaptions, ref alertCaption);
                    str1 = str1.Replace("{activeIndexes.Count}", allActive.Count.ToString());

                    var result = ModernAlert.Show(str1 + "\n\n" + str2, str3,
                        MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result != MessageBoxResult.Yes) return;

                    // Stop all active recordings before restarting streams
                    await StopAllRecordingsAsync();
                }

                bool isLive = false;
                try { isLive = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }

                // Resume every configured slot. A slot left paused by Stop All just needs
                // Play() to continue on the same connection; anything never started (or
                // whose connection was lost) gets reconnected from scratch.
                foreach (var slot in _slots)
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(slot.WebUrl))
                        {
                            // Web (FITT360 / WebView2) slot — no native pause, so reconnect.
                            await SwitchSlotToWebAsync(slot.Index, slot.WebUrl, slot.Label, slot.DeviceItemID, slot.DeviceTypeID);
                        }
                        else if (!string.IsNullOrEmpty(slot.RtspUrl))
                        {
                            if (slot.Player != null && slot.Player.State == VLCState.Paused)
                            {
                                // Resume the paused stream in place — no reconnect needed.
                                slot.Player.Play();
                                if (isLive)
                                    StartCameraRecording(slot.Index);
                            }
                            else
                            {
                                // Never started, or the connection was lost — reconnect fresh.
                                await StartVlcStream(slot.Index, slot.RtspUrl, slot.Label, slot.DeviceItemID, slot.DeviceTypeID);
                                if (isLive)
                                    StartCameraRecording(slot.Index);
                            }
                        }
                    }
                    catch (Exception slotEx)
                    {
                        _biz.LogError($"btnStartAll_Click slot {slot.Index}: {slotEx.Message}");
                    }
                }

                //SetStatus("All streams started.");
            }
            catch (Exception ex)
            {
                _biz.LogError("btnStartAll_Click: " + ex.Message);
            }
        }

        private async void btnStopAll_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;  // stop event bubbling into any HwndHost ancestor
            string alertCaption = string.Empty;
            try
            {
                bool anyStream = _slots.Any(s => s.IsStreaming);
                if (!anyStream)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoCameraFound",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Stop & clear all active recordings first.
                bool hasRec = _slots.Any(s => s.IsRecording) || _ffmpegProcesses.Count > 0 || _webIsRecording.Any(k => k.Value);
                if (hasRec) { bool ok = await StopAllRecordingsAsync(); if (!ok) return; }

                // Pause (don't tear down) every active stream so the current frame freezes
                // in place and Start All can resume playback instead of reconnecting.
                foreach (var slot in _slots)
                {
                    try
                    {
                        if (slot.IsWebSlot)
                        {
                            // WebView2/FITT360 has no native pause — stop the feed but keep
                            // WebUrl/config intact so Start All can reconnect it.
                            StopWebStream(slot.Index);
                        }
                        else if (slot.IsStreaming && slot.Player != null)
                        {
                            slot.Player.Stop();
                        }
                    }
                    catch (Exception slotEx)
                    {
                        _biz.LogError($"btnStopAll_Click slot {slot.Index}: {slotEx.Message}");
                    }
                }

                //SetStatus("All streams paused.");
            }
            catch (Exception ex)
            {
                _biz.LogError("btnStopAll_Click: " + ex.Message);
            }
        }

        private async void btnStopAllRecording_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            _isVlcStopping = true;
            string alertCaption = string.Empty;
            var window = Window.GetWindow(this);
            System.ComponentModel.CancelEventHandler preventClose = (s2, ce) => ce.Cancel = true;
            if (window != null) window.Closing += preventClose;
            try
            {
                var activeVlc = _slots.Where(s => s.IsRecording).Select(s => s.Index).ToList();
                var activeWeb = _webIsRecording.Where(k => k.Value).Select(k => k.Key).ToList();
                var allActive = activeVlc.Union(activeWeb).Distinct().ToList();

                if (allActive.Count == 0)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveRecord",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool ok = await StopAllRecordingsAsync();
                //if (ok) SetStatus("All recordings stopped.");
            }
            catch (Exception ex)
            {
                string errMsg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ErrorStopAllRecord",
                    UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(errMsg + " " + ex.Message, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                _biz.LogError("btnStopAllRecording_Click: " + ex.Message);
            }
            finally
            {
                _isVlcStopping = false;
                if (window != null) window.Closing -= preventClose;
            }
        }

        // ── Slot button handlers ──────────────────────────────────────────────

        private int SlotIndex(object sender) =>
            sender is Button b && b.Tag is int i ? i : -1;

        private void BtnExpand_Click(object sender, RoutedEventArgs e)
        {
            int idx = SlotIndex(sender);
            if (idx < 0) return;
            if (_fullscreenSlot == idx) ExitFullscreen(); else EnterFullscreen(idx);
        }

        private void BtnMute_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int i = SlotIndex(sender);
                if (i < 0 || i >= _slots.Count) return;
                var slot = _slots[i];
                if (slot.Player == null || !slot.IsStreaming) return;

                slot.IsMuted = !slot.IsMuted;
                slot.Player.Mute = slot.IsMuted;

                if (slot.BtnMute != null)
                {
                    slot.BtnMute.Content = slot.IsMuted ? "🔇" : "🔊";
                    slot.BtnMute.ToolTip = slot.IsMuted ? "Unmute" : "Mute";
                }
                //SetStatus($"Slot {i + 1}: {(slot.IsMuted ? "muted" : "unmuted")}.");
            }
            catch (Exception ex) { _biz.LogError("BtnMute_Click: " + ex.Message); }
        }

        // ── PTZ control panel ─────────────────────────────────────────────────
        // The 🕹 button is visible only when the streaming device's LiveDetails
        // XML carries <PTZ>true</PTZ> (detected via ONVIF at Device Registration).
        // Opens a non-modal PtzControlWindow so the user keeps watching the live
        // tile while operating Pan / Tilt / Zoom / Presets.

        private void BtnPtz_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int idx = SlotIndex(sender);
                if (idx < 0 || idx >= _slots.Count) return;
                var slot = _slots[idx];
                if (!slot.IsStreaming || !slot.PtzEnabled) return;

                // Re-activate the already-open panel for this slot, if any.
                // Show() first: Activate() silently does nothing on a hidden
                // window (the card may have been hidden by a fullscreen switch).
                if (slot.PtzWindow != null)
                {
                    try
                    {
                        if (!slot.PtzWindow.IsVisible) slot.PtzWindow.Show();
                        slot.PtzWindow.Activate();
                        RepositionPtzWindow(slot);
                        return;
                    }
                    catch { slot.PtzWindow = null; }
                }

                // Camera address + ONVIF credentials from the registered LiveDetails.
                string host = "", user = "", pwd = "";
                try
                {
                    string? liveDetails = _biz.GetDeviceItemInfo(slot.DeviceItemID)?.LiveDetails;
                    // The column may also carry a sibling <DeviceDiscovery>
                    // section — extract just <LiveDetails> (LiveDetailsXml).
                    var xml = LiveDetailsXml.TryGetLiveDetails(liveDetails);
                    if (xml != null)
                    {
                        user = xml.Element("Username")?.Value ?? "";
                        pwd = xml.Element("Password")?.Value ?? "";
                        host = ExtractIpFromRtsp(xml.Element("URL")?.Value ?? "");
                    }
                }
                catch { /* fall back to the slot's playing URL below */ }
                if (string.IsNullOrEmpty(host)) host = ExtractIpFromRtsp(slot.RtspUrl);

                if (string.IsNullOrEmpty(host))
                {
                    string alertCaption = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "PtzNoAddress",
                        UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "No camera address is available for PTZ control.";
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var win = new PtzControlWindow(host, GetOnlyDeviceName(slot.Label, idx), user, pwd)
                {
                    Owner = Window.GetWindow(this)
                };

                // Float the compact PTZ card over its own tile (left edge, vertically
                // centred) — falls back to CenterOwner when the tile's feed area
                // isn't available. Positioned in Loaded, once the card has a size.
                if (GetPtzAnchor(slot) is FrameworkElement a && a.IsLoaded)
                {
                    win.WindowStartupLocation = WindowStartupLocation.Manual;
                    win.Loaded += (_, __) => RepositionPtzWindow(slot);
                }
                slot.PtzWindow = win;
                win.Closed += (_, __) => { if (slot.PtzWindow == win) slot.PtzWindow = null; };
                win.Show();
            }
            catch (Exception ex) { _biz.LogError("BtnPtz_Click: " + ex.Message); }
        }

        /// <summary>Closes the slot's PTZ panel (if open) — called when its stream closes.</summary>
        private static void ClosePtzWindow(VideoSlot slot)
        {
            var win = slot.PtzWindow;
            slot.PtzWindow = null;
            if (win != null) { try { win.Close(); } catch { } }
        }

        /// <summary>
        /// Moves the slot's open PTZ card to its default spot — over the left edge
        /// of the slot's own tile, vertically centred. No-op when the panel is
        /// closed or the tile's video view isn't visible (e.g. hidden by another
        /// slot's fullscreen).
        /// </summary>
        /// <summary>
        /// Visual the PTZ card is anchored to: the tile's feed area (FeedGrid).
        /// NOT VlcView — the VideoView stays Collapsed (frames render via AiImage),
        /// so it has no usable layout position.
        /// </summary>
        private static FrameworkElement? GetPtzAnchor(VideoSlot slot) =>
            slot.FeedGrid as FrameworkElement ?? slot.VlcView as FrameworkElement;

        private static void RepositionPtzWindow(VideoSlot slot)
        {
            var win = slot.PtzWindow;
            var anchor = GetPtzAnchor(slot);
            if (win == null || anchor == null || !anchor.IsLoaded || !anchor.IsVisible) return;
            try
            {
                var origin = anchor.PointToScreen(new System.Windows.Point(0, 0));
                var target = PresentationSource.FromVisual(anchor)?.CompositionTarget;
                if (target != null) origin = target.TransformFromDevice.Transform(origin);
                win.Left = origin.X + 4;
                win.Top = origin.Y + Math.Max(0, (anchor.ActualHeight - win.ActualHeight) / 2);
            }
            catch { /* keep the current position */ }
        }

        /// <summary>
        /// Snaps every open PTZ card back onto its own tile after the grid layout
        /// changes (enter/exit fullscreen). Deferred to DispatcherPriority.Loaded so
        /// the tiles have their new sizes/positions before the cards are moved.
        /// </summary>
        private void RepositionOpenPtzWindows()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                foreach (var s in _slots)
                {
                    var win = s.PtzWindow;
                    if (win == null) continue;
                    var anchor = GetPtzAnchor(s);
                    bool tileVisible = anchor != null && anchor.IsLoaded && anchor.IsVisible;
                    try
                    {
                        if (!tileVisible)
                        {
                            // Tile hidden (another slot went fullscreen) — hide its
                            // card too; shown and repositioned when the tile returns.
                            win.Hide();
                            continue;
                        }
                        if (!win.IsVisible) win.Show();
                        RepositionPtzWindow(s);
                    }
                    catch { /* leave this card as-is */ }
                }
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        // Tooltip for the expand button in normal (grid) state.
        // Same caption key used when the button is first built in BuildSlotBorder.
        private static string GetExpandTooltip()
        {
            string tip = string.Empty;
            try { tip = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Fullscreen", UserSession.UserCaptions); } catch { }
            if (string.IsNullOrWhiteSpace(tip)) tip = "Expand to Fullscreen";
            return tip;
        }

        // Tooltip for the expand button while the slot is in fullscreen.
        // Falls back to a hardcoded string when no caption is configured.
        private static string GetExitFullscreenTooltip()
        {
            string tip = string.Empty;
            try { tip = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "ExitFullscreen", UserSession.UserCaptions); } catch { }
            if (string.IsNullOrWhiteSpace(tip)) tip = "Exit Full Screen";
            return tip;
        }

        private void EnterFullscreen(int idx)
        {
            if (videoGrid == null || idx < 0 || idx >= videoGrid.Children.Count) return;
            _fullscreenSlot = idx;
            for (int i = 0; i < videoGrid.Children.Count; i++)
                videoGrid.Children[i].Visibility = i == idx ? Visibility.Visible : Visibility.Collapsed;
            videoGrid.Rows = 1; videoGrid.Columns = 1;
            if (idx < _slots.Count)
            {
                var slot = _slots[idx];
                if (slot.BtnExpand != null) { slot.BtnExpand.Content = "⊡"; slot.BtnExpand.ToolTip = GetExitFullscreenTooltip(); }
                // Show mute button and unmute audio when entering fullscreen
                if (slot.BtnMute != null) slot.BtnMute.Visibility = Visibility.Visible;
                slot.IsMuted = false;
                try { if (slot.Player != null) slot.Player.Mute = false; } catch { }
                if (slot.BtnMute != null) { slot.BtnMute.Content = "🔊"; slot.BtnMute.ToolTip = "Mute"; }
            }
            if (colSidebar != null) colSidebar.Width = new GridLength(0);
            RepositionOpenPtzWindows();   // keep the PTZ card on its (now fullscreen) tile
            //SetStatus($"Slot {idx + 1}: fullscreen.");
        }

        private void ExitFullscreen()
        {
            if (_fullscreenSlot < 0 || videoGrid == null) return;
            if (_fullscreenSlot < _slots.Count)
            {
                var slot = _slots[_fullscreenSlot];
                if (slot.BtnExpand != null) { slot.BtnExpand.Content = "⛶"; slot.BtnExpand.ToolTip = GetExpandTooltip(); }
                // Hide mute button and re-mute audio on exit fullscreen
                if (slot.BtnMute != null) { slot.BtnMute.Visibility = Visibility.Collapsed; slot.BtnMute.Content = "🔊"; slot.BtnMute.ToolTip = "Mute"; }
                slot.IsMuted = false;
                try { if (slot.Player != null) slot.Player.Mute = true; } catch { }
            }
            _fullscreenSlot = -1;
            foreach (UIElement c in videoGrid.Children) c.Visibility = Visibility.Visible;
            videoGrid.Rows = _gridRows; videoGrid.Columns = _gridCols;
            if (_sidebarVisible && colSidebar != null) colSidebar.Width = new GridLength(210);
            RepositionOpenPtzWindows();   // snap the PTZ card back onto its grid tile
            //SetStatus("Fullscreen exited.");
        }

        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            string alertCaption = string.Empty;
            try
            {
                int i = SlotIndex(sender);
                if (i < 0 || i >= _slots.Count) return;
                var slot = _slots[i];

                // Web slot validation
                if (slot.IsWebSlot)
                {
                    if (string.IsNullOrEmpty(slot.WebUrl))
                    {
                        string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveWebStream",
                            UserSession.UserCaptions, ref alertCaption);
                        ModernAlert.Show(msg + $" {i + 1}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    await SwitchSlotToWebAsync(i, slot.WebUrl, slot.Label, slot.DeviceItemID, slot.DeviceTypeID);
                    bool isLiveRecord = false;
                    try { isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }
                    lock (_webRecLock) { _webAutoArmed[i] = isLiveRecord; }
                    //SetStatus($"Slot {i + 1}: web refreshed.");
                    return;
                }

                // VLC slot validation
                if (string.IsNullOrEmpty(slot.RtspUrl))
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveStream",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg + $" {i + 1}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (slot.Player == null)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "CameraSlotAlert",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if ((slot.DeviceTypeID == 13 || slot.DeviceTypeID == 83) && !string.IsNullOrEmpty(slot.RtspUrl))
                {
                    string ip = ExtractIpFromRtsp(slot.RtspUrl);
                    if (!string.IsNullOrEmpty(ip))
                    {
                        bool wasRec = slot.IsRecording;
                        if (wasRec) await StopCameraRecordingProcess(i);
                        await Task.Run(() => ConfigureRtsp(ip));
                        await StartVlcStream(i, slot.RtspUrl, slot.Label, slot.DeviceItemID, slot.DeviceTypeID);
                        if (wasRec) StartCameraRecording(i);
                        //SetStatus($"Slot {i + 1}: P3000 refreshed."); return;
                    }
                }

                await StartVlcStream(i, slot.RtspUrl, slot.Label, slot.DeviceItemID, slot.DeviceTypeID);
                //SetStatus($"Slot {i + 1}: refreshed.");
            }
            catch (Exception ex)
            {
                _biz.LogError("BtnRefresh_Click: " + ex.Message);
                string errMsg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "RefreshError",
                    UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(ex.Message, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Active-highlight brushes (defined once; reused every click)
        private static readonly SolidColorBrush _detectOnBg = new SolidColorBrush(Color.FromArgb(200, 0, 210, 80));   // green
        private static readonly SolidColorBrush _aiOffBg = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));  // default translucent

        private static void SetAiBtnActive(Button? btn, bool active, SolidColorBrush activeBg, string onTip, string offTip)
        {
            if (btn == null) return;
            btn.Background = active ? activeBg : _aiOffBg;
            btn.BorderBrush = active ? activeBg : Brushes.Transparent;
            btn.BorderThickness = active ? new Thickness(1) : new Thickness(0);
            btn.ToolTip = active ? onTip : offTip;
        }

        private void BtnObjectDetect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!_aiEnabled || !_objectDetectEnabled) return;
                int i = SlotIndex(sender);
                if (i < 0 || i >= _slots.Count) return;
                var slot = _slots[i];
                if (slot == null) return;

                slot.DetectEnabled = !slot.DetectEnabled;
                SetAiBtnActive(sender as Button, slot.DetectEnabled,
                    _detectOnBg, "Object Detection On", "Object Detection Off");

                if (!slot.DetectEnabled)
                    slot.LastDets = new List<Detection>();

                //SetStatus($"Slot {i + 1}: object detection {(slot.DetectEnabled ? "On" : "Off")}.");
            }
            catch (Exception ex) { _biz.LogError("BtnObjectDetect_Click: " + ex.Message); }
        }

        private void BtnZoomIn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int i = SlotIndex(sender);
                if (i < 0 || i >= _slots.Count) return;
                var slot = _slots[i];

                // Matches WinForms: Math.Min(6.0f, zoomFactor[i] + 0.25f)
                slot.AiZoom = Math.Min(slot.AiZoom + 0.25f, 6.0f);

                // Initialise pan center to video frame center on first zoom-in
                if (slot.AiCenterX < 1f) slot.AiCenterX = OUT_W / 2f;
                if (slot.AiCenterY < 1f) slot.AiCenterY = OUT_H / 2f;

                ClampZoomCenter(slot);
                ApplyZoom(slot);
            }
            catch (Exception ex) { _biz.LogError("BtnZoomIn_Click: " + ex.Message); }
        }

        private void BtnZoomOut_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int i = SlotIndex(sender);
                if (i < 0 || i >= _slots.Count) return;
                var slot = _slots[i];

                // Minimum 1.0 — matches WinForms ClampZoomCenter (factor < 1.0f treated as 1.0)
                slot.AiZoom = Math.Max(slot.AiZoom - 0.25f, 1.0f);

                ClampZoomCenter(slot);
                ApplyZoom(slot);
            }
            catch (Exception ex) { _biz.LogError("BtnZoomOut_Click: " + ex.Message); }
        }

        // ── Zoom helpers — ported from WinForms zoomFactor/zoomCenter logic ──────

        /// <summary>
        /// Clamps the pan centre so the visible sub-region never goes outside the frame.
        /// Matches WinForms ClampZoomCenter() exactly.
        /// </summary>
        private static void ClampZoomCenter(VideoSlot slot)
        {
            float factor = slot.AiZoom < 1.0f ? 1.0f : slot.AiZoom;
            float halfW = (OUT_W / factor) / 2f;
            float halfH = (OUT_H / factor) / 2f;
            slot.AiCenterX = Math.Clamp(slot.AiCenterX, halfW, OUT_W - halfW);
            slot.AiCenterY = Math.Clamp(slot.AiCenterY, halfH, OUT_H - halfH);
        }

        /// <summary>
        /// Applies the current zoom level.
        ///
        /// Both AI and non-AI modes render via raw VLC frame callbacks into a WriteableBitmap
        /// (same as WinForms PictureBox approach).  Zoom is always performed inside
        /// RenderBufferWithAI_UI via OpenCV sub-region crop + resize — the AiImage element
        /// and the panel never change size, only the pixel content zooms.
        ///
        /// No WPF transform or Player.Scale is used; calling this method just ensures
        /// AiImage transforms stay at Identity (guards against any lingering transform).
        /// </summary>
        private static void ApplyZoom(VideoSlot slot)
        {
            // Zoom is applied in the render pipeline on the next frame; no transform needed.
            // Explicitly keep Identity so the panel never expands.
            if (slot.AiImage != null)
            {
                slot.AiImage.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
                slot.AiImage.RenderTransform = System.Windows.Media.Transform.Identity;
                slot.AiImage.LayoutTransform = System.Windows.Media.Transform.Identity;
            }
        }

        // ── Mouse-drag pan handlers (all VLC slots — AI and non-AI) ─────────────

        private void AiImage_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is not System.Windows.Controls.Image img) return;
            int idx = img.Tag is int i ? i : -1;
            if (idx < 0 || idx >= _slots.Count) return;
            var slot = _slots[idx];
            if (slot.AiZoom <= 1.01f) return;          // only drag when zoomed in
            _dragSlot = slot;
            _dragLastPos = e.GetPosition(img);
            img.CaptureMouse();
            img.Cursor = System.Windows.Input.Cursors.SizeAll;
            e.Handled = true;
        }

        private void AiImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_dragSlot == null) return;
            if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
            {
                // Button released without MouseUp (e.g. focus lost) — cancel drag
                if (sender is System.Windows.Controls.Image img2) { img2.ReleaseMouseCapture(); img2.Cursor = null; }
                _dragSlot = null;
                return;
            }
            if (_dragSlot.AiIsDisposing) { _dragSlot = null; return; }
            if (sender is not System.Windows.Controls.Image img) return;

            var pos = e.GetPosition(img);
            var delta = pos - _dragLastPos;
            _dragLastPos = pos;
            if (delta.X == 0 && delta.Y == 0) return;

            // Convert screen-pixel delta to video-pixel delta
            float srcW = OUT_W / _dragSlot.AiZoom;
            float srcH = OUT_H / _dragSlot.AiZoom;
            float tileW = (float)(img.ActualWidth > 0 ? img.ActualWidth : OUT_W);
            float tileH = (float)(img.ActualHeight > 0 ? img.ActualHeight : OUT_H);

            // Dragging right → pan left (subtract), dragging left → pan right
            _dragSlot.AiCenterX -= (float)(delta.X * srcW / tileW);
            _dragSlot.AiCenterY -= (float)(delta.Y * srcH / tileH);
            ClampZoomCenter(_dragSlot);

            // Force an immediate redraw so pan feels instant
            try
            {
                if (_dragSlot.AiBuffer != null && _dragSlot.AiDisplayBuf != null && _dragSlot.AiBitmap != null)
                    RenderBufferWithAI_UI(_dragSlot, OUT_W, OUT_H);
            }
            catch { }
            e.Handled = true;
        }

        private void AiImage_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.Image img)
            {
                img.ReleaseMouseCapture();
                img.Cursor = null;
            }
            _dragSlot = null;
            e.Handled = true;
        }

        private void AiImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            // Only cancel drag if the left button is no longer held
            // (mouse can briefly leave the image edge during fast drags)
            if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
            {
                if (sender is System.Windows.Controls.Image img) img.Cursor = null;
                _dragSlot = null;
            }
        }

        private void BtnRecord_Click(object sender, RoutedEventArgs e)
        {
            string alertCaption = string.Empty;
            int i = SlotIndex(sender);
            if (i < 0 || i >= _slots.Count) return;
            var slot = _slots[i];

            // Web slot
            if (slot.IsWebSlot)
            {
                if (slot.WebView?.CoreWebView2 == null)
                {
                    string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "WebStremNotReady",
                        UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(msg + $" {i + 1}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                try { slot.WebView.CoreWebView2.PostWebMessageAsJson("{\"type\":\"START_RECORD\"}"); } catch { }
                return;
            }

            // VLC slot — validate stream is playing
            if (!slot.IsStreaming || slot.Player == null ||
                slot.Player.State != VLCState.Playing)
            {
                string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "LivefeedSlot",
                    UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(msg + $" {i + 1}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(slot.RtspUrl))
            {
                string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveStream",
                    UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(msg + $" {i + 1}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            StartCameraRecording(i);
        }

        private async void BtnStopRecord_Click(object sender, RoutedEventArgs e)
        {
            string alertCaption = string.Empty;
            int i = SlotIndex(sender);
            if (i < 0 || i >= _slots.Count) return;
            var slot = _slots[i];

            if (slot.IsWebSlot)
            {
                try { slot.WebView?.CoreWebView2?.PostWebMessageAsJson("{\"type\":\"STOP_RECORD\"}"); } catch { }
                StopWebRecordingInternal(i);
                lock (_webRecLock) { _webIsRecording[i] = false; slot.IsRecording = false; }
                SetRecordButtonsUi(i, false);
                return;
            }

            if (string.IsNullOrEmpty(slot.RtspUrl))
            {
                string msg = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveStream",
                    UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(msg + $" {i + 1}", alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            await StopCameraRecordingProcess(i);
        }

        private async void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            // IMPORTANT: mark as handled so the RoutedEvent does NOT bubble further.
            // Without this, WPF propagates the Click up through the visual tree and, in some
            // host configurations, the HwndHost used by VideoView interprets the routed event
            // as a window-close signal, causing the application to shut down.
            e.Handled = true;
            try { int i = SlotIndex(sender); if (i >= 0) await CloseStreamAsync(i); }
            catch (Exception ex) { _biz.LogError("BtnClose_Click: " + ex.Message); }
        }

        // ── P3000 RTSP configuration ──────────────────────────────────────────

        private bool ConfigureRtsp(string ip)
        {
            bool ok = false; string res = ""; int code = 0;
            var cam = new ClsCameraSettings();
            var set = new CameraSettings { AccessToken = UserSession.P3000AccessToken, IPAddress = ip, SettingType = "rtsp-get" };
            cam.Configuresettings(set, ref res, ref code);
            if (res.Trim().ToLower() == "true") return true;
            set.SettingType = "admin-set"; set.Enable = "true";
            if (!cam.Configuresettings(set, ref res, ref code)) return false;
            set.SettingType = "RTSP"; set.Enable = "true";
            ok = cam.Configuresettings(set, ref res, ref code);
            if (!ok && code == 500)
            { set.Enable = "false"; cam.Configuresettings(set, ref res, ref code); set.Enable = "true"; ok = cam.Configuresettings(set, ref res, ref code); }
            return ok;
        }

        private static string ExtractIpFromRtsp(string rtspUrl)
        {
            if (string.IsNullOrWhiteSpace(rtspUrl)) return "";
            try { string r = rtspUrl.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) ? rtspUrl : "rtsp://" + rtspUrl; return new Uri(r).Host; }
            catch { return ""; }
        }

        // ── URL extraction ────────────────────────────────────────────────────

        /// <summary>Reads the RTSP transport ("TCP"/"UDP") saved by Device Registration.
        /// Returns "TCP" for older devices whose LiveDetails has no TransportProtocol element.</summary>
        private static string ExtractRtspTransport(string? liveDetails)
        {
            try
            {
                var xml = LiveDetailsXml.TryGetLiveDetails(liveDetails);
                if (xml == null) return "TCP";
                string t = (xml.Element("TransportProtocol")?.Value ?? "TCP").Trim();
                return t.Equals("UDP", StringComparison.OrdinalIgnoreCase) ? "UDP" : "TCP";
            }
            catch { return "TCP"; }
        }

        /// <summary>Reads the &lt;PTZ&gt; element saved by Device Registration
        /// (ONVIF GetCapabilities detection). False for older devices whose
        /// LiveDetails has no PTZ element.</summary>
        private static bool ExtractPtzEnabled(string? liveDetails)
        {
            try
            {
                var xml = LiveDetailsXml.TryGetLiveDetails(liveDetails);
                if (xml == null) return false;
                return string.Equals((xml.Element("PTZ")?.Value ?? "").Trim(), "true",
                                     StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static string ExtractRtspUrl(string? liveDetails)
        {
            try
            {
                var xml = LiveDetailsXml.TryGetLiveDetails(liveDetails);
                if (xml == null) return "";
                int proto = int.TryParse(xml.Element("ProtocolType")?.Value, out int p) ? p : 0;
                string url = proto == 90 ? xml.Element("SignalServer")?.Value ?? "" : xml.Element("URL")?.Value ?? "";
                if (string.IsNullOrEmpty(url)) return url;
                string user = xml.Element("Username")?.Value ?? "";
                string pass = xml.Element("Password")?.Value ?? "";
                if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass) && url.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase))
                    url = $"rtsp://{Uri.EscapeDataString(user)}:{Uri.EscapeDataString(pass)}@{url.Substring(7)}";
                return url;
            }
            catch { return ""; }
        }

        private static string ExtractFitt360Url(string? liveDetails)
        {
            try
            {
                var xml = LiveDetailsXml.TryGetLiveDetails(liveDetails);
                if (xml == null) return "";
                string server = xml.Element("SignalServer")?.Value ?? "";
                string sid = xml.Element("StreamId")?.Value ?? xml.Element("StreamID")?.Value ?? "";
                string pwd = xml.Element("Password")?.Value ?? "";

                if (string.IsNullOrEmpty(server) || string.IsNullOrEmpty(sid) || string.IsNullOrEmpty(pwd))
                    return "";

                // FITT360 streams via the local index.html viewer page.
                // Pass serverUrl / streamId / password as query parameters — matching WinForms behaviour.
                string indexPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "index.html");
                string query =
                    "?serverUrl=" + Uri.EscapeDataString(server) +
                    "&streamId=" + Uri.EscapeDataString(sid) +
                    "&password=" + Uri.EscapeDataString(pwd);

                return new Uri(indexPath).AbsoluteUri + query;
            }
            catch { return ""; }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static string GetOnlyDeviceName(string? label, int slotIndex)
        {
            if (string.IsNullOrWhiteSpace(label)) return $"Camera_{slotIndex + 1}";
            var parts = label.Split('|');
            return parts.Length > 0 ? parts[0].Trim() : label.Trim();
        }

        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }

        // ── AI initialization ─────────────────────────────────────────────────

        private void InitAI()
        {
            // ── Object Detection (IsObjectDetection = true) ───────────────────
            // InferenceSession creation + DirectML shader compilation can take 3-5 s.
            // Run entirely on a background thread so the UI never freezes.
            if (_objectDetectEnabled)
            {
                _ = Task.Run(() =>
                {
                    try
                    {
                        string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                        string labelsPath = Path.Combine(exeDir, "coco.names");
                        string onnxPath = Path.Combine(exeDir, "yolov8n.onnx");

                        string[]? labels = null;
                        if (File.Exists(labelsPath))
                            labels = File.ReadAllLines(labelsPath);

                        InferenceSession? yolo = null;
                        if (File.Exists(onnxPath))
                        {
                            var so = new SessionOptions();
                            try { so.AppendExecutionProvider_DML(0); } catch { }
                            so.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;
                            yolo = new InferenceSession(onnxPath, so);

                            // Warm-up: ONNX/DirectML JIT-compiles on first inference — do it now
                            // so the first real button click is instant, not frozen for ~1 s.
                            try
                            {
                                var dummy = new DenseTensor<float>(new[] { 1, 3, YoloH, YoloW });
                                var warmupInput = new[] { NamedOnnxValue.CreateFromTensor(
                                    yolo.InputMetadata.Keys.First(), dummy) };
                                using var _ = yolo.Run(warmupInput);
                            }
                            catch { /* warm-up failure is non-fatal */ }
                        }

                        _labels = labels ?? _labels;
                        _yolo = yolo;
                        _biz.LogError("InitAI: YOLO ready.");
                    }
                    catch (Exception ex) { _biz.LogError("InitAI YOLO: " + ex.Message); }
                });
            }

        }

        // ── AI resource management ────────────────────────────────────────────

        /// <summary>
        /// Disconnects VLC callbacks, frees the pinned buffer, and clears the AI image.
        /// Must be called on the UI thread. Must be called BEFORE Player.Stop().
        /// </summary>
        private void ReleaseSlotAiResources(VideoSlot slot)
        {
            slot.AiIsDisposing = true;

            // Disconnect VLC callbacks so no further DisplayCb fires
            try
            {
                if (slot.AiLockCb != null || slot.AiDisplayCb != null)
                    slot.Player?.SetVideoCallbacks(null, null, null);
            }
            catch { }

            // Free the GCHandle that pins the frame buffer
            try { if (slot.AiHandle.IsAllocated) slot.AiHandle.Free(); } catch { }
            slot.AiPtr = IntPtr.Zero;
            slot.AiBuffer = null;
            slot.AiDisplayBuf = null;

            // Clear bitmap and image source
            slot.AiBitmap = null;
            if (slot.AiImage != null)
            {
                slot.AiImage.Source = null;
                slot.AiImage.Visibility = Visibility.Collapsed;
            }

            // Clear callback delegates
            slot.AiLockCb = null;
            slot.AiUnlockCb = null;
            slot.AiDisplayCb = null;

            // Reset inference state
            slot.LastDets = new List<Detection>();
            slot.LastInferMs = 0;
            slot.LastUiRenderTicks = 0;
            Interlocked.Exchange(ref slot.AiRenderPending, 0);

            slot.AiIsDisposing = false;  // allow future stream starts on this slot
        }

        // ── AI rendering ──────────────────────────────────────────────────────

        /// <summary>
        /// Copies the VLC capture buffer, applies face blur and bounding boxes via OpenCV,
        /// applies digital zoom (crop sub-region + scale to full size), then writes the
        /// result to the slot's WriteableBitmap.
        ///
        /// ZOOM APPROACH (matches WinForms zoomFactor / zoomCenter):
        ///   • When AiZoom > 1, extract the sub-region of size (w/zoom × h/zoom) centred on
        ///     AiCenterX / AiCenterY, then resize it back up to (w × h) with OpenCV bilinear
        ///     interpolation.  The WriteableBitmap and the panel never change size — the video
        ///     content zooms inward.  This is the correct port of WinForms Graphics.DrawImage
        ///     with a scaled source rectangle.
        ///   • A WPF RenderTransform/ScaleTransform on the Image element is NOT used here
        ///     because that scales the UI element itself and expands the panel.
        ///
        /// Must be called on the UI thread (WriteableBitmap.WritePixels requirement).
        /// </summary>
        private unsafe void RenderBufferWithAI_UI(VideoSlot slot, int w, int h)
        {
            if (slot.AiBuffer == null || slot.AiDisplayBuf == null || slot.AiBitmap == null) return;

            // Copy VLC capture buffer into display buffer (never modify the live capture buffer)
            Buffer.BlockCopy(slot.AiBuffer, 0, slot.AiDisplayBuf, 0, slot.AiBuffer.Length);

            // OpenCV (OpenCvSharpExtern.dll, needs the VC++ x64 runtime) is only required
            // for detection overlays and digital zoom. Plain viewing must not touch it —
            // otherwise a machine without the VC++ redistributable shows a black tile
            // even though VLC is delivering frames perfectly.
            bool needsOpenCv = (slot.DetectEnabled && slot.LastDets.Count > 0)
                               || slot.AiZoom > 1.01f;
            if (needsOpenCv)
                fixed (byte* p = slot.AiDisplayBuf)
                {
                    using var mat = Mat.FromPixelData(h, w, MatType.CV_8UC4, (IntPtr)p);

                    // 1) Bounding boxes
                    if (slot.DetectEnabled && slot.LastDets.Count > 0)
                    {
                        var limeScalar = new Scalar(0, 255, 0, 255);    // BGRA green
                        var yellowScalar = new Scalar(0, 255, 255, 255);  // BGRA yellow
                        foreach (var d in slot.LastDets)
                        {
                            Cv2.Rectangle(mat, d.Rect, limeScalar, 2);
                            string name = (d.ClassId >= 0 && d.ClassId < _labels.Length)
                                ? _labels[d.ClassId] : d.ClassId.ToString();
                            Cv2.PutText(mat,
                                $"{name} {d.Confidence:0.00}",
                                new OpenCvSharp.Point(d.Rect.X, Math.Max(15, d.Rect.Y - 5)),
                                HersheyFonts.HersheySimplex, 0.5, yellowScalar, 1);
                        }
                    }

                    // 3) Digital zoom — crop the zoomed sub-region and scale it up to full size.
                    //    The panel and WriteableBitmap stay the same dimensions; only the pixels
                    //    visible inside the crop window are magnified, identical to the WinForms
                    //    PictureBox paint approach (Graphics.DrawImage with scaled srcRect).
                    if (slot.AiZoom > 1.01f)
                    {
                        // Sub-region size: shrink by zoom factor, centred on AiCenterX / AiCenterY
                        int srcW = Math.Max(4, (int)(w / slot.AiZoom));
                        int srcH = Math.Max(4, (int)(h / slot.AiZoom));

                        // Clamp centre so the sub-region never goes outside the frame
                        float cx = Math.Clamp(slot.AiCenterX, srcW / 2f, w - srcW / 2f);
                        float cy = Math.Clamp(slot.AiCenterY, srcH / 2f, h - srcH / 2f);
                        slot.AiCenterX = cx;
                        slot.AiCenterY = cy;

                        int srcX = Math.Clamp((int)(cx - srcW / 2f), 0, w - srcW);
                        int srcY = Math.Clamp((int)(cy - srcH / 2f), 0, h - srcH);

                        // Extract sub-region and resize to full frame
                        using var zoomed = new Mat();
                        {
                            using var zRoi = mat[srcY, srcY + srcH, srcX, srcX + srcW];
                            Cv2.Resize(zRoi, zoomed, new OpenCvSharp.Size(w, h),
                                       interpolation: InterpolationFlags.Linear);
                        }   // zRoi disposed — safe to write back to mat

                        // Overwrite display buffer with zoomed pixels
                        zoomed.CopyTo(mat);
                    }
                }

            // Write display buffer into the WriteableBitmap (stride = w × 4 bytes per pixel)
            slot.AiBitmap.WritePixels(new Int32Rect(0, 0, w, h), slot.AiDisplayBuf!, w * 4, 0);
        }

        // ── YOLO inference ────────────────────────────────────────────────────

        private unsafe List<Detection> RunYoloOnBuffer(byte[] bgraBytes, int w, int h)
        {
            fixed (byte* p = bgraBytes)
            {
                using var bgra = Mat.FromPixelData(h, w, MatType.CV_8UC4, (IntPtr)p);
                using var bgr = new Mat();
                Cv2.CvtColor(bgra, bgr, ColorConversionCodes.BGRA2BGR);
                return DetectYolov8(bgr);
            }
        }

        private List<Detection> DetectYolov8(Mat bgr)
        {
            var (tensor, scale, padX, padY) = Preprocess(bgr);
            string inputName = _yolo!.InputMetadata.Keys.First();

            var inputs = new List<NamedOnnxValue>
                { NamedOnnxValue.CreateFromTensor(inputName, tensor) };

            var dets = new List<Detection>(256);
            using var results = _yolo.Run(inputs);
            var t = results.First().AsTensor<float>();
            var dims = t.Dimensions.ToArray();
            if (dims.Length != 3 || dims[0] != 1) return new List<Detection>();

            bool chw;
            if (dims[1] == 84 || dims[1] == 85) chw = true;
            else if (dims[2] == 84 || dims[2] == 85) chw = false;
            else chw = dims[1] < dims[2];

            int features = chw ? dims[1] : dims[2];
            int count = chw ? dims[2] : dims[1];
            bool hasObj = features == 85;
            int classStart = hasObj ? 5 : 4;
            int classCount = features - classStart;

            for (int i = 0; i < count; i++)
            {
                float cx = chw ? t[0, 0, i] : t[0, i, 0];
                float cy = chw ? t[0, 1, i] : t[0, i, 1];
                float bw = chw ? t[0, 2, i] : t[0, i, 2];
                float bh = chw ? t[0, 3, i] : t[0, i, 3];
                float obj = hasObj ? (chw ? t[0, 4, i] : t[0, i, 4]) : 1f;

                int bestId = -1; float bestScore = 0f;
                for (int c = 0; c < classCount; c++)
                {
                    float s = chw ? t[0, classStart + c, i] : t[0, i, classStart + c];
                    if (s > bestScore) { bestScore = s; bestId = c; }
                }

                float conf = bestScore * obj;
                if (conf < ConfTh) continue;

                float x1 = AiClamp((cx - bw / 2 - padX) / scale, 0, bgr.Width - 1);
                float y1 = AiClamp((cy - bh / 2 - padY) / scale, 0, bgr.Height - 1);
                float x2 = AiClamp((cx + bw / 2 - padX) / scale, 0, bgr.Width - 1);
                float y2 = AiClamp((cy + bh / 2 - padY) / scale, 0, bgr.Height - 1);

                int rx = (int)x1, ry = (int)y1, rw = (int)(x2 - x1), rh = (int)(y2 - y1);
                if (rw < 2 || rh < 2) continue;

                dets.Add(new Detection
                {
                    Rect = new OpenCvSharp.Rect(rx, ry, rw, rh),
                    Confidence = conf,
                    ClassId = bestId
                });
            }
            return ApplyNms(dets, NmsTh);
        }

        private unsafe (DenseTensor<float> Tensor, float Scale, float PadX, float PadY) Preprocess(Mat img)
        {
            float r = Math.Min((float)YoloW / img.Width, (float)YoloH / img.Height);
            int nw = (int)Math.Round(img.Width * r);
            int nh = (int)Math.Round(img.Height * r);
            int padX = (YoloW - nw) / 2;
            int padY = (YoloH - nh) / 2;

            using var resized = new Mat();
            using var canvas = new Mat(
                new OpenCvSharp.Size(YoloW, YoloH), MatType.CV_8UC3, Scalar.All(114));

            Cv2.Resize(img, resized, new OpenCvSharp.Size(nw, nh));
            using (var roi = canvas[padY, padY + nh, padX, padX + nw])
                resized.CopyTo(roi);

            // Fast tensor fill via raw pointer — avoids 409 600 P/Invoke calls that
            // the old Mat.At<Vec3b> loop caused (2–5 s per frame, freezing VLC thread).
            // canvas is BGR; YOLO expects normalised RGB CHW [0..1].
            var tensor = new DenseTensor<float>(new[] { 1, 3, YoloH, YoloW });
            var tSpan = tensor.Buffer.Span;
            int planeSize = YoloH * YoloW;

            byte* src = (byte*)canvas.DataPointer;
            long step = canvas.Step();           // bytes per row (may include padding)

            for (int y = 0; y < YoloH; y++)
            {
                byte* row = src + y * step;
                int yOff = y * YoloW;
                for (int x = 0; x < YoloW; x++)
                {
                    // canvas pixel layout: B G R  (OpenCV default)
                    tSpan[0 * planeSize + yOff + x] = row[x * 3 + 2] * (1f / 255f); // R
                    tSpan[1 * planeSize + yOff + x] = row[x * 3 + 1] * (1f / 255f); // G
                    tSpan[2 * planeSize + yOff + x] = row[x * 3 + 0] * (1f / 255f); // B
                }
            }

            return (tensor, r, padX, padY);
        }

        private static List<Detection> ApplyNms(List<Detection> dets, float iouTh)
        {
            var result = new List<Detection>();
            var sorted = dets.OrderByDescending(d => d.Confidence).ToList();
            while (sorted.Count > 0)
            {
                var best = sorted[0]; result.Add(best); sorted.RemoveAt(0);
                sorted = sorted.Where(d => AiIoU(best.Rect, d.Rect) < iouTh).ToList();
            }
            return result;
        }

        private static float AiIoU(OpenCvSharp.Rect a, OpenCvSharp.Rect b)
        {
            int x1 = Math.Max(a.X, b.X), y1 = Math.Max(a.Y, b.Y);
            int x2 = Math.Min(a.X + a.Width, b.X + b.Width);
            int y2 = Math.Min(a.Y + a.Height, b.Y + b.Height);
            int inter = Math.Max(0, x2 - x1) * Math.Max(0, y2 - y1);
            return inter <= 0 ? 0f : (float)inter / (a.Width * a.Height + b.Width * b.Height - inter);
        }

        private static float AiClamp(float v, float min, float max)
            => v < min ? min : v > max ? max : v;
    }
}
