using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Wpf;
using NAudio.CoreAudioApi;
using OpenCvSharp;
using OpenCvSharp.Flann;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.WebSockets;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI.WebControls;
using System.Windows.Forms;
using System.Xml.Linq;
using BorderStyle = System.Windows.Forms.BorderStyle;
using Button = System.Windows.Forms.Button;
using Image = System.Drawing.Image;
using Label = System.Windows.Forms.Label;
using Panel = System.Windows.Forms.Panel;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;
using Timer = System.Windows.Forms.Timer;
using ToolTip = System.Windows.Forms.ToolTip;
using TreeNode = System.Windows.Forms.TreeNode;
using TreeView = System.Windows.Forms.TreeView;
using WebView2 = Microsoft.Web.WebView2.WinForms.WebView2;

namespace AegentVMS
{
    public partial class LiveDetails : Form, ICleanupForm
    {
        private Panel navPanel, topPanel, videoPanel, controlPanel;
        private TableLayoutPanel videoGrid;
        private List<MediaPlayer> activePlayers = new List<MediaPlayer>();
        private List<Label> videoLabels = new List<Label>();
        private Panel fullScreenPanel = null;
        private ContextMenuStrip treeViewContextMenu;
        private TreeNode selectedNode;
        private int selectedDeviceItemID;
        private LibVLC _libVLC;               // Normal playback
        private System.Windows.Forms.TreeView treeView1;
        private bool isLoading = false;
        private CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();
        private string[] videoUrls;
        private string[] labelvalue;
        private int[] deviceItemIds;
        private bool[] isMagnified;
        private int gridType;
        private ToolTip sharedToolTip = new System.Windows.Forms.ToolTip();
        private ToolTip toolTip = new System.Windows.Forms.ToolTip();
        private readonly List<Media> activeMedias = new List<Media>();
        private Dictionary<int, bool> isRecording = new Dictionary<int, bool>();
        private System.Windows.Forms.Timer streamCheckTimer;
        private List<(TreeNode node, string rtspUrl, string deviceName, bool isLive, int deviceItemID, int deviceTypeID)> checkList = new List<(TreeNode node, string rtspUrl, string deviceName, bool isLive, int deviceItemID, int deviceTypeID)>();
        private Control previousParent = null;
        private DockStyle previousDock;
        private int previousIndex;
        private Form fullScreenForm = null;
        private readonly Dictionary<int, Process> ffmpegProcesses = new Dictionary<int, Process>();
        private readonly Dictionary<int, string> cameraOutputFolders = new Dictionary<int, string>();
        private static readonly object ffmpegLogLock = new object();

        // ---------------- YOLO + Callback Slots ----------------
        private InferenceSession _yolo;
        private string[] _labels;
        private readonly List<CameraSlot> _slots = new List<CameraSlot>();
        private const int OUT_W = 1280;   // must match SetVideoFormat()
        private const int OUT_H = 720;    // must match SetVideoFormat()
        private const int OUT_PITCH = OUT_W * 4;
        private const int YoloW = 640;
        private const int YoloH = 640;
        private const float ConfTh = 0.30f;     // clean boxes
        private const float NmsTh = 0.45f;      // remove duplicates
        private const int InferIntervalMs = 120; // run yolo every 120ms
        private bool _isChangingGrid = false;
        private CancellationTokenSource _restartCts = new CancellationTokenSource();

        // ---------------- WEBVIEW2 (per grid slot) ----------------
        private WebView2[] webViews;     // one WebView2 per tile
        private string[] webUrls;        // url per tile (web)
        private bool[] isWebSlot;        // true => this tile is WebView mode
        private bool[] webReady;         // CoreWebView2 initialized


        // per tile references
        private FlowLayoutPanel[] slotButtonPanels;  // holds all bottom controls for that tile

        private Button[] btnExpandArr;
        private Button[] btnMinMaxArr;
        private Button[] btnMagnifyArr;
        private Button[] btnRefreshArr;
        private Button[] btnRecordArr;
        private Button[] btnStopRecordArr;
        private Button[] btnCloseArr;
        private Button[] btnDetectArr;
        private Button[] btnZoomInArr;
        private Button[] btnZoomOutArr;
        private TableLayoutPanelCellPosition _prevCellPos;
        private Control _prevParent;
        private DockStyle _prevDock;

        // Web recording state per slot
        private readonly Dictionary<int, bool> _webIsRecording = new Dictionary<int, bool>();

        // Your existing ones (must already exist)
        private readonly object _webRecLock = new object();
        private readonly HashSet<int> _webHookedSlots = new HashSet<int>();
        private readonly Dictionary<int, bool> _webAutoArmed = new Dictionary<int, bool>();
        private readonly Dictionary<int, FileStream> _webRecFs = new Dictionary<int, FileStream>();
        private readonly Dictionary<int, string> _webRecPath = new Dictionary<int, string>();

        // per-slot zoom state
        private float[] zoomFactor;      // e.g. 1.0 = normal, 2.0 = 2x
        private PointF[] zoomCenter;     // in SOURCE pixel coords (OUT_W/OUT_H space)
        private readonly object _slotsLock = new object();
        private readonly Dictionary<int, DateTime> _webRecStartedAt = new Dictionary<int, DateTime>();
        public void Cleanup()
        {
            try
            {
                // Stop and dispose existing players before clearing (optional but safer)
                foreach (var player in activePlayers)
                {
                    try
                    {
                        player.Stop();
                        player.Dispose();
                    }
                    catch { }
                }

                // Clear the list
                activePlayers.Clear();
                StopWatchdog();
                StopStreamCheckTimer();

                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_Cleanup :" + ex.Message}");
            }
        }
        public LiveDetails()
        {
            InitializeComponent();
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            string headervalue = ClsCommon.LoadFormHeaderValue("LiveDetails", 39, "FormLiveDetails", UserSession.UserCaptions);
            this.Text = headervalue;
            Core.Initialize();

            // ---- YOLO init ----
            string labelsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "coco.names");
            _labels = File.Exists(labelsPath) ? File.ReadAllLines(labelsPath) : new string[0];

