using AegentCamApp;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.DAL;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using NAudio.SoundFont;
using NAudio.Wave;
using Newtonsoft.Json;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Azure.Core.HttpHeader;
//using static System.Net.Mime.MediaTypeNames;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;
using Timer = System.Windows.Forms.Timer;

namespace AegentVMS
{
    public partial class FormPlayAIVideo : Form
    {
        private LibVLC _libVLC;
        private Timer _progressTimer;
        private int _fileID;
        private string ReserveDate;
        private DataTable fullResults;
        private MediaPlayer[] _players = new MediaPlayer[4];
        private VideoView[] _videoViews = new VideoView[4];
        private MediaPlayer _mediaPlayer, _mediaPlayer1, _mediaPlayer2, _mediaPlayer3, _mediaPlayer4;
        public int VideoWidth { get; set; }
        public int VideoHeight { get; set; }
        public int DeviceTypeID { get; set; }
        public string VideoFilePath { get; set; }
        long totalTime;
        private int currentRowIndex = 0; // Track the current playing row index
        public string AWSVideoFilePath { get; set; }
        public bool IsAWSSetup { get; set; }
        // Store original layout state
        private DockStyle originalDock_panelGridView;
        private DockStyle originalDock_panelVideo;
        private DockStyle originalDock_videoView;
        private DockStyle originalDock_panelIcon;

        private Point originalLoc_panelGridView;
        private Point originalLoc_panelVideo;
        private Point originalLoc_videoView;
        private Point originalLoc_panelIcon;

        private Size originalSize_panelGridView;
        private Size originalSize_panelVideo;
        private Size originalSize_videoView;
        private Size originalSize_panelIcon;
        private DataTable _objectSegments;
        private Label lblObjects;
        private ListBox lstObjects;

        private AegentBusinessAccess _common;
        public bool IsAdvancedSearch { get; set; }
        private DataTable _aiObjects;
        public double? SeekToSeconds { get; set; }
        private bool isFullscreen = false;
        public List<string> SelectedSearchObjects { get; set; }
        public string AutoDetectObject { get; set; }
        public bool StartDetectionOnLoad { get; internal set; }
        // TEMP: Disable Object Detection completely
        private bool _disableDetect = true;

        //  OBJECT DETECTION FIELDS
        private TransparentOverlayPanel _overlayPanel;
        private readonly object _detLock = new object();
        private List<Detection> _lastDetections = new List<Detection>();
        private long _lastDetectionsTimeMs = 0;

        private CancellationTokenSource _detCts;
        private Task _detTask;

        // detection throttle
        private int _detEveryNFrames = 6;  // detect every 6th frame
        private int _maxDetFps = 6;        // cap detection loop fps
        private Timer _overlayRefreshTimer;

        // ---------------- YOLO + Callback Slots ----------------
        private InferenceSession _yolo;
        private string[] _labels;

        private const int OUT_W = 1280;   // must match SetVideoFormat()
        private const int OUT_H = 720;    // must match SetVideoFormat()
        private const int OUT_PITCH = OUT_W * 4;

        private const int YoloW = 640;
        private const int YoloH = 640;
        private const float ConfTh = 0.55f;     // clean boxes
        private const float NmsTh = 0.45f;      // remove duplicates
        private const int InferIntervalMs = 120; // run yolo every 120ms

        // ---- VLC vmem rendering ----
        private PictureBox _pb;
        private byte[] _frameBuffer;
        private GCHandle _frameHandle;
        private IntPtr _framePtr;
        private Bitmap _frameBmp;
        private readonly object _frameSync = new object();

        private uint _vmemW = 1280;
        private uint _vmemH = 720;
        private uint _vmemPitch; // w * 4

        // ===== Detection Toggle =====
        private bool _detEnabled = false;          // OFF by default
        private string _currentSource = null;      // current file path / url
        private bool _useVmemCallbacks = false;    // true for local playback that uses DisplayCb()

        private Button btnObjectDetect;
        //private bool _gridDetectionActive = false;
        private string _gridSelectedObject = null;
        private bool _isClosing = false;
        private bool _isDisposing = false;

        private static readonly Dictionary<string, string[]> ObjectAliasMap =
                        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                        {
                                        { "Gun", new[] { "Gun", "handgun", "longgun" } },
                                        { "Automobile", new[] { "automobile", "car", "truck", "bus", "motorbike" } },
                                        { "Knife", new[] { "Knife" } },
                                        { "Fire", new[] { "Fire" } }
                        };


        //private bool isFullscreen = false;

        public FormPlayAIVideo(string videoFilePath, int fileID, int deviceTypeID, string reserveDate, DataTable Results, int RowIndex)
        {
            InitializeComponent();
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "PlayAIVideo");
            string headervalue = ClsCommon.LoadFormHeaderValue("PlayAIVideo", 39, "FormPlayAIVideo", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(System.Windows.Forms.Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);

            CreateObjectDetectionButtonNearClose();
            // ---- YOLO init ----
            string labelsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom.names");
            _labels = File.Exists(labelsPath) ? File.ReadAllLines(labelsPath) : new string[0];

            string onnxPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "yolov8n_new.onnx");
            if (!File.Exists(onnxPath))
            {
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "MissingONNX", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
              //  MessageBox.Show("Missing yolov8m.onnx next to exe.");
            }
            else
            {
                var so = new SessionOptions();
                try { so.AppendExecutionProvider_DML(0); } catch { }
                so.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;
                _yolo = new InferenceSession(onnxPath, so);
            }
          

            fullResults = Results;
            VideoGridView.Visible = false;
            panelVideo.Visible = true;
            DeviceTypeID = deviceTypeID;
            VideoFilePath = videoFilePath;
            ReserveDate = reserveDate;
            _fileID = fileID;
            btnFullScreen.Visible = true;
            btnNormal.Visible = false;
            currentRowIndex = RowIndex;
            btn_Zoom.Visible = true;
            btn_ZoomOut.Visible = false;

            toolTip1.SetToolTip(btnPlay, "Play");
            toolTip1.SetToolTip(btnPause, "Pause");
            toolTip1.SetToolTip(btnDownload, "Download");
            toolTip1.SetToolTip(btnFullScreen, "FullScreen");
            toolTip1.SetToolTip(btnNormal, "NormalScreen");
            toolTip1.SetToolTip(btnAll, "AllFrames");
            toolTip1.SetToolTip(btnLeftVideo, "1st Frame");
            toolTip1.SetToolTip(btnCenterVideo, "2nd Frame");
            toolTip1.SetToolTip(btnRightVideo, "3rd Frame");
            toolTip1.SetToolTip(btnReplay, "Replay");
            toolTip1.SetToolTip(btnPrev, "Prev Video");
            toolTip1.SetToolTip(btnNext, "Next Video");
            toolTip1.SetToolTip(btn_Zoom, "ZoomIn");
            toolTip1.SetToolTip(btn_ZoomOut, "ZoomOut");

            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            DataTable dtAccessSettings = new DataTable();
            var data1 = dtAccessSettings?.Rows.Count > 0 ? Convert.ToString(dtAccessSettings.Rows[0]["Data1"]) : null;
            IsAWSSetup = !string.IsNullOrEmpty(data1);
        }
        private void CreateObjectDetectionButtonNearClose()
        {
            if (btnObjectDetect != null) return;

            btnObjectDetect = new Button();
            btnObjectDetect.Name = "btnObjectDetect";
            btnObjectDetect.Text = "OD : OFF";
            btnObjectDetect.Width = 90;
            btnObjectDetect.Height = 26;


            btnObjectDetect.FlatStyle = FlatStyle.Flat;
            btnObjectDetect.FlatAppearance.BorderSize = 0;
            btnObjectDetect.BackColor = Color.FromArgb(230, 230, 230);
            btnObjectDetect.ForeColor = Color.Black;
            btnObjectDetect.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            // Add to TOP HEADER panel
            kryptonPanel2.Controls.Add(btnObjectDetect);

            // Position near Close button (top-right)
            btnObjectDetect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnObjectDetect.Top = 6;
            btnObjectDetect.Left = kryptonPanel2.Width - btnObjectDetect.Width - 50;

            // keep position on resize
            kryptonPanel2.Resize += (s, e) =>
            {
                btnObjectDetect.Left = kryptonPanel2.Width - btnObjectDetect.Width - 50;
            };

            //btnObjectDetect.Click += (s, e) =>
            //{
            //    SetDetectionEnabled(!_detEnabled);
            //};
            btnObjectDetect.Visible = false;
            //SetDetectionEnabled(false);   
        }
        private void SetDetectionEnabled(bool enabled)
        {
            _detEnabled = enabled;

            if (btnObjectDetect.InvokeRequired)
            {
                btnObjectDetect.BeginInvoke(new Action(() =>
                {
                    UpdateDetectionUI(enabled);
                }));
            }
            else
            {
                UpdateDetectionUI(enabled);
            }
            if (!enabled)
            {
                StopObjectDetection();

                lock (_detLock)
                {
                    _lastDetections.Clear();
                    _lastDetectionsTimeMs = 0;
                }

                _overlayPanel?.BeginInvoke(new Action(() =>
                {
                    _overlayPanel.Invalidate();
                    _pb?.Invalidate();
                }));

                return;
            }
            if (!_useVmemCallbacks && !string.IsNullOrEmpty(_currentSource))
            {
                StartObjectDetectionForCurrentSource(_currentSource);
            }
        }
        private void UpdateDetectionUI(bool enabled)
        {
            btnObjectDetect.Text = enabled ? "OD : ON" : "OD : OFF";
            btnObjectDetect.BackColor = enabled ? Color.LimeGreen : Color.LightGray;
            btnObjectDetect.ForeColor = enabled ? Color.White : Color.Black;
        }

        private async void SearchPlayVideo_Load(object sender, EventArgs e)
        {

            if (IsAdvancedSearch)
            {
                LoadAIObjectsIfNeeded();
                //FillAIValuesIntoLeftGrid();
                ConfigureLeftGridForAI();
            }

            if (VideoGridView.Columns.Count == 0)
            {
                VideoGridView.AutoGenerateColumns = false;

                VideoGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "fileid",
                    DataPropertyName = "fileid",
                    Visible = false
                });

