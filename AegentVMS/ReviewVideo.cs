using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using NAudio.CoreAudioApi;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using File = System.IO.File;
using Timer = System.Windows.Forms.Timer;

namespace AegentVMS
{
    public partial class FormReviewVideo : Form
    {
        // === Fields ===
        private LibVLC _libVLC;
        private List<MediaPlayer> _mediaPlayers = new List<MediaPlayer>();
        private List<Label> _videoLabels = new List<Label>();
        private List<Panel> _videoPanels = new List<Panel>();
        private List<Label> _noRecordLabels = new List<Label>();

        private TableLayoutPanel videoGrid;
        private TrackBar timeSlider;
        private Label lblStartTime, lblEndTime, lblSelectedTime;
        private Panel pnlLoader;
        private Label lblLoading;
        private Timer playbackTimer = new Timer();
        private double globalTimelineSeconds;
        private DateTime globalStart;
        private DateTime playbackCursor;
        private Button btnPlayPause;
        private bool isPlaying = false;
        private bool isLoaded = false;
        private Dictionary<string, List<(DateTime start, DateTime end, string file)>> cameraTimeline;
        private Panel expandedPanel = null;
        private bool isExpanded = false;

        public FormReviewVideo()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ReviewVideo");
            string headervalue = ClsCommon.LoadFormHeaderValue("ReviewVideo", 39, "FormReviewVideo", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(System.Windows.Forms.Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            Core.Initialize();
            _libVLC = new LibVLC();
            BuildLayout();
        }

        // === UI LAYOUT ===
        private void BuildLayout()
        {
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = Color.Black,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Top filter
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Video grid
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));  // Timeline

            // Ensure pnlTopFilter exists (from designer)
            try
            {
                pnlTopFilter.Dock = DockStyle.Top;
                pnlTopFilter.Height = 100;
            }
            catch { /* designer control missing — adapt if needed */ }

            videoGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Black,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            videoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            videoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            videoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            videoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            _mediaPlayers.Clear();
            _videoLabels.Clear();
            _videoPanels.Clear();
            _noRecordLabels.Clear();

            for (int i = 0; i < 4; i++)
            {
                var container = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.Black,
                    Margin = new Padding(0),
                    Padding = new Padding(0),
                    Tag = i
                };

                var view = new VideoView
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.Black,
                    Margin = new Padding(0),
                    Padding = new Padding(0)
                };

                var player = new MediaPlayer(_libVLC)
                {
                    AspectRatio = "",
                    Scale = 0,
                    Mute = true
                };
                //player.Mute = true; // default mute
                view.MediaPlayer = player;

                container.Resize += (s, e) =>
                {
                    var c = (Panel)s;
                    player.AspectRatio = $"{Math.Max(c.Width, 1)}:{Math.Max(c.Height, 1)}";
                };

                _mediaPlayers.Add(player);
                string Camera = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Camera", UserSession.UserCaptions);

                var lbl = new Label
                {
                    Dock = DockStyle.Top,
                    Height = 25,
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(160, 0, 0, 0),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Padding = new Padding(8, 0, 0, 0),
                    //Text = $"Camera {i + 1}",
                    Text = Camera + $" {i + 1}",
                    Margin = new Padding(0)
                };
                _videoLabels.Add(lbl);