            string onnxPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "yolov8n.onnx");
            if (!File.Exists(onnxPath))
            {
                string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "MissingOnnxFile",
              UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                //MessageBox.Show("Missing yolov8n.onnx next to exe.");
            }
            else
            {
                var so = new SessionOptions();
                try { so.AppendExecutionProvider_DML(0); } catch { }
                so.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;
                _yolo = new InferenceSession(onnxPath, so);
            }

            _libVLC = new LibVLC();

            InitializeComponentload();
            LoadTreeView(UserSession.CustomerID); // Initial load
        }
        private void InitializeComponentload()
        {
            // Left Navigation Panel with TreeView
            navPanel = new Panel { Dock = DockStyle.Left, Width = 200, BackColor = Color.FromArgb(45, 55, 65) };
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Edit", UserSession.UserCaptions);
            treeView1 = new TreeView
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                ContextMenuStrip = treeViewContextMenu
            };

            // Context Menu for TreeView
            treeViewContextMenu = new ContextMenuStrip();
            ToolStripMenuItem editMenuItem = new ToolStripMenuItem(dropdowndefault);
            editMenuItem.Click += EditMenuItem_Click;
            treeViewContextMenu.Items.Add(editMenuItem);

            treeView1.ContextMenuStrip = treeViewContextMenu;
            treeView1.NodeMouseClick += TreeView1_NodeMouseClick;
            treeView1.DrawNode += TreeView1_DrawNode;
            treeView1.NodeMouseDoubleClick += TreeView1_NodeMouseDoubleClick;
            navPanel.Controls.Add(treeView1);

            topPanel = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.FromArgb(30, 144, 255) };
            var menuStrip = new MenuStrip { Dock = DockStyle.Fill, BackColor = Color.White };

            string img1 = Path.Combine(Application.StartupPath, "Images", "table1.png");
            string img2 = Path.Combine(Application.StartupPath, "Images", "table2.png");
            string img3 = Path.Combine(Application.StartupPath, "Images", "table3.png");

            Image icon1x1 = Image.FromFile(img1);
            Image icon2x2 = Image.FromFile(img2);
            Image icon3x3 = Image.FromFile(img3);

            var btn1x1 = new ToolStripButton("1x1", icon1x1) { TextImageRelation = TextImageRelation.ImageBeforeText, BackColor = Color.Red };
            var btn2x2 = new ToolStripButton("2x2", icon2x2) { TextImageRelation = TextImageRelation.ImageBeforeText };
            var btn3x3 = new ToolStripButton("3x3", icon3x3) { TextImageRelation = TextImageRelation.ImageBeforeText };

            btn1x1.Click += (s, e) => SetVideoGrid(1, 1);
            btn2x2.Click += (s, e) => SetVideoGrid(2, 2);
            btn3x3.Click += (s, e) => SetVideoGrid(3, 3);

            // Spacer to push Start/Stop buttons to right (using a flexible ToolStripLabel as workaround)
            ToolStripLabel spacer = new ToolStripLabel();
            spacer.AutoSize = false;
            spacer.Size = new System.Drawing.Size(700, 0); // Adjust the width as needed to push right-aligned buttons

            // Start/Stop buttons (right aligned)
            string RefreshtAll = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "RefreshAll", UserSession.UserCaptions);
            string StartAll = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "StartAll", UserSession.UserCaptions);
            string StopAll = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "StopAll", UserSession.UserCaptions);
            string StopAllRecording = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "StopAllRecording", UserSession.UserCaptions);

            var btnStopAllRecording = new ToolStripButton(StopAllRecording) { ForeColor = Color.Blue, BackColor = Color.White };
            var btnStartAll = new ToolStripButton(StartAll) { ForeColor = Color.Green, BackColor = Color.Blue };
            var btnStopAll = new ToolStripButton(StopAll) { ForeColor = Color.Red, BackColor = Color.White };

            btnStartAll.Click += btnStart_Click;
            btnStopAll.Click += btnStop_Click;
            btnStopAllRecording.Click += btnStopAllRecording_Click;

            // Add items to MenuStrip
            menuStrip.Items.AddRange(new ToolStripItem[]
            {
                 btn1x1, btn2x2, btn3x3,spacer,btnStopAllRecording,btnStartAll, btnStopAll
            });

            topPanel.Controls.Add(menuStrip);

            // Video Panel (holds the video grid)
            videoPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
            videoGrid = new TableLayoutPanel { Dock = DockStyle.Fill };
            videoPanel.Controls.Add(videoGrid);

            // Add panels to Form
            this.Controls.Add(videoPanel);
            this.Controls.Add(topPanel);
            this.Controls.Add(navPanel);

            SetVideoGrid(1, 1); // Default Grid
        }
        private CameraSlot[] GetSlotsSnapshot()
        {
            lock (_slotsLock)
                return _slots.ToArray();
        }
        private void DisposeSlots(IEnumerable<CameraSlot> slots)
        {
            foreach (var s in slots)
            {
                if (s == null) continue;

                try { s.IsDisposing = true; } catch { }

                try
                {
                    if (s.Player != null)
                    {
                        s.Player.SetVideoCallbacks(null, null, null);
                        s.Player.SetVideoFormatCallbacks(null, null);
                    }
                }
                catch { }

                try { s.Player?.Stop(); } catch { }
                try { s.Player?.Dispose(); } catch { }

                try { if (s.Handle.IsAllocated) s.Handle.Free(); } catch { }
                try { s.Bitmap?.Dispose(); } catch { }

                try { if (s.PictureBox != null) s.PictureBox.Image = null; } catch { }

                s.PictureBox = null;
                s.Player = null;
                s.Bitmap = null;
            }
        }
        private void SetVideoGrid(int rows, int cols)
        {
            // keep old webview arrays
            var prevWebViews = webViews;
            var prevWebReady = webReady;

            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() => SetVideoGrid(rows, cols)));
                return;
            }

            try
            {
                // SNAPSHOT CURRENT STATE
                string[] prevVideoUrls = videoUrls != null ? (string[])videoUrls.Clone() : null;
                string[] prevLabels = labelvalue != null ? (string[])labelvalue.Clone() : null;
                int[] prevDeviceIds = deviceItemIds != null ? (int[])deviceItemIds.Clone() : null;

                bool[] prevIsWeb = isWebSlot != null ? (bool[])isWebSlot.Clone() : null;
                string[] prevWebUrls = webUrls != null ? (string[])webUrls.Clone() : null;

                // cancel any pending restart tasks
                _restartCts?.Cancel();
                _restartCts?.Dispose();
                _restartCts = new CancellationTokenSource();

                _isChangingGrid = true;

                try { StopWatchdog(); } catch { }

                // SAFE SHUTDOWN OF OLD VLC SLOTS
                var oldSlots = GetSlotsSnapshot();

                foreach (var s in oldSlots)
                {
                    try { if (s != null) s.IsDisposing = true; } catch { }
                }

                Application.DoEvents();
                Thread.Sleep(50);

                foreach (var s in oldSlots)
                {
                    try
                    {
                        var p = s?.Player;
                        if (p == null) continue;
                        p.SetVideoCallbacks(null, null, null);
                        p.SetVideoFormatCallbacks(null, null);
                    }
                    catch { }
                }

                foreach (var s in oldSlots)
                {
                    try { s?.Player?.Stop(); } catch { }
                }

                try { DisposeSlots(oldSlots); } catch { }

                lock (_slotsLock) _slots.Clear();

                try
                {
                    foreach (var m in activeMedias) { try { m?.Dispose(); } catch { } }
                    activeMedias.Clear();
                }
                catch { }

                try { activePlayers.Clear(); } catch { }
                try { videoLabels.Clear(); } catch { }

                if (fullScreenPanel != null)
                {
                    try
                    {
                        fullScreenPanel.Parent = videoGrid;
                        fullScreenPanel.Dock = DockStyle.Fill;
                        videoGrid.Visible = true;
                        fullScreenPanel = null;
                    }
                    catch { }
                }

                gridType = rows;

                // DETACH OLD WEBVIEWS BEFORE CLEAR (IMPORTANT)
                if (prevWebViews != null)
                {
                    for (int i = 0; i < prevWebViews.Length; i++)
                    {
                        try
                        {
                            var wv = prevWebViews[i];
                            if (wv != null && !wv.IsDisposed && wv.Parent != null)
                                wv.Parent.Controls.Remove(wv);
                        }
                        catch { }
                    }
                }

                // RESET GRID UI
                videoGrid.SuspendLayout();
                try
                {
                    videoGrid.Controls.Clear();
                    videoGrid.RowStyles.Clear();
                    videoGrid.ColumnStyles.Clear();

                    videoGrid.RowCount = rows;
                    videoGrid.ColumnCount = cols;

                    for (int i = 0; i < rows; i++)
                        videoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));

                    for (int j = 0; j < cols; j++)
                        videoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cols));

                    int totalSlots = rows * cols;

                    // RESIZE ARRAYS (KEEP PREVIOUS VALUES)
                    videoUrls = ResizeArray(prevVideoUrls, totalSlots);
                    labelvalue = ResizeArray(prevLabels, totalSlots);
                    deviceItemIds = ResizeArray(prevDeviceIds, totalSlots);
                    isMagnified = ResizeArray(isMagnified, totalSlots);

                    // Web arrays
                    webViews = new WebView2[totalSlots];
                    webUrls = ResizeArray(prevWebUrls, totalSlots);
                    isWebSlot = ResizeArray(prevIsWeb, totalSlots);
                    webReady = new bool[totalSlots];

                    // store button refs
                    slotButtonPanels = new FlowLayoutPanel[totalSlots];

                    btnExpandArr = new Button[totalSlots];
                    btnMinMaxArr = new Button[totalSlots];
                    btnMagnifyArr = new Button[totalSlots];
                    btnRefreshArr = new Button[totalSlots];
                    btnRecordArr = new Button[totalSlots];
                    btnStopRecordArr = new Button[totalSlots];
                    btnCloseArr = new Button[totalSlots];
                    btnDetectArr = new Button[totalSlots];
                    btnZoomInArr = new Button[totalSlots];
                    btnZoomOutArr = new Button[totalSlots];

                    // BUILD NEW SLOTS
                    var newSlots = new List<CameraSlot>(totalSlots);
                    var newPlayers = new List<MediaPlayer>(totalSlots);

                    for (int index = 0; index < totalSlots; index++)
                    {
                        Panel container = new Panel
                        {
                            Dock = DockStyle.Fill,
                            BorderStyle = BorderStyle.FixedSingle,
                            BackColor = Color.Black
                        };

                        PictureBox pb = new PictureBox
                        {
                            Dock = DockStyle.Fill,
                            BackColor = Color.Black,
                            SizeMode = PictureBoxSizeMode.Zoom,
                            Margin = new Padding(0),
                            Padding = new Padding(0)
                        };

                        int idx = index; // capture

                        pb.MouseMove += (s, e) =>
                        {
                            try
                            {
                                if (zoomFactor == null || zoomCenter == null) return;
                                if (idx < 0 || idx >= zoomFactor.Length) return;

                                if (zoomFactor[idx] <= 1.01f) return;

                                var srcPt = PictureBoxPointToSource(pb, e.Location, OUT_W, OUT_H);
                                zoomCenter[idx] = srcPt;
                                ClampZoomCenter(idx);
                            }
                            catch { }
                        };

                        var slot = CreateSlotPlayer(_libVLC, pb, OUT_W, OUT_H, index);
                        slot.IsDisposing = false;

                        newSlots.Add(slot);
                        newPlayers.Add(slot.Player);

                        // --- Taskbar + buttons ---
                        Panel taskbarPanel = new Panel
                        {
                            Dock = DockStyle.Bottom,
                            Height = 30,
                            BackColor = Color.FromArgb(112, 112, 112)
                        };

                        FlowLayoutPanel buttonPanel = new FlowLayoutPanel
                        {
                            Dock = DockStyle.Fill,
                            FlowDirection = FlowDirection.LeftToRight,
                            WrapContents = false,
                            AutoSize = false,
                            Padding = new Padding(5, 2, 5, 2)
                        };
                        taskbarPanel.Controls.Add(buttonPanel);

                        string NoStreaming = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "NoStreaming", UserSession.UserCaptions);
                        Label infoLabel = new Label
                        {
                            Text = NoStreaming,
                            AutoSize = true,
                            ForeColor = Color.White,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 5, 5, 5),
                            Tag = index
                        };
                        buttonPanel.Controls.Add(infoLabel);
                        videoLabels.Add(infoLabel);

                        // Expand
                        string imagePathExpand = Path.Combine(Application.StartupPath, "Images", "fullscreen.png");
                        Button btnExpand = new Button
                        {
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2)
                        };
                        btnExpand.FlatAppearance.BorderSize = 0;
                        btnExpand.BackgroundImage = File.Exists(imagePathExpand) ? Image.FromFile(imagePathExpand) : SystemIcons.Information.ToBitmap();
                        buttonPanel.Controls.Add(btnExpand);
                        toolTip.SetToolTip(btnExpand, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Fullscreen", UserSession.UserCaptions));

                        // MinMax
                        string imagePathMinMax = Path.Combine(Application.StartupPath, "Images", "screen.png");
                        Button btnMinMax = new Button
                        {
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Visible = false
                        };
                        btnMinMax.FlatAppearance.BorderSize = 0;
                        btnMinMax.BackgroundImage = File.Exists(imagePathMinMax) ? Image.FromFile(imagePathMinMax) : SystemIcons.Information.ToBitmap();
                        buttonPanel.Controls.Add(btnMinMax);
                        toolTip.SetToolTip(btnMinMax, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "RestoretoGrid", UserSession.UserCaptions));

                        btnExpand.Tag = new Tuple<Panel, Button>(container, btnMinMax);
                        btnMinMax.Tag = new Tuple<Panel, Button>(container, btnExpand);
                        btnExpand.Click += BtnExpand_Click;
                        btnMinMax.Click += BtnMinMax_Click;

                        // Refresh
                        string imagePathRefresh = Path.Combine(Application.StartupPath, "Images", "refresh.png");
                        Button btnRefresh = new Button
                        {
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Tag = new Tuple<Panel, int>(container, index)
                        };
                        btnRefresh.FlatAppearance.BorderSize = 0;
                        btnRefresh.BackgroundImage = File.Exists(imagePathRefresh) ? Image.FromFile(imagePathRefresh) : SystemIcons.Information.ToBitmap();
                        toolTip.SetToolTip(btnRefresh, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnRefresh", UserSession.UserCaptions));

                        //toolTip.SetToolTip(btnRefresh, "Refresh");
                        btnRefresh.Click += BtnRefresh_Click;
                        buttonPanel.Controls.Add(btnRefresh);

                        // Record
                        string imagePathRecord = Path.Combine(Application.StartupPath, "Images", "record.png");
                        Button btnRecord = new Button
                        {
                            Name = $"btnRecord{index}",
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Tag = new Tuple<Panel, int>(container, index)
                        };
                        btnRecord.FlatAppearance.BorderSize = 0;
                        btnRecord.BackgroundImage = File.Exists(imagePathRecord) ? Image.FromFile(imagePathRecord) : SystemIcons.Information.ToBitmap();
                        toolTip.SetToolTip(btnRecord, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnRecord", UserSession.UserCaptions));

                      //  toolTip.SetToolTip(btnRecord, "Start Record");
                        btnRecord.Click += (s, e) => btnRecord_Click(s, e);
                        buttonPanel.Controls.Add(btnRecord);

                        // StopRecord
                        string imagePathStopRecord = Path.Combine(Application.StartupPath, "Images", "stoprecord.png");
                        Button btnStopRecord = new Button
                        {
                            Name = $"btnStopRecord{index}",
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Tag = new Tuple<Panel, int>(container, index)
                        };
                        btnStopRecord.FlatAppearance.BorderSize = 0;
                        btnStopRecord.BackgroundImage = File.Exists(imagePathStopRecord) ? Image.FromFile(imagePathStopRecord) : SystemIcons.Information.ToBitmap();
                        toolTip.SetToolTip(btnStopRecord, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnRecord", UserSession.UserCaptions));

                  //      toolTip.SetToolTip(btnStopRecord, "Stop Record");
                        btnStopRecord.Click += (s, e) => btnStopRecord_Click(s, e);
                        buttonPanel.Controls.Add(btnStopRecord);

                        // Restore record buttons for BOTH VLC + WEB
                        bool vlcRec = isRecording.TryGetValue(index, out bool rec) && rec;
                        bool webRec = _webIsRecording.TryGetValue(index, out bool wrec) && wrec;
                        bool currentlyRecording = vlcRec || webRec;

                        btnRecord.Visible = !currentlyRecording;
                        btnStopRecord.Visible = currentlyRecording;

                        // Detect
                        string imagePathDetect = Path.Combine(Application.StartupPath, "Images", "detect.png");
                        Button btnDetect = new Button
                        {
                            Name = $"btnDetect{index}",
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Tag = index
                        };
                        btnDetect.FlatAppearance.BorderSize = 0;
                        btnDetect.BackgroundImage = File.Exists(imagePathDetect) ? Image.FromFile(imagePathDetect) : SystemIcons.Information.ToBitmap();
                        toolTip.SetToolTip(btnDetect, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnDetect", UserSession.UserCaptions));

                  //      toolTip.SetToolTip(btnDetect, "Object Detection OFF");
                        btnDetect.Click += BtnDetect_Click;
                        buttonPanel.Controls.Add(btnDetect);

                        // Zoom +
                        string imagePathplus = Path.Combine(Application.StartupPath, "Images", "plus.png");
                        Button btnZoomPlus = new Button
                        {
                            Name = $"btnZoomPlus{index}",
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Tag = index
                        };
                        btnZoomPlus.FlatAppearance.BorderSize = 0;
                        btnZoomPlus.BackgroundImage = File.Exists(imagePathplus) ? Image.FromFile(imagePathplus) : SystemIcons.Information.ToBitmap();
                        toolTip.SetToolTip(btnZoomPlus, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnZoomPlus", UserSession.UserCaptions));

                      //  toolTip.SetToolTip(btnZoomPlus, "Zoom In");
                        btnZoomPlus.Click += (s, e) =>
                        {
                            int i = (int)((Button)s).Tag;
                            if (zoomFactor == null || zoomCenter == null) return;
                            if (i < 0 || i >= zoomFactor.Length) return;

                            zoomFactor[i] = Math.Min(6.0f, zoomFactor[i] + 0.25f);
                            if (zoomCenter[i] == PointF.Empty) zoomCenter[i] = new PointF(OUT_W / 2f, OUT_H / 2f);
                            isMagnified[i] = zoomFactor[i] > 1.01f; // optional
                            ClampZoomCenter(i);
                            ForceRedrawSlot(i);
                        };
                        buttonPanel.Controls.Add(btnZoomPlus);

                        // Zoom -
                        string imagePathminus = Path.Combine(Application.StartupPath, "Images", "minus.png");
                        Button btnZoomMinus = new Button
                        {
                            Name = $"btnZoomMinus{index}",
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Tag = index
                        };
                        btnZoomMinus.FlatAppearance.BorderSize = 0;
                        btnZoomMinus.BackgroundImage = File.Exists(imagePathminus) ? Image.FromFile(imagePathminus) : SystemIcons.Information.ToBitmap();
                        toolTip.SetToolTip(btnZoomMinus, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "btnZoomMinus", UserSession.UserCaptions));

                     //   toolTip.SetToolTip(btnZoomMinus, "Zoom Out");
                        btnZoomMinus.Click += (s, e) =>
                        {
                            int i = (int)((Button)s).Tag;
                            if (zoomFactor == null || zoomCenter == null) return;
                            if (i < 0 || i >= zoomFactor.Length) return;

                            zoomFactor[i] = Math.Max(1.0f, zoomFactor[i] - 0.25f);
                            isMagnified[i] = zoomFactor[i] > 1.01f; // optional
                            ClampZoomCenter(i);
                            ForceRedrawSlot(i);
                        };
                        buttonPanel.Controls.Add(btnZoomMinus);

                        // Close
                        string imagePathClose = Path.Combine(Application.StartupPath, "Images", "close.png");
                        Button btnClose = new Button
                        {
                            Size = new Size(30, 25),
                            FlatStyle = FlatStyle.Flat,
                            BackgroundImageLayout = ImageLayout.Stretch,
                            BackColor = Color.Transparent,
                            Margin = new Padding(5, 2, 5, 2),
                            Tag = index
                        };
                        btnClose.FlatAppearance.BorderSize = 0;
                        btnClose.BackgroundImage = File.Exists(imagePathClose) ? Image.FromFile(imagePathClose) : SystemIcons.Error.ToBitmap();
                        toolTip.SetToolTip(btnClose, ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "CloseStream", UserSession.UserCaptions));
                        btnClose.Click += BtnClose_Click;
                        buttonPanel.Controls.Add(btnClose);

                        // WebView2 per tile (reuse if possible)
                        WebView2 wv = null;

                        bool reuse =
                            prevWebViews != null &&
                            index < prevWebViews.Length &&
                            prevWebViews[index] != null &&
                            !prevWebViews[index].IsDisposed &&
                            prevIsWeb != null &&
                            index < prevIsWeb.Length &&
                            prevIsWeb[index] &&
                            prevWebUrls != null &&
                            index < prevWebUrls.Length &&
                            !string.IsNullOrEmpty(prevWebUrls[index]);

                        if (reuse)
                        {
                            wv = prevWebViews[index];
                            webReady[index] = (prevWebReady != null && index < prevWebReady.Length) ? prevWebReady[index] : false;
                        }
                        else
                        {
                            wv = new WebView2();
                            webReady[index] = false;
                        }

                        wv.Dock = DockStyle.Fill;
                        wv.Visible = false;
                        webViews[index] = wv;

                        // Add controls
                        container.Controls.Add(wv);
                        container.Controls.Add(pb);
                        container.Controls.Add(taskbarPanel);
                        taskbarPanel.BringToFront();

                        int row = index / cols;
                        int col = index % cols;
                        videoGrid.Controls.Add(container, col, row);

                        // store refs
                        slotButtonPanels[index] = buttonPanel;
                        btnExpandArr[index] = btnExpand;
                        btnMinMaxArr[index] = btnMinMax;
                        btnRefreshArr[index] = btnRefresh;
                        btnRecordArr[index] = btnRecord;
                        btnStopRecordArr[index] = btnStopRecord;
                        btnDetectArr[index] = btnDetect;
                        btnZoomInArr[index] = btnZoomPlus;
                        btnZoomOutArr[index] = btnZoomMinus;
                        btnCloseArr[index] = btnClose;
                        // also assign zoom/close arrays if you keep those blocks
                    }

                    lock (_slotsLock)
                    {
                        _slots.Clear();
                        _slots.AddRange(newSlots);
                    }

                    activePlayers.Clear();
                    activePlayers.AddRange(newPlayers);

                    // RESTORE TILES (WEB first, then VLC)
                    for (int i = 0; i < totalSlots; i++)
                    {
                        bool hasWeb = (isWebSlot != null && i < isWebSlot.Length && isWebSlot[i])
                                     && (webUrls != null && i < webUrls.Length && !string.IsNullOrEmpty(webUrls[i]));

                        if (hasWeb)
                        {
                            if (videoUrls != null && i < videoUrls.Length)
                                videoUrls[i] = null;

                            if (videoLabels != null && i < videoLabels.Count)
                                videoLabels[i].Text = (labelvalue != null && i < labelvalue.Length && !string.IsNullOrEmpty(labelvalue[i]))
                                    ? labelvalue[i]
                                    : "Web";

                            //  If web recording is ON, DO NOT reload the page
                            bool webRec = _webIsRecording.TryGetValue(i, out bool wr) && wr;

                            string vlcUrl = (videoUrls != null && i < videoUrls.Length) ? videoUrls[i] : null;
                            bool hasVlc = Uri.IsWellFormedUriString(vlcUrl, UriKind.Absolute);

                            if (webRec)
                            {
                                ShowExistingWebTileOnly(i);
                                SetWebTileButtons(i, true);     // <-- ADD THIS
                            }
                            else if (hasVlc)
                            {
                                SwitchSlotToWeb_NoAwait(i, webUrls[i]);
                                SetWebTileButtons(i, false);
                            }
                            else
                            {
                                // EMPTY slot
                                SetEmptyTileButtons(i);   // <-- IMPORTANT
                            }

                            continue;
                        }

                        // VLC restore
                        string source = (videoUrls != null && i < videoUrls.Length) ? videoUrls[i] : null;
                        string NoStreaming = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "NoStreaming", UserSession.UserCaptions);

                        if (!Uri.IsWellFormedUriString(source, UriKind.Absolute))
                        {
                            if (videoLabels != null && i < videoLabels.Count)
                                videoLabels[i].Text = NoStreaming;
                            continue;
                        }

                        var media = new Media(_libVLC, source, FromType.FromLocation);
                        media.AddOption(":rtsp-tcp");
                        media.AddOption(":network-caching=1000");
                        media.AddOption(":clock-jitter=0");
                        media.AddOption(":clock-synchro=0");
                        activeMedias.Add(media);

                        activePlayers[i].Play(media);

                        if (videoLabels != null && i < videoLabels.Count &&
                            labelvalue != null && i < labelvalue.Length)
                        {
                            videoLabels[i].Text = labelvalue[i];
                        }

                        lock (_watchdogLock)
                        {
                            if (!playerCameraMap.ContainsKey(activePlayers[i]))
                                playerCameraMap[activePlayers[i]] = i;
                        }
                        SetWebTileButtons(i, false);
                    }

                    zoomFactor = ResizeArray(zoomFactor, totalSlots);
                    zoomCenter = ResizeArray(zoomCenter, totalSlots);

                    for (int i = 0; i < totalSlots; i++)
                    {
                        if (zoomFactor[i] <= 0) zoomFactor[i] = 1.0f;
                        if (zoomCenter[i] == PointF.Empty) zoomCenter[i] = new PointF(OUT_W / 2f, OUT_H / 2f);
                    }

                    // Dispose old webviews that were NOT reused
                    try
                    {
                        if (prevWebViews != null)
                        {
                            for (int i = 0; i < prevWebViews.Length; i++)
                            {
                                var old = prevWebViews[i];
                                if (old == null || old.IsDisposed) continue;

                                bool reused = (webViews != null && i < webViews.Length && ReferenceEquals(webViews[i], old));
                                if (!reused)
                                {
                                    try { old.Dispose(); } catch { }
                                }
                            }
                        }
                        EnforceAllTileButtons();
                    }
                    catch { }
                }
                finally
                {
                    videoGrid.ResumeLayout(true);
                }

                _isChangingGrid = false;
                InitStreamWatchdog();
            }
            catch (Exception ex)
            {
                _isChangingGrid = false;
                new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer)
                    .LogError("LiveDetails_SetVideoGrid " + ex.Message);
            }
        }
        private void SetWebTileButtons(int index, bool isWeb)
        {
            if (index < 0) return;

            void ui()
            {
                void Set(Button[] arr, bool visible)
                {
                    if (arr == null || index >= arr.Length) return;
                    if (arr[index] != null) arr[index].Visible = visible;
                }

                // Always visible
                Set(btnExpandArr, true);
                Set(btnCloseArr, true);

                // MinMax only when expanded (your expand logic controls it)
                if (btnMinMaxArr != null && index < btnMinMaxArr.Length && btnMinMaxArr[index] != null)
                    btnMinMaxArr[index].Visible = false;

                if (isWeb)
                {
                    // WEB: hide all except Expand/Close/Record/Stop
                    Set(btnMagnifyArr, false);
                    Set(btnRefreshArr, false);
                    Set(btnDetectArr, false);
                    Set(btnZoomInArr, false);
                    Set(btnZoomOutArr, false);

                    bool webRec = _webIsRecording.TryGetValue(index, out bool wr) && wr;
                    Set(btnRecordArr, !webRec);
                    Set(btnStopRecordArr, webRec);
                }
                else
                {
                    // VLC: show normal buttons
                    Set(btnMagnifyArr, true);
                    Set(btnRefreshArr, true);
                    Set(btnDetectArr, true);
                    Set(btnZoomInArr, true);
                    Set(btnZoomOutArr, true);

                    bool vlcRec = (isRecording != null && isRecording.TryGetValue(index, out bool r) && r);
                    Set(btnRecordArr, !vlcRec);
                    Set(btnStopRecordArr, vlcRec);
                }
            }

            if (InvokeRequired) Invoke((Action)ui);
            else ui();
        }
        private void EnforceAllTileButtons()
        {
            if (btnDetectArr == null) return;

            for (int i = 0; i < btnDetectArr.Length; i++)
            {
                bool web = isWebSlot != null && i < isWebSlot.Length && isWebSlot[i];
                SetWebTileButtons(i, web);
            }
        }

        private static T[] ResizeArray<T>(T[] src, int newSize)
        {
            var dst = new T[newSize];
            if (src == null) return dst;
            Array.Copy(src, dst, Math.Min(src.Length, newSize));
            return dst;
        }
        private void SwitchSlotToWeb_NoAwait(int index, string url)
        {
            try
            {
                // If already recording in this WEB slot, DO NOT navigate/reload.
                bool webRec = _webIsRecording.TryGetValue(index, out bool wr) && wr;
                if (webRec)
                {
                    // just show current WebView, keep recording
                    this.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            if (IsDisposed || Disposing) return;

                            if (isWebSlot != null && index < isWebSlot.Length) isWebSlot[index] = true;

                            var wv = webViews?[index];
                            if (wv != null && !wv.IsDisposed) wv.Visible = true;

                            var pb = GetTilePictureBox(index);
                            if (pb != null) pb.Visible = false;
                            wv.Visible = true;
                            pb.Visible = false;
                            // WEB mode buttons (Expand+Close+Record/Stop)
                            SetWebTileButtons(index, true);
                        }
                        catch { }
                    }));
                    return;
                }

                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (IsDisposed || Disposing) return;
                        await Task.Delay(50);

                        if (IsDisposed || Disposing) return;
                        this.BeginInvoke(new Action(async () =>
                        {
                            try
                            {
                                if (IsDisposed || Disposing) return;
                                await SwitchSlotToWebAsync(index, url);

                                // ensure web-only buttons after switch
                                SetWebTileButtons(index, false);
                            }
                            catch { }
                        }));
                    }
                    catch { }
                });
            }
            catch { }
        }
        // --- Stream Freeze Watchdog Process ---
        private System.Windows.Forms.Timer streamWatchdog;
        private Dictionary<MediaPlayer, long> lastTimestamp = new Dictionary<MediaPlayer, long>();
        private Dictionary<MediaPlayer, int> freezeCounter = new Dictionary<MediaPlayer, int>();
        private Dictionary<MediaPlayer, int> playerCameraMap = new Dictionary<MediaPlayer, int>(); // NEW
        private Task RestartPlayer(MediaPlayer player)
        {
            var token = _restartCts.Token;

            return Task.Run(() =>
            {
                try
                {
                    if (token.IsCancellationRequested) return;
                    if (_isChangingGrid) return;
                    if (player == null) return;

                    int index;

                    lock (_watchdogLock)
                    {
                        if (!playerCameraMap.TryGetValue(player, out index))
                            return; //  player already removed
                    }

                    if (_isChangingGrid) return;

                    if (videoUrls == null || index < 0 || index >= videoUrls.Length)
                        return;

                    string url = videoUrls[index];
                    if (string.IsNullOrEmpty(url)) return;

                    // UI thread safe
                    if (IsDisposed || Disposing) return;

                    this.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            if (token.IsCancellationRequested) return;
                            if (_isChangingGrid) return;
                            if (IsDisposed || Disposing) return;

                            // player may be disposed at this point
                            try { player.Stop(); } catch { }

                            var media = new Media(_libVLC, url, FromType.FromLocation);
                            media.AddOption(":rtsp-tcp");
                            media.AddOption(":network-caching=800");
                            media.AddOption(":clock-jitter=0");
                            media.AddOption(":clock-synchro=0");

                            player.Play(media);
                            try { player.Time = 0; } catch { }
                        }
                        catch { }
                    }));
                }
                catch { }
            });
        }
        private async void StreamWatchdog_Tick(object sender, EventArgs e)
        {
            if (_isChangingGrid) return; //  skip during grid change

            List<KeyValuePair<MediaPlayer, int>> snapshot;

            lock (_watchdogLock)
            {
                snapshot = playerCameraMap.ToList(); //  snapshot prevents "collection modified" crash
            }

            foreach (var kv in snapshot)
            {
                if (_isChangingGrid) return;

                MediaPlayer player = kv.Key;
                int index = kv.Value;

                if (videoUrls == null || index < 0 || index >= videoUrls.Length || string.IsNullOrEmpty(videoUrls[index]))
                    continue;

                if (!IsPlayerValid(player))
                    continue;

                long now;
                try { now = player.Time; }
                catch { continue; }

                lock (_watchdogLock)
                {
                    if (!lastTimestamp.ContainsKey(player))
                    {
                        lastTimestamp[player] = now;
                        freezeCounter[player] = 0;
                        continue;
                    }

                    long prev = lastTimestamp[player];

                    if (now == prev)
                    {
                        freezeCounter[player]++;

                        if (freezeCounter[player] >= 3)
                        {
                            freezeCounter[player] = 0;

                            if (!_isChangingGrid)
                                _ = RestartPlayer(player);
                        }

                    }
                    else
                    {
                        freezeCounter[player] = 0;
                    }

                    lastTimestamp[player] = now;
                }
            }
        }
        private bool IsPlayerValid(MediaPlayer p)
        {
            try
            {
                if (p == null) return false;
                var st = p.State;
                return st != VLCState.Stopped && st != VLCState.Ended && st != VLCState.Error;
            }
            catch
            {
                return false;
            }
        }
        private readonly object _watchdogLock = new object();
        private void StopWatchdog()
        {
            try
            {
                if (this.IsDisposed) return;
                try
                {
                    if (this.InvokeRequired)
                    {
                        try { this.BeginInvoke(new Action(StopWatchdog)); } catch { }
                        return;
                    }

                    // stop timer FIRST
                    if (streamWatchdog != null)
                    {
                        try { streamWatchdog.Stop(); } catch { }
                        try { streamWatchdog.Tick -= StreamWatchdog_Tick; } catch { }
                        try { streamWatchdog.Dispose(); } catch { }
                        streamWatchdog = null;
                    }
                }
                catch (Exception ex)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    MessageBox.Show(ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                    //MessageBox.Show(ex.ToString());
                }

                // cancel restart tasks (important)
                try
                {
                    _restartCts?.Cancel();
                    _restartCts?.Dispose();
                }
                catch { }
                _restartCts = new CancellationTokenSource();

                // clear maps safely
                lock (_watchdogLock)
                {
                    playerCameraMap.Clear();
                    lastTimestamp.Clear();
                    freezeCounter.Clear();
                }
            }
            catch { }
        }
        private void InitStreamWatchdog()
        {
            try
            {
                if (streamWatchdog != null) return; // already running

                streamWatchdog = new Timer();
                streamWatchdog.Interval = 2000;
                streamWatchdog.Tick += StreamWatchdog_Tick;
                streamWatchdog.Start();
            }
            catch { }
        }
        private void StopStreamCheckTimer()
        {
            try
            {
                if (streamCheckTimer != null)
                {
                    streamCheckTimer.Stop();
                    streamCheckTimer.Dispose();
                    streamCheckTimer = null;
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_StopStreamCheckTimer :" + ex.Message}");
            }
        }
        // --- Stream Freeze Watchdog Process---
        private void LiveDetails_Load(object sender, EventArgs e)
        {
            try
            {
                treeView1.DrawMode = TreeViewDrawMode.OwnerDrawText;
                this.FormClosing += LiveDetails_FormClosing;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_Load :" + ex.Message}");
            }
        }
        private void LiveDetails_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                //DisposeSlots();
                _slots.Clear();

                try { _yolo?.Dispose(); } catch { }
                _yolo = null;
                StopWatchdog();
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
                StopStreamCheckTimer();

                if (ffmpegProcesses != null && ffmpegProcesses.Count > 0)
                {
                    foreach (var kvp in ffmpegProcesses.Values)
                    {
                        try
                        {
                            if (kvp != null && !kvp.HasExited)
                            {
                                kvp.Kill();
                                kvp.WaitForExit(2000);
                            }
                        }
                        catch { /* ignore individual errors */ }
                    }

                    ffmpegProcesses.Clear();
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_FormClosing :" + ex.Message}");
            }

        }
        // ---Check Stream live or Offline Process---
        private async Task<bool> CheckIfStreamIsLive(string rtspUrl, int timeoutSeconds = 5)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                string ip = string.Empty;
                if (rtspUrl.ToUpper().Contains("RTSP"))
                {
                    string url = rtspUrl;
                    Uri uri = new Uri(url);
                    ip = uri.Host;   // → "192.168.1.117"
                }

                int timeoutMs = 2000;
                using (Ping ping = new Ping())
                {
                    PingReply reply = await ping.SendPingAsync(ip, timeoutMs);
                    return reply.Status == IPStatus.Success;
                }
            }

            catch (Exception ex)
            {
                commonService.LogError($"{"LiveDetails_CheckIfStreamIsLive:" + ex.Message}");
                return false;
            }
        }
        private async Task<bool> CheckIfWebStreamIsLive(string serverUrl, string streamId, string password, int timeoutMs = 3000)
        {
            using (var cts = new CancellationTokenSource(timeoutMs))
            using (var ws = new ClientWebSocket())
            {
                try
                {
                    await ws.ConnectAsync(new Uri(serverUrl), cts.Token);

                    // register as viewer (same as your JS)
                    var reg = new
                    {
                        type = "register",
                        role = "viewer",
                        streamId = streamId,
                        password = password
                    };

                    string json = System.Text.Json.JsonSerializer.Serialize(reg);
                    byte[] sendBytes = Encoding.UTF8.GetBytes(json);
                    await ws.SendAsync(new ArraySegment<byte>(sendBytes), WebSocketMessageType.Text, true, cts.Token);

                    // wait for response (registered / error)
                    var buffer = new byte[8192];
                    var sb = new StringBuilder();

                    while (!cts.IsCancellationRequested)
                    {
                        sb.Clear();
                        WebSocketReceiveResult result;

                        do
                        {
                            result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                            if (result.MessageType == WebSocketMessageType.Close) return false;

                            sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                        }
                        while (!result.EndOfMessage);

                        string msgText = sb.ToString();

                        // parse response
                        using (var doc = System.Text.Json.JsonDocument.Parse(msgText))
                        {
                            var root = doc.RootElement;
                            string type = root.GetProperty("type").GetString();

                            if (type == "registered")
                            {
                                int publisherCount = 0;
                                if (root.TryGetProperty("publisherCount", out var pc))
                                    publisherCount = pc.GetInt32();

                                return publisherCount > 0;
                            }

                            if (type == "stream-available")
                                return true;

                            if (type == "error")
                                return false;
                        }
                    }
                }
                catch
                {
                    return false;
                }
            }
            return false;
        }
        private async Task CheckAndUpdateStreamsAsync(CancellationToken token)
        {
            try
            {
                AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                for (int i = 0; i < checkList.Count; i++)
                {
                    token.ThrowIfCancellationRequested();

                    var index = i;
                    var item = checkList[index];

                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            if (token.IsCancellationRequested) return;

                            bool isLive = false;

                            // ===================== WEB (DeviceTypeID == 11) =====================
                            if (item.deviceTypeID == 11)
                            {
                                var deviceItemInfo = _commonService.GetDeviceItemInfo(item.deviceItemID);

                                XElement liveDetails = XElement.Parse(deviceItemInfo?.LiveDetails);
                                string serverUrl = liveDetails.Element("SignalServer")?.Value;
                                string streamId = liveDetails.Element("StreamId")?.Value;
                                string password = liveDetails.Element("Password")?.Value;

                                //string streamId = "PBNRKR56246F400", password = "Aegent@123", serverUrl = "wss://aegentapp.moonbeta.com/ws";
                                //if (TryGetWebStreamInfo(item.liveDetails, out streamId, out password, out serverUrl))
                                if (streamId != "" && password != "" && serverUrl != "")
                                {
                                    isLive = await CheckIfWebStreamIsLive(serverUrl, streamId, password);
                                }
                                else
                                {
                                    isLive = false; // no streamId = offline/unknown
                                }
                            }
                            // ===================== VLC / RTSP =====================
                            else
                            {
                                isLive = await CheckIfStreamIsLive(item.rtspUrl);
                            }

                            if (token.IsCancellationRequested) return;

                            if (isLive != item.isLive)
                            {
                                if (!IsDisposed && !Disposing)
                                {
                                    string Live = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Live", UserSession.UserCaptions);
                                    string Offline = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Offline", UserSession.UserCaptions);

                                    this.Invoke((MethodInvoker)(() =>
                                    {
                                        item.node.Text = isLive
                                            ? $"{item.deviceName}  " + Live
                                            : $"{item.deviceName}  " + Offline;

                                        treeView1.Invalidate();
                                    }));
                                }

                                // update tuple (keep liveDetails)
                                checkList[index] = (item.node, item.rtspUrl, item.deviceName, isLive, item.deviceItemID, item.deviceTypeID);

                            }
                        }
                        catch
                        {
                            // optional log
                        }
                    }, token);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when closing
            }
            catch (Exception ex)
            {
                new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer)
                    .LogError("LiveDetails_CheckAndUpdateStreamsAsync " + ex.Message);
            }
        }
        private void StartStreamCheckTimer()
        {
            if (streamCheckTimer != null)
            {
                streamCheckTimer.Stop();
                streamCheckTimer.Dispose();
            }

            streamCheckTimer = new System.Windows.Forms.Timer();
            streamCheckTimer.Interval = 10000; // 10 seconds
            streamCheckTimer.Tick += async (sender, e) =>
            {
                if (_cancellationTokenSource != null)
                    await CheckAndUpdateStreamsAsync(_cancellationTokenSource.Token);
            };
            streamCheckTimer.Start();
        }
        private async void LoadTreeView(int customerID)
        {
            if (isLoading) return;
            isLoading = true;
            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                treeView1.Nodes.Clear();
                treeView1.ImageList = imageList2;

                int DeviceGroup = Convert.ToInt32(AegentConstants.DeviceGroup);
                int CustomerID = UserSession.CustomerID;
                int UserID = UserSession.UserID;

                var groups = _commonService.GetGroupsByType(DeviceGroup, CustomerID);
                var devices = _commonService.GetLiveDevices(customerID, UserID);

                checkList = new List<(TreeNode, string, string, bool, int, int)>();
                foreach (var group in groups)
                {
                    var groupDevices = devices.Where(d => d.GroupID == group.GroupID).ToList();

                    if (groupDevices.Any())
                    {
                        TreeNode groupNode = new TreeNode(group.GroupName)
                        {
                            Tag = group.GroupID,
                            ImageIndex = 2,
                            SelectedImageIndex = 2
                        };

                        foreach (var device in groupDevices)
                        {
                            var deviceItemInfo = _commonService.GetDeviceItemInfo(device.DeviceItemID);
                            bool isLiveFeed = deviceItemInfo?.IsLiveFeed ?? false;

                            int dt = Convert.ToInt32(deviceItemInfo.DeviceTypeID);
                            string ld = deviceItemInfo.LiveDetails;
                            string rtspUrl = string.Empty;
                            if (dt != 11)
                            {
                                rtspUrl = ExtractRtspUrl(deviceItemInfo?.LiveDetails);
                            }



                            int imageIndex = isLiveFeed ? 0 : 1;
                            string Checking = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Checking", UserSession.UserCaptions);
                            TreeNode deviceNode = new TreeNode($"{device.DeviceName}  " + Checking)
                            {
                                Tag = device.DeviceItemID,
                                ImageIndex = imageIndex,
                                SelectedImageIndex = imageIndex
                            };

                            groupNode.Nodes.Add(deviceNode);
                            if (deviceItemInfo != null)
                            {
                                //int dt = Convert.ToInt32(deviceItemInfo.DeviceTypeID);
                                //string ld = deviceItemInfo.LiveDetails;

                                if (dt == 11)
                                {
                                    // web device: no rtsp needed
                                    checkList.Add((deviceNode, "", device.DeviceName, false, Convert.ToInt32(deviceItemInfo.DeviceItemID), Convert.ToInt32(deviceItemInfo.DeviceTypeID)));
                                }
                                else if (!string.IsNullOrEmpty(rtspUrl))
                                {
                                    checkList.Add((deviceNode, rtspUrl, device.DeviceName, false, Convert.ToInt32(deviceItemInfo.DeviceItemID), Convert.ToInt32(deviceItemInfo.DeviceTypeID)));
                                }
                            }

                            if (!string.IsNullOrEmpty(rtspUrl))
                            {
                                checkList.Add((deviceNode, rtspUrl, device.DeviceName, false, Convert.ToInt32(deviceItemInfo.DeviceItemID), Convert.ToInt32(deviceItemInfo.DeviceTypeID)));
                            }
                            else
                                deviceNode.Text = $"{device.DeviceName}";
                        }
                        treeView1.Nodes.Add(groupNode);
                    }
                }

                treeView1.ExpandAll();

                for (int i = 0; i < checkList.Count; i++)
                {
                    var index = i;
                    var item = checkList[index];
                    _ = Task.Run(async () =>
                    {
                        bool isLive = false;

                        if (item.deviceTypeID == 11)
                        {
                            var deviceItemInfo = _commonService.GetDeviceItemInfo(item.deviceItemID);

                            XElement liveDetails = XElement.Parse(deviceItemInfo?.LiveDetails);
                            string serverUrl = liveDetails.Element("SignalServer")?.Value;
                            string streamId = liveDetails.Element("StreamId")?.Value;
                            string password = liveDetails.Element("Password")?.Value;
                            //  string streamId = "PBNRKR56246F400", password = "Aegent@123", serverUrl = "wss://aegentapp.moonbeta.com/ws";
                            //if (TryGetWebStreamInfo(item.liveDetails, out streamId, out password, out serverUrl))
                            if (streamId != "" && password != "" && serverUrl != "")
                            {
                                isLive = await CheckIfWebStreamIsLive(serverUrl, streamId, password);
                            }
                            else
                            {
                                isLive = false; // no streamId = offline/unknown
                            }
                        }
                        else
                        {
                            isLive = await CheckIfStreamIsLive(item.rtspUrl);
                        }

                        string Live = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Live", UserSession.UserCaptions);
                        string Offline = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Offline", UserSession.UserCaptions);

                        this.Invoke((MethodInvoker)(() =>
                        {
                            item.node.Text = isLive
                                ? $"{item.deviceName}   " + Live
                                : $"{item.deviceName}  " + Offline;

                            treeView1.Invalidate();
                        }));
                    });


                }
                StartStreamCheckTimer();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_LoadTreeView" + ex.Message}");
            }
            finally
            {
                isLoading = false;
            }
        }
        // ---Check Stream live or Offline Process---
        private void TreeView1_DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            try
            {
                AegentBusinessAccess _commonService = new AegentBusinessAccess(
                  UserSession.isLocalServer,
                  UserSession.isRemoteServer,
                  UserSession.isHybridServer);
                string text = e.Node.Text;
                Font defaultFont = e.Node.NodeFont ?? e.Node.TreeView.Font;
                Brush textBrush = Brushes.Black;
                Brush liveTextBrush = Brushes.White; // "LIVE" text in white
                Brush liveBackgroundBrush = Brushes.Red; // "LIVE" background in red

                e.Graphics.FillRectangle(SystemBrushes.Window, e.Bounds); // Clear background
                string Live = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Live", UserSession.UserCaptions);
                int liveIndex = text.IndexOf(Live);
                if (liveIndex >= 0)
                {
                    // Measure text parts
                    string beforeLive = text.Substring(0, liveIndex);
                    SizeF beforeSize = e.Graphics.MeasureString(beforeLive, defaultFont);

                    // Draw text before "LIVE"
                    e.Graphics.DrawString(beforeLive, defaultFont, textBrush, e.Bounds.Location);

                    // Measure "LIVE"
                    SizeF liveSize = e.Graphics.MeasureString(" Live ", defaultFont);
                    Rectangle liveRect = new Rectangle(
                        e.Bounds.Left + (int)beforeSize.Width, e.Bounds.Top,
                        (int)liveSize.Width, e.Bounds.Height);

                    // Draw red background for "LIVE"
                    e.Graphics.FillRectangle(liveBackgroundBrush, liveRect);

                    // Draw "LIVE" in white
                    e.Graphics.DrawString("Live", new Font(defaultFont, FontStyle.Bold), liveTextBrush, liveRect.Location);

                    // Draw text after "LIVE" (if any)
                    string afterLive = text.Substring(liveIndex + 4);
                    if (!string.IsNullOrEmpty(afterLive))
                    {
                        SizeF liveSizeAgain = e.Graphics.MeasureString(Live, defaultFont);
                        System.Drawing.Point afterLivePosition = new System.Drawing.Point(e.Bounds.Left + (int)beforeSize.Width + (int)liveSizeAgain.Width, e.Bounds.Top);
                        e.Graphics.DrawString(afterLive, defaultFont, textBrush, afterLivePosition);
                    }
                }
                else
                {
                    // Normal text drawing if "LIVE" is not present
                    e.Graphics.DrawString(text, defaultFont, textBrush, e.Bounds.Location);
                }

                e.DrawDefault = false; // Prevent default rendering
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_TreeView1_DrawNode" + ex.Message}");
            }

        }
        private async void TreeView1_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            try
            {
                if (e.Node != null && e.Node.Level == 1 && e.Node.Tag is int deviceItemID)
                {
                    AegentBusinessAccess _commonService = new AegentBusinessAccess(
                        UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                    string AlertCaption = string.Empty;
                    var deviceItemInfo = _commonService.GetDeviceItemInfo(deviceItemID);
                    bool isLiveFeed = deviceItemInfo?.IsLiveFeed ?? false;

                    string Streaming = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "Streaming", UserSession.UserCaptions);

                    // ========================= WEB DEVICE =========================
                    if (deviceItemInfo != null && deviceItemInfo.DeviceTypeID == 11)
                    {
                        bool isAlreadyAdded = labelvalue != null &&
                            labelvalue.Any(val => val != null && val.Contains($"{deviceItemInfo?.DeviceName} " + Streaming));

                        if (isAlreadyAdded)
                        {
                            string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "DeviceAlreadyAdd",
                                UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        // Find empty slot (both RTSP + WEB empty)
                        int targetIndex1 = -1;
                        int total = videoUrls?.Length ?? 0;

                        for (int i = 0; i < total; i++)
                        {
                            bool hasVlc = videoUrls != null && !string.IsNullOrEmpty(videoUrls[i]);
                            bool hasWeb = webUrls != null && !string.IsNullOrEmpty(webUrls[i]);
                            if (!hasVlc && !hasWeb)
                            {
                                targetIndex1 = i;
                                break;
                            }
                        }

                        if (targetIndex1 == -1)
                        {
                            string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoEmptySlot",
                              UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                            //MessageBox.Show("No empty slot available in current grid.", "Info",
                            //    MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }

                        if (isWebSlot != null && targetIndex1 < isWebSlot.Length) isWebSlot[targetIndex1] = true;

                        if (labelvalue != null && targetIndex1 < labelvalue.Length)
                            labelvalue[targetIndex1] = $"{deviceItemInfo?.DeviceName} " + Streaming;

                        if (deviceItemIds != null && targetIndex1 < deviceItemIds.Length)
                            deviceItemIds[targetIndex1] = deviceItemInfo.DeviceItemID;

                        //string url = "https://aegentapp.moonbeta.com";
                        string indexPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "index.html");
                        // values you want to pass
                        //string serverUrl = "wss://aegentapp.moonbeta.com/ws";
                        //string streamId = "PBNRKR56246F400";
                        //string password = "Aegent@123";

                        XElement liveDetails = XElement.Parse(deviceItemInfo?.LiveDetails);
                        string serverUrl = liveDetails.Element("SignalServer")?.Value;
                        string streamId = liveDetails.Element("StreamId")?.Value;
                        string password = liveDetails.Element("Password")?.Value;

                        if (string.IsNullOrEmpty(serverUrl) || string.IsNullOrEmpty(streamId) || string.IsNullOrEmpty(password))
                        {
                            string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ValidateFittServer",
                              UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            //MessageBox.Show("SignalServer / StreamId / Password cannot be blank. ", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        // IMPORTANT: URL-encode query values
                        string query =
                            $"?serverUrl={Uri.EscapeDataString(serverUrl)}" +
                            $"&streamId={Uri.EscapeDataString(streamId)}" +
                            $"&password={Uri.EscapeDataString(password)}";

                        string url = new Uri(indexPath).AbsoluteUri + query;

                        //string indexPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "index.html");
                        //string url = new Uri(indexPath).AbsoluteUri;

                        if (webUrls != null && targetIndex1 < webUrls.Length) webUrls[targetIndex1] = url;

                        if (videoLabels != null && targetIndex1 < videoLabels.Count)
                            videoLabels[targetIndex1].Text = $"{deviceItemInfo?.DeviceName}";

                        await SwitchSlotToWebAsync(targetIndex1, url);

                        bool IsLiveRecordfitt = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]);
                        if (IsLiveRecordfitt)
                        {
                            // arm: when JS reports stream_playing, it will auto start recording
                            _webAutoArmed[targetIndex1] = true;
                        }
                        else
                        {
                            _webAutoArmed[targetIndex1] = false;
                        }

                        return;
                    }

                    // ========================= VLC DEVICE =========================
                    if (!isLiveFeed)
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "Nolivedetails",
                            UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string rtspUrl = ExtractRtspUrl(deviceItemInfo?.LiveDetails);
                    if (string.IsNullOrEmpty(rtspUrl))
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "LivestreamNotFound",
                            UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // prevent duplicate add
                    bool alreadyAddedVlc = labelvalue != null &&
                        labelvalue.Any(val => val != null && val.Contains($"{deviceItemInfo?.DeviceName} " + Streaming));

                    if (alreadyAddedVlc)
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "DeviceAlreadyAdd",
                            UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // Decide grid type (optional logic, kept as-is)
                    int camCount = videoUrls?.Count(url => !string.IsNullOrEmpty(url)) ?? 0;

                    if (camCount >= 1 && camCount < 4 && gridType == 1)
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ValidateFittServer",
                            UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        //MessageBox.Show("Multiple cameras detected.\nSwitching to 2×2 grid layout.",
                        //    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    else if (camCount >= 4 && camCount < 9 && gridType == 2)
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ValidateGridLayout4",
                         UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        //MessageBox.Show("More than 4 cameras detected.\nSwitching to 3×3 grid layout.",
                        //    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    else if (camCount >= 9)
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ValidateGridLayout9",
                      UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        //MessageBox.Show("Maximum supported grid is 3×3 (9 cameras). Extra streams will be ignored.",
                        //    "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // IMPORTANT: Find truly empty slot (NOT web slot)
                    int targetIndex = -1;
                    int totalSlots = videoUrls?.Length ?? 0;

                    for (int i = 0; i < totalSlots; i++)
                    {
                        bool hasVlc = videoUrls != null && !string.IsNullOrEmpty(videoUrls[i]);
                        bool hasWeb = webUrls != null && !string.IsNullOrEmpty(webUrls[i]);

                        if (!hasVlc && !hasWeb)
                        {
                            targetIndex = i;
                            break;
                        }
                    }

                    if (targetIndex == -1)
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoEmptySlot",
                     UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        //MessageBox.Show("No empty slot available in current grid.", "Info",
                        //    MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    // if previously web (extra safety), force tile back to VLC visuals
                    SwitchSlotToVlc(targetIndex);

                    videoUrls[targetIndex] = rtspUrl;
                    if (labelvalue != null && targetIndex < labelvalue.Length)
                        labelvalue[targetIndex] = $"{deviceItemInfo?.DeviceName} " + Streaming;

                    if (deviceItemIds != null && targetIndex < deviceItemIds.Length)
                        deviceItemIds[targetIndex] = deviceItemInfo.DeviceItemID;

                    if (isMagnified != null && targetIndex < isMagnified.Length)
                        isMagnified[targetIndex] = false;

                    // P3000 special devices
                    if (deviceItemInfo.DeviceTypeID == 13 || deviceItemInfo.DeviceTypeID == 83)
                    {
                        string ip = ExtractP3000RtspUrl(deviceItemInfo?.LiveDetails);
                        if (string.IsNullOrEmpty(ip))
                        {
                            string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "LivestreamNotFound",
                                UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        ConfigureRtsp(ip);
                    }

                    // play on callback player
                    if (targetIndex < activePlayers.Count && targetIndex < videoUrls.Length)
                    {
                        string source = videoUrls[targetIndex];
                        if (Uri.IsWellFormedUriString(source, UriKind.Absolute))
                        {
                            //var player = activePlayers[targetIndex];

                            // Ensure the slot/player exists (Close should not dispose, but extra safety)
                            if (activePlayers == null || targetIndex >= activePlayers.Count || activePlayers[targetIndex] == null)
                            {
                                // rebuild missing player only if somehow null
                                EnsureVlcSlotExists(targetIndex);
                            }

                            var player = (activePlayers != null && targetIndex < activePlayers.Count) ? activePlayers[targetIndex] : null;
                            if (player == null)
                            {
                                string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ValidatePlayerSlot",UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(alertMessage + $"{targetIndex + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                                //MessageBox.Show($"Player not ready for slot {targetIndex + 1}.", "Error",
                                //    MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }


                            var media = new Media(_libVLC, source, FromType.FromLocation);
                            media.AddOption(":rtsp-tcp");
                            media.AddOption(":network-caching=1000");
                            media.AddOption(":clock-jitter=0");
                            media.AddOption(":clock-synchro=0");

                            activeMedias.Add(media);
                            player.Play(media);
                            try { player.Time = 0; } catch { }
                            lock (_watchdogLock)
                            {
                                if (!playerCameraMap.ContainsKey(player))
                                    playerCameraMap[player] = targetIndex;
                            }

                            if (videoLabels != null && targetIndex < videoLabels.Count)
                                videoLabels[targetIndex].Text = $"{deviceItemInfo?.DeviceName} " + Streaming;
                        }
                    }

                    bool IsLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]);
                    if (IsLiveRecord)
                    {
                        StartCameraRecording(targetIndex, Convert.ToInt32(deviceItemInfo.DeviceTypeID));
                    }


                    InitStreamWatchdog();
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(
                    UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                commonService.LogError($"{"LiveDetails_TreeView1_NodeMouseDoubleClick" + ex.Message}");
            }
        }
        private void EnsureVlcSlotExists(int index)
        {
            try
            {
                if (index < 0) return;

                lock (_slotsLock)
                {
                    while (_slots.Count <= index) _slots.Add(null);

                    if (_slots[index] != null && _slots[index].Player != null)
                    {
                        while (activePlayers.Count <= index) activePlayers.Add(null);
                        activePlayers[index] = _slots[index].Player;
                        return;
                    }

                    var pb = GetTilePictureBox(index);
                    if (pb == null) return;

                    var slot = CreateSlotPlayer(_libVLC, pb, OUT_W, OUT_H, index);
                    slot.IsDisposing = false;
                    _slots[index] = slot;

                    while (activePlayers.Count <= index) activePlayers.Add(null);
                    activePlayers[index] = slot.Player;
                }
            }
            catch { }
        }
        private PointF PictureBoxPointToSource(PictureBox pb, Point clientPt, int srcW, int srcH)
        {
            // Because you render a bitmap of size OUT_W x OUT_H into pb (Zoom mode),
            // we map mouse position over the drawn image area.
            if (pb == null) return new PointF(srcW / 2f, srcH / 2f);

            Rectangle rc = pb.ClientRectangle;
            if (rc.Width <= 0 || rc.Height <= 0) return new PointF(srcW / 2f, srcH / 2f);

            // SizeMode.Zoom mapping
            float imgAspect = (float)srcW / srcH;
            float boxAspect = (float)rc.Width / rc.Height;

            float drawW, drawH, offX, offY;

            if (boxAspect > imgAspect)
            {
                // letterbox left/right
                drawH = rc.Height;
                drawW = drawH * imgAspect;
                offX = (rc.Width - drawW) / 2f;
                offY = 0;
            }
            else
            {
                // letterbox top/bottom
                drawW = rc.Width;
                drawH = drawW / imgAspect;
                offX = 0;
                offY = (rc.Height - drawH) / 2f;
            }

            float x = clientPt.X - offX;
            float y = clientPt.Y - offY;

            // clamp within image region
            x = Math.Max(0, Math.Min(drawW, x));
            y = Math.Max(0, Math.Min(drawH, y));

            // map to source pixels
            float sx = (x / drawW) * srcW;
            float sy = (y / drawH) * srcH;

            return new PointF(sx, sy);
        }
        private class CameraSlot
        {
            public int Index;
            public LibVLCSharp.Shared.MediaPlayer Player;
            public PictureBox PictureBox;

            public byte[] Buffer;
            public GCHandle Handle;
            public IntPtr Ptr;

            public Bitmap Bitmap;
            public readonly object BmpLock = new object();

            public LibVLCSharp.Shared.MediaPlayer.LibVLCVideoLockCb LockCb;
            public LibVLCSharp.Shared.MediaPlayer.LibVLCVideoUnlockCb UnlockCb;
            public LibVLCSharp.Shared.MediaPlayer.LibVLCVideoDisplayCb DisplayCb;

            public long LastInferMs;
            public List<Detection> LastDets = new List<Detection>();

            // ADD THIS: object detection toggle per slot
            public volatile bool DetectEnabled = false;
            public volatile bool IsDisposing = false;

            // UI render coalescing/throttle (prevents BeginInvoke queue freeze on zoom)
            public int UiRenderPending = 0;
            public long LastUiRenderTicks = 0;
        }
        private class Detection
        {
            public OpenCvSharp.Rect Rect;
            public float Confidence;
            public int ClassId;
        }
        private CameraSlot CreateSlotPlayer(LibVLC lib, PictureBox pb, int w, int h, int index)
        {
            var slot = new CameraSlot();
            slot.Index = index;
            slot.PictureBox = pb;

            slot.Buffer = new byte[w * h * 4];
            slot.Handle = GCHandle.Alloc(slot.Buffer, GCHandleType.Pinned);
            slot.Ptr = slot.Handle.AddrOfPinnedObject();

            slot.Bitmap = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            pb.Image = slot.Bitmap;

            slot.Player = new LibVLCSharp.Shared.MediaPlayer(lib) { Mute = true };
            slot.Player.AspectRatio = "";
            slot.Player.Scale = 0;

            slot.LockCb = (opaque, planes) =>
            {
                try
                {
                    // IMPORTANT: Always provide a valid buffer pointer to VLC
                    if (planes != IntPtr.Zero && slot.Ptr != IntPtr.Zero)
                        Marshal.WriteIntPtr(planes, slot.Ptr);

                    // never block VLC; just return
                    return IntPtr.Zero;
                }
                catch
                {
                    return IntPtr.Zero;
                }
            };

            slot.DisplayCb = (opaque, picture) =>
            {
                try
                {
                    // During grid change/dispose: DO NOT do any UI / inference work
                    if (_isChangingGrid || slot.IsDisposing) return;

                    long now = Environment.TickCount;

                    if (slot.DetectEnabled && _yolo != null && now - slot.LastInferMs >= InferIntervalMs)
                    {
                        slot.LastInferMs = now;
                        slot.LastDets = RunYoloOnBuffer(slot.Buffer, w, h);
                    }

                    var pbLocal = slot.PictureBox;
                    if (pbLocal == null) return;
                    if (pbLocal.IsDisposed || !pbLocal.IsHandleCreated) return;

                    try
                    {
                        // Coalesce UI renders to avoid flooding the message queue (prevents freeze on zoom)
                        if (System.Threading.Interlocked.Exchange(ref slot.UiRenderPending, 1) == 1)
                            return;

                        pbLocal.BeginInvoke(new Action(() =>
                        {
                            try
                            {
                                if (_isChangingGrid || slot.IsDisposing) return;
                                if (pbLocal.IsDisposed || !pbLocal.IsHandleCreated) return;

                                // throttle to ~30 FPS
                                long _now = Environment.TickCount;
                                if (slot.LastUiRenderTicks != 0 && (_now - slot.LastUiRenderTicks) < 33)
                                    return;

                                slot.LastUiRenderTicks = _now;

                                RenderBufferWithBoxes_UI(slot, w, h);
                                pbLocal.Invalidate();
                            }
                            catch { }
                            finally
                            {
                                System.Threading.Interlocked.Exchange(ref slot.UiRenderPending, 0);
                            }
                        }));
                    }
                    catch { }
                }
                catch { }
            };





            slot.Player.SetVideoFormat("RV32", (uint)w, (uint)h, (uint)(w * 4));
            slot.Player.SetVideoCallbacks(slot.LockCb, slot.UnlockCb, slot.DisplayCb);

            return slot;
        }
        private void RenderBufferWithBoxes_UI(CameraSlot slot, int w, int h)
        {
            lock (slot.BmpLock)
            {
                // 1) Build a temp frame from raw buffer (source image)
                using (var frame = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    BitmapData srcData = null;
                    try
                    {
                        srcData = frame.LockBits(new Rectangle(0, 0, w, h),
                            ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

                        Marshal.Copy(slot.Buffer, 0, srcData.Scan0, slot.Buffer.Length);
                    }
                    finally
                    {
                        if (srcData != null) frame.UnlockBits(srcData);
                    }

                    // 2) Decide zoom
                    float factor = 1.0f;
                    if (zoomFactor != null && slot.Index >= 0 && slot.Index < zoomFactor.Length)
                        factor = zoomFactor[slot.Index];

                    if (factor < 1.0f) factor = 1.0f;

                    PointF center = new PointF(w / 2f, h / 2f);
                    if (zoomCenter != null && slot.Index >= 0 && slot.Index < zoomCenter.Length && zoomCenter[slot.Index] != PointF.Empty)
                        center = zoomCenter[slot.Index];

                    //bool doZoom =
                    //    (isMagnified != null && slot.Index >= 0 && slot.Index < isMagnified.Length && isMagnified[slot.Index])
                    //    || (factor > 1.01f);

                    bool doZoom = (factor > 1.01f);

                    // keep center within valid bounds
                    if (doZoom)
                        ClampZoomCenter(slot.Index);

                    // 3) Compute source crop rect (zoom window) in source coords
                    RectangleF srcRectF;
                    if (!doZoom)
                    {
                        srcRectF = new RectangleF(0, 0, w, h);
                        factor = 1.0f;
                    }
                    else
                    {
                        float cropW = w / factor;
                        float cropH = h / factor;

                        float left = center.X - cropW / 2f;
                        float top = center.Y - cropH / 2f;

                        // clamp crop
                        if (left < 0) left = 0;
                        if (top < 0) top = 0;
                        if (left + cropW > w) left = w - cropW;
                        if (top + cropH > h) top = h - cropH;

                        srcRectF = new RectangleF(left, top, cropW, cropH);
                    }

                    // 4) Draw zoomed (or normal) frame into destination bitmap
                    using (var g = Graphics.FromImage(slot.Bitmap))
                    {
                        g.Clear(Color.Black);

                        // High-speed rendering to keep UI responsive (especially when zooming)
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighSpeed;
                        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighSpeed;

                        // draw the cropped source to full destination
                        g.DrawImage(
                            frame,
                            new Rectangle(0, 0, w, h),                   // destination full
                            Rectangle.Round(srcRectF),                   // source crop
                            GraphicsUnit.Pixel
                        );

                        // 5) Draw boxes (mapped into destination)
                        if (slot.DetectEnabled && slot.LastDets != null && slot.LastDets.Count > 0)
                        {
                            using (var pen = new Pen(Color.Lime, 2))
                            {
                                foreach (var d in slot.LastDets)
                                {
                                    // map rect from source -> destination based on crop + factor
                                    var r = MapRectToZoom(d.Rect, srcRectF, factor);

                                    g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

                                    string name = (d.ClassId >= 0 && d.ClassId < _labels.Length)
                                        ? _labels[d.ClassId]
                                        : d.ClassId.ToString();

                                    g.DrawString($"{name} {d.Confidence:0.00}",
                                        SystemFonts.DefaultFont, Brushes.Yellow,
                                        r.X, Math.Max(0, r.Y - 18));
                                }
                            }
                        }
                    }
                }
            }
        }
        private static Rectangle MapRectToZoom(OpenCvSharp.Rect srcRect, RectangleF crop, float factor)
        {
            // Convert source rect into "cropped" coordinate space then scale to destination
            float x = (srcRect.X - crop.X) * factor;
            float y = (srcRect.Y - crop.Y) * factor;
            float w = srcRect.Width * factor;
            float h = srcRect.Height * factor;

            return Rectangle.Round(new RectangleF(x, y, w, h));
        }
        private List<Detection> RunYoloOnBuffer(byte[] bgraBytes, int w, int h)
        {
            unsafe
            {
                fixed (byte* p = bgraBytes)
                {
                    using (var bgra = Mat.FromPixelData(h, w, MatType.CV_8UC4, (IntPtr)p))
                    using (var bgr = new Mat())
                    {
                        Cv2.CvtColor(bgra, bgr, ColorConversionCodes.BGRA2BGR);
                        return DetectYolov8(bgr);
                    }
                }
            }
        }
        private List<Detection> DetectYolov8(Mat bgr)
        {
            var prep = Preprocess(bgr);
            var inputName = _yolo.InputMetadata.Keys.First();

            var inputs = new List<NamedOnnxValue>
                        {
                            NamedOnnxValue.CreateFromTensor(inputName, prep.Tensor)
                        };

            var dets = new List<Detection>(256);

            using (var results = _yolo.Run(inputs))
            {
                var t = results.First().AsTensor<float>();
                var dims = t.Dimensions.ToArray();
                if (dims.Length != 3 || dims[0] != 1) return new List<Detection>();

                bool chw;
                if (dims[1] == 84 || dims[1] == 85) chw = true;
                else if (dims[2] == 84 || dims[2] == 85) chw = false;
                else chw = (dims[1] < dims[2]);

                int features = chw ? dims[1] : dims[2];
                int count = chw ? dims[2] : dims[1];

                bool hasObj = (features == 85);
                int classStart = hasObj ? 5 : 4;
                int classCount = features - classStart;

                for (int i = 0; i < count; i++)
                {
                    float cx = chw ? t[0, 0, i] : t[0, i, 0];
                    float cy = chw ? t[0, 1, i] : t[0, i, 1];
                    float w = chw ? t[0, 2, i] : t[0, i, 2];
                    float h = chw ? t[0, 3, i] : t[0, i, 3];

                    float obj = hasObj ? (chw ? t[0, 4, i] : t[0, i, 4]) : 1f;

                    int bestId = -1;
                    float bestScore = 0f;

                    for (int c = 0; c < classCount; c++)
                    {
                        float s = chw ? t[0, classStart + c, i] : t[0, i, classStart + c];
                        if (s > bestScore) { bestScore = s; bestId = c; }
                    }

                    float conf = bestScore * obj;
                    if (conf < ConfTh) continue;

                    float x1 = (cx - w / 2 - prep.PadX) / prep.Scale;
                    float y1 = (cy - h / 2 - prep.PadY) / prep.Scale;
                    float x2 = (cx + w / 2 - prep.PadX) / prep.Scale;
                    float y2 = (cy + h / 2 - prep.PadY) / prep.Scale;

                    x1 = Clamp(x1, 0, bgr.Width - 1);
                    y1 = Clamp(y1, 0, bgr.Height - 1);
                    x2 = Clamp(x2, 0, bgr.Width - 1);
                    y2 = Clamp(y2, 0, bgr.Height - 1);

                    int rx = (int)x1;
                    int ry = (int)y1;
                    int rw = (int)(x2 - x1);
                    int rh = (int)(y2 - y1);
                    if (rw < 2 || rh < 2) continue;

                    dets.Add(new Detection
                    {
                        Rect = new OpenCvSharp.Rect(rx, ry, rw, rh),
                        Confidence = conf,
                        ClassId = bestId
                    });
                }
            }

            return ApplyNms(dets, NmsTh);
        }
        private (DenseTensor<float> Tensor, float Scale, float PadX, float PadY) Preprocess(Mat img)
        {
            float r = Math.Min((float)YoloW / img.Width, (float)YoloH / img.Height);
            int nw = (int)Math.Round(img.Width * r);
            int nh = (int)Math.Round(img.Height * r);

            int padX = (YoloW - nw) / 2;
            int padY = (YoloH - nh) / 2;

            using (var resized = new Mat())
            using (var canvas = new Mat(new OpenCvSharp.Size(YoloW, YoloH), MatType.CV_8UC3, Scalar.All(114)))
            using (var rgb = new Mat())
            {
                Cv2.Resize(img, resized, new OpenCvSharp.Size(nw, nh));
                resized.CopyTo(new Mat(canvas, new OpenCvSharp.Rect(padX, padY, nw, nh)));
                Cv2.CvtColor(canvas, rgb, ColorConversionCodes.BGR2RGB);

                var t = new DenseTensor<float>(new[] { 1, 3, YoloH, YoloW });

                for (int y = 0; y < YoloH; y++)
                    for (int x = 0; x < YoloW; x++)
                    {
                        Vec3b p = rgb.At<Vec3b>(y, x);
                        t[0, 0, y, x] = p.Item0 / 255f;
                        t[0, 1, y, x] = p.Item1 / 255f;
                        t[0, 2, y, x] = p.Item2 / 255f;
                    }

                return (t, r, padX, padY);
            }
        }
        private static List<Detection> ApplyNms(List<Detection> dets, float iouThreshold)
        {
            var result = new List<Detection>();
            var sorted = dets.OrderByDescending(d => d.Confidence).ToList();

            while (sorted.Count > 0)
            {
                var best = sorted[0];
                result.Add(best);
                sorted.RemoveAt(0);

                sorted = sorted.Where(d => IoU(best.Rect, d.Rect) < iouThreshold).ToList();
            }
            return result;
        }
        private static float IoU(OpenCvSharp.Rect a, OpenCvSharp.Rect b)
        {
            int x1 = Math.Max(a.X, b.X);
            int y1 = Math.Max(a.Y, b.Y);
            int x2 = Math.Min(a.X + a.Width, b.X + b.Width);
            int y2 = Math.Min(a.Y + a.Height, b.Y + b.Height);

            int interW = Math.Max(0, x2 - x1);
            int interH = Math.Max(0, y2 - y1);
            int inter = interW * interH;

            int areaA = a.Width * a.Height;
            int areaB = b.Width * b.Height;

            return inter <= 0 ? 0f : (float)inter / (areaA + areaB - inter);
        }
        private static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
        private void TreeView1_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (UserSession.UserType != 5)
            {
                if (e.Button == MouseButtons.Right)
                {
                    treeView1.SelectedNode = e.Node;
                    selectedNode = e.Node;
                    treeViewContextMenu.Show(Cursor.Position);
                }
            }
        }
        private void EditMenuItem_Click(object sender, EventArgs e)
        {
            if (selectedNode != null && selectedNode.Level == 1 && selectedNode.Tag is int deviceItemID)
            {
                selectedDeviceItemID = deviceItemID;
                DeviceRegistration editDeviceForm = new DeviceRegistration("EditDevice", deviceItemID, "", "");
                editDeviceForm.ShowDialog();
            }
            else if (selectedNode != null && selectedNode.Level == 0)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "SelectDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                selectedDeviceItemID = 0;
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ValidateUser", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private void StartAllStreams()
        {
            try
            {
                if (videoUrls == null || videoUrls.Length == 0) return;

                // Dispose old medias
                foreach (var media in activeMedias)
                    media?.Dispose();
                activeMedias.Clear();

                for (int i = 0; i < activePlayers.Count && i < videoUrls.Length; i++)
                {
                    // ===================== WEBVIEW2 (FITT360/WebRTC) =====================
                    if (isWebSlot != null && i < isWebSlot.Length && isWebSlot[i])
                    {
                        if (webUrls != null && i < webUrls.Length && !string.IsNullOrWhiteSpace(webUrls[i]))
                        {
                            int webIndex = i;
                            this.BeginInvoke(new Action(async () =>
                            {
                                await SwitchSlotToWebAsync(webIndex, webUrls[webIndex]);

                                bool isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]);
                                _webAutoArmed[webIndex] = isLiveRecord;
                            }));
                        }

                        continue;
                    }

                    string source = videoUrls[i];
                    if (!Uri.IsWellFormedUriString(source, UriKind.Absolute))
                        continue;

                    Uri uri = new Uri(source);
                    string objIp = uri.Host;

                    bool result = ConfigureRtsp(objIp);

                    var player = activePlayers[i];

                    // Clean up previous
                    try { player.Stop(); } catch { }

                    // Create new media with RTSP options
                    var media = new Media(_libVLC, source, FromType.FromLocation);
                    media.AddOption(":rtsp-tcp");                 // More stable than UDP
                    media.AddOption(":network-caching=1000");     // 1 second buffer
                    media.AddOption(":clock-jitter=0");           // Reduce jitter
                    media.AddOption(":clock-synchro=0");          // Avoid drift

                    activeMedias.Add(media);

                    // Attach restart handlers (important for RTSP drops)
                    player.EndReached += (s, e) => RestartStream(player, source);
                    player.EncounteredError += (s, e) => RestartStream(player, source);

                    // Play safely on UI thread
                    int idx = i;
                    this.BeginInvoke(new Action(() =>
                    {
                        player.Play(media);
                        try { player.Time = 0; } catch { }
                        // Update label
                        if (videoLabels != null && idx < videoLabels.Count)
                            videoLabels[idx].Text = labelvalue[idx];
                    }));




                    // Get deviceItemID for this slot
                    int deviceItemID = (deviceItemIds != null && idx < deviceItemIds.Length) ? deviceItemIds[idx] : -1;
                    if (deviceItemID == -1) return; // no device assigned to this slot

                    // Get device info
                    AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    var deviceItemInfo = _commonService.GetDeviceItemInfo(deviceItemID);
                    if (deviceItemInfo == null) return;
                    bool IsLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]);
                    if (IsLiveRecord)
                    {
                        StartCameraRecording(idx, Convert.ToInt32(deviceItemInfo.DeviceTypeID));
                        isRecording[idx] = true; // Save recording state
                    }

                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_StartAllStreams :" + ex.Message}");
            }


        }
        private void RestartStream(MediaPlayer player, string source)
        {
            try
            {
                this.BeginInvoke(new Action(() =>
                {
                    var media = new Media(_libVLC, source, FromType.FromLocation);
                    media.AddOption(":rtsp-tcp");
                    media.AddOption(":network-caching=1000");
                    media.AddOption(":clock-jitter=0");
                    media.AddOption(":clock-synchro=0");

                    activeMedias.Add(media);
                    player.Play(media);
                    try { player.Time = 0; } catch { }
                }));
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(
                    UserSession.isLocalServer,
                    UserSession.isRemoteServer,
                    UserSession.isHybridServer
                );
                commonService.LogError($"LiveDetails_RestartStream: {ex.Message}");
            }
        }
        private string ExtractRtspUrl(string liveDetailsXml)
        {
            //rtsp://admin:admin@192.168.0.180:8551/all
            if (string.IsNullOrEmpty(liveDetailsXml)) return null;
            try
            {
                XElement liveDetails = XElement.Parse(liveDetailsXml);

                string URL = liveDetails.Element("URL")?.Value;
                string username = liveDetails.Element("Username")?.Value;
                string password = liveDetails.Element("Password")?.Value;
                string LiveURL = string.Empty;
                if (URL.ToUpper().Contains("RTSP"))
                {
                    if (username != "" && password != "")
                    {
                        LiveURL = URL.Replace("rtsp://", "rtsp://" + username + ":" + password + "@");
                    }
                    else
                    {
                        LiveURL = URL;
                    }
                }
                else if (URL.ToUpper().Contains("RTMP"))
                {

                    LiveURL = URL;
                }

                return LiveURL;
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ExtractRtspUrl", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }
        private string ExtractP3000RtspUrl(string liveDetailsXml)
        {
            if (string.IsNullOrEmpty(liveDetailsXml)) return null;

            try
            {
                XElement liveDetails = XElement.Parse(liveDetailsXml);
                string URL = liveDetails.Element("URL")?.Value;
                string username = liveDetails.Element("Username")?.Value;
                string password = liveDetails.Element("Password")?.Value;
                string ip = string.Empty;
                if (URL.ToUpper().Contains("RTSP"))
                {
                    string url = URL;
                    Uri uri = new Uri(url);
                    ip = uri.Host;   // → "192.168.1.117"
                }
                return ip;
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ExtractRtspUrl", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }
        //----------Header Button event Process
        private async void btnStopAllRecording_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                var activeIndexes = isRecording
                           .Where(kvp => kvp.Value) // true means recording (VLC)
                           .Select(kvp => kvp.Key)
                           .ToList();

                // include FITT360/WebView2 recordings
                var activeWebIndexes = _webIsRecording
                           .Where(kvp => kvp.Value)
                           .Select(kvp => kvp.Key)
                           .ToList();

                activeIndexes = activeIndexes.Union(activeWebIndexes).Distinct().ToList();

                if (activeIndexes.Count == 0)
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveRecord",UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show("No active recordings are currently running.", "Info",
                    //    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                // confirmation
                //DialogResult result = MessageBox.Show(
                //    $"There are {activeIndexes.Count} active recording(s).\n\n" +
                //    "Do you want to stop all ongoing recordings?",
                //    "Confirm Stop All Recordings",
                //    MessageBoxButtons.YesNo,
                //    MessageBoxIcon.Question
                //);
                string ActiveRecordingStr1 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr1", UserSession.UserCaptions, ref AlertCaption);
                string ActiveRecordingStr2 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr2", UserSession.UserCaptions, ref AlertCaption);
                string ActiveRecordingStr3 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr3", UserSession.UserCaptions, ref AlertCaption);
                ActiveRecordingStr1 = ActiveRecordingStr1.Replace("{activeIndexes.Count}", Convert.ToString(activeIndexes.Count));

                // confirmation
                DialogResult result = MessageBox.Show(
                   ActiveRecordingStr1 + "\n\n" +
                   ActiveRecordingStr2,
                    ActiveRecordingStr3,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result != DialogResult.Yes)
                {
                    return; // user canceled
                }

                // Stop all active recordings safely
                foreach (int index in activeIndexes)
                {
                    try
                    {
                        // WebView2/FITT360 recording
                        if (isWebSlot != null && index < isWebSlot.Length && isWebSlot[index])
                        {
                            StopWebRecording(index);
                        }
                        else
                        {
                            await StopCameraRecordingProcess(index);
                        }
                    }
                    catch (Exception ex)
                    {
                        // optional logging
                    }
                }

                //Clean up flags
                foreach (int index in activeIndexes)
                {
                    if (isRecording.ContainsKey(index))
                        isRecording[index] = false;

                    if (_webIsRecording.ContainsKey(index))
                        _webIsRecording[index] = false;
                }

            }
            catch (Exception ex)
            {
                string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ErrorStopAllRecord",
          UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(alertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                //MessageBox.Show($"Error while stopping all recordings: {ex.Message}",
                //    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }


        }
        private void btnStart_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (videoUrls == null || videoUrls.Length == 0)
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoCameraFound",
        UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    //MessageBox.Show("No cameras found in the livelist.", "Info",
                    //    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                var activeIndexes = isRecording
                     .Where(kvp => kvp.Value) // true means recording (VLC)
                     .Select(kvp => kvp.Key)
                     .ToList();

                // include FITT360/WebView2 recordings
                var activeWebIndexes = _webIsRecording
                     .Where(kvp => kvp.Value)
                     .Select(kvp => kvp.Key)
                     .ToList();

                activeIndexes = activeIndexes.Union(activeWebIndexes).Distinct().ToList();
                if (activeIndexes.Count != 0)
                {
                    // confirmation
                    //DialogResult result = MessageBox.Show(
                    //    $"There are {activeIndexes.Count} active recording(s).\n\n" +
                    //    "Do you want to stop all ongoing recordings?",
                    //    "Confirm Stop All Recordings",
                    //    MessageBoxButtons.YesNo,
                    //    MessageBoxIcon.Question
                    //);
                    string ActiveRecordingStr1 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr1", UserSession.UserCaptions, ref AlertCaption);
                    string ActiveRecordingStr2 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr2", UserSession.UserCaptions, ref AlertCaption);
                    string ActiveRecordingStr3 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr3", UserSession.UserCaptions, ref AlertCaption);

                    ActiveRecordingStr1 = ActiveRecordingStr1.Replace("{activeIndexes.Count}", Convert.ToString(activeIndexes.Count));
                    // confirmation
                    DialogResult result = MessageBox.Show(
                       ActiveRecordingStr1 + "\n\n" +
                       ActiveRecordingStr2,
                        ActiveRecordingStr3,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question
                    );
                    if (result != DialogResult.Yes)
                    {
                        return; // user canceled
                    }
                }

                StartAllStreams();


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_BtnStart_Click" + ex.Message}");
            }
        }
        private async void btnStop_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (videoUrls == null || videoUrls.Length == 0)
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoCameraFound",
     UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    //MessageBox.Show("No cameras found in the livelist.", "Info",
                    //    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                var activeIndexes = isRecording
                     .Where(kvp => kvp.Value) // true means recording (VLC)
                     .Select(kvp => kvp.Key)
                     .ToList();

                // include FITT360/WebView2 recordings
                var activeWebIndexes = _webIsRecording
                     .Where(kvp => kvp.Value)
                     .Select(kvp => kvp.Key)
                     .ToList();

                activeIndexes = activeIndexes.Union(activeWebIndexes).Distinct().ToList();
                if (activeIndexes.Count != 0)
                {
                    // confirmation
                    //DialogResult result = MessageBox.Show(
                    //    $"There are {activeIndexes.Count} active recording(s).\n\n" +
                    //    "Do you want to stop all ongoing recordings?",
                    //    "Confirm Stop All Recordings",
                    //    MessageBoxButtons.YesNo,
                    //    MessageBoxIcon.Question
                    //);
                    string ActiveRecordingStr1 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr1", UserSession.UserCaptions, ref AlertCaption);
                    string ActiveRecordingStr2 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr2", UserSession.UserCaptions, ref AlertCaption);
                    string ActiveRecordingStr3 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr3", UserSession.UserCaptions, ref AlertCaption);
                    ActiveRecordingStr1 = ActiveRecordingStr1.Replace("{activeIndexes.Count}", Convert.ToString(activeIndexes.Count));
                    // confirmation
                    DialogResult result = MessageBox.Show(
                       ActiveRecordingStr1 + "\n\n" +
                       ActiveRecordingStr2,
                        ActiveRecordingStr3,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question
                    );
                    if (result != DialogResult.Yes)
                    {
                        return; // user canceled
                    }
                }

                // Stop all active recordings safely
                foreach (int index in activeIndexes)
                {
                    try
                    {
                        if (isWebSlot != null && index < isWebSlot.Length && isWebSlot[index])
                        {
                            StopWebRecording(index);
                        }
                        else
                        {
                            await StopCameraRecordingProcess(index);
                        }
                    }
                    catch (Exception ex)
                    {
                        // optional logging
                    }
                }

                //Clean up flags
                foreach (int index in activeIndexes)
                {
                    if (isRecording.ContainsKey(index))
                        isRecording[index] = false;

                    if (_webIsRecording.ContainsKey(index))
                        _webIsRecording[index] = false;
                }
                // Stop WebView2 streams (FITT360/WebRTC)
                if (isWebSlot != null)
                {
                    for (int i = 0; i < isWebSlot.Length; i++)
                    {
                        if (isWebSlot[i])
                        {
                            StopWebStream(i);
                        }
                    }
                }

                foreach (var player in activePlayers)
                    player?.Stop();


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{"LiveDetails_Cleanup :" + ex.Message}");
            }

        }
        //----------Header Button event Process
        private void BtnExpand_Click(object sender, EventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.Tag is Tuple<Panel, Button> tag && fullScreenForm == null)
                {
                    Panel panel = tag.Item1;
                    Button minMaxButton = tag.Item2;

                    fullScreenForm = new Form
                    {
                        FormBorderStyle = FormBorderStyle.None,
                        WindowState = FormWindowState.Maximized,
                        TopMost = true,
                        KeyPreview = true
                    };

                    // move panel
                    _prevCellPos = videoGrid.GetPositionFromControl(panel);
                    _prevDock = panel.Dock;

                    panel.Parent = fullScreenForm;
                    panel.Dock = DockStyle.Fill;
                    fullScreenForm.Show();

                    // keep same place in FlowLayoutPanel
                    var parent = btn.Parent; // FlowLayoutPanel
                    int expandPos = parent.Controls.GetChildIndex(btn);

                    btn.Visible = false;
                    minMaxButton.Visible = true;

                    parent.Controls.SetChildIndex(minMaxButton, expandPos); // ✅ same slot
                }
            }
            catch { }
        }
        private void BtnMinMax_Click(object sender, EventArgs e)
        {
            try
            {
                if (fullScreenForm != null && sender is Button btn && btn.Tag is Tuple<Panel, Button> tag)
                {
                    Panel panel = tag.Item1;
                    Button expandButton = tag.Item2;

                    // restore
                    panel.Parent = videoGrid;
                    panel.Dock = _prevDock;
                    videoGrid.Controls.Add(panel, _prevCellPos.Column, _prevCellPos.Row);

                    fullScreenForm.Close();
                    fullScreenForm.Dispose();
                    fullScreenForm = null;

                    // keep same place in FlowLayoutPanel
                    var parent = btn.Parent; // FlowLayoutPanel
                    int minmaxPos = parent.Controls.GetChildIndex(btn);

                    btn.Visible = false;
                    expandButton.Visible = true;

                    parent.Controls.SetChildIndex(expandButton, minmaxPos);
                }
            }
            catch { }
        }
        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (!(sender is Button btn) || !(btn.Tag is Tuple<Panel, int> tag))
                    return;

                int index = tag.Item2;
                if (index < 0) return;

                // ===================== WEBVIEW2 (FITT360/WebRTC) REFRESH =====================
                if (isWebSlot != null && index < isWebSlot.Length && isWebSlot[index])
                {
                    if (webUrls == null || index >= webUrls.Length || string.IsNullOrWhiteSpace(webUrls[index]))
                    {
                        string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveWebStream", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(alertMessage + $"{index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        //MessageBox.Show($"No active Web stream found for slot {index + 1}.",
                        //    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    // re-load the page and re-arm auto recording
                    await SwitchSlotToWebAsync(index, webUrls[index]);

                    bool isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]);
                    _webAutoArmed[index] = isLiveRecord;

                    return;
                }

                // Validate URL
                if (videoUrls == null || index >= videoUrls.Length || string.IsNullOrWhiteSpace(videoUrls[index]))
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveStream", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage + $"{index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    //MessageBox.Show($"No active video stream found for slot {index + 1}.",
                    //    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Get CameraSlot safely
                CameraSlot slot = null;
                lock (_slotsLock)
                {
                    if (index >= 0 && index < _slots.Count)
                        slot = _slots[index];
                }

                if (slot == null || slot.Player == null)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "CameraSlotAlert", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show("Camera slot not initialized.",
                    //    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Get device info
                int deviceItemID = (deviceItemIds != null && index < deviceItemIds.Length)
                    ? deviceItemIds[index]
                    : -1;

                if (deviceItemID == -1) return;

                var commonService = new AegentBusinessAccess(
                    UserSession.isLocalServer,
                    UserSession.isRemoteServer,
                    UserSession.isHybridServer);

                var deviceItemInfo = commonService.GetDeviceItemInfo(deviceItemID);
                if (deviceItemInfo == null) return;

                // Handle P3000 devices
                if (deviceItemInfo.DeviceTypeID == 13 || deviceItemInfo.DeviceTypeID == 83)
                {
                    string ip = ExtractP3000RtspUrl(deviceItemInfo.LiveDetails);
                    if (!string.IsNullOrEmpty(ip))
                    {
                        try { ConfigureRtsp(ip); }
                        catch (Exception ex)
                        {
                            commonService.LogError("ConfigureRtsp failed: " + ex);
                        }
                    }
                }

                // Remove from watchdog BEFORE stopping
                lock (_watchdogLock)
                {
                    playerCameraMap.Remove(slot.Player);
                    lastTimestamp.Remove(slot.Player);
                    freezeCounter.Remove(slot.Player);
                }

                // Stop player safely
                try { slot.Player.Stop(); } catch { }

                // Recreate MEDIA ONLY (NOT MediaPlayer)
                string url = videoUrls[index];
                var media = new Media(_libVLC, url, FromType.FromLocation);
                media.AddOption(":rtsp-tcp");
                media.AddOption(":network-caching=1000");
                media.AddOption(":clock-jitter=0");
                media.AddOption(":clock-synchro=0");

                slot.Player.Play(media);

                // Re-register watchdog
                lock (_watchdogLock)
                {
                    playerCameraMap[slot.Player] = index;
                }

                // ---------------- RECORDING HANDLING ----------------
                bool isLiveRecordEnabled = false;
                try
                {
                    isLiveRecordEnabled = Convert.ToBoolean(
                        ConfigurationManager.AppSettings["IsLiveRecord"]);
                }
                catch { }

                if (isLiveRecordEnabled)
                {
                    bool wasRecording =
                        isRecording.ContainsKey(index) && isRecording[index];

                    if (wasRecording)
                    {
                        await StopCameraRecordingProcess(index);
                        await Task.Delay(1500);

                        StartCameraRecording(
                            index,
                            deviceItemInfo.DeviceTypeID.GetValueOrDefault()
                        );

                        isRecording[index] = true;
                    }

                }

                // ---------------- BUTTON UI UPDATE ----------------
                var parent = btn.Parent;
                if (parent != null)
                {
                    var btnStop = parent.Controls
                        .OfType<Button>()
                        .FirstOrDefault(b => b.Name == $"btnStopRecord{index}");

                    var btnRec = parent.Controls
                        .OfType<Button>()
                        .FirstOrDefault(b => b.Name == $"btnRecord{index}");

                    if (btnStop != null) btnStop.Visible = isRecording.ContainsKey(index) && isRecording[index];
                    if (btnRec != null) btnRec.Visible = !isRecording.ContainsKey(index) || !isRecording[index];
                }
            }
            catch (Exception ex)
            {
                new AegentBusinessAccess(
                    UserSession.isLocalServer,
                    UserSession.isRemoteServer,
                    UserSession.isHybridServer)
                    .LogError("LiveDetails_BtnRefresh_Click: " + ex);
                AlertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "RefreshError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                //MessageBox.Show(ex.Message,
                //    "Refresh Error",
                //    MessageBoxButtons.OK,
                //    MessageBoxIcon.Error);
            }
        }
        private void btnRecord_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            var btn = sender as Button;
            if (btn == null) return;

            var tag = btn.Tag as Tuple<Panel, int>;
            if (tag == null) return;

            int index = tag.Item2;

            // ===================== WEB SLOT RECORD =====================
            if (isWebSlot != null &&
                index >= 0 &&
                index < isWebSlot.Length &&
                isWebSlot[index])
            {
                var wv = (webViews != null && index < webViews.Length)
                    ? webViews[index]
                    : null;

                if (wv?.CoreWebView2 == null)
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "WebStremNotReady", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage + $"{ index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show($"Web stream not ready for slot {index + 1}.",
                    //    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                wv.CoreWebView2.PostWebMessageAsJson("{\"type\":\"START_RECORD\"}");

                if (isRecording != null)
                    isRecording[index] = true;


                btnRecordArr[index].Visible = false;
                btnStopRecordArr[index].Visible = true;
                return;
            }

            // ===================== VLC SLOT RECORD =====================
            if (activePlayers == null ||
                activePlayers.Count <= index ||
                activePlayers[index] == null ||
                activePlayers[index].State != LibVLCSharp.Shared.VLCState.Playing)
            {
                string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "LivefeedSlot",
     UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(alertMessage + $"{index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                //MessageBox.Show($"Live feed is not playing for slot {index + 1}.",
                //    "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (videoUrls == null ||
                index < 0 ||
                index >= videoUrls.Length ||
                string.IsNullOrEmpty(videoUrls[index]))
            {
                string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveStream", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(alertMessage + $"{index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                //MessageBox.Show($"No active video stream found for slot {index + 1}.",
                //    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int deviceItemID = (deviceItemIds != null && index < deviceItemIds.Length)
                ? deviceItemIds[index]
                : -1;

            if (deviceItemID == -1) return;

            var svc = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            var deviceItemInfo = svc.GetDeviceItemInfo(deviceItemID);
            if (deviceItemInfo == null) return;

            StartCameraRecording(index, Convert.ToInt32(deviceItemInfo.DeviceTypeID));

            isRecording[index] = true;
            btn.Visible = false;

            var btnStop = btn.Parent.Controls
                .OfType<Button>()
                .FirstOrDefault(b => b.Name == $"btnStopRecord{index}");

            if (btnStop != null)
                btnStop.Visible = true;
        }
        private async void btnStopRecord_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            var btn = sender as Button;
            if (btn == null) return;

            var tag = btn.Tag as Tuple<Panel, int>;
            if (tag == null) return;

            int index = tag.Item2;

            // ===================== WEB SLOT STOP =====================
            if (isWebSlot != null && index >= 0 && index < isWebSlot.Length && isWebSlot[index])
            {
                var wv = (webViews != null && index < webViews.Length) ? webViews[index] : null;

                // 1) Ask JS to stop (it will send rec_stop normally)
                try
                {
                    wv?.CoreWebView2?.PostWebMessageAsJson("{\"type\":\"STOP_RECORD\"}");
                }
                catch { }

                // 2) Close file immediately too (safe / idempotent)
                StopWebRecordingInternal(index);

                // 3) Update WEB record state so grid rebuild won't show Stop again
                lock (_webRecLock)
                {
                    _webIsRecording[index] = false;
                }

                // 4) Update buttons
                SetRecordButtonsUi(index, false);

                return;
            }

            // ===================== VLC SLOT STOP =====================
            if (videoUrls == null || index < 0 || index >= videoUrls.Length || string.IsNullOrEmpty(videoUrls[index]))
            {
                string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveStream", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(alertMessage + $"{index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                //MessageBox.Show($"No active video stream found for slot {index + 1}.",
                //    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool stopped = await StopCameraRecording(index);

            if (stopped)
            {
                if (isRecording != null)
                    isRecording[index] = false;

                // Use your unified UI helper (clean)
                SetRecordButtonsUi(index, false);
            }
        }
        private async void BtnClose_Click(object sender, EventArgs e)
        {
            try
            {
                if (!(sender is Button btn) || !(btn.Tag is int index)) return;
                if (index < 0) return;

                // WEB TILE CLOSE
                bool isWeb = (isWebSlot != null && index < isWebSlot.Length && isWebSlot[index]);
                if (isWeb)
                {
                    try
                    {
                        var wv = (webViews != null && index < webViews.Length) ? webViews[index] : null;
                        if (wv?.CoreWebView2 != null)
                            wv.CoreWebView2.PostWebMessageAsJson("{\"type\":\"STOP_RECORD\"}");
                    }
                    catch { }

                    try { StopWebRecordingInternal(index); } catch { }

                    if (isRecording != null) isRecording[index] = false;

                    ClearWebSlot(index);

                    if (labelvalue != null && index < labelvalue.Length) labelvalue[index] = null;
                    if (deviceItemIds != null && index < deviceItemIds.Length) deviceItemIds[index] = -1;

                    ResetTileState(index);
                    SetEmptyTileButtons(index);
                    return;
                }

                // VLC TILE CLOSE
                // If already empty, just reset UI and return
                if (videoUrls == null || index >= videoUrls.Length || string.IsNullOrEmpty(videoUrls[index]))
                {
                    ResetTileState(index);
                    return;
                }

                // Stop recording if active
                if (isRecording != null && isRecording.TryGetValue(index, out bool rec) && rec)
                {
                    try { await StopCameraRecordingProcess(index); } catch { }
                    isRecording[index] = false;
                }

                // Stop VLC safely but DO NOT dispose slot/player (important!)
                CameraSlot slot = null;
                lock (_slotsLock)
                {
                    if (index >= 0 && index < _slots.Count)
                        slot = _slots[index];
                }

                if (slot?.Player != null)
                {
                    // remove from watchdog
                    lock (_watchdogLock)
                    {
                        playerCameraMap.Remove(slot.Player);
                        lastTimestamp.Remove(slot.Player);
                        freezeCounter.Remove(slot.Player);
                    }

                    try { slot.Player.Stop(); } catch { }

                    // clear detection state
                    try
                    {
                        slot.DetectEnabled = false;
                        slot.LastDets = new List<Detection>();
                        slot.LastInferMs = 0;
                    }
                    catch { }
                }

                // Clear slot state arrays (make it empty)
                if (videoUrls != null && index < videoUrls.Length) videoUrls[index] = null;
                if (labelvalue != null && index < labelvalue.Length) labelvalue[index] = null;
                if (deviceItemIds != null && index < deviceItemIds.Length) deviceItemIds[index] = -1;

                if (isMagnified != null && index < isMagnified.Length) isMagnified[index] = false;
                // CLEAR VIDEO VIEW CONTENT (important)
                ClearSlotVisual(index);

                ResetTileState(index);
            }
            catch (Exception ex)
            {
                new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer)
                    .LogError("LiveDetails_BtnClose_Click: " + ex.ToString());
            }
        }
        private void SetEmptyTileButtons(int index)
        {
            if (index < 0) return;

            void ui()
            {
                void Set(Button[] arr, bool visible)
                {
                    if (arr == null || index >= arr.Length) return;
                    if (arr[index] != null) arr[index].Visible = visible;
                }

                // show only what you want for empty tile
                Set(btnExpandArr, true);
                Set(btnCloseArr, true);

                Set(btnMinMaxArr, false);
                Set(btnMagnifyArr, false);
                Set(btnRefreshArr, false);
                Set(btnDetectArr, false);
                Set(btnZoomInArr, false);
                Set(btnZoomOutArr, false);
                Set(btnRecordArr, false);
                Set(btnStopRecordArr, false);
            }

            if (InvokeRequired) BeginInvoke((Action)ui);
            else ui();
        }

        private void ResetTileState(int index)
        {
            try
            {
                // Reset zoom state
                if (zoomFactor != null && index < zoomFactor.Length) zoomFactor[index] = 1.0f;
                if (zoomCenter != null && index < zoomCenter.Length) zoomCenter[index] = new PointF(OUT_W / 2f, OUT_H / 2f);

                // Reset label
                string NoStreaming = ClsCommon.LoadDropDownDefaultValue("LiveDetails", 38, "NoStreaming", UserSession.UserCaptions);
                if (videoLabels != null && index >= 0 && index < videoLabels.Count)
                    videoLabels[index].Text = NoStreaming;

                // Reset detect button UI
                if (btnDetectArr != null && index < btnDetectArr.Length && btnDetectArr[index] != null)
                {
                    var b = btnDetectArr[index];
                    toolTip.SetToolTip(b, "Object Detection OFF");
                    b.FlatAppearance.BorderSize = 0;
                }

                // Toggle record buttons
                if (btnRecordArr != null && index < btnRecordArr.Length && btnRecordArr[index] != null)
                    btnRecordArr[index].Visible = true;

                if (btnStopRecordArr != null && index < btnStopRecordArr.Length && btnStopRecordArr[index] != null)
                    btnStopRecordArr[index].Visible = false;

                // Clear picture frame (avoid stuck last frame)
                var pb = GetTilePictureBox(index);
                if (pb != null && !pb.IsDisposed)
                {
                    pb.Visible = true;

                    try
                    {
                        if (pb.Image != null)
                        {
                            using (var g = Graphics.FromImage(pb.Image))
                                g.Clear(Color.Black);
                        }
                        pb.Invalidate();
                    }
                    catch
                    {
                        try { pb.Image = null; } catch { }
                    }
                }

                // Also hide WebView (safety)
                var wv = webViews != null && index < webViews.Length ? webViews[index] : null;
                if (wv != null && !wv.IsDisposed)
                {
                    try { wv.Visible = false; } catch { }
                }
            }
            catch { }
        }
        private void ClearSlotVisual(int index)
        {
            try
            {
                CameraSlot slot = null;
                lock (_slotsLock)
                {
                    if (index >= 0 && index < _slots.Count)
                        slot = _slots[index];
                }
                if (slot == null) return;

                // stop detection results
                slot.DetectEnabled = false;
                slot.LastDets = new List<Detection>();
                slot.LastInferMs = 0;

                // clear raw buffer (so next draw won't re-use old pixels)
                if (slot.Buffer != null)
                    Array.Clear(slot.Buffer, 0, slot.Buffer.Length);

                // clear bitmap content (THIS is the important part)
                lock (slot.BmpLock)
                {
                    if (slot.Bitmap != null)
                    {
                        using (var g = Graphics.FromImage(slot.Bitmap))
                        {
                            g.Clear(Color.Black);
                        }
                    }
                }

                // force picturebox refresh
                var pb = slot.PictureBox;
                if (pb != null && !pb.IsDisposed && pb.IsHandleCreated)
                {
                    try
                    {
                        pb.BeginInvoke(new Action(() =>
                        {
                            try { pb.Invalidate(); } catch { }
                        }));
                    }
                    catch { }
                }
            }
            catch { }
        }
        //----------View Panel Button event Process
        private async void StartCameraRecording(int index, int deviceTypeID)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (videoUrls == null || index >= videoUrls.Length || string.IsNullOrEmpty(videoUrls[index]))
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "RTSPURLMissing", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show($"RTSP URL for camera {index + 1} is missing.");
                    return;
                }

                string rtspUrl = videoUrls[index];
                Uri uri = new Uri(rtspUrl);
                string objIp = uri.Host;

                bool result = ConfigureRtsp(objIp);

                string camName = (labelvalue != null && index < labelvalue.Length) ? labelvalue[index] : $"Cam{index + 1}";
                if (camName.Contains("|")) camName = camName.Split('|')[0].Trim();

                string baseFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Videos", "Live_Recordings");
                // Create a date-based subfolder (e.g., 2025-10-13)
                string dateFolder = DateTime.Now.ToString("yyyyMMdd");
                string datedFolder = Path.Combine(baseFolder, dateFolder);

                // Then create camera-specific folder inside that
                string camFolder = Path.Combine(datedFolder, camName);

                // Ensure the directories exist
                Directory.CreateDirectory(camFolder);
                cameraOutputFolders[index] = camFolder;

                string ffmpegPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");

                // Prevent duplicate recording
                if (isRecording.ContainsKey(index) && isRecording[index])
                    return;

                isRecording[index] = true;
                // Update UI immediately to show Stop button
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() =>
                    {
                        ToggleRecordButtons(index, isRecording[index]);
                    }));
                }
                else
                {
                    ToggleRecordButtons(index, isRecording[index]);
                }
                // Build FFmpeg arguments using segment muxer
                // One file per 60 seconds automatically, no manual restart needed
                string milli = DateTime.Now.ToString("fff");
                string segmentDuration = ConfigurationManager.AppSettings["LiveRecordTime"] ?? "60";
                string args;

                if (deviceTypeID == 12)
                {
                    args = $"-rtsp_transport tcp -rtsp_flags prefer_tcp " +
                           "-fflags +genpts -use_wallclock_as_timestamps 0 -avoid_negative_ts make_zero " +
                           $"-i \"{rtspUrl}\" " +
                           "-vcodec mpeg4 -b:v 2M -r 25 " +
                           "-acodec copy " +  //  keep original audio from camera
                                              //"-f segment -segment_time 60 -reset_timestamps 1 -strftime 1 " +
                               $"-f segment -segment_time {segmentDuration} -reset_timestamps 1 -strftime 1 " +
                           $"\"{camFolder}\\Temp_L_%Y%m%d_%H%M%S_{camName}.avi\"";
                }
                else
                {
                    args = $"-rtsp_transport tcp -rtsp_flags prefer_tcp " +
                       "-fflags +genpts -use_wallclock_as_timestamps 1 -avoid_negative_ts make_zero " +
                       $"-i \"{rtspUrl}\" " +
                       "-vcodec libx264 -pix_fmt yuv420p -preset ultrafast -tune zerolatency " +
                       "-b:v 2M -r 25 -acodec copy -movflags +faststart " +   // copy existing audio
                                                                              //"-f segment -segment_time 60 -reset_timestamps 1 -strftime 1 " +
                         $"-f segment -segment_time {segmentDuration} -reset_timestamps 1 -strftime 1 " +
                       $"\"{camFolder}\\Temp_L_%Y%m%d_%H%M%S_{camName}.mp4\"";
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = ffmpegPath,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    RedirectStandardInput = true,
                    CreateNoWindow = true
                };

                var ffmpegProcess = new Process { StartInfo = startInfo };

                // Log FFmpeg output to file for debugging
                ffmpegProcess.ErrorDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        string logPath = Path.Combine(camFolder, "ffmpeg_output.log");
                        lock (ffmpegLogLock)
                        {
                            File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss}] {e.Data}\n");
                        }
                    }
                };

                if (!ffmpegProcess.Start())
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "FailedStartRecord",
        UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage + camName, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show($"Failed to start recording for {camName}");
                    return;
                }

                ffmpegProcess.BeginErrorReadLine();
                ffmpegProcesses[index] = ffmpegProcess;

                //Start file watcher for cleanup & rename
                MonitorTempRecordings(camFolder);

                // Wait in background until stopped
                _ = Task.Run(async () =>
                {
                    try
                    {
                        ffmpegProcess.WaitForExit();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[{camName}] WaitForExitAsync error: {ex.Message}");
                    }
                    finally
                    {
                        if (ffmpegProcesses.ContainsKey(index))
                            ffmpegProcesses.Remove(index);

                        if (isRecording.ContainsKey(index))
                            isRecording[index] = false;

                        try
                        {
                            ffmpegProcess.Dispose();
                        }
                        catch { }

                        // Update UI (safe cross-thread)
                        if (InvokeRequired)
                        {
                            BeginInvoke(new Action(() =>
                            {
                                UpdateRecordButtonsOnStop(index, camName);
                            }));
                        }
                        else
                        {
                            UpdateRecordButtonsOnStop(index, camName);
                        }
                    }
                });

            }
            catch (Exception ex)
            {
               
                AlertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ErrorStarting", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                //MessageBox.Show($"Error starting recording: {ex.Message}");
            }
        }
        private void MonitorTempRecordings(string camFolder)
        {
            var watcher = new FileSystemWatcher(camFolder, "Temp_L_*.*")
            {
                IncludeSubdirectories = false,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };

            // Trigger on CHANGED instead of CREATED — fires when FFmpeg finishes segment
            watcher.Changed += async (s, e) =>
            {
                try
                {
                    // Wait a moment to allow FFmpeg to close file
                    await Task.Delay(2000);

                    FileInfo file = new FileInfo(e.FullPath);
                    if (!file.Exists) return;

                    // Skip if file still being written
                    if (IsFileLocked(file)) return;

                    // Ensure file size stable
                    long prevSize = -1;
                    while (true)
                    {
                        long currSize = file.Length;
                        if (currSize == prevSize) break;
                        prevSize = currSize;
                        await Task.Delay(1000);
                        file.Refresh();
                    }

                    if (file.Length > 200 * 1024)
                    {
                        string finalName = e.FullPath.Replace("Temp_L_", "L_");

                        if (File.Exists(finalName))
                            File.Delete(finalName);

                        File.Move(e.FullPath, finalName);
                    }
                    else
                    {
                        File.Delete(e.FullPath);

                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($" Watcher error: {ex.Message}");
                }
            };
        }
        private static bool IsFileLocked(FileInfo file)
        {
            try
            {
                using (FileStream stream = file.Open(FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    stream.Close();
                }
                return false;
            }
            catch
            {
                return true;
            }
        }
        private void ToggleRecordButtons(int index, bool recording)
        {
            try
            {
                var btnRecord = videoGrid.Controls.Find($"btnRecord{index}", true).FirstOrDefault() as Button;
                var btnStop = videoGrid.Controls.Find($"btnStopRecord{index}", true).FirstOrDefault() as Button;

                if (btnRecord != null && btnStop != null)
                {
                    btnRecord.Visible = !recording; // hide record when recording
                    btnStop.Visible = recording;    // show stop when recording
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ToggleRecordButtons error: {ex.Message}");
            }
        }
        private void UpdateRecordButtonsOnStop(int index, string camName)
        {
            try
            {
                // Run on UI thread if called from background
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(() => UpdateRecordButtonsOnStop(index, camName)));
                    return;
                }

                // Safety checks
                if (videoGrid == null)
                {
                    Console.WriteLine("[WARN] videoGrid is null");
                    return;
                }

                if (index < 0 || index >= videoGrid.Controls.Count)
                {
                    Console.WriteLine($"[WARN] Invalid index: {index}");
                    return;
                }

                if (videoGrid.Controls[index] is Panel container)
                {
                    var allControls = GetAllControls(container);

                    var btnRecord = allControls.OfType<Button>()
                        .FirstOrDefault(b => b.Name == $"btnRecord{index}");
                    var btnStopRecord = allControls.OfType<Button>()
                        .FirstOrDefault(b => b.Name == $"btnStopRecord{index}");

                    if (btnRecord != null)
                    {
                        btnRecord.Visible = true;
                        sharedToolTip.SetToolTip(btnRecord, "Start Record");
                    }

                    if (btnStopRecord != null)
                    {
                        btnStopRecord.Visible = false;
                        sharedToolTip.SetToolTip(btnStopRecord, "Stop Record");
                    }

                    Console.WriteLine($"[{camName}] Recording stopped — buttons toggled.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] UpdateRecordButtonsOnStop: {ex.Message}");
            }
        }
        private IEnumerable<Control> GetAllControls(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;

                foreach (var grandChild in GetAllControls(child))
                    yield return grandChild;
            }
        }
        public async Task<bool> StopAllRecordingsAsync()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            var indexes = ffmpegProcesses.Keys.ToList();

            var activeIndexes = isRecording
                    .Where(kvp => kvp.Value) // true means recording
                    .Select(kvp => kvp.Key)
                    .ToList();
            // Check if any recordings are active
            if (activeIndexes.Count == 0)
            {
                return true; // Exit the method since there's nothing to stop
            }
            // confirmation
            //DialogResult result = MessageBox.Show(
            //    $"There are {activeIndexes.Count} active recording(s).\n\n" +
            //    "Do you want to stop all ongoing recordings?",
            //    "Confirm Stop All Recordings",
            //    MessageBoxButtons.YesNo,
            //    MessageBoxIcon.Question
            //);
            string ActiveRecordingStr1 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr1", UserSession.UserCaptions, ref AlertCaption);
            string ActiveRecordingStr2 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr2", UserSession.UserCaptions, ref AlertCaption);
            string ActiveRecordingStr3 = ClsCommon.LoadAlertMessage("LiveDetails", 28, "ActiveRecordingStr3", UserSession.UserCaptions, ref AlertCaption);
            ActiveRecordingStr1 = ActiveRecordingStr1.Replace("{activeIndexes.Count}", Convert.ToString(activeIndexes.Count));
            // confirmation
            DialogResult result = MessageBox.Show(
               ActiveRecordingStr1 + "\n\n" +
               ActiveRecordingStr2,
                ActiveRecordingStr3,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (result != DialogResult.Yes)
            {
                return false; // user canceled
            }

            foreach (var index in indexes)
            {
                await StopCameraRecordingProcess(index);
            }
            return true;
        }
        private async Task<bool> StopCameraRecording(int index)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (!ffmpegProcesses.TryGetValue(index, out var ffmpeg))
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveRecording", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage + $"{index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    //MessageBox.Show($"No active recording found for camera {index + 1}.");
                    return false;
                }

                // stop the loop for this index
                isRecording[index] = false;

                if (ffmpeg != null && !ffmpeg.HasExited)
                {
                    try
                    {
                        ffmpeg.StandardInput.WriteLine("q");
                        ffmpeg.StandardInput.Flush();

                        // Give FFmpeg up to 5 seconds to exit gracefully
                        bool exited = await Task.Run(() => ffmpeg.WaitForExit(5000));

                        if (!exited && !ffmpeg.HasExited)
                        {
                            ffmpeg.Kill();
                            ffmpeg.WaitForExit();
                        }

                        // Ensure file is finalized
                        await Task.Delay(1500);
                    }
                    catch (Exception ex)
                    {
                        if (!ffmpeg.HasExited)
                        {
                            ffmpeg.Kill();
                        }
                    }
                }

                ffmpegProcesses.Remove(index);

                string camFolder = cameraOutputFolders.ContainsKey(index)
                    ? cameraOutputFolders[index]
                    : "Unknown Folder";

                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        private async Task<bool> StopCameraRecordingProcess(int index)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (!ffmpegProcesses.TryGetValue(index, out var process) || process == null)
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("LiveDetails", 28, "NoActiveRecording", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(alertMessage + $"{index + 1}", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    //MessageBox.Show($"No active recording found for camera {index + 1}.");
                    return false;
                }

                // make local copy to avoid threading issues
                var ffmpeg = process;
                isRecording[index] = false;

                if (ffmpeg != null && !ffmpeg.HasExited)
                {
                    try
                    {
                        if (ffmpeg.StartInfo.RedirectStandardInput && ffmpeg.StandardInput != null)
                        {
                            ffmpeg.StandardInput.WriteLine("q");
                            ffmpeg.StandardInput.Flush();
                        }

                        bool exited = await Task.Run(() => ffmpeg.WaitForExit(5000));

                        if (!exited && ffmpeg != null && !ffmpeg.HasExited)
                        {
                            ffmpeg.Kill();
                            await Task.Run(() => ffmpeg.WaitForExit(2000));
                        }

                        await Task.Delay(1000);
                    }
                    catch (Exception ex)
                    {
                        if (ffmpeg != null && !ffmpeg.HasExited)
                        {
                            try { ffmpeg.Kill(); } catch { }
                        }
                        Console.WriteLine($"Error stopping FFmpeg: {ex.Message}");
                    }
                }

                ffmpegProcesses.Remove(index);
                return true;
            }
            catch (Exception ex)
            {
                return true;
            }
        }
        public async Task<bool> StopAllRecordingsAsyncinCloseForm()
        {
            var indexes = ffmpegProcesses.Keys.ToList();

            var activeIndexes = isRecording
                    .Where(kvp => kvp.Value) // true means recording
                    .Select(kvp => kvp.Key)
                    .ToList();
            // Check if any recordings are active
            if (activeIndexes.Count == 0)
            {
                return true; // Exit the method since there's nothing to stop
            }

            foreach (var index in indexes)
            {
                await StopCameraRecordingProcess(index);
            }
            return true;
        }
        private bool ConfigureRtsp(string ip)
        {
            bool isSuccess = false;
            string strResult = string.Empty;
            int statuscode = 0;

            ClsCameraSettings cam = new ClsCameraSettings();
            CameraSettings set = new CameraSettings();
            set.AccessToken = UserSession.P3000AccessToken;
            set.IPAddress = ip;

            //  Check RTSP status
            set.SettingType = "rtsp-get";
            isSuccess = cam.Configuresettings(set, ref strResult, ref statuscode);
            string normalized = strResult.Trim().ToLower();

            if (normalized == "true")
                return true; // RTSP already enabled

            //  Enable Admin
            set.SettingType = "admin-set";
            set.Enable = "true";
            isSuccess = cam.Configuresettings(set, ref strResult, ref statuscode);

            if (!isSuccess)
                return false;

            //  Enable RTSP
            set.SettingType = "RTSP";
            set.Enable = "true";
            isSuccess = cam.Configuresettings(set, ref strResult, ref statuscode);

            //  If failed with 500 → reset RTSP
            if (!isSuccess && statuscode == 500)
            {
                set.Enable = "false";
                cam.Configuresettings(set, ref strResult, ref statuscode);

                set.Enable = "true";
                isSuccess = cam.Configuresettings(set, ref strResult, ref statuscode);
            }

            return isSuccess;
        }
        private void BtnDetect_Click(object sender, EventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.Tag is int index)
                {
                    var snap = GetSlotsSnapshot();
                    if (index < 0 || index >= snap.Length) return;

                    var slot = snap[index];
                    if (slot == null) return;

                    slot.DetectEnabled = !slot.DetectEnabled;

                    toolTip.SetToolTip(btn, slot.DetectEnabled ? "Object Detection ON" : "Object Detection OFF");

                    btn.FlatAppearance.BorderSize = slot.DetectEnabled ? 1 : 0;
                    btn.FlatAppearance.BorderColor = Color.Lime;

                    if (!slot.DetectEnabled)
                        slot.LastDets = new List<Detection>();
                }
            }
            catch (Exception ex)
            {
                new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer)
                    .LogError("LiveDetails_BtnDetect_Click: " + ex.Message);
            }
        }
        private Panel GetTilePanel(int index)
        {
            try
            {
                return videoGrid?.Controls?.OfType<Panel>()?.ElementAtOrDefault(index);
            }
            catch { return null; }
        }
        private PictureBox GetTilePictureBox(int index)
        {
            try
            {
                var panel = GetTilePanel(index);
                return panel?.Controls?.OfType<PictureBox>()?.FirstOrDefault();
            }
            catch { return null; }
        }
        private async Task EnsureWebViewReadyAsync(int index)
        {
            if (webViews == null || index < 0 || index >= webViews.Length) return;
            var wv = webViews[index];
            if (wv == null || wv.IsDisposed) return;

            if (webReady != null && webReady[index]) return;

            await wv.EnsureCoreWebView2Async(null);

            if (webReady != null) webReady[index] = true;
        }
        private async Task SwitchSlotToWebAsync(int index, string url)
        {
            if (index < 0) return;

            // Stop VLC on this slot safely
            if (activePlayers != null && index < activePlayers.Count && activePlayers[index] != null)
            {
                var p = activePlayers[index];
                lock (_watchdogLock)
                {
                    playerCameraMap.Remove(p);
                    lastTimestamp.Remove(p);
                    freezeCounter.Remove(p);
                }
                try { p.Stop(); } catch { }
            }

            // mark as web slot first
            if (isWebSlot != null && index < isWebSlot.Length)
                isWebSlot[index] = true;

            // hide VLC picturebox, show WebView
            var pb = GetTilePictureBox(index);
            if (pb != null) pb.Visible = false;

            var wv = webViews?[index];
            if (wv == null || wv.IsDisposed) return;

            wv.Visible = true;
            wv.BringToFront();

            // Ensure WebView ready
            await EnsureWebViewReadyAsync(index);

            // Hook recording & stream events ONCE
            HookWebViewRecordingForSlot(index, wv);

            // If this slot is already web-recording, DO NOT navigate (it will reset recorder)
            bool alreadyRecording;
            lock (_webRecLock)
            {
                alreadyRecording = _webIsRecording.TryGetValue(index, out bool wr) && wr;
            }

            if (alreadyRecording)
            {
                // Keep current page/recorder alive, just enforce buttons
                SetWebTileButtons(index, true);
                return;
            }

            // Fresh web load: reset any old recording state + close old file
            StopWebRecordingInternal(index);  // safe even if not recording
            lock (_webRecLock)
            {
                _webIsRecording[index] = false;
            }

            // Ensure correct buttons BEFORE and AFTER navigate
            //  SetWebTileButtons(index, true);   // will show Record (not Stop)

            // Navigate AFTER reset + hooks
            try
            {
                // Force a fresh load (avoid cached peer connection) with cache-buster
                string webUrl = url ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(webUrl))
                {
                    string sep = webUrl.Contains("?") ? "&" : "?";
                    webUrl = webUrl + sep + "t=" + DateTime.UtcNow.Ticks;
                }

                // Arm auto-record for the next 'stream_playing'
                bool isLiveRecord = false;
                try { isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }
                lock (_webRecLock) { _webAutoArmed[index] = isLiveRecord; }

                // Hard reset before navigate
                try { if (wv.CoreWebView2 != null) wv.CoreWebView2.Navigate("about:blank"); } catch { }

                wv.Source = new Uri(webUrl);
            }
            catch
            {
            }

            // Final enforce (important: navigation can trigger UI changes)
            SetWebTileButtons(index, true);
        }
        private void SwitchSlotToVlc(int index)
        {
            if (index < 0) return;

            // set mode first
            if (isWebSlot != null && index < isWebSlot.Length)
                isWebSlot[index] = false;

            // restore all VLC buttons
            SetWebTileButtons(index, false);

            var wv = webViews?[index];
            if (wv != null && !wv.IsDisposed)
            {
                try { wv.Visible = false; } catch { }
            }

            var pb = GetTilePictureBox(index);
            if (pb != null) pb.Visible = true;
        }
        private void ClearWebSlot(int index)
        {
            try
            {
                if (index < 0) return;

                // do NOT stop recording here (handled by close / stop button)

                if (isWebSlot != null && index < isWebSlot.Length) isWebSlot[index] = false;
                if (webUrls != null && index < webUrls.Length) webUrls[index] = null;
                if (webReady != null && index < webReady.Length) webReady[index] = false;
                if (_webIsRecording != null) _webIsRecording[index] = false; // if this is a dict, remove key


                var wv = (webViews != null && index < webViews.Length) ? webViews[index] : null;
                if (wv != null && !wv.IsDisposed)
                {
                    try { wv.Visible = false; } catch { }
                    try
                    {
                        if (wv.CoreWebView2 != null)
                            wv.CoreWebView2.Navigate("about:blank");
                        else
                            wv.Source = null;
                    }
                    catch { }

                    try { wv.Stop(); } catch { } // keep last
                }

                var pb = GetTilePictureBox(index);
                if (pb != null) pb.Visible = true;
            }
            catch { }
        }
        private static float ClampF(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
        private void ClampZoomCenter(int slotIndex)
        {
            if (zoomCenter == null || zoomFactor == null) return;
            if (slotIndex < 0 || slotIndex >= zoomCenter.Length) return;

            float factor = zoomFactor[slotIndex];
            if (factor < 1.0f) factor = 1.0f;

            // When scaling around center, visible region is w/factor x h/factor
            float halfW = (OUT_W / factor) / 2f;
            float halfH = (OUT_H / factor) / 2f;

            var c = zoomCenter[slotIndex];
            c.X = ClampF(c.X, halfW, OUT_W - halfW);
            c.Y = ClampF(c.Y, halfH, OUT_H - halfH);

            zoomCenter[slotIndex] = c;
        }
        private void ForceRedrawSlot(int index)
        {
            try
            {
                CameraSlot slot = null;
                lock (_slotsLock)
                {
                    if (index >= 0 && index < _slots.Count)
                        slot = _slots[index];
                }
                if (slot?.PictureBox == null) return;

                var pb = slot.PictureBox;
                if (pb.IsDisposed || !pb.IsHandleCreated) return;

                // IMPORTANT:
                // Do NOT call RenderBufferWithBoxes_UI() or pb.Refresh() here.
                // Live playback already triggers frequent UI renders; forcing synchronous refresh can deadlock/freeze the UI.
                pb.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        if (_isChangingGrid || slot.IsDisposing) return;
                        pb.Invalidate(); // request repaint asynchronously
                    }
                    catch { }
                }));
            }
            catch { }
        }
        private void HookWebViewRecordingForSlot(int slotIndex, WebView2 wv)
        {
            if (wv == null || wv.CoreWebView2 == null) return;
            if (_webHookedSlots.Contains(slotIndex)) return;

            _webHookedSlots.Add(slotIndex);

            wv.CoreWebView2.WebMessageReceived += (s, e) =>
            {
                // IMPORTANT: ignore late messages while grid is rebuilding
                if (_isChangingGrid) return;

                try
                {
                    using (var doc = System.Text.Json.JsonDocument.Parse(e.WebMessageAsJson))
                    {
                        var root = doc.RootElement;
                        string type = root.GetProperty("type").GetString() ?? "";

                        // ================= STREAM PLAYING =================
                        if (type == "stream_playing")
                        {
                            bool isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]);

                            if (isLiveRecord)
                            {
                                // If this slot wasn't armed yet (e.g., after reconnect), arm it now.
                                if (!_webAutoArmed.ContainsKey(slotIndex))
                                    _webAutoArmed[slotIndex] = true;

                                if (_webAutoArmed.TryGetValue(slotIndex, out bool armed) && armed)
                                {
                                    _webAutoArmed[slotIndex] = false;
                                    wv.CoreWebView2.PostWebMessageAsJson("{\"type\":\"START_RECORD\"}");
                                }
                            }
                            return;
                        }

                        // ================= RECORD START =================
                        if (type == "rec_start")
                        {
                            string camName = GetOnlyDeviceName(
                                (labelvalue != null && slotIndex < labelvalue.Length)
                                    ? labelvalue[slotIndex]
                                    : null,
                                slotIndex);

                            string baseFolder = Path.Combine(
                                AppDomain.CurrentDomain.BaseDirectory,
                                "Videos",
                                "Live_Recordings");

                            string dateFolder = DateTime.Now.ToString("yyyyMMdd");
                            string camFolder = Path.Combine(baseFolder, dateFolder, camName);
                            Directory.CreateDirectory(camFolder);

                            string fileName = $"R_{DateTime.Now:yyyyMMdd_HHmmss}_{camName}.webm";
                            string fullPath = Path.Combine(camFolder, fileName);

                            lock (_webRecLock)
                            {
                                // Close previous file for this slot (if any)
                                if (_webRecFs.TryGetValue(slotIndex, out var oldFs))
                                {
                                    try { oldFs.Dispose(); } catch { }
                                    _webRecFs.Remove(slotIndex);
                                }

                                _webRecFs[slotIndex] = new FileStream(
                                    fullPath,
                                    FileMode.Create,
                                    FileAccess.Write,
                                    FileShare.Read);

                                _webRecPath[slotIndex] = fullPath;

                                // mark as recording
                                _webIsRecording[slotIndex] = true;
                                // keep shared recording dictionary in sync (used by Stop All Recording / Start/Stop All)
                                isRecording[slotIndex] = true;
                                SetWebTileButtons(slotIndex, true);
                            }

                            // show STOP button
                            SetRecordButtonsUi(slotIndex, true);
                            return;
                        }

                        // ================= RECORD CHUNK =================
                        if (type == "rec_chunk")
                        {
                            // ignore while grid changing
                            if (_isChangingGrid) return;

                            var arr = root.GetProperty("data");
                            byte[] bytes = new byte[arr.GetArrayLength()];
                            int i = 0;
                            foreach (var b in arr.EnumerateArray())
                                bytes[i++] = (byte)b.GetInt32();

                            lock (_webRecLock)
                            {
                                if (_isChangingGrid) return;

                                if (_webRecFs.TryGetValue(slotIndex, out var fs))
                                    fs.Write(bytes, 0, bytes.Length);
                            }
                            return;
                        }

                        // ================= RECORD STOP =================
                        if (type == "rec_stop" || type == "stream_ended")
                        {
                            StopWebRecordingInternal(slotIndex);

                            lock (_webRecLock)
                            {
                                _webIsRecording[slotIndex] = false;
                                // keep shared recording dictionary in sync
                                isRecording[slotIndex] = false;

                                // re-arm auto recording for next reconnect (if live recording is enabled)
                                bool isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]);
                                _webAutoArmed[slotIndex] = isLiveRecord;

                                SetWebTileButtons(slotIndex, true);
                            }

                            SetRecordButtonsUi(slotIndex, false);
                            return;
                        }
                    }
                }
                catch
                {
                    // optional logging
                }
            };
        }
        private string GetOnlyDeviceName(string labelText, int slotIndex)
        {
            if (string.IsNullOrWhiteSpace(labelText))
                return $"Camera_{slotIndex + 1}";

            // Split by pipe |
            var parts = labelText.Split('|');

            if (parts.Length > 0)
            {
                return parts[0].Trim();
            }

            return labelText.Trim();
        }

        /// <summary>
        /// Sends STOP_RECORD to the WebView2 tile (FITT360/WebRTC) and closes the current file stream safely.
        /// </summary>
        private void StopWebRecording(int slotIndex)
        {
            try
            {
                if (webViews == null || slotIndex < 0 || slotIndex >= webViews.Length) return;

                var wv = webViews[slotIndex];
                if (wv?.CoreWebView2 == null) return;

                // Ask JS to stop sending chunks
                wv.CoreWebView2.PostWebMessageAsJson("{\"type\":\"STOP_RECORD\"}");
            }
            catch { }

            // Safety: close local file stream to avoid locks
            StopWebRecordingInternal(slotIndex);

            lock (_webRecLock)
            {
                _webIsRecording[slotIndex] = false;
                isRecording[slotIndex] = false;
                SetWebTileButtons(slotIndex, true);
            }

            SetRecordButtonsUi(slotIndex, false);
        }

        /// <summary>
        /// Sends STOP_STREAM to the WebView2 tile (optional, if your JS supports it).
        /// </summary>
        private void StopWebStream(int slotIndex)
        {
            try
            {
                if (webViews == null || slotIndex < 0 || slotIndex >= webViews.Length) return;
                var wv = webViews[slotIndex];
                if (wv == null || wv.IsDisposed || wv.CoreWebView2 == null) return;

                // Ask the page to stop WebRTC (if implemented in JS)
                try { wv.CoreWebView2.PostWebMessageAsJson("{\"type\":\"STOP_STREAM\"}"); } catch { }

                // Hard stop: navigate away to break playback/peer connection
                try { wv.CoreWebView2.Navigate("about:blank"); } catch { }

                // Reset state so next StartAll / re-init can auto-record again
                bool isLiveRecord = false;
                try { isLiveRecord = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLiveRecord"]); } catch { }

                lock (_webRecLock)
                {
                    _webIsRecording[slotIndex] = false;
                    _webAutoArmed[slotIndex] = isLiveRecord;
                    _webRecStartedAt.Remove(slotIndex);
                }

                if (isRecording != null && isRecording.ContainsKey(slotIndex))
                    isRecording[slotIndex] = false;

                SetWebTileButtons(slotIndex, true);
                SetRecordButtonsUi(slotIndex, false);
            }
            catch { }
        }

        private void StopWebRecordingInternal(int slotIndex)
        {
            lock (_webRecLock)
            {
                if (_webRecFs.TryGetValue(slotIndex, out var fs))
                {
                    try { fs.Flush(); } catch { }
                    try { fs.Dispose(); } catch { }
                    _webRecFs.Remove(slotIndex);
                }

                _webRecPath.Remove(slotIndex);

                // keep state consistent
                _webIsRecording[slotIndex] = false;
            }
        }
        private void ShowExistingWebTileOnly(int slotIndex)
        {
            if (webViews == null || slotIndex < 0 || slotIndex >= webViews.Length) return;

            var wv = webViews[slotIndex];
            if (wv == null || wv.IsDisposed) return;

            // show web
            wv.Visible = true;
            wv.BringToFront();

            // hide picturebox (if exists)
            var container = wv.Parent as Panel;
            if (container != null)
            {
                foreach (Control c in container.Controls)
                {
                    if (c is PictureBox) c.Visible = false;
                }

                // keep taskbar on top
                var taskbar = container.Controls.OfType<Panel>()
                    .FirstOrDefault(p => p.Dock == DockStyle.Bottom);
                taskbar?.BringToFront();
            }

            // stop button visible
            SetRecordButtonsUi(slotIndex, true);
        }
        private void SetRecordButtonsUi(int slotIndex, bool isRecording)
        {
            if (this.IsDisposed) return;

            void ui()
            {
                if (btnRecordArr == null || btnStopRecordArr == null) return;
                if (slotIndex < 0 || slotIndex >= btnRecordArr.Length) return;

                var btnRec = btnRecordArr[slotIndex];
                var btnStop = btnStopRecordArr[slotIndex];

                if (btnRec != null && !btnRec.IsDisposed) btnRec.Visible = !isRecording;
                if (btnStop != null && !btnStop.IsDisposed) btnStop.Visible = isRecording;

                //if (isRecording && btnStop != null) btnStop.BringToFront();
            }

            if (this.InvokeRequired) this.BeginInvoke((Action)ui);
            else ui();
        }

    }
}