                // Object
                VideoGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "object_class",
                    HeaderText = "Object",
                    DataPropertyName = "object_class"
                });

                // Time (sec)
                VideoGridView.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = "timestamp_seconds",
                    HeaderText = "Time (sec)",
                    DataPropertyName = "timestamp_seconds"
                });

                //// Confidence
                //VideoGridView.Columns.Add(new DataGridViewTextBoxColumn
                //{
                //    Name = "confidence",
                //    HeaderText = "Confidence",
                //    DataPropertyName = "confidence"
                //});
            }

            VideoGridView.AutoGenerateColumns = false;
            VideoGridView.DataSource = _aiObjects;

            VideoGridView.Visible = true;
            FormatGridColumns();

            SelectRow(currentRowIndex);
            this.Size = new System.Drawing.Size(1500, 678);
            this.Location = new System.Drawing.Point(
                  (Screen.PrimaryScreen.WorkingArea.Width - this.Width) / 2,
                  (Screen.PrimaryScreen.WorkingArea.Height - this.Height) / 2
              );
            int deviceTypeID = Convert.ToInt32(DeviceTypeID);
            string deviceType = deviceTypeID == 11 ? "FITT360PB" : "Other";

            if (deviceType == "FITT360PB")
            {
                btnAll.Visible = true;
                btnLeftVideo.Visible = true;
                btnRightVideo.Visible = true;
                btnCenterVideo.Visible = true;
            }
            else
            {
                btnAll.Visible = false;
                btnLeftVideo.Visible = false;
                btnRightVideo.Visible = false;
                btnCenterVideo.Visible = false;
            }

            // AUTO SELECT FIRST AI OBJECT
            if (IsAdvancedSearch &&
                VideoGridView.Rows.Count > 0 &&
                VideoGridView.Rows[0].Cells["object_class"].Value != null)
            {
                VideoGridView.ClearSelection();
                VideoGridView.Rows[0].Selected = true;

                _gridSelectedObject =
                    VideoGridView.Rows[0].Cells["object_class"].Value.ToString(); 
            }
            
            Core.Initialize(); // Initialize LibVLC
            _libVLC = new LibVLC();
            PlayVideoProcess();
            btnDownload.Visible = false;
            btnPrev.Visible = false;
            btnNext.Visible = false;
            btn_Zoom.Visible = false;
            btn_ZoomOut.Visible = false;
            //await Task.Run(() => DeleteExistingAVIVideos());
            //await Task.Delay(10000); // wait 10 seconds before proceeding
            //await ProcessGridRowsAVIVideotoDownload();


        }
        // ===================== OVERLAY (OBJECT DETECTION) =====================
        private void EnsureOverlay()
        {
            if (_overlayPanel == null)
            {
                _overlayPanel = new TransparentOverlayPanel();

                // overlay must be CHILD of videoView (not videoView.Parent)
                _overlayPanel.Parent = videoView;
                _overlayPanel.Dock = DockStyle.Fill;
                _overlayPanel.BringToFront();

                _overlayPanel.Paint += OverlayPanel_Paint;

                // keep always on top of videoView
                videoView.ControlAdded += (s, e) => _overlayPanel?.BringToFront();
                videoView.SizeChanged += (s, e) => _overlayPanel?.BringToFront();
            }

            if (_overlayRefreshTimer == null)
            {
                _overlayRefreshTimer = new Timer();
                _overlayRefreshTimer.Interval = 80;
                _overlayRefreshTimer.Tick += (s, e) =>
                {
                    try
                    {
                        if (_overlayPanel == null) return;
                        _overlayPanel.BringToFront();   // IMPORTANT
                        _overlayPanel.Invalidate();
                    }
                    catch { }
                };
                _overlayRefreshTimer.Start();
            }
        }


        private void OverlayPanel_Paint(object sender, PaintEventArgs e)
        {
            try
            {
                if (_disableDetect) return;
                //if (!_gridDetectionActive) return;
                if (_isClosing) return;
                if (!_detEnabled) return;
                if (_overlayPanel == null) return;
                int vw = VideoWidth > 0 ? VideoWidth : OUT_W;
                int vh = VideoHeight > 0 ? VideoHeight : OUT_H;


                List<Detection> dets;
                long detTime;
                lock (_detLock)
                {
                    dets = _lastDetections?.ToList() ?? new List<Detection>();
                    detTime = _lastDetectionsTimeMs;
                }

                if (dets.Count == 0) return;

                long cur = _mediaPlayer?.Time ?? 0;
                // ignore stale detections
                if (cur > 0 && detTime > 0 && Math.Abs(cur - detTime) > 1500)
                    return;

                var g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                Rectangle client = _overlayPanel.ClientRectangle;

                float sx = client.Width / (float)vw;
                float sy = client.Height / (float)vh;
                float scale = Math.Min(sx, sy);

                float drawW = vw * scale;
                float drawH = vh * scale;
                float offX = (client.Width - drawW) / 2f;
                float offY = (client.Height - drawH) / 2f;


                using (var pen = new Pen(Color.Lime, 2f))
                using (var bg = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
                using (var font = new Font("Segoe UI", 9f, FontStyle.Bold))
                using (var textBrush = new SolidBrush(Color.White))
                {
                    foreach (var d in dets)
                    {
                        float x = (float)d.Box.X * scale + offX;
                        float y = (float)d.Box.Y * scale + offY;
                        float w = (float)d.Box.Width * scale;
                        float h = (float)d.Box.Height * scale;

                        var rect = new RectangleF(x, y, w, h);
                        g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);

                        string label = string.IsNullOrWhiteSpace(d.Label)
                            ? $"{d.ClassId} {d.Score:0.00}"
                            : $"{d.Label} {d.Score:0.00}";

                        var size = g.MeasureString(label, font);
                        var labelRect = new RectangleF(rect.X, rect.Y - size.Height - 2, size.Width + 6, size.Height + 2);
                        if (labelRect.Y < 0) labelRect.Y = rect.Y + 2;

                        g.FillRectangle(bg, labelRect);
                        g.DrawString(label, font, textBrush, labelRect.X + 3, labelRect.Y + 1);
                    }
                }
            }
            catch { }
        }

        private void StartObjectDetectionForCurrentSource(string source)
        {
            StopObjectDetection();

            _currentSource = source;
            _detCts = new CancellationTokenSource();

            _detTask = Task.Run(() =>
                DetectionLoop(source, _detCts.Token),
                _detCts.Token
            );
        }


        private void StopObjectDetection()
        {
            try
            {
                _detEnabled = false;

                if (_detCts != null)
                {
                    _detCts.Cancel();
                    _detCts.Dispose();
                    _detCts = null;
                }

                _detTask = null;  

                lock (_detLock)
                {
                    _lastDetections.Clear();
                    _lastDetectionsTimeMs = 0;
                }
            }
            catch { }
        }

        private void DetectionLoop(string source, CancellationToken token)
        {
            try
            {
                using (var cap = new VideoCapture(source))
                {
                    if (!cap.IsOpened())
                        return;

                    int frameIndex = 0;
                    var frame = new Mat();
                    int minDelayMs = 1000 / Math.Max(1, _maxDetFps);

                    while (!token.IsCancellationRequested)
                    {
                        int loopStart = Environment.TickCount;

                        // try to sync OpenCV to LibVLC time occasionally (helps on seek)
                        if (frameIndex % 30 == 0 && _mediaPlayer != null && _mediaPlayer.Length > 0)
                        {
                            long t = _mediaPlayer.Time;
                            if (t > 0)
                                cap.Set(VideoCaptureProperties.PosMsec, t);
                        }

                        if (!cap.Read(frame) || frame.Empty())
                            break;

                        frameIndex++;

                        if (frameIndex % _detEveryNFrames != 0)
                        {
                            SleepToLimit(loopStart, minDelayMs, token);
                            continue;
                        }

                        // IMPORTANT: this method must exist in your project (you already had it earlier)
                        // It must return boxes in ORIGINAL VIDEO PIXEL COORDS (not resized coords)
                        List<Detection> dets = DetectYolov8(frame);

                        long tMs = (long)cap.Get(VideoCaptureProperties.PosMsec);

                        lock (_detLock)
                        {
                            _lastDetections = dets ?? new List<Detection>();
                            _lastDetectionsTimeMs = tMs;
                        }

                        SleepToLimit(loopStart, minDelayMs, token);
                    }
                }
            }
            catch
            {
                // log if you want
            }
        }

        private void SleepToLimit(int loopStartTick, int minDelayMs, CancellationToken token)
        {
            int spent = unchecked(Environment.TickCount - loopStartTick);
            int remaining = minDelayMs - spent;
            if (remaining > 0)
            {
                try { Task.Delay(remaining, token).Wait(token); } catch { }
            }
        }
        // =====================================================================
        private async void DeleteExistingAVIVideos()
        {
            try
            {
                if (fullResults != null)
                {
                    if (fullResults.Rows.Count > 0)
                    {
                        string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
                        var files = Directory.GetFiles(folderPath);
                        if (files.Length == 0)
                        {
                            return;
                        }
                        // Extract filenames from fullResults (assuming a column named "FileName" exists)
                        var existingFileParts = fullResults.AsEnumerable()
                                                            .Select(row => row.Field<string>("FileName")) // Adjust column name if needed
                                                            .Where(name => !string.IsNullOrEmpty(name))
                                                            .ToList(); // Store as a list for substring checks

                        int deletedFiles = 0;
                        int skippedFiles = 0;
                        await Task.Run(() =>
                        {
                            Parallel.ForEach(files, file =>
                            {
                                string fileName = Path.GetFileName(file);
                                fileName = fileName.Replace("_combined.mp4", ".avi");
                                bool containsSubstring = existingFileParts.Any(part =>
                                    fileName.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0); // Use IndexOf for case-insensitive check

                                if (containsSubstring)
                                {
                                    Interlocked.Increment(ref skippedFiles);
                                }
                                else
                                {
                                    try
                                    {
                                        File.Delete(file);
                                        Interlocked.Increment(ref deletedFiles);
                                    }
                                    catch (Exception)
                                    {
                                        //Console.WriteLine($"Failed to delete '{fileName}': {ex.Message}");
                                    }
                                }
                            });
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Failed to delete Error: {ex.Message}");
            }

        }


        private void SelectRow(int currentRowIndex)
        {
            if (currentRowIndex >= 0 && currentRowIndex < VideoGridView.Rows.Count)
            {
                // Deselect all rows
                VideoGridView.ClearSelection();
                // Select the desired row
                VideoGridView.Rows[currentRowIndex].Selected = true;
                // Set focus to the row
                //VideoGridView.CurrentCell = VideoGridView.Rows[currentRowIndex].Cells[3];
            }
        }
        private void FormatGridColumns()
        {
            ClsCommon.LoadDataGridViewHeaders(VideoGridView, "PlayVideo", 32, "PlayVideo", UserSession.UserCaptions);
        }
        
        private void VideoGridView_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                // Non-AI flow not allowed here
                if (!IsAdvancedSearch || e.RowIndex < 0)
                    return;

                if (_mediaPlayer == null)
                    return;

                // READ GRID VALUES (AI GRID)
                string selectedObject = Convert.ToString(
                    VideoGridView.Rows[e.RowIndex].Cells["object_class"].Value
                );

                double seconds = Convert.ToDouble(
                    VideoGridView.Rows[e.RowIndex].Cells["timestamp_seconds"].Value
                );

                long seekMs = (long)(seconds * 1000);

                if (_mediaPlayer.State == VLCState.Ended)
                {
                    _mediaPlayer.Stop();
                    _mediaPlayer.Play();
                    Task.Delay(120).Wait(); 
                }
                _mediaPlayer.Time = seekMs;
                _mediaPlayer.SetPause(false);
                _gridSelectedObject = selectedObject;
                // TEMP: Force OD OFF when grid is used
                _detEnabled = false;
                UpdateDetectionUI(false);
                SetDetectionEnabled(false);

                // Clear old boxes
                lock (_detLock)
                {
                    _lastDetections.Clear();
                }

                _overlayPanel?.Invalidate();
                _pb?.Invalidate();

                
            }
            catch (TaskCanceledException ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("AI seek canceled: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "VideoLoadedTime", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"AI Grid double click error: {ex.Message}");
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "CellContentError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataRow GetCurrentVideoRow()
        {
            if (currentRowIndex < 0 || currentRowIndex >= fullResults.Rows.Count)
                return null;

            return fullResults.Rows[currentRowIndex];
        }

        private async void PlayVideoProcess()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            int deviceTypeID = Convert.ToInt32(DeviceTypeID);
            string deviceType = deviceTypeID == 11 ? "FITT360PB" : "Other";
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            if (deviceType == "FITT360PB")
            {
                btnAll.Visible = true;
                btnLeftVideo.Visible = true;
                btnRightVideo.Visible = true;
                btnCenterVideo.Visible = true;
            }
            else
            {
                btnAll.Visible = false;
                btnLeftVideo.Visible = false;
                btnRightVideo.Visible = false;
                btnCenterVideo.Visible = false;
            }

            if (UserSession.isLocalServer == true)
            {
                if (System.IO.File.Exists(VideoFilePath))
                {
                    string fileExtension = Path.GetExtension(VideoFilePath).ToLower(); // Get file extension

                    string fileName = Path.GetFileName(VideoFilePath);
                    // Get file name without extension
                    string fileNameWithoutExt = Path.GetFileNameWithoutExtension(VideoFilePath);

                    if (fileExtension == ".avi" && DeviceTypeID == 12)
                    {
                        if (UserSession.isLocalServer)
                        {
                            if (fileNameWithoutExt.StartsWith("L_"))
                            {
                                if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                                {
                                    PlayLocalVideo(VideoFilePath);
                                }
                                else
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "ExpandPlayTrackError", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                }
                            }
                            else
                            {
                                if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                                {
                                    ExtractAndPlayAVI(VideoFilePath);
                                }
                                else
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "FileProcess", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                }
                            }

                        }
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                        {
                            PlayLocalVideo(VideoFilePath);
                        }
                        else
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "FileNotAvailable", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }

                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "FileNotExist", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + VideoFilePath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else if (UserSession.isRemoteServer || UserSession.isHybridServer)
            {
                if (string.IsNullOrWhiteSpace(ReserveDate))
                {
                    if (System.IO.File.Exists(VideoFilePath))
                    {
                        string fileExtension = Path.GetExtension(VideoFilePath).ToLower();

                        string fileNameWithoutExt = Path.GetFileNameWithoutExtension(VideoFilePath);

                        if (fileExtension == ".avi" && DeviceTypeID == 12)
                        {
                            if (string.IsNullOrWhiteSpace(ReserveDate))
                            {
                                if (fileNameWithoutExt.StartsWith("L_"))
                                {
                                    if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                                    {
                                        PlayLocalVideo(VideoFilePath);
                                    }
                                    else
                                    {
                                        AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "ExpandPlayTrackError", UserSession.UserCaptions, ref AlertCaption);
                                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    }
                                }
                                
                                else
                                {
                                    if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                                    {
                                        ExtractAndPlayAVI(VideoFilePath);
                                    }
                                    else
                                    {
                                        AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "FileProcess", UserSession.UserCaptions, ref AlertCaption);
                                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    }
                                }

                            }
                            else
                            {
                                string filePath = VideoFilePath; // Video file path
                                string fileName = "DownloadVideo_" + Guid.NewGuid().ToString() + ".avi";
                                await DownloadAVIVideoForWindowsAsync(filePath, fileName);
                            }
                        }
                        else
                        {
                            if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                            {
                                PlayLocalVideo(VideoFilePath);
                            }
                            else
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "ExpandPlayTrackError", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }

                        //var deviceLog = new DeviceLog
                        //{
                        //    UserID = UserSession.UserID,
                        //    LogType = 4, // LogType 4 for playing video
                        //    LogDate = DateTime.Now,
                        //    LogNotes = "Video played",
                        //    LogAction = "",
                        //    FilePath = "",
                        //    FileID = _fileID
                        //};

                        //commonService.InsertDeviceLog(deviceLog);
                    }
                    else
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "VideoFilePathError", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage + " " + VideoFilePath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else
                {
                    string fileExtension = Path.GetExtension(VideoFilePath).ToLower();

                    if (fileExtension == ".avi" && DeviceTypeID == 12)
                    {
                        if (string.IsNullOrWhiteSpace(ReserveDate))
                        {
                            if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                            {
                                ExtractAndPlayAVI(VideoFilePath);
                            }
                            else
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "VideoFileNotFound", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }
                        else
                        {
                            string filePath = VideoFilePath; // Video file path
                            string fileName = "DownloadVideo_" + Guid.NewGuid().ToString() + ".avi";
                            await DownloadAVIVideoForWindowsAsync(filePath, fileName);
                        }
                    }
                    else
                    {
                        PlayServerStream(VideoFilePath);
                    }
                    //var deviceLog = new DeviceLog
                    //{
                    //    UserID = UserSession.UserID,
                    //    LogType = 4, // LogType 4 for playing video
                    //    LogDate = DateTime.Now,
                    //    LogNotes = "Video played",
                    //    LogAction = "",
                    //    FilePath = "",
                    //    FileID = _fileID
                    //};
                    //commonService.InsertDeviceLog(deviceLog);
                }
            }

            var deviceLog = new DeviceLog
            {
                UserID = UserSession.UserID,
                LogType = 7, // playing video
                LogDate = DateTime.Now,
                LogNotes = "FileID:" + _fileID + " | File Path:" + VideoFilePath,
                LogAction = "Video played",
                FilePath = VideoFilePath,
                FileID = _fileID
            };

            commonService.InsertDeviceLog(deviceLog);
        }
        // Event triggered when the current video ends
        private async void MediaPlayer_EndReached(object sender, EventArgs e)
        {
            try
            {
                // Force last frame render
                ForceSeekToEnd();

                await Task.Delay(120);

                if (_isClosing) return;

                this.Invoke(new Action(() =>
                {
                    _mediaPlayer?.SetPause(true);
                }));
            }
            catch { }
        }
        private void ForceSeekToEnd()
        {
            if (_mediaPlayer == null || _mediaPlayer.Length <= 0)
                return;

            long end = _mediaPlayer.Length - 50; // last 50ms safe
            if (end > 0)
                _mediaPlayer.Time = end;
        }


        // Function to trigger the next row's double-click event
        private void PlayNextRowVideo()
        {
            if (currentRowIndex >= 0 && currentRowIndex < VideoGridView.Rows.Count - 1)
            {
                int nextIndex = currentRowIndex + 1; // Move to next row
                // Select the next row
                VideoGridView.ClearSelection();
                VideoGridView.Rows[nextIndex].Selected = true;
                VideoGridView.CurrentCell = VideoGridView.Rows[nextIndex].Cells[3]; // Set focus to trigger double-click
                                                                                    // Simulate the double-click event
                VideoGridView_CellContentDoubleClick(VideoGridView, new DataGridViewCellEventArgs(1, nextIndex));
                // Update the current row index
                currentRowIndex = nextIndex;
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "NoMoreVideos", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private void SearchPlayVideo_FormClosing(object sender, FormClosingEventArgs e)
        {
            
            _isClosing = true;
            _detEnabled = false;
            StopObjectDetection();
            if (_overlayRefreshTimer != null)
            {
                _overlayRefreshTimer.Stop();
                _overlayRefreshTimer.Dispose();
                _overlayRefreshTimer = null;
            }

            if (_progressTimer != null)
            {
                _progressTimer.Stop();
                _progressTimer.Dispose();
                _progressTimer = null;
            }
            if (_mediaPlayer != null)
            {
                _mediaPlayer.Stop();
                _mediaPlayer.Dispose();
                _mediaPlayer = null;
            }
            if (_libVLC != null)
            {
                _libVLC.Dispose();
                _libVLC = null;
            }
        }
        private async void PlayLocalVideo(string filePath)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            string fileExtension = Path.GetExtension(filePath).ToLower(); // Get file extension
            btn_Zoom.Visible = false;
            btn_ZoomOut.Visible = false;

            int deviceTypeID = Convert.ToInt32(DeviceTypeID);
            string deviceType = deviceTypeID == 11 ? "FITT360PB" : "Other";

            if (deviceType == "FITT360PB")
            {
                btnAll.Visible = true;
                btnLeftVideo.Visible = true;
                btnRightVideo.Visible = true;
                btnCenterVideo.Visible = true;
            }
            else
            {
                btnAll.Visible = false;
                btnLeftVideo.Visible = false;
                btnRightVideo.Visible = false;
                btnCenterVideo.Visible = false;
            }
            if (UserSession.isLocalServer)
            {
                if (!System.IO.File.Exists(filePath))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "PlayLocalVideo", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + filePath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else if (UserSession.isHybridServer || UserSession.isRemoteServer)
            {
                DataTable dtAccessSettings = new DataTable();
                dtAccessSettings = commonService.GetUserSettingsByID(UserSession.CustomerID, UserSession.UserID);
                if (dtAccessSettings != null)
                {
                    if (dtAccessSettings.Rows.Count > 0)
                    {
                        if (string.IsNullOrEmpty(Convert.ToString(dtAccessSettings.Rows[0]["Data1"])))
                        {
                            filePath = VideoFilePath;
                        }
                        else
                        {
                            filePath = AWSVideoFilePath;
                        }
                    }
                    else
                    {
                        filePath = VideoFilePath;

                    }
                }
                else
                {
                    filePath = VideoFilePath;
                }
            }

            //_libVLC = new LibVLC();
            ////// Stop and dispose of the existing media player safely
            //if (videoView.MediaPlayer != null)
            //{
            //    if (videoView.MediaPlayer.IsPlaying)
            //    {
            //        videoView.MediaPlayer.Stop();
            //        System.Threading.Thread.Sleep(100); // Allow time for cleanup
            //    }
            //    await Task.Delay(100);
            //    videoView.MediaPlayer.Dispose();
            //    videoView.MediaPlayer = null;
            //}
            EnsureOverlay();

            if (_libVLC != null) { try { _libVLC.Dispose(); } catch { } }
            _libVLC = new LibVLC();

            if (videoView.MediaPlayer != null)
            {
                try { if (videoView.MediaPlayer.IsPlaying) videoView.MediaPlayer.Stop(); } catch { }
                try { videoView.MediaPlayer.Dispose(); } catch { }
                videoView.MediaPlayer = null;
            }

            // 1) Create MediaPlayer FIRST
            _mediaPlayer = new MediaPlayer(_libVLC);
            videoView.MediaPlayer = _mediaPlayer;

            // 2) Init picturebox surface
            InitVmemSurface();

            // 3) Setup vmem buffer
            _vmemW = (uint)(VideoWidth > 0 ? VideoWidth : OUT_W);
            _vmemH = (uint)(VideoHeight > 0 ? VideoHeight : OUT_H);
            _vmemPitch = _vmemW * 4;

            FreeVmem();

            _frameBuffer = new byte[_vmemPitch * _vmemH];
            _frameHandle = GCHandle.Alloc(_frameBuffer, GCHandleType.Pinned);
            _framePtr = _frameHandle.AddrOfPinnedObject();

            _frameBmp = new Bitmap((int)_vmemW, (int)_vmemH, (int)_vmemPitch,
                PixelFormat.Format32bppRgb, _framePtr);

            // 4) NOW SetVideoFormat / Callbacks (because _mediaPlayer is not null)
            _mediaPlayer.SetVideoFormat("RV32", _vmemW, _vmemH, _vmemPitch);
            _mediaPlayer.SetVideoCallbacks(LockCb, UnlockCb, DisplayCb);

            // 5) show bitmap
            _pb.Image = _frameBmp;

            // 6) create media and play
            var media = new Media(_libVLC, new Uri(filePath));
            media.Parse(MediaParseOptions.ParseLocal);

            _mediaPlayer.Play(media);
            _mediaPlayer.Playing += (s, e) =>
            {
                _useVmemCallbacks = true;
                SetDetectionEnabled(false);
            };
            _mediaPlayer.Mute = false;
            //_mediaPlayer.EndReached += MediaPlayer_EndReached;

            media.Parse(MediaParseOptions.ParseLocal);

            media.ParsedChanged += (sender, args) =>
            {
                if (args.ParsedStatus == MediaParsedStatus.Done)
                {
                    var videoTrack = media.Tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                    if (videoTrack.Data.Video.Width > 0 && videoTrack.Data.Video.Height > 0)
                    {
                        VideoWidth = (int)videoTrack.Data.Video.Width;
                        VideoHeight = (int)videoTrack.Data.Video.Height;
                    }
                    totalTime = media.Duration;
                }
            };

            _progressTimer = new Timer { Interval = 1000 };
            _progressTimer.Tick += UpdateProgressBar;
            _progressTimer.Start();

            _mediaPlayer.Play(media);
            _mediaPlayer.Mute = false;
            //_mediaPlayer.EndReached += MediaPlayer_EndReached;
            //SetDetectionEnabled(false);

            // ENABLE DETECTION AFTER PLAY STARTS
            _mediaPlayer.Playing += (s, e) =>
            {
                _useVmemCallbacks = true; 

                if (IsAdvancedSearch && !string.IsNullOrEmpty(_gridSelectedObject))
                {
                    SetDetectionEnabled(true);                   
                }
            };

            btnPlay.Visible = false;
            btnPause.Visible = true;

            progressBar.MouseDown += ProgressBar_MouseDown;
            progressBar.MouseMove += ProgressBar_MouseMove;
            progressBar.MouseUp += ProgressBar_MouseUp;

            //  start detection on this source
            //StartObjectDetectionForCurrentSource(filePath);
        }
        private IntPtr LockCb(IntPtr opaque, IntPtr planes)
        {
            // planes is pointer-to-pointer; write our buffer pointer into it
            Marshal.WriteIntPtr(planes, _framePtr);
            return IntPtr.Zero;
        }

        private void UnlockCb(IntPtr opaque, IntPtr picture, IntPtr planes)
        {
            // no-op
        }
        private int _dispCount = 0;
        private void DisplayCb(IntPtr opaque, IntPtr picture)
        {
            // Always repaint video frame
            _pb.BeginInvoke(new Action(() => _pb.Invalidate()));

            // TEMP: skip detection only
            if (_disableDetect)
                return;
            if (_isClosing) return;
            try
            {
                if (_pb == null || _pb.IsDisposed) return;

                // Live detection OFF
                if (!_detEnabled)
                {
                    _pb.BeginInvoke(new Action(() => _pb.Invalidate()));
                    return;
                }

                _dispCount++;
                if (_dispCount % _detEveryNFrames != 0)
                {
                    _pb.BeginInvoke(new Action(() => _pb.Invalidate()));
                    return;
                }

                Mat bgr;
                lock (_frameSync)
                {
                    var bgra = Mat.FromPixelData(
                        (int)_vmemH, (int)_vmemW,
                        MatType.CV_8UC4,
                        _framePtr,
                        (long)_vmemPitch
                    );

                    bgr = new Mat();
                    Cv2.CvtColor(bgra, bgr, ColorConversionCodes.BGRA2BGR);
                }

                // LIVE YOLO
                var dets = DetectYolov8(bgr);

                //FILTER BY GRID SELECTION
                if (!string.IsNullOrEmpty(_gridSelectedObject))
                {
                    if (ObjectAliasMap.TryGetValue(_gridSelectedObject, out var cocoClasses))
                    {
                        dets = dets
                            .Where(d => cocoClasses.Contains(
                                d.Label,
                                StringComparer.OrdinalIgnoreCase))
                            .ToList();
                    }
                }
                //if (!string.IsNullOrEmpty(_gridSelectedObject))
                //{
                //    if (ObjectAliasMap.TryGetValue(_gridSelectedObject, out var aliases))
                //    {
                //        dets = dets
                //            .Where(d => aliases.Contains(d.Label, StringComparer.OrdinalIgnoreCase))
                //            .ToList();
                //    }
                //}

                lock (_detLock)
                {
                    _lastDetections = dets;
                    _lastDetectionsTimeMs = _mediaPlayer?.Time ?? 0;
                }

                bgr.Dispose();

                _pb.BeginInvoke(new Action(() => _pb.Invalidate()));
            }
            catch { }
        }

        private void FreeVmem()
        {
            lock (_frameSync)
            {
                try { _frameBmp?.Dispose(); } catch { }
                _frameBmp = null;

                if (_frameHandle.IsAllocated) _frameHandle.Free();
                _framePtr = IntPtr.Zero;
                _frameBuffer = null;
            }
        }
       
        private void btnCancelMP4_Click(object sender, EventArgs e)
        {
            if (_isClosing) return;
            _isClosing = true;

            try
            {
                _isClosing = true;

                SetDetectionEnabled(false);
                StopObjectDetection();

                if (_overlayRefreshTimer != null)
                {
                    _overlayRefreshTimer.Stop();
                    _overlayRefreshTimer.Dispose();
                    _overlayRefreshTimer = null;
                }

                if (_progressTimer != null)
                {
                    _progressTimer.Stop();
                    _progressTimer.Dispose();
                    _progressTimer = null;
                }

                if (_mediaPlayer != null)
                {
                    try { _mediaPlayer.Stop(); } catch { }
                    try { _mediaPlayer.Dispose(); } catch { }
                    _mediaPlayer = null;
                }

                if (_libVLC != null)
                {
                    try { _libVLC.Dispose(); } catch { }
                    _libVLC = null;
                }

                // CLEAR callbacks objects
                _frameBuffer = null;
                _framePtr = IntPtr.Zero;

                BeginInvoke(new Action(Close));
            }
            catch
            {
                Close();
            }
        }


        private void btnNormal_Click(object sender, EventArgs e)
        {
            progressBar.Value = 0;
            lblTime.Text = "00:00 / 00:00";
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.WindowState = FormWindowState.Normal;

            kryptonPanel2.Visible = true;
            panelGrid.Visible = true;

            // Restore docks
            panelgridandview.Dock = originalDock_panelGridView;
            panelVideo.Dock = originalDock_panelVideo;
            videoView.Dock = originalDock_videoView;
            panelicon.Dock = originalDock_panelIcon;

            // Restore locations
            panelgridandview.Location = originalLoc_panelGridView;
            panelVideo.Location = originalLoc_panelVideo;
            videoView.Location = originalLoc_videoView;
            panelicon.Location = originalLoc_panelIcon;

            // Restore sizes
            panelgridandview.Size = originalSize_panelGridView;
            panelVideo.Size = originalSize_panelVideo;
            videoView.Size = originalSize_videoView;
            panelicon.Size = originalSize_panelIcon;

            btnFullScreen.Visible = true;
            btnNormal.Visible = false;
            UpdateProgressBar(null, EventArgs.Empty);

            isFullscreen = false;
        }
        private void btnPrev_Click(object sender, EventArgs e)
        {
            if (currentRowIndex > 0)
            {
                int nextIndex = currentRowIndex - 1; // Move to prev row

                // Select the next row
                VideoGridView.ClearSelection();
                VideoGridView.Rows[nextIndex].Selected = true;
                VideoGridView.CurrentCell = VideoGridView.Rows[nextIndex].Cells[3]; // Set focus to trigger double-click
                                                                                    // Simulate the double-click event
                VideoGridView_CellContentDoubleClick(VideoGridView, new DataGridViewCellEventArgs(1, nextIndex));

                // Update the current row index
                currentRowIndex = nextIndex;
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "PlaybackFinished", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private void btnNext_Click(object sender, EventArgs e)
        {
            if (currentRowIndex >= 0 && currentRowIndex < VideoGridView.Rows.Count - 1)
            {
                int nextIndex = currentRowIndex + 1; // Move to next row

                // Select the next row
                VideoGridView.ClearSelection();
                VideoGridView.Rows[nextIndex].Selected = true;
                VideoGridView.CurrentCell = VideoGridView.Rows[nextIndex].Cells[3]; // Set focus to trigger double-click
                                                                                    // Simulate the double-click event
                VideoGridView_CellContentDoubleClick(VideoGridView, new DataGridViewCellEventArgs(1, nextIndex));

                // Update the current row index
                currentRowIndex = nextIndex;
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "btnNext", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private async Task ProcessGridRowsAVIVideotoDownload()
        {
            try
            {
                string sourceDbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
                Directory.CreateDirectory(sourceDbPath);
                //int rowCount = 0;
                foreach (DataGridViewRow row in VideoGridView.Rows)
                {
                    if (row.IsNewRow) continue;
                    //// Limit to first 20 rows
                    //if (rowCount >= 20) break;
                    //rowCount++;

                    string reserveDate = Convert.ToString(row.Cells["RestoreDate"].Value);
                    string filePath = Convert.ToString(row.Cells["FilePath"].Value);
                    string fileName = Convert.ToString(row.Cells["FileName"].Value);
                    int objDeviceTypeID = Convert.ToInt32(row.Cells["DeviceTypeID"].Value);
                    string fullPath;

                    if (!string.IsNullOrEmpty(reserveDate))
                    {
                        if (UserSession.isLocalServer)
                            fullPath = Path.Combine(UserSession.RootFolderPath, filePath, fileName);
                        else
                            fullPath = Path.Combine(filePath, fileName);
                    }
                    else
                    {
                        string localPath = UserSession.isLocalServer ? UserSession.RootFolderPath : UserSession.LocalPath;
                        fullPath = Path.Combine(localPath, filePath, fileName);
                    }

                    if (File.Exists(fullPath))
                    {
                        string fileExtension = Path.GetExtension(fullPath).ToLower();
                        if (fileExtension == ".avi" && objDeviceTypeID == 12)
                        {
                            if (UserSession.isLocalServer)
                            {
                                if (!string.IsNullOrWhiteSpace(fullPath) && File.Exists(fullPath))
                                {
                                    string baseName = Path.GetFileNameWithoutExtension(fileName);

                                    // Merge into one video
                                    string outputCombinedPath = Path.Combine(sourceDbPath, $"{baseName}_combined.mp4");

                                    if (!System.IO.File.Exists(outputCombinedPath))
                                    {
                                        await Task.Run(() => CombineAVIVideoTracks(fullPath, outputCombinedPath));

                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"ProcessGridRowsAVIVideotoDownload Error: {ex.Message}");
            }
        }
        private void PlayLocalVideoWithMagnify(string filePath)
        {
            int deviceTypeID = Convert.ToInt32(DeviceTypeID);
            string deviceType = deviceTypeID == 11 ? "FITT360PB" : "Other";

            btnAll.Visible = false;
            btnRightVideo.Visible = false;
            btnCenterVideo.Visible = false;
            btnLeftVideo.Visible = false;

            if (UserSession.isLocalServer)
            {
                if (!System.IO.File.Exists(filePath))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "PlayLocalVideo", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + filePath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else if (UserSession.isHybridServer || UserSession.isRemoteServer)
            {
                filePath = AWSVideoFilePath;
            }

            EnsureOverlay();

            _libVLC = new LibVLC(
                "--vout=direct3d11",
                "--no-video-title-show",
                "--avcodec-hw=none",
                "--video-filter=magnify"
            );

            if (videoView.MediaPlayer != null)
            {
                if (videoView.MediaPlayer.IsPlaying)
                {
                    videoView.MediaPlayer.Stop();
                    Thread.Sleep(100);
                }

                videoView.MediaPlayer.Dispose();
                videoView.MediaPlayer = null;
            }

            _mediaPlayer = new MediaPlayer(_libVLC);
            videoView.MediaPlayer = _mediaPlayer;

            var media = new Media(_libVLC, new Uri(filePath));
            media.AddOption(":video-filter=magnify");
            media.AddOption(":magnify-x=0.5");
            media.AddOption(":magnify-y=0.5");
            media.AddOption(":magnify-radius=0.2");
            media.AddOption(":magnify-factor=2.0");
            media.Parse(MediaParseOptions.ParseLocal);

            media.ParsedChanged += (sender, args) =>
            {
                if (args.ParsedStatus == MediaParsedStatus.Done)
                {
                    var videoTrack = media.Tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                    if (videoTrack.Data.Video.Width > 0 && videoTrack.Data.Video.Height > 0)
                    {
                        VideoWidth = (int)videoTrack.Data.Video.Width;
                        VideoHeight = (int)videoTrack.Data.Video.Height;
                    }
                    totalTime = media.Duration;
                }
            };

            _progressTimer = new Timer { Interval = 1000 };
            _progressTimer.Tick += UpdateProgressBar;
            _progressTimer.Start();

            _mediaPlayer.Play(media);
            //_mediaPlayer.EndReached += MediaPlayer_EndReached;

            btnPlay.Visible = false;
            btnPause.Visible = true;

            progressBar.MouseDown += ProgressBar_MouseDown;
            progressBar.MouseMove += ProgressBar_MouseMove;
            progressBar.MouseUp += ProgressBar_MouseUp;

            // detection still works (OpenCV reads same filePath/AWSVideoFilePath)
            _currentSource = filePath;
            _useVmemCallbacks = false; // magnify is not using your vmem callbacks currently

            //if (_detEnabled)
            //    //StartObjectDetectionForCurrentSource(filePath);
            //else
            //    StopObjectDetection();

        }
        private void PlayServerStream(string videoUrl)
        {
            try
            {
                EnsureOverlay();

                string filePath = videoUrl;
                int customerId = UserSession.CustomerID;
                int userId = UserSession.UserID;
                string baseApiUrl = UserSession.ApiUrl;
                string streamUrl = string.Empty;

                if (IsAWSSetup)
                    streamUrl = $"{baseApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(filePath)}&customerId={customerId}&userId={userId}";
                else
                    streamUrl = $"{baseApiUrl}/File/DownloadNetworkVideo?filePath={Uri.EscapeDataString(filePath)}";

                Core.Initialize();
                AWSVideoFilePath = streamUrl;

                ClearMediaPlayer();
                //_mediaPlayer.EndReached += MediaPlayer_EndReached;
                videoView.MediaPlayer = _mediaPlayer;

                var media = new Media(_libVLC, new Uri(streamUrl));
                media.Parse(MediaParseOptions.ParseLocal);

                media.ParsedChanged += (sender, args) =>
                {
                    if (args.ParsedStatus == MediaParsedStatus.Done)
                    {
                        var videoTrack = media.Tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                        if (videoTrack.Data.Video.Width > 0 && videoTrack.Data.Video.Height > 0)
                        {
                            VideoWidth = (int)videoTrack.Data.Video.Width;
                            VideoHeight = (int)videoTrack.Data.Video.Height;
                        }
                        totalTime = media.Duration;
                    }
                };

                _progressTimer = new Timer { Interval = 1000 };
                _progressTimer.Tick += UpdateProgressBar;
                _progressTimer.Start();

                _mediaPlayer.Play(media);
                SetDetectionEnabled(true);

                btnPlay.Visible = false;
                btnPause.Visible = true;
                btn_Zoom.Visible = false;
                btn_ZoomOut.Visible = false;

                progressBar.MouseDown += ProgressBar_MouseDown;
                progressBar.MouseMove += ProgressBar_MouseMove;
                progressBar.MouseUp += ProgressBar_MouseUp;

                _currentSource = streamUrl;
                _useVmemCallbacks = false;               
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "PlayServerStream", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " Error: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Stream Video Error: {ex.Message}");
            }
        }
        private void btnAll_Click(object sender, EventArgs e)
        {
            btn_Zoom.Visible = true;
            btn_ZoomOut.Visible = false;
            try
            {
                videoView.MediaPlayer.Pause();
                _mediaPlayer.CropGeometry = $"{VideoWidth}x{VideoHeight}+{0}+0";

                _mediaPlayer.SetPause(true);
                _mediaPlayer.SetPause(false);
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private void btnLeftVideo_Click(object sender, EventArgs e)
        {
            btn_Zoom.Visible = false;
            btn_ZoomOut.Visible = false;
            try
            {
                videoView.MediaPlayer.Pause();
                int cropWidth = VideoWidth / 3;
                int videoHeight = VideoHeight;
                int cropX = 0;
                // Apply cropping (LibVLC format: "widthxheight+x+y")
                _mediaPlayer.CropGeometry = $"{cropWidth}x{videoHeight}+{cropX}+0";
                videoView.MediaPlayer = _mediaPlayer;
                _mediaPlayer.SetPause(true);
                _mediaPlayer.SetPause(false);
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private void btnCenterVideo_Click(object sender, EventArgs e)
        {
            btn_Zoom.Visible = false;
            btn_ZoomOut.Visible = false;
            try
            {
                videoView.MediaPlayer.Pause();
                int cropWidth = VideoWidth / 3;
                int videoHeight = VideoHeight;
                int cropX = cropWidth * 2; // Third section (Angle2)
                // Apply cropping
                _mediaPlayer.CropGeometry = $"{cropX}x{VideoHeight}+{cropWidth}+0";
                videoView.MediaPlayer = _mediaPlayer;
                _mediaPlayer.SetPause(true);
                _mediaPlayer.SetPause(false);
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private void btnRightVideo_Click(object sender, EventArgs e)
        {
            btn_Zoom.Visible = false;
            btn_ZoomOut.Visible = false;
            try
            {
                videoView.MediaPlayer.Pause();
                // Divide the video into 3 equal parts
                int cropWidth = VideoWidth / 3;
                int videoHeight = VideoHeight;
                int cropX = cropWidth * 3; // Third section (Angle3)
                int cropX1 = cropWidth * 2;
                // Apply cropping
                _mediaPlayer.CropGeometry = $"{cropX}x{VideoHeight}+{cropX1}+0";
                videoView.MediaPlayer = _mediaPlayer;
                _mediaPlayer.SetPause(true);
                _mediaPlayer.SetPause(false);
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private void btnReplay_Click(object sender, EventArgs e)
        {
            btn_Zoom.Visible = false;
            btn_ZoomOut.Visible = false;
            progressBar.Value = 0;
            lblTime.Text = "00:00 / 00:00";
           
            if (UserSession.isLocalServer)
            {
                if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                {
                    PlayLocalVideo(VideoFilePath);
                }
                else
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "btnReplay", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else if (UserSession.isRemoteServer || UserSession.isHybridServer)
            {
                if (string.IsNullOrWhiteSpace(ReserveDate))
                {
                    if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                    {
                        PlayLocalVideo(VideoFilePath);
                    }
                    else
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "PlayLocalVideoError", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else
                {
                    DataTable dtAccessSettings = new DataTable();
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    dtAccessSettings = commonService.GetUserSettingsByID(UserSession.CustomerID, UserSession.UserID);
                    if (dtAccessSettings != null)
                    {
                        if (dtAccessSettings.Rows.Count > 0)
                        {
                            if (!string.IsNullOrEmpty(Convert.ToString(dtAccessSettings.Rows[0]["Data1"])))
                            {
                                PlayServerStream(VideoFilePath);
                            }
                            else
                            {
                                PlayLocalVideo(VideoFilePath);
                            }
                        }
                        else
                        {
                            PlayLocalVideo(VideoFilePath);
                        }
                    }

                }
            }
        }
        private void UpdateProgressBar(object sender, EventArgs e)
        {
            if (_mediaPlayer != null && _mediaPlayer.IsPlaying)
            {
                if (_mediaPlayer.Length > 0)
                {
                    int currentTime = (int)_mediaPlayer.Time;
                    int totalTime = (int)_mediaPlayer.Length;

                    progressBar.Value = (int)((double)currentTime / totalTime * 100);
                    lblTime.Text = $"{TimeSpan.FromMilliseconds(currentTime):mm\\:ss} / {TimeSpan.FromMilliseconds(totalTime):mm\\:ss}";
                }
            }
        }
        private bool isDragging = false; // Track if the user is dragging the progress bar
        private long dragSeekTime = 0;   // Store the drag seek time
        // Mouse Down - Start Dragging
        private void ProgressBar_MouseDown(object sender, MouseEventArgs e)
        {
            if (_mediaPlayer != null && _mediaPlayer.Length > 0)
            {
                isDragging = true;
                double ratio = (double)e.X / progressBar.Width;
                dragSeekTime = (long)(ratio * _mediaPlayer.Length); // Store the new seek position
                progressBar.Value = (int)(ratio * 100); // Update UI without affecting playback
            }
        }
        // Mouse Move - Update Progress Bar While Dragging
        private void ProgressBar_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging && _mediaPlayer != null && _mediaPlayer.Length > 0)
            {
                double ratio = (double)e.X / progressBar.Width;
                dragSeekTime = (long)(ratio * _mediaPlayer.Length); // Update stored seek position
                progressBar.Value = (int)(ratio * 100);
                lblTime.Text = $"{TimeSpan.FromMilliseconds(dragSeekTime):mm\\:ss} / {TimeSpan.FromMilliseconds(_mediaPlayer.Length):mm\\:ss}";
            }
        }
        // Mouse Up - Seek to New Position and Resume
        private void ProgressBar_MouseUp(object sender, MouseEventArgs e)
        {
            if (isDragging && _mediaPlayer != null && _mediaPlayer.Length > 0)
            {
                _mediaPlayer.Time = dragSeekTime; // Seek to new position
                isDragging = false; // Reset dragging state
            }
        }
        private void ClearMediaPlayer()
        {
            if (_libVLC != null)
            {
                _libVLC?.Dispose();
            }

            // Ensure LibVLC is initialized
            _libVLC = new LibVLC();

            if (videoView.MediaPlayer != null)
            {
                videoView.Dispose();
                _mediaPlayer.Dispose();
            }

            // Create MediaPlayer instances
            _mediaPlayer = new MediaPlayer(_libVLC);

        }
        //MP4 VIDEO EVENT
        //private void btnPlay_Click(object sender, EventArgs e)
        //{
        //    videoView.MediaPlayer.Pause();
        //    _mediaPlayer.SetPause(false);
        //    btnPlay.Visible = false;
        //    btnPause.Visible = true;
        //}
        private void btnPlay_Click(object sender, EventArgs e)
        {
            if (_mediaPlayer == null) return;

            _mediaPlayer.SetPause(false);

            // AUTO START DETECTION FOR FIRST OBJECT
            if (IsAdvancedSearch &&
                !string.IsNullOrEmpty(_gridSelectedObject))
            {
                SetDetectionEnabled(true);
                
            }

            lock (_detLock)
            {
                _lastDetections.Clear();
            }

            _overlayPanel?.Invalidate();
            _pb?.Invalidate();

            btnPlay.Visible = false;
            btnPause.Visible = true;
        }

        private void btnPause_Click(object sender, EventArgs e)
        {
            videoView.MediaPlayer.Pause();
            _mediaPlayer.SetPause(true);
            btnPlay.Visible = true;
            btnPause.Visible = false;
        }
        private async void btnDownload_Click(object sender, EventArgs e)
        {
            try
            {
                string filePath = VideoFilePath; // Video file path
                string fileName = "DownloadVideo_" + Guid.NewGuid().ToString() + ".mp4";

                string selectedPath = "";
                using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
                {
                    folderDialog.Description = "Select download location";
                    if (folderDialog.ShowDialog() == DialogResult.OK)
                    {
                        selectedPath = folderDialog.SelectedPath;
                    }
                    else
                    {
                        // User cancelled or closed the dialog — stop the process
                        return;  // Exits the current method cleanly
                    }
                }

                if (UserSession.isLocalServer)
                {
                    DownloadVideoFromLocalPathAsync(filePath, fileName, selectedPath);
                }
                else if (UserSession.isRemoteServer || UserSession.isHybridServer)
                {
                    if (string.IsNullOrWhiteSpace(ReserveDate))
                    {
                        if (!string.IsNullOrWhiteSpace(VideoFilePath) && System.IO.File.Exists(VideoFilePath))
                        {
                            DownloadVideoFromLocalPathAsync(filePath, fileName, selectedPath);
                        }
                        else
                        {
                            string AlertCaption = string.Empty;
                            string AlertMessage = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "btnDownload", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                    else
                    {
                        await DownloadVideoForWindowsAsync(filePath, fileName, selectedPath);
                    }
                }

                var deviceLog = new DeviceLog
                {
                    UserID = UserSession.UserID,
                    LogType = 10, // "Download Video"
                    LogDate = DateTime.Now,
                    LogNotes = "Video downloaded",
                    LogAction = "FileID:" + _fileID + " | File Path:" + filePath,
                    FilePath = filePath,
                    FileID = _fileID
                };
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.InsertDeviceLog(deviceLog);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
            }
        }
        private void btnFullScreen_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (!isFullscreen)
            {
                // Save docks
                originalDock_panelGridView = panelgridandview.Dock;
                originalDock_panelVideo = panelVideo.Dock;
                originalDock_videoView = videoView.Dock;
                originalDock_panelIcon = panelicon.Dock;

                // Save locations
                originalLoc_panelGridView = panelgridandview.Location;
                originalLoc_panelVideo = panelVideo.Location;
                originalLoc_videoView = videoView.Location;
                originalLoc_panelIcon = panelicon.Location;

                // Save sizes
                originalSize_panelGridView = panelgridandview.Size;
                originalSize_panelVideo = panelVideo.Size;
                originalSize_videoView = videoView.Size;
                originalSize_panelIcon = panelicon.Size;

                isFullscreen = true;
                btn_Zoom.Visible = false;
                UpdateProgressBar(null, EventArgs.Empty);
            }

            try
            {
                this.FormBorderStyle = FormBorderStyle.None;
                this.WindowState = FormWindowState.Maximized;

                // Hide header
                kryptonPanel2.Visible = false;

                // Hide left grid
                panelGrid.Visible = false;

                // Video fills entire top-area
                panelgridandview.Dock = DockStyle.Fill;
                panelVideo.Dock = DockStyle.Fill;
                videoView.Dock = DockStyle.Fill;

                // Bottom controls stay bottom
                panelicon.Dock = DockStyle.Bottom;

                btnFullScreen.Visible = false;
                btnNormal.Visible = true;
                btn_Zoom.Visible = false;
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "FullScreenError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

               // MessageBox.Show("Fullscreen Error: " + ex.Message);
            }
        }


        private void DownloadVideoFromLocalPathAsync(string sourcePath, string fileName, string selectedPath)
        {
            try
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                // Ensure the source file exists
                if (!System.IO.File.Exists(sourcePath))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "DownloadVideo", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Get the Downloads folder path
                string downloadsPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string destinationPath = Path.Combine(selectedPath, fileName);

                // Copy the file to the destination
                System.IO.File.Copy(sourcePath, destinationPath, overwrite: true);

                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "DownloadVideoDirectory", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + destinationPath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                // Handle errors
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while DownloadVideoFromLocalPathAsync: " + ex.Message);
            }
        }
        private async Task DownloadVideoForWindowsAsync(string videoUrl, string fileName, string selectedPath)
        {
            try
            {
                int customerId = UserSession.CustomerID;
                int userId = UserSession.UserID;
                string BaseApiUrl = UserSession.ApiUrl;
                string serverVideoUrl = $"{BaseApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(videoUrl)}&customerId={customerId}&userId={userId}";

                string downloadfileName = System.IO.Path.GetFileName(videoUrl);
                //string videoDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads";
                string videoDirectory = selectedPath;

                if (!Directory.Exists(videoDirectory))
                {
                    Directory.CreateDirectory(videoDirectory);
                }

                string tempFilePath = System.IO.Path.Combine(videoDirectory, downloadfileName);

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(30);
                    HttpResponseMessage response = await client.GetAsync(serverVideoUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception("Failed to download video from server.");
                    }

                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;

                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "DownloadVideoDirectory", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + videoDirectory, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);

            }
        }
        private async Task DownloadAVIVideoForWindowsAsync(string videoUrl, string fileName)
        {
            try
            {
                var docList = new List<string>();
                string filePath = videoUrl;
                int customerId = UserSession.CustomerID;
                int userId = UserSession.UserID;
                string baseApiUrl = UserSession.ApiUrl;
                string apiUrl = string.Empty;
                string objvideoUrl = string.Empty;
                var httpClient = new HttpClient();
                if (IsAWSSetup)
                {
                    apiUrl = $"{baseApiUrl}/File/DownloadAVIVideo?filePath={Uri.EscapeDataString(filePath)}&customerId={customerId}&userId={userId}";
                    var response = await httpClient.GetStringAsync(apiUrl);
                    var result = JsonConvert.DeserializeObject<dynamic>(response);
                    objvideoUrl = result.extractedFiles;
                }
                else
                {

                    apiUrl = $"{baseApiUrl}/File/DownloadAVINetworkVideo?filePath={Uri.EscapeDataString(filePath)}";
                    var response = await httpClient.GetStringAsync(apiUrl);
                    var result = JsonConvert.DeserializeObject<dynamic>(response);
                    objvideoUrl = result.extractedFiles;

                }
                //Core.Initialize();
                ClearMediaPlayer();
                videoView.MediaPlayer = _mediaPlayer;

                //ClearMediaPlayer();
                var media = new Media(_libVLC, new Uri(objvideoUrl));
                media.Parse(MediaParseOptions.ParseLocal); // Parse metadata

                // Handle metadata parsing asynchronously
                media.ParsedChanged += (sender, args) =>
                {
                    if (args.ParsedStatus == MediaParsedStatus.Done)
                    {
                        var videoTrack = media.Tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                        VideoWidth = (int)videoTrack.Data.Video.Width;
                        VideoHeight = (int)videoTrack.Data.Video.Height;
                        totalTime = media.Duration; // Duration in milliseconds
                    }
                };

                // Start progress timer
                _progressTimer = new Timer { Interval = 1000 };
                _progressTimer.Tick += UpdateProgressBar;
                _progressTimer.Start();
                // Play the video
                _mediaPlayer.Play(media);
                _mediaPlayer.Mute = false;

                // Handle when video ends
                //_mediaPlayer.EndReached += MediaPlayer_EndReached;
                btnPlay.Visible = false;
                btnPause.Visible = true;
                // Attach event handlers for dragging support
                progressBar.MouseDown += ProgressBar_MouseDown;
                progressBar.MouseMove += ProgressBar_MouseMove;
                progressBar.MouseUp += ProgressBar_MouseUp;

                //using (var httpClient = new HttpClient())
                //{
                //    HttpResponseMessage response = await httpClient.GetAsync(apiUrl);

                //    if (response.IsSuccessStatusCode)
                //    {
                //        string content = await response.Content.ReadAsStringAsync();

                //        // Deserialize the content into VideoResponse
                //        VideoResponse videoResponse = JsonConvert.DeserializeObject<VideoResponse>(content);

                //        // Now you can access the list of extracted files
                //        List<string> ExtractedFiles = videoResponse.ExtractedFiles;

                //        if (ExtractedFiles.Count != 0)
                //        {

                //            //ClearAVIMediaPlayer();
                //            //btnAVIPlay.Visible = false;
                //            //btnAVIPause.Visible = true;

                //            var media = new Media(_libVLC, new Uri(ExtractedFiles[0]));
                //            media.Parse(MediaParseOptions.ParseLocal); // Parse metadata

                //            media.ParsedChanged += (sender, args) =>
                //            {
                //                if (args.ParsedStatus == MediaParsedStatus.Done)
                //                {
                //                    var videoTrack = media.Tracks.FirstOrDefault(t => t.TrackType == TrackType.Video);
                //                    VideoWidth = (int)videoTrack.Data.Video.Width;
                //                    VideoHeight = (int)videoTrack.Data.Video.Height;
                //                    totalTime = media.Duration; // Duration in milliseconds
                //                }
                //            };

                //            _progressTimer = new Timer { Interval = 1000 };
                //            //_progressTimer.Tick += UpdateProgressBarAvi;
                //            _progressTimer.Start();

                //            //// Play videos inside VideoViews (after assigning MediaPlayer)
                //            //_mediaPlayer1.Play(new Media(_libVLC, new Uri(ExtractedFiles[0])));
                //            //_mediaPlayer2.Play(new Media(_libVLC, new Uri(ExtractedFiles[1])));
                //            //_mediaPlayer3.Play(new Media(_libVLC, new Uri(ExtractedFiles[2])));
                //            //_mediaPlayer4.Play(new Media(_libVLC, new Uri(ExtractedFiles[3])));
                //            //_mediaPlayer1.EndReached += MediaPlayer_EndReached;

                //            // Store media references to keep alive
                //            var mediaList = new List<Media>
                //            {
                //                new Media(_libVLC, new Uri(ExtractedFiles[0])),
                //                new Media(_libVLC, new Uri(ExtractedFiles[1])),
                //                new Media(_libVLC, new Uri(ExtractedFiles[2])),
                //                new Media(_libVLC, new Uri(ExtractedFiles[3]))
                //            };

                //            // Hook up events
                //            _mediaPlayer1.EndReached += MediaPlayer_EndReached;
                //            _mediaPlayer2.EndReached += MediaPlayer_EndReached;
                //            _mediaPlayer3.EndReached += MediaPlayer_EndReached;
                //            _mediaPlayer4.EndReached += MediaPlayer_EndReached;

                //            // Play
                //            _mediaPlayer1.Play(mediaList[0]);
                //            _mediaPlayer2.Play(mediaList[1]);
                //            _mediaPlayer3.Play(mediaList[2]);
                //            _mediaPlayer4.Play(mediaList[3]);

                //        }
                //    }

                //}
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);

            }
        }
        public class VideoResponse
        {
            public List<string> ExtractedFiles { get; set; }
        }
        private async void btnCrop_Click(object sender, EventArgs e)
        {
            string outputFilePath = "";
            string outputAudioPath = "";
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                this.Enabled = false;
                int startTime = int.Parse(txtStartTime.Text); // Example: startTimeEntry is a TextBox for start time
                int endTime = int.Parse(txtEndTime.Text);
                if (string.IsNullOrWhiteSpace(txtStartTime.Text) || !int.TryParse(txtStartTime.Text, out startTime))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "ValidStartTime", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (string.IsNullOrWhiteSpace(txtEndTime.Text) || !int.TryParse(txtEndTime.Text, out endTime))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "ValidEndTime", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (startTime >= endTime)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "InvalidInputError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (startTime >= endTime || startTime < 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "InvalidInput", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }


                string inputFilePath = "";
                if (UserSession.isLocalServer)
                {
                    inputFilePath = VideoFilePath;
                }
                else if (UserSession.isHybridServer || UserSession.isRemoteServer)
                {
                    if (string.IsNullOrWhiteSpace(ReserveDate))
                    {
                        inputFilePath = VideoFilePath;
                    }
                    else
                    {
                        inputFilePath = await DownloadVideoFromServer();
                        if (string.IsNullOrEmpty(inputFilePath))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "DownloadVideoFailed", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                    }
                }

                string selectedPath = "";

                using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
                {
                    folderDialog.Description = "Select download location";
                    if (folderDialog.ShowDialog() == DialogResult.OK)
                    {
                        selectedPath = folderDialog.SelectedPath;
                    }
                    else
                    {
                        // User cancelled or closed the dialog — stop the process
                        return;  // Exits the current method cleanly
                    }
                }

                //Pause Video
                videoView.MediaPlayer.Pause();
                _mediaPlayer.SetPause(true);
                btnPlay.Visible = true;
                btnPause.Visible = false;

                string _splitFilePath = selectedPath;
                string _splitAudioName = "Audio.wav";
                string videoDirectory = System.IO.Path.GetDirectoryName(inputFilePath);
                string videoFileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(inputFilePath);
                outputFilePath = System.IO.Path.Combine(_splitFilePath, $"{videoFileNameWithoutExtension}_{Guid.NewGuid().ToString()}.mp4");
                outputAudioPath = System.IO.Path.Combine(_splitFilePath, $"{_splitAudioName}");
                string finalOutputPath = System.IO.Path.Combine(_splitFilePath, $"{videoFileNameWithoutExtension}_{Guid.NewGuid().ToString()}.mp4");

                // Step 1: Crop the video
                await Task.Run(() => CropVideoWithoutAngles(inputFilePath, outputFilePath, startTime, endTime));

                // Step 2: Crop the audio
                await Task.Run(() => CropAudio(inputFilePath, outputAudioPath, startTime, endTime));

                // Step 3: Combine the video and audio
                await Task.Run(() => CombineVideoAndAudio(outputFilePath, outputAudioPath, finalOutputPath));

                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "CroppedVideo", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + finalOutputPath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                //Play Video
                videoView.MediaPlayer.Pause();
                _mediaPlayer.SetPause(false);
                btnPlay.Visible = false;
                btnPause.Visible = true;

                var deviceLog = new DeviceLog
                {
                    UserID = UserSession.UserID,
                    LogType = 9, // "Split Video"
                    LogDate = DateTime.Now,
                    LogNotes = "Video cropped",
                    LogAction = "FileID:" + _fileID + " | File Path:" + VideoFilePath,
                    FilePath = VideoFilePath,
                    FileID = _fileID
                };

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.InsertDeviceLog(deviceLog);

                txtStartTime.Text = string.Empty;
                txtEndTime.Text = string.Empty;

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
            }
            finally
            {
                CleanupFiles(outputFilePath, outputAudioPath);
                this.Enabled = true;

            }
        }
        private async Task<string> DownloadVideoFromServer()
        {
            try
            {
                int customerId = UserSession.CustomerID;
                int userId = UserSession.UserID;
                string baseApiUrl = UserSession.ApiUrl;
                string serverVideoUrl = $"{baseApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(VideoFilePath)}&customerId={customerId}&userId={userId}";

                string fileName = System.IO.Path.GetFileName(VideoFilePath);
                string videoDirectory = UserSession.LocalPath;

                if (!Directory.Exists(videoDirectory))
                {
                    Directory.CreateDirectory(videoDirectory);
                }
                string tempFilePath = System.IO.Path.Combine(videoDirectory, fileName);

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(30);
                    HttpResponseMessage response = await client.GetAsync(serverVideoUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception("Failed to download video from server.");
                    }

                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }

                return tempFilePath; // Return the path to the downloaded file
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
                return null;
            }
        }
        private void CleanupFiles(params string[] filePaths)
        {
            foreach (var filePath in filePaths)
            {
                try
                {
                    int retries = 3;
                    while (retries > 0)
                    {
                        try
                        {
                            File.Delete(filePath);
                            break;
                        }
                        catch (IOException)
                        {
                            retries--;
                            Task.Delay(500).Wait(); // Wait for 500ms
                        }
                    }
                }
                catch
                {
                    // Log or silently handle if files can't be deleted
                }
            }
        }
        private void CropVideoWithoutAngles(string inputFilePath, string outputFilePath, int startTime, int endTime)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                using (var capture = new VideoCapture(inputFilePath))
                {
                    if (!capture.IsOpened())
                    {

                        AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "OpenVideoError", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    int frameWidth = capture.FrameWidth;
                    int frameHeight = capture.FrameHeight;
                    double fps = capture.Fps;
                    using (var writer = new VideoWriter(outputFilePath, FourCC.MP4V, fps, new OpenCvSharp.Size(frameWidth, frameHeight)))
                    {
                        if (!writer.IsOpened())
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "CropVideoWithoutAngles", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        int startFrame = (int)(fps * startTime);
                        int endFrame = (int)(fps * endTime);

                        capture.Set(VideoCaptureProperties.PosFrames, startFrame);

                        Mat frame = new Mat();
                        for (int i = startFrame; i < endFrame; i++)
                        {
                            if (!capture.Read(frame) || frame.Empty())
                            {
                                break;
                            }

                            writer.Write(frame); // Write the full video frame without cropping angles
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
            }
        }
        private void CropAudio(string inputFilePath, string outputAudioPath, int startTime, int endTime)
        {
            try
            {
                using (var reader = new AudioFileReader(inputFilePath))
                {
                    var outputAudio = new WaveFileWriter(outputAudioPath, reader.WaveFormat);

                    reader.CurrentTime = TimeSpan.FromSeconds(startTime);

                    float[] buffer = new float[reader.WaveFormat.SampleRate];
                    int samplesRead;

                    while ((samplesRead = reader.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (reader.CurrentTime.TotalSeconds >= endTime) break;
                        outputAudio.WriteSamples(buffer, 0, samplesRead);
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
            }
        }
        private void CombineVideoAndAudio(string videoPath, string audioPath, string outputFilePath)
        {
            System.Diagnostics.Process process = null;
            StringBuilder outputBuilder = new StringBuilder();
            StringBuilder errorBuilder = new StringBuilder();

            try
            {
                string ffmpegPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");
                // Check if ffmpeg.exe exists
                if (!System.IO.File.Exists(ffmpegPath))
                {
                    throw new Exception("FFmpeg executable not found at: " + ffmpegPath);
                }

                KillExistingFfmpegProcesses();

                string arguments = $"-i \"{videoPath}\" -i \"{audioPath}\" -c:v copy -c:a aac -strict experimental \"{outputFilePath}\"";

                // Initialize the FFmpeg process
                process = new System.Diagnostics.Process();
                process.StartInfo.FileName = ffmpegPath;
                process.StartInfo.Arguments = arguments;
                process.StartInfo.CreateNoWindow = true;
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;

                // Handle outputs
                process.OutputDataReceived += (sender, e) => { if (e.Data != null) outputBuilder.AppendLine(e.Data); };
                process.ErrorDataReceived += (sender, e) => { if (e.Data != null) errorBuilder.AppendLine(e.Data); };

                // Start the FFmpeg process
                process.Start();

                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                // Wait for FFmpeg process to exit
                process.WaitForExit();

                // Check if FFmpeg process ended with an error
                if (process.ExitCode != 0)
                {
                    string errorMessage = errorBuilder.ToString();
                    throw new Exception($"FFmpeg failed with exit code {process.ExitCode}. Details: {errorMessage}");
                }
            }
            catch (Exception ex)
            {
                // Log the error
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
            }
            finally
            {
                // Ensure the FFmpeg process is killed if it's still running
                if (process != null && !process.HasExited)
                {
                    try
                    {
                        process.Kill();  // Kill the process if it's still running
                        process.WaitForExit();  // Wait for the process to exit
                    }
                    catch (Exception ex)
                    {
                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.LogError("Error killing process: " + ex.Message);
                    }
                }
            }
        }
        private void KillExistingFfmpegProcesses()
        {
            try
            {
                var ffmpegProcesses = System.Diagnostics.Process.GetProcessesByName("ffmpeg");

                foreach (var ffmpegProcess in ffmpegProcesses)
                {
                    // Kill each process
                    ffmpegProcess.Kill();
                    ffmpegProcess.WaitForExit(); // Wait for the process to exit
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error killing existing FFmpeg processes: " + ex.Message);
            }
        }
        private void btn_Zoom_Click(object sender, EventArgs e)
        {
            btn_Zoom.Visible = false;
            btn_ZoomOut.Visible = true;
            long currentTime = 0;
            if (videoView.MediaPlayer != null)
                currentTime = videoView.MediaPlayer.Time;

            // Play with magnify
            PlayLocalVideoWithMagnify(VideoFilePath);

            if (_mediaPlayer != null)
                _mediaPlayer.Time = currentTime;
        }

        private void VideoGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void btn_ZoomOut_Click(object sender, EventArgs e)
        {
            btn_Zoom.Visible = true;
            btn_ZoomOut.Visible = false;

            long currentTime = 0;
            if (videoView.MediaPlayer != null)
                currentTime = videoView.MediaPlayer.Time;

            // Restart playback (normal mode)
            PlayLocalVideo(VideoFilePath);

            Task.Run(async () =>
            {
                await Task.Delay(300);  // IMPORTANT
                if (_mediaPlayer != null)
                    _mediaPlayer.Time = currentTime;
            });
        }


        //private void PlayVideoZoom(string filePath, bool enableZoom)
        //{

        //    //SAVE CURRENT POSITION

        //    long currentTime = 0;
        //    if (videoView.MediaPlayer != null)
        //        currentTime = videoView.MediaPlayer.Time;

        //    // Dispose old player

        //    if (videoView.MediaPlayer != null)
        //    {
        //        if (videoView.MediaPlayer.IsPlaying)
        //            videoView.MediaPlayer.Stop();

        //        videoView.MediaPlayer.Dispose();
        //        videoView.MediaPlayer = null;
        //    }

        //    if (enableZoom)
        //    {
        //        // With magnify filter
        //        _libVLC = new LibVLC(
        //            "--vout=direct3d11",
        //            "--no-video-title-show",
        //            "--avcodec-hw=none",
        //            "--video-filter=magnify"
        //        );
        //    }
        //    else
        //    {
        //        // Normal playback
        //        _libVLC = new LibVLC();
        //    }

        //    _mediaPlayer = new MediaPlayer(_libVLC);
        //    videoView.MediaPlayer = _mediaPlayer;


        //    // Prepare media

        //    Media media = new Media(_libVLC, new Uri(filePath));

        //    if (enableZoom)
        //    {
        //        media.AddOption(":video-filter=magnify");
        //        media.AddOption(":magnify-x=0.5");
        //        media.AddOption(":magnify-y=0.5");
        //        media.AddOption(":magnify-radius=0.2");
        //        media.AddOption(":magnify-factor=2.0");
        //    }

        //    media.Parse(MediaParseOptions.ParseLocal);

        //    _mediaPlayer.Play(media);

        //    // RESTORE POSITION

        //    Task.Run(async () =>
        //    {
        //        await Task.Delay(300);  // Wait for playback start
        //        if (currentTime > 0)
        //            _mediaPlayer.Time = currentTime;
        //    });

        //    btnPlay.Visible = false;
        //    btnPause.Visible = true;
        //}

        private void ExtractAndPlayAVI(string aviFilePath)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (!File.Exists(aviFilePath))
            {
                AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "ExtractAndPlayTracksError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                //ShowAlert("PlayAIVideo", 28, "ExtractAndPlayTracksError");
                return;
            }

            string sourceDbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
            Directory.CreateDirectory(sourceDbPath);

            string baseName = Path.GetFileNameWithoutExtension(aviFilePath);
            string outputCombinedPath = Path.Combine(sourceDbPath, $"{baseName}_combined.mp4");

            if (File.Exists(outputCombinedPath))
            {
                // Already combined — play directly
                VideoFilePath = outputCombinedPath;
                PlayLocalVideo(outputCombinedPath);
                return;
            }

            // Show loader form
            var loader = new FormLoading();
            loader.StartPosition = FormStartPosition.CenterScreen;
            loader.SetMessage("Processing video, please wait...");
            loader.Show(this); // "this" = parent form
            loader.Refresh(); // Force immediate paint
            // Combine video in background
            Task.Run(() =>
            {
                CombineAVIVideoTracks(aviFilePath, outputCombinedPath);

                // Switch to UI thread
                loader.Invoke((Action)(() =>
                {
                    loader.Close(); // Done processing — close loader

                    if (File.Exists(outputCombinedPath))
                    {
                        VideoFilePath = outputCombinedPath;
                        PlayLocalVideo(outputCombinedPath); // ✅ Safe to play now
                    }
                    else
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("PlayAIVideo", 28, "FFmpegcombinefailed", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                       // ShowAlert("PlayAIVideo", 29, "FFmpeg combine failed.");
                    }
                }));
            });
        }
        private void CombineAVIVideoTracks(string inputFile, string outputFile)
        {
            string ffmpegPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");

            string filter =
                "[0:v:0]scale=640:360[v0];" +
                "[0:v:1]scale=640:360[v1];" +
                "[0:v:2]scale=640:360[v2];" +
                "[0:v:3]scale=640:360[v3];" +
                "[v0][v1][v2][v3]xstack=inputs=4:layout=0_0|w0_0|0_h0|w0_h0[v]";

            string arguments = $"-i \"{inputFile}\" -filter_complex \"{filter}\" -map \"[v]\" -map 0:a " +
                               "-c:v libx264 -preset ultrafast -crf 28 -threads 16 -c:a aac -b:a 192k " +
                               $"\"{outputFile}\"";

            ProcessStartInfo processStartInfo = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            try
            {
                using (Process process = Process.Start(processStartInfo))
                {
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    if (process.ExitCode != 0)
                    {
                        //MessageBox.Show("FFmpegCombineError", error);
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                return;
                //MessageBox.Show("CombineTracksError", ex.Message);
            }
        }
        private void ShowAlert(string module, int code, string key)
        {
            string alertCaption = string.Empty;
            string alertMessage = ClsCommon.LoadAlertMessage(module, code, key, UserSession.UserCaptions, ref alertCaption);
            MessageBox.Show(alertMessage, alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        private void LoadAIObjectsIfNeeded()
        {
            if (!IsAdvancedSearch)
                return;

            var commonService = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            _aiObjects = commonService.GetVideoObjectsByFileID(_fileID);

            if (_aiObjects == null || _aiObjects.Rows.Count == 0)
                return;

            if (SelectedSearchObjects != null && SelectedSearchObjects.Any())
            {
                var expanded = new List<string>();

                foreach (var obj in SelectedSearchObjects)
                {
                    if (ObjectAliasMap.TryGetValue(
                        obj, out var aliases))
                        expanded.AddRange(aliases);
                    else
                        expanded.Add(obj);
                }

                expanded = expanded
                    .Select(x => x.ToLower())
                    .Distinct()
                    .ToList();

                var filteredRows = _aiObjects.AsEnumerable()
                    .Where(r =>
                        expanded.Contains(
                            r["object_class"].ToString().ToLower()
                        )
                    );

                _aiObjects = filteredRows.Any()
                    ? filteredRows.CopyToDataTable()
                    : _aiObjects.Clone();
            }
        }



        private void SeekToTime(double seconds)
        {
            if (_mediaPlayer == null) return;

            _mediaPlayer.Time = (long)(seconds * 1000);
        }
        private void ConfigureLeftGridForAI()
        {
            foreach (DataGridViewColumn col in VideoGridView.Columns)
                col.Visible = false;

            if (VideoGridView.Columns.Contains("Object"))
                VideoGridView.Columns["Object"].Visible = true;

            if (VideoGridView.Columns.Contains("TimeSec"))
                VideoGridView.Columns["TimeSec"].Visible = true;

            //if (VideoGridView.Columns.Contains("Confidence"))
            //    VideoGridView.Columns["Confidence"].Visible = true;

            VideoGridView.ReadOnly = true;
            VideoGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }
        // ===================== REQUIRED: Detection types =====================
        public class Detection
        {
            public Rect2d Box { get; set; }       // ✅ for drawing
            public float Score { get; set; }      // ✅ for drawing + NMS
            public int ClassId { get; set; }
            public string Label { get; set; }

            public OpenCvSharp.Rect Rect { get; set; }  // ✅ for IoU
        }

        public class TransparentOverlayPanel : Panel
        {
            public TransparentOverlayPanel()
            {
                SetStyle(ControlStyles.UserPaint |
                         ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.SupportsTransparentBackColor, true);

                BackColor = Color.Transparent;
                Enabled = false;
                TabStop = false;
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.ExStyle |= 0x00000020; // WS_EX_TRANSPARENT (click-through)
                    return cp;
                }
            }
        }
        // ===================== REQUIRED: Your YOLO detect method =====================
        // KEEP your existing DetectYolov8(Mat bgr) here.
        // This stub prevents compile error if you forgot to paste it.
        //private List<Detection> DetectYolov8(Mat bgr)
        //{
        //    if (_yolo == null) return new List<Detection>();

        //    var prep = Preprocess(bgr);
        //    var inputName = _yolo.InputMetadata.Keys.First();

        //    var inputs = new List<NamedOnnxValue>
        //        {
        //            NamedOnnxValue.CreateFromTensor(inputName, prep.Tensor)
        //        };

        //    using (var results = _yolo.Run(inputs))
        //    {
        //        // ---- Print all outputs + pick the correct one ----
        //        Tensor<float> bestTensor = null;
        //        string bestName = "";

        //        foreach (var r in results)
        //        {
        //            var tt = r.AsTensor<float>();
        //            var dd = tt.Dimensions.ToArray();
        //            Debug.WriteLine($"YOLO OUT: {r.Name} => [{string.Join(",", dd)}]");

        //            // Choose tensor that matches YOLOv8 "single output" styles:
        //            // [1,84/85,N] or [1,N,84/85]
        //            if (dd.Length == 3 && dd[0] == 1)
        //            {
        //                if (dd[1] == 84 || dd[1] == 85 || dd[2] == 84 || dd[2] == 85)
        //                {
        //                    bestTensor = tt;
        //                    bestName = r.Name;
        //                }
        //            }
        //        }

        //        if (bestTensor == null)
        //        {
        //            Debug.WriteLine("YOLO: No compatible output tensor found (expected 3D with 84/85).");
        //            return new List<Detection>();
        //        }

        //        var t = bestTensor;
        //        var dims = t.Dimensions.ToArray();
        //        Debug.WriteLine($"USING: {bestName} => [{string.Join(",", dims)}]");

        //        // expected: [1, 84/85, N] or [1, N, 84/85]
        //        if (dims.Length != 3 || dims[0] != 1) return new List<Detection>();

        //        bool chw = (dims[1] == 84 || dims[1] == 85);  // [1, 84, N]
        //        int features = chw ? dims[1] : dims[2];
        //        int count = chw ? dims[2] : dims[1];

        //        bool hasObj = (features == 85);
        //        int classStart = hasObj ? 5 : 4;
        //        int classCount = features - classStart;

        //        var dets = new List<Detection>(256);

        //        for (int i = 0; i < count; i++)
        //        {
        //            float cx = chw ? t[0, 0, i] : t[0, i, 0];
        //            float cy = chw ? t[0, 1, i] : t[0, i, 1];
        //            float w = chw ? t[0, 2, i] : t[0, i, 2];
        //            float h = chw ? t[0, 3, i] : t[0, i, 3];

        //            float obj = hasObj ? (chw ? t[0, 4, i] : t[0, i, 4]) : 1f;

        //            int bestId = -1;
        //            float best = 0f;

        //            for (int c = 0; c < classCount; c++)
        //            {
        //                float s = chw ? t[0, classStart + c, i] : t[0, i, classStart + c];
        //                if (s > best) { best = s; bestId = c; }
        //            }

        //            float conf = best * obj;
        //            if (conf < ConfTh) continue;

        //            // map back from letterboxed 640x640 to original
        //            float x1 = (cx - w / 2f - prep.PadX) / prep.Scale;
        //            float y1 = (cy - h / 2f - prep.PadY) / prep.Scale;
        //            float x2 = (cx + w / 2f - prep.PadX) / prep.Scale;
        //            float y2 = (cy + h / 2f - prep.PadY) / prep.Scale;

        //            x1 = Clamp(x1, 0, bgr.Width - 1);
        //            y1 = Clamp(y1, 0, bgr.Height - 1);
        //            x2 = Clamp(x2, 0, bgr.Width - 1);
        //            y2 = Clamp(y2, 0, bgr.Height - 1);

        //            int rx = (int)x1;
        //            int ry = (int)y1;
        //            int rw = (int)(x2 - x1);
        //            int rh = (int)(y2 - y1);
        //            if (rw < 2 || rh < 2) continue;

        //            string label = (bestId >= 0 && bestId < (_labels?.Length ?? 0)) ? _labels[bestId] : bestId.ToString();

        //            dets.Add(new Detection
        //            {
        //                Rect = new OpenCvSharp.Rect(rx, ry, rw, rh),
        //                Box = new Rect2d(rx, ry, rw, rh),
        //                Score = conf,
        //                ClassId = bestId,
        //                Label = label
        //            });
        //        }

        //        return ApplyNms(dets, NmsTh);
        //    }
        //}
        private List<Detection> DetectYolov8(Mat bgr)
        {
            if (_yolo == null) return new List<Detection>();

            var prep = Preprocess(bgr);
            var inputName = _yolo.InputMetadata.Keys.First();

            var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor(inputName, prep.Tensor)
                };

            using (var results = _yolo.Run(inputs))
            {
                Tensor<float> t = null;

                // ---- Pick first valid 3D output tensor ----
                foreach (var r in results)
                {
                    var tt = r.AsTensor<float>();
                    var dimsSpan = tt.Dimensions;

                    if (dimsSpan.Length == 3 && dimsSpan[0] == 1)
                    {
                        t = tt;
                        Debug.WriteLine(
                            $"YOLO OUT: {r.Name} => [{string.Join(",", dimsSpan.ToArray())}]"
                        );
                        break;
                    }
                }

                if (t == null)
                    return new List<Detection>();

                int[] dims = t.Dimensions.ToArray();

                // -------- Detect layout --------
                // features dimension is small (<=100)
                bool chw = dims[1] <= 100; // [1, C, N]
                int features = chw ? dims[1] : dims[2];
                int count = chw ? dims[2] : dims[1];

                int classCount = _labels.Length;

                // -------- Detect objectness --------
                // YOLOv8:
                // with obj : 4 + 1 + classes
                // no obj   : 4 + classes
                bool hasObj = (features == classCount + 5);
                int classStart = hasObj ? 5 : 4;

                var dets = new List<Detection>(256);

                for (int i = 0; i < count; i++)
                {
                    float cx = chw ? t[0, 0, i] : t[0, i, 0];
                    float cy = chw ? t[0, 1, i] : t[0, i, 1];
                    float w = chw ? t[0, 2, i] : t[0, i, 2];
                    float h = chw ? t[0, 3, i] : t[0, i, 3];

                    float obj = 1f;
                    if (hasObj)
                    {
                        float rawObj = chw ? t[0, 4, i] : t[0, i, 4];
                        obj = Sigmoid(rawObj);
                    }

                    int bestId = -1;
                    float bestScore = 0f;

                    for (int c = 0; c < classCount; c++)
                    {
                        float raw = chw
                            ? t[0, classStart + c, i]
                            : t[0, i, classStart + c];

                        float score = Sigmoid(raw); // ALWAYS sigmoid

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestId = c;
                        }
                    }

                    float conf = hasObj ? bestScore * obj : bestScore;
                    if (conf < ConfTh) continue;

                    // ---- Map back to original image ----
                    float x1 = (cx - w / 2f - prep.PadX) / prep.Scale;
                    float y1 = (cy - h / 2f - prep.PadY) / prep.Scale;
                    float x2 = (cx + w / 2f - prep.PadX) / prep.Scale;
                    float y2 = (cy + h / 2f - prep.PadY) / prep.Scale;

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
                        Box = new Rect2d(rx, ry, rw, rh),
                        Score = conf,
                        ClassId = bestId,
                        Label = (bestId >= 0 && bestId < _labels.Length)
                            ? _labels[bestId]
                            : bestId.ToString()
                    });
                }

                return ApplyNms(dets, NmsTh);
            }
        }

        private static float Sigmoid(float x)
        {
            return (float)(1.0 / (1.0 + Math.Exp(-x)));
        }


        private static List<Detection> ApplyNms(List<Detection> dets, float iouThreshold)
        {
            var result = new List<Detection>();
            var sorted = dets.OrderByDescending(d => d.Score).ToList();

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
        //private List<Detection> DetectYolov8(Mat bgr)
        //{
        //    // TODO: paste your real YOLOv8 ONNX detection here (from your previous code).
        //    // Return Detection list with Box in original frame pixel coordinates.
        //    return new List<Detection>();
        //}
        private void InitVmemSurface()
        {
            if (_pb != null) return;

            _pb = new PictureBox();
            _pb.Dock = DockStyle.Fill;
            _pb.BackColor = Color.Black;
            _pb.SizeMode = PictureBoxSizeMode.Zoom;   // keep aspect
            panelVideo.Controls.Add(_pb);
            _pb.BringToFront();

            _pb.Paint += Pb_Paint;
        }

        private void Pb_Paint(object sender, PaintEventArgs e)
        {
            if (_isClosing) return;
            Bitmap bmp;
            List<Detection> dets;
            //if (!_detEnabled) return;
            // Video already drawn by PictureBox
            if (_disableDetect) return;
            lock (_frameSync)
            {
                bmp = _frameBmp;
                dets = _lastDetections?.ToList() ?? new List<Detection>();
            }

            if (bmp == null) return;

            // PictureBox draws image itself; we only draw boxes on top:
            // Compute how Zoom fits bitmap into PictureBox
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int cw = _pb.ClientSize.Width;
            int ch = _pb.ClientSize.Height;
            float iw = bmp.Width;
            float ih = bmp.Height;

            float scale = Math.Min(cw / iw, ch / ih);
            float drawW = iw * scale;
            float drawH = ih * scale;
            float offX = (cw - drawW) / 2f;
            float offY = (ch - drawH) / 2f;

            using (var pen = new Pen(Color.Lime, 2))
            using (var bg = new SolidBrush(Color.FromArgb(140, 0, 0, 0)))
            using (var font = new Font("Segoe UI", 9, FontStyle.Bold))
            using (var tb = new SolidBrush(Color.White))
            {
                foreach (var d in dets)
                {
                    float x = offX + (float)d.Box.X * scale;
                    float y = offY + (float)d.Box.Y * scale;
                    float w = (float)d.Box.Width * scale;
                    float h = (float)d.Box.Height * scale;

                    g.DrawRectangle(pen, x, y, w, h);

                    string label = string.IsNullOrWhiteSpace(d.Label) ? $"{d.ClassId} {d.Score:0.00}" : $"{d.Label} {d.Score:0.00}";
                    var s = g.MeasureString(label, font);
                    var lr = new RectangleF(x, y - s.Height - 2, s.Width + 6, s.Height + 2);
                    if (lr.Y < 0) lr.Y = y + 2;

                    g.FillRectangle(bg, lr);
                    g.DrawString(label, font, tb, lr.X + 3, lr.Y + 1);
                }
            }
        }

       



    }
}