                string objNoRecording = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "NoRecording", UserSession.UserCaptions);

                var lblNoRecording = new Label
                {
                    Text = objNoRecording,
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(120, 0, 0, 0),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 14, FontStyle.Bold),
                    Dock = DockStyle.Fill,
                    Visible = false  // default hidden
                };
                _noRecordLabels.Add(lblNoRecording);

                // === Expand/Restore button ===
                var expandBtn = new Button
                {
                    Text = "⛶",
                    Size = new Size(28, 28),
                    BackColor = Color.FromArgb(60, 60, 60),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                expandBtn.FlatAppearance.BorderSize = 0;
                expandBtn.Location = new Point(container.Width - 35, 5);
                expandBtn.Click += (s, e) =>
                {
                    Button clickedBtn = (Button)s;
                    Panel parentPanel = (Panel)clickedBtn.Parent;
                    HandleExpandClick(parentPanel, clickedBtn);
                };


                // Add controls to container: view goes first (fills), then overlays
                container.Controls.Add(view);
                container.Controls.Add(lbl);
                container.Controls.Add(expandBtn);
                expandBtn.BringToFront();
                container.Controls.Add(lblNoRecording);
                lblNoRecording.BringToFront();

                container.Resize += (s, e) =>
                {
                    expandBtn.Location = new Point(container.Width - 35, 5);
                };

                videoGrid.Controls.Add(container, i % 2, i / 2);
                _videoPanels.Add(container);
            }

            // === Timeline Panel ===
            var timelinePanel = new Panel
            {
                Dock = DockStyle.Fill,
                Height = 80,
                BackColor = Color.FromArgb(30, 30, 30),
                Margin = new Padding(0),
                Padding = new Padding(20, 6, 20, 6)
            };
            string objSelected = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Selected", UserSession.UserCaptions);

            lblSelectedTime = new Label
            {
                Dock = DockStyle.Top,
                Text = objSelected + ": 00:00:00",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Height = 22,
                Margin = new Padding(0, 0, 0, 4)
            };

            var timelineLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            timelineLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            timelineLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            timelineLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            timelineLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));

            lblStartTime = new Label
            {
                Dock = DockStyle.Fill,
                Text = "00:00:00",
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9)
            };

            timeSlider = new TrackBar
            {
                Dock = DockStyle.Fill,
                TickStyle = TickStyle.BottomRight,
                TickFrequency = 30,
                Minimum = 0,
                Maximum = 100,
                Height = 28,
                BackColor = Color.FromArgb(60, 60, 60)
            };

            lblEndTime = new Label
            {
                Dock = DockStyle.Fill,
                Text = "23:59:59",
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9)
            };
            string objPlay = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Play", UserSession.UserCaptions);

            btnPlayPause = new Button
            {
                Text = "▶ " + objPlay,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(0, 160, 0),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Margin = new Padding(10, 0, 0, 0)
            };
            btnPlayPause.FlatAppearance.BorderSize = 0;
            btnPlayPause.Click += BtnPlayPause_Click;

            timelineLayout.Controls.Add(lblStartTime, 0, 0);
            timelineLayout.Controls.Add(timeSlider, 1, 0);
            timelineLayout.Controls.Add(lblEndTime, 2, 0);
            timelineLayout.Controls.Add(btnPlayPause, 3, 0);

            timelinePanel.Controls.Add(timelineLayout);
            timelinePanel.Controls.Add(lblSelectedTime);

            pnlLoader = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(150, Color.Black),
                Visible = false
            };
            string objPreparing = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Preparing", UserSession.UserCaptions);

            lblLoading = new Label
            {
                Text = objPreparing,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlLoader.Controls.Add(lblLoading);

            mainLayout.Controls.Add(pnlTopFilter, 0, 0);
            mainLayout.Controls.Add(videoGrid, 0, 1);
            mainLayout.Controls.Add(timelinePanel, 0, 2);

            Controls.Add(mainLayout);
            Controls.Add(pnlLoader);
            pnlLoader.BringToFront();

            // Events
            playbackTimer.Interval = 1000;
            playbackTimer.Tick += PlaybackTimer_Tick;
            timeSlider.Scroll += TimeSlider_Scroll;
            timeSlider.MouseDown += (s, e) => isPlaying = false;
            timeSlider.MouseUp += (s, e) =>
            {
                isPlaying = true;
                playbackTimer.Start();
            };

            // Defaults for date pickers (designer should define dtpDateFrom / dtpDateTo)
            try
            {
                dtpDateFrom.Value = DateTime.Today.Date;
                dtpDateTo.Value = DateTime.Today.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            }
            catch { }
        }

        private int expandedIndex = -1;
        // === Expand/Restore Logic ===
        private void HandleExpandClick(Panel targetPanel, Button btn)
        {
            // Always find correct index
            int targetIndex = _videoPanels.IndexOf(targetPanel);

            if (targetIndex == -1)
            {
                // Extra fallback (should never happen)
                targetIndex = _videoPanels.FindIndex(p => p == targetPanel);
                if (targetIndex == -1) return;
            }

            if (!isExpanded)
            {
                foreach (Control c in videoGrid.Controls)
                    if (c != targetPanel)
                        c.Visible = false;

                targetPanel.Dock = DockStyle.Fill;
                videoGrid.Controls.Clear();
                videoGrid.Controls.Add(targetPanel, 0, 0);

                videoGrid.RowCount = 1;
                videoGrid.ColumnCount = 1;

                btn.Text = "🗗";

                expandedIndex = targetIndex;   // <—— IMPORTANT

                _mediaPlayers[expandedIndex].Mute = false;
                //_mediaPlayers[i].Mute = (i != expandedIndex);

                _noRecordLabels[targetIndex].BringToFront();

                isExpanded = true;
                expandedPanel = targetPanel;
            }

            else
            {
                // RESTORE 2x2 GRID
                videoGrid.Controls.Clear();
                videoGrid.RowCount = 2;
                videoGrid.ColumnCount = 2;

                videoGrid.ColumnStyles.Clear();
                videoGrid.RowStyles.Clear();

                videoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                videoGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                videoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
                videoGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

                int idx = 0;
                for (int r = 0; r < 2; r++)
                {
                    for (int c = 0; c < 2; c++)
                    {
                        if (idx < _videoPanels.Count)
                        {
                            videoGrid.Controls.Add(_videoPanels[idx], c, r);
                            _videoPanels[idx].Visible = true;
                            idx++;
                        }
                    }
                }

                btn.Text = "⛶";
                btn.BackColor = Color.FromArgb(60, 60, 60);

                // Mute ALL cameras in grid mode
                foreach (var mp in _mediaPlayers)
                    mp.Mute = true;

                isExpanded = false;
                expandedPanel = null;
            }
        }

        // === PLAY/PAUSE TOGGLE BUTTON ===
        private void BtnPlayPause_Click(object sender, EventArgs e)
        {
            if (!isLoaded) return;

            if (isPlaying)
            {
                // Pause
                isPlaying = false;
                playbackTimer.Stop();
                foreach (var player in _mediaPlayers)
                {
                    if (player.IsPlaying)
                        player.Pause();
                }
                string objPlay = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Play", UserSession.UserCaptions);

                btnPlayPause.Text = "▶ " + objPlay;
                btnPlayPause.BackColor = Color.Green;
            }
            else
            {
                // Resume
                isPlaying = true;
                playbackTimer.Start();
                foreach (var player in _mediaPlayers)
                {
                    player.SetPause(false);
                }
                string objPause = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Pause", UserSession.UserCaptions);

                btnPlayPause.Text = "⏸ " + objPause;
                btnPlayPause.BackColor = Color.Red;

            }
        }

        // === PLAY CLICK ===
        private async void btnPlay_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                isLoaded = false;
                isPlaying = false;
                playbackTimer.Stop();

                foreach (var mp in _mediaPlayers)
                {
                    try { mp.Stop(); } catch { }
                }

                foreach (var lbl in _videoLabels)
                    lbl.Text = "";

                foreach (var nr in _noRecordLabels)
                    nr.Visible = false;

                timeSlider.Value = 0;
                lblSelectedTime.Text = "00:00:00";

                // Playback not yet loaded → Load everything
                pnlLoader.Visible = true;
                string objPreparingSync = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "PreparingSync", UserSession.UserCaptions);

                lblLoading.Text = objPreparingSync;

                var Devices = txtSelectedDevice.Text.Split(',')
                    .Select(d => d.Trim())
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .ToList();

                if (Devices.Count == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ReviewVideo", 28, "ValidateDevice", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);


                    //   MessageBox.Show("Please select at least one device.");
                    pnlLoader.Visible = false;
                    btnPlay.Enabled = true;
                    return;
                }

                AegentBusinessAccess common = new AegentBusinessAccess(
                    UserSession.isLocalServer,
                    UserSession.isRemoteServer,
                    UserSession.isHybridServer);

                DataTable results = common.GetReviewVideoDetails(
                    dtpDateFrom.Value, dtpDateTo.Value, txtSelectedDevice.Text, UserSession.CustomerID);

                if (results.Rows.Count == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ReviewVideo", 28, "NoVideoFound", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    //  MessageBox.Show("No video found.");
                    pnlLoader.Visible = false;
                    btnPlay.Enabled = true;
                    return;
                }

                string ffmpeg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe");

                globalStart = results.AsEnumerable().Min(r => r.Field<DateTime>("FileDate"));
                DateTime globalEnd = results.AsEnumerable()
                    .Select(r =>
                    {
                        string fp = NormalizePath(r["FilePath"].ToString());
                        string fn = r["FileName"].ToString();
                        string full = Path.Combine(UserSession.RootFolderPath, fp, fn);
                        return r.Field<DateTime>("FileDate").AddSeconds(GetDuration(ffmpeg, full));
                    }).Max();

                globalTimelineSeconds = (globalEnd - globalStart).TotalSeconds;
                timeSlider.Maximum = (int)Math.Max(0, globalTimelineSeconds);
                lblStartTime.Text = globalStart.ToString("hh:mm:ss tt");
                lblEndTime.Text = globalEnd.ToString("hh:mm:ss tt");
                lblSelectedTime.Text = globalStart.ToString("hh:mm:ss tt");

                foreach (var mp in _mediaPlayers) mp.Stop();
                foreach (var lbl in _videoLabels) lbl.Text = "";

                cameraTimeline = new Dictionary<string, List<(DateTime start, DateTime end, string file)>>();

                foreach (string device in Devices)
                {
                    var clips = results.AsEnumerable()
                        .Where(r => string.Equals(r.Field<string>("DeviceName").Trim(), device, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(r => r.Field<DateTime>("FileDate"))
                        .Select(r =>
                        {
                            string fp = NormalizePath(r["FilePath"].ToString());
                            string fn = r["FileName"].ToString();
                            string full = Path.Combine(UserSession.RootFolderPath, fp, fn);
                            double dur = GetDuration(ffmpeg, full);
                            return (r.Field<DateTime>("FileDate"), r.Field<DateTime>("FileDate").AddSeconds(dur), full);
                        })
                        .Where(x => File.Exists(x.full))
                        .ToList();

                    cameraTimeline[device] = clips;
                }

                playbackCursor = globalStart;
                isLoaded = true;
                isPlaying = true;
                pnlLoader.Visible = false;

                playbackTimer.Start();
                string objPause = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Pause", UserSession.UserCaptions);

                btnPlayPause.Text = "⏸ " + objPause;
                btnPlayPause.BackColor = Color.Red;
                return;
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("AddGroupPopUp", 28, "Error", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                //  MessageBox.Show($"Error: {ex.Message}");
                pnlLoader.Visible = false;
            }
        }

        //  === MAIN PLAYBACK LOOP ===
        private async void PlaybackTimer_Tick(object sender, EventArgs e)
        {
            if (!isLoaded || !isPlaying) return;
            string objPause = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Pause", UserSession.UserCaptions);

            btnPlayPause.Text = "⏸ " + objPause;
            btnPlayPause.BackColor = Color.Red;

            playbackCursor = playbackCursor.AddMilliseconds(playbackTimer.Interval);
            double elapsed = (playbackCursor - globalStart).TotalSeconds;
            if (elapsed > globalTimelineSeconds)
                playbackCursor = globalStart;

            lblSelectedTime.Text = playbackCursor.ToString("hh:mm:ss tt");
            timeSlider.Value = Math.Min((int)elapsed, timeSlider.Maximum);

            var devices = txtSelectedDevice.Text
                .Split(',')
                .Select(d => d.Trim())
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .ToList();

            // Run playback logic asynchronously so UI remains responsive
            await Task.Run(() =>
            {
                for (int i = 0; i < devices.Count && i < _mediaPlayers.Count; i++)
                {
                    string device = devices[i];
                    var player = _mediaPlayers[i];
                    var lbl = _videoLabels[i];

                    if (!cameraTimeline.ContainsKey(device))
                    {
                        string NoRecording = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "NoRecording", UserSession.UserCaptions);

                        // No timeline for this device
                        this.Invoke(new Action(() =>
                        {
                            lbl.Text = $"{device} " + NoRecording;
                            _noRecordLabels[i].Visible = true;
                        }));
                        continue;
                    }

                    var clips = cameraTimeline[device];
                    var currentClip = clips.FirstOrDefault(c => playbackCursor >= c.start && playbackCursor < c.end);

                    if (currentClip.file != null)
                    {
                        // Hide no-recording overlay for this panel
                        this.Invoke(new Action(() => _noRecordLabels[i].Visible = false));
                        //MessageBox.Show("path: " + player.Media.Mrl);

                        string currentFile = player.Media?.Mrl?.Replace("file:///", "")?.Replace("/", "\\");
                        string name1 = Path.GetFileName(currentFile);
                        string name2 = Path.GetFileName(currentClip.file);

                        bool shouldSwitch = !string.Equals(name1, name2, StringComparison.OrdinalIgnoreCase);
                        if (currentFile == null || shouldSwitch)
                        {
                            try
                            {
                                string Switching = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Switching", UserSession.UserCaptions);

                                this.Invoke(new Action(() => lbl.Text = $"{device} " + Switching));
                                player.Stop();
                                var media = new Media(_libVLC, new Uri(currentClip.file), ":input-fast-seek", ":network-caching=200");
                                player.Play(media);
                                long seekMs = (long)((playbackCursor - currentClip.start).TotalMilliseconds);
                                Task.Delay(300).ContinueWith(_ => player.Time = seekMs);
                                string Playing = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Playing", UserSession.UserCaptions);

                                this.Invoke(new Action(() => lbl.Text = $"{device} " + Playing));
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"Playback error for {device}: {ex.Message}");
                                this.Invoke(new Action(() => lbl.Text = $"{device} (Error)"));
                            }
                        }
                    }
                    else
                    {
                        if (player.IsPlaying) player.Stop();

                        this.Invoke(new Action(() =>
                        {
                            string NoRecording = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "NoRecording", UserSession.UserCaptions);

                            lbl.Text = $"{device} " + NoRecording;
                            _noRecordLabels[i].Visible = true;  // show centered label
                        }));
                        continue;
                    }
                }
            });

        }

        private string NormalizePath(string p)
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

        private async void TimeSlider_Scroll(object sender, EventArgs e)
        {
            if (!isLoaded || cameraTimeline == null || cameraTimeline.Count == 0)
                return;

            // Calculate new global target time
            double selectedSeconds = timeSlider.Value;
            playbackCursor = globalStart.AddSeconds(selectedSeconds);
            lblSelectedTime.Text = playbackCursor.ToString("hh:mm:ss tt");

            // Temporarily stop timer while seeking
            playbackTimer.Stop();
            isPlaying = false;

            var Devices = txtSelectedDevice.Text.Split(',')
                .Select(d => d.Trim())
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .ToList();

            for (int i = 0; i < Devices.Count && i < _mediaPlayers.Count; i++)
            {
                string device = Devices[i];
                var player = _mediaPlayers[i];
                var lbl = _videoLabels[i];
                if (!cameraTimeline.ContainsKey(device)) continue;

                var clips = cameraTimeline[device];
                var currentClip = clips.FirstOrDefault(c => playbackCursor >= c.start && playbackCursor < c.end);

                if (currentClip.file == null || !File.Exists(currentClip.file))
                {
                    try { player.Stop(); } catch { }
                    string NoRecording = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "NoRecording", UserSession.UserCaptions);

                    lbl.Text = $"{device} " + NoRecording;
                    _noRecordLabels[i].Visible = true;
                    continue;
                }

                try
                {
                    // Check if current media file is already loaded
                    string currentFile = player.Media?.Mrl?.Replace("file:///", "")?.Replace("/", "\\");
                    string name1 = Path.GetFileName(currentFile);
                    string name2 = Path.GetFileName(currentClip.file);

                    bool shouldSwitch = !string.Equals(name1, name2, StringComparison.OrdinalIgnoreCase);
                    if (currentFile == null || shouldSwitch)
                    {
                        // --- same file: perform fast seek only ---
                        long seekMs = (long)((playbackCursor - currentClip.start).TotalMilliseconds);
                        player.Time = seekMs;
                        _noRecordLabels[i].Visible = false;
                        string Playing = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Playing", UserSession.UserCaptions);

                        lbl.Text = $"{device} " + Playing;
                    }
                    else
                    {
                        // --- file changed: reload media ---
                        try { player.Stop(); } catch { }
                        string Switching = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Switching", UserSession.UserCaptions);

                        lbl.Text = $"{device} " + Switching;

                        var media = new Media(_libVLC, new Uri(currentClip.file), ":input-fast-seek", ":network-caching=200");
                        player.Play(media);

                        // wait for libVLC to buffer a bit
                        await Task.Delay(300);
                        long seekMs = (long)((playbackCursor - currentClip.start).TotalMilliseconds);
                        player.Time = seekMs;

                        _noRecordLabels[i].Visible = false;
                        string Playing = ClsCommon.LoadDropDownDefaultValue("ReviewVideo", 38, "Playing", UserSession.UserCaptions);

                        lbl.Text = $"{device} " + Playing;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Seek failed for {device}: {ex.Message}");
                    lbl.Text = $"{device} (Error)";
                }
            }

            // Resume playback
            isPlaying = true;
            await Task.Delay(800);
            playbackTimer.Start();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            // Stop and dispose players safely
            try
            {
                playbackTimer.Stop();
                foreach (var mp in _mediaPlayers)
                {
                    try { mp.Stop(); mp.Dispose(); } catch { }
                }
            }
            catch { }

            this.Close();
        }

        private void btnselectdevice_Click(object sender, EventArgs e)
        {
            using (FormSelectDevice deviceForm = new FormSelectDevice())
            {
                if (deviceForm.ShowDialog() == DialogResult.OK)
                {
                    var deviceNames = deviceForm.SelectedDevices
                        .Select(d =>
                        {
                            var match = Regex.Match(d, @"DeviceName\s*=\s*(\S+)");
                            return match.Success ? match.Groups[1].Value.Trim() : d.Trim();
                        })
                        .Distinct()
                        .ToList();

                    txtSelectedDevice.Text = string.Join(", ", deviceNames);
                }
            }
        }
    }
}
