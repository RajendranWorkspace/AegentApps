using AegentCamApp;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.DAL;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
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
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Net.Mime.MediaTypeNames;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;
using Timer = System.Windows.Forms.Timer;

namespace AegentVMS
{
    public partial class PlayVideo : Form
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

        private bool isFullscreen = false;

        public PlayVideo(string videoFilePath, int fileID, int deviceTypeID, string reserveDate, DataTable Results, int RowIndex)
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "PlayVideo");
            string headervalue = ClsCommon.LoadFormHeaderValue("PlayVideo", 39, "FormPlayVideo", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(System.Windows.Forms.Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);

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
            toolTip1.SetToolTip(btnPlay, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnPlay", UserSession.UserCaptions));

        
            toolTip1.SetToolTip(btnPause, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnPlay", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnDownload, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnDownload", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnFullScreen, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnFullScreen", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnNormal, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnNormal", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnAll, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnAll", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnLeftVideo, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnLeftVideo", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnCenterVideo, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnCenterVideo", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnRightVideo, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnRightVideo", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnReplay, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnReplay", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnPrev, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnPrev", UserSession.UserCaptions));
            toolTip1.SetToolTip(btnNext, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btnNext", UserSession.UserCaptions));
            toolTip1.SetToolTip(btn_Zoom, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btn_Zoom", UserSession.UserCaptions));
            toolTip1.SetToolTip(btn_ZoomOut, ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "btn_ZoomOut", UserSession.UserCaptions));

            //toolTip1.SetToolTip(btnPlay, "Play");
            //toolTip1.SetToolTip(btnPause, "Pause");
            //toolTip1.SetToolTip(btnDownload, "Download");
            //toolTip1.SetToolTip(btnFullScreen, "FullScreen");
            //toolTip1.SetToolTip(btnNormal, "NormalScreen");
            //toolTip1.SetToolTip(btnAll, "AllFrames");
            //toolTip1.SetToolTip(btnLeftVideo, "1st Frame");
            //toolTip1.SetToolTip(btnCenterVideo, "2nd Frame");
            //toolTip1.SetToolTip(btnRightVideo, "3rd Frame");
            //toolTip1.SetToolTip(btnReplay, "Replay");
            //toolTip1.SetToolTip(btnPrev, "Prev Video");
            //toolTip1.SetToolTip(btnNext, "Next Video");
            //toolTip1.SetToolTip(btn_Zoom, "ZoomIn");
            //toolTip1.SetToolTip(btn_ZoomOut, "ZoomOut");

            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            DataTable dtAccessSettings = new DataTable();
            var data1 = dtAccessSettings?.Rows.Count > 0 ? Convert.ToString(dtAccessSettings.Rows[0]["Data1"]) : null;
            IsAWSSetup = !string.IsNullOrEmpty(data1);
        }
        private async void SearchPlayVideo_Load(object sender, EventArgs e)
        {
            VideoGridView.DataSource = fullResults;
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

            Core.Initialize(); // Initialize LibVLC
            _libVLC = new LibVLC();

            PlayVideoProcess();
            await Task.Run(() => DeleteExistingAVIVideos());
            await Task.Delay(10000); // wait 10 seconds before proceeding
            await ProcessGridRowsAVIVideotoDownload();
        }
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
                                    catch (Exception ex)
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
                VideoGridView.CurrentCell = VideoGridView.Rows[currentRowIndex].Cells[3];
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
                currentRowIndex = e.RowIndex;
                ReserveDate = Convert.ToString(VideoGridView.Rows[e.RowIndex].Cells["RestoreDate"].Value);

                if (!string.IsNullOrEmpty(ReserveDate))
                {
                    //string videofilepath = Convert.ToString(ConfigurationManager.AppSettings["VideoFilePath"]);
                    string videofilepath = UserSession.RootFolderPath;
                    var senderGrid = (DataGridView)sender;
                    if (UserSession.isLocalServer)
                    {
                        VideoFilePath = Path.Combine(videofilepath,
                              VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                               VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                           );
                    }
                    else
                    {
                        if (IsAWSSetup)
                        {
                            VideoFilePath = Path.Combine(
                                  VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                   VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                               );
                        }
                        else
                        {
                            VideoFilePath = Path.Combine(videofilepath,
                                      VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                       VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                                   );
                        }


                    }
                }
                else
                {
                    string localvideofilepath = UserSession.LocalPath;
                    if (UserSession.isLocalServer)
                    {
                        localvideofilepath = UserSession.RootFolderPath;
                    }

                    var senderGrid = (DataGridView)sender;
                    VideoFilePath = Path.Combine(localvideofilepath,
                               VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                            );
                }
                _fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);
                DeviceTypeID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["DeviceTypeID"].Value);
                if (videoView.MediaPlayer != null)
                {
                    videoView.MediaPlayer.Pause();
                }
                    _mediaPlayer.SetPause(true);
                PlayVideoProcess();
            }
            catch (TaskCanceledException ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Video loading was canceled due to a timeout: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "VideoLoadedTime", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error handling VideoGridView cell content double click: {ex.Message}");
                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "CellContentError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
                                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "ExpandPlayTrackError", UserSession.UserCaptions, ref AlertCaption);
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
                                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "FileProcess", UserSession.UserCaptions, ref AlertCaption);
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
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "FileNotAvailable", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }

                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "FileNotExist", UserSession.UserCaptions, ref AlertCaption);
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
                                        AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "ExpandPlayTrackError", UserSession.UserCaptions, ref AlertCaption);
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
                                        AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlayTracksError", UserSession.UserCaptions, ref AlertCaption);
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
                                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "ExpandPlayTrackError", UserSession.UserCaptions, ref AlertCaption);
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
                        AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "VideoFilePathError", UserSession.UserCaptions, ref AlertCaption);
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
                                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "VideoFileNotFound", UserSession.UserCaptions, ref AlertCaption);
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
                await Task.Delay(200); // Small delay for cleanup
                this.Invoke(new Action(() =>
                {
                    PlayNextRowVideo();
                }));
            }
            catch
            {

            }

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
                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "NoMoreVideos", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private void SearchPlayVideo_FormClosing(object sender, FormClosingEventArgs e)
        {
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
            btn_Zoom.Visible = true;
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
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlayLocalVideo", UserSession.UserCaptions, ref AlertCaption);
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

            _libVLC = new LibVLC();
            //// Stop and dispose of the existing media player safely
            if (videoView.MediaPlayer != null)
            {
                if (videoView.MediaPlayer.IsPlaying)
                {
                    videoView.MediaPlayer.Stop();
                    System.Threading.Thread.Sleep(100); // Allow time for cleanup
                }
                await Task.Delay(100);
                videoView.MediaPlayer.Dispose();
                videoView.MediaPlayer = null;
            }

            // Create a new media player
            _mediaPlayer = new MediaPlayer(_libVLC);
            videoView.MediaPlayer = _mediaPlayer; // Assign before playing

            var media = new Media(_libVLC, new Uri(filePath));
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
            _mediaPlayer.EndReached += MediaPlayer_EndReached;
            btnPlay.Visible = false;
            btnPause.Visible = true;
            // Attach event handlers for dragging support
            progressBar.MouseDown += ProgressBar_MouseDown;
            progressBar.MouseMove += ProgressBar_MouseMove;
            progressBar.MouseUp += ProgressBar_MouseUp;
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
                    //// ✅ Limit to first 20 rows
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

            if (deviceType == "FITT360PB")
            {
                btnAll.Visible = false;
                btnRightVideo.Visible = false;
                btnCenterVideo.Visible = false;
                btnLeftVideo.Visible = false;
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
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlayLocalVideo", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + filePath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else if (UserSession.isHybridServer || UserSession.isRemoteServer)
            {
                filePath = AWSVideoFilePath;
            }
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
                    System.Threading.Thread.Sleep(100);
                }

                videoView.MediaPlayer.Dispose();
                videoView.MediaPlayer = null;
            }

            _mediaPlayer = new MediaPlayer(_libVLC);
            videoView.MediaPlayer = _mediaPlayer;

            // 🔍 Enable magnify with filter and options
            var media = new Media(_libVLC, new Uri(filePath));

            media.AddOption(":video-filter=magnify");
            media.AddOption(":magnify-x=0.5");               // Center X
            media.AddOption(":magnify-y=0.5");               // Center Y
            media.AddOption(":magnify-radius=0.2");          // Small zoom area
            media.AddOption(":magnify-factor=2.0");          // Zoom level (2x)

            media.Parse(MediaParseOptions.ParseLocal);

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

            _progressTimer = new Timer { Interval = 1000 };
            _progressTimer.Tick += UpdateProgressBar;
            _progressTimer.Start();

            _mediaPlayer.Play(media);
            _mediaPlayer.EndReached += MediaPlayer_EndReached;

            btnPlay.Visible = false;
            btnPause.Visible = true;

            progressBar.MouseDown += ProgressBar_MouseDown;
            progressBar.MouseMove += ProgressBar_MouseMove;
            progressBar.MouseUp += ProgressBar_MouseUp;
        }
        private void PlayServerStream(string videoUrl)
        {
            try
            {
                string filePath = videoUrl;
                int customerId = UserSession.CustomerID;
                int userId = UserSession.UserID;
                string baseApiUrl = UserSession.ApiUrl;
                string streamUrl = string.Empty;
                if (IsAWSSetup)
                {
                    streamUrl = $"{baseApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(filePath)}&customerId={customerId}&userId={userId}";
                }
                else
                {
                    streamUrl = $"{baseApiUrl}/File/DownloadNetworkVideo?filePath={Uri.EscapeDataString(filePath)}";
                }
                Core.Initialize();
                AWSVideoFilePath = streamUrl;
                ClearMediaPlayer();
                _mediaPlayer.EndReached += MediaPlayer_EndReached;
                videoView.MediaPlayer = _mediaPlayer;

                var media = new Media(_libVLC, new Uri(streamUrl));
                media.Parse(MediaParseOptions.ParseLocal); // Parse metadata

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

                _progressTimer = new Timer { Interval = 1000 };
                _progressTimer.Tick += UpdateProgressBar;
                _progressTimer.Start();

                _mediaPlayer.Play(media);

                btnPlay.Visible = false;
                btnPause.Visible = true;

                // Attach event handlers for dragging support
                progressBar.MouseDown += ProgressBar_MouseDown;
                progressBar.MouseMove += ProgressBar_MouseMove;
                progressBar.MouseUp += ProgressBar_MouseUp;

            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlayServerStream", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " Error: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Stream Video Error: {ex.Message}");
            }
        }
        private void UpdateProgressBar(object sender, EventArgs e)
        {
            if (_mediaPlayer != null && _mediaPlayer.IsPlaying)
            {
                if (_mediaPlayer.Length > 0)
                {
                    int currentTime = (int)_mediaPlayer.Time; // Get current playback time in ms
                    int totalTime = (int)_mediaPlayer.Length; // Get total duration in ms

                    progressBar.Value = (int)((double)currentTime / totalTime * 100);
                    lblTime.Text = $"{TimeSpan.FromMilliseconds(currentTime):mm\\:ss} / {TimeSpan.FromMilliseconds(totalTime):mm\\:ss}";
                }
            }
        }

        private double ClampRatio(int x) => Math.Max(0.0, Math.Min(1.0, (double)x / progressBar.Width));

        private bool isDragging = false; // Track if the user is dragging the progress bar
        private long dragSeekTime = 0;   // Store the drag seek time
        // Mouse Down - Start Dragging
        private void ProgressBar_MouseDown(object sender, MouseEventArgs e)
        {
            if (_mediaPlayer != null && _mediaPlayer.Length > 0)
            {
                isDragging = true;
                //double ratio = (double)e.X / progressBar.Width;
                double ratio = ClampRatio(e.X);
                dragSeekTime = (long)(ratio * _mediaPlayer.Length); // Store the new seek position
                progressBar.Value = (int)(ratio * 100); // Update UI without affecting playback
            }
        }
        // Mouse Move - Update Progress Bar While Dragging
        private void ProgressBar_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging && _mediaPlayer != null && _mediaPlayer.Length > 0)
            {
                //double ratio = (double)e.X / progressBar.Width;
                double ratio = ClampRatio(e.X);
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
                double ratio = ClampRatio(e.X);
                dragSeekTime = (long)(ratio * _mediaPlayer.Length);
                _mediaPlayer.Time = dragSeekTime;
                isDragging = false;
                //_mediaPlayer.Time = dragSeekTime; // Seek to new position
                //isDragging = false; // Reset dragging state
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
        private void btnPlay_Click(object sender, EventArgs e)
        {
            videoView.MediaPlayer.Pause();
            _mediaPlayer.SetPause(false);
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
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "btnDownload", UserSession.UserCaptions, ref AlertCaption);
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
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fullscreen Error: " + ex.Message);
            }
        }

        private void btnNormal_Click(object sender, EventArgs e)
        {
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

            isFullscreen = false;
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
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "btnReplay", UserSession.UserCaptions, ref AlertCaption);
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
                        AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlayLocalVideoError", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "PlaybackFinished", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "btnNext", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        private void btnCancelMP4_Click(object sender, EventArgs e)
        {
            _progressTimer?.Stop();
            _progressTimer?.Dispose();
            this.Close();
            return;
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
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "DownloadVideo", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Get the Downloads folder path
                string downloadsPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string destinationPath = Path.Combine(selectedPath, fileName);

                // Copy the file to the destination
                System.IO.File.Copy(sourcePath, destinationPath, overwrite: true);

                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "DownloadVideoDirectory", UserSession.UserCaptions, ref AlertCaption);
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

                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "DownloadVideoDirectory", UserSession.UserCaptions, ref AlertCaption);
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
                _mediaPlayer.EndReached += MediaPlayer_EndReached;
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
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "ValidStartTime", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (string.IsNullOrWhiteSpace(txtEndTime.Text) || !int.TryParse(txtEndTime.Text, out endTime))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "ValidEndTime", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (startTime >= endTime)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "InvalidInputError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (startTime >= endTime || startTime < 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "InvalidInput", UserSession.UserCaptions, ref AlertCaption);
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
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "DownloadVideoFailed", UserSession.UserCaptions, ref AlertCaption);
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

                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "CroppedVideo", UserSession.UserCaptions, ref AlertCaption);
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

                        AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "OpenVideoError", UserSession.UserCaptions, ref AlertCaption);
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
                            AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "CropVideoWithoutAngles", UserSession.UserCaptions, ref AlertCaption);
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
              //  ShowAlert("PlayVideo", 28, "ExtractAndPlayTracksError");
                AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "ExtractAndPlayTracksError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            string loaderMsg = ClsCommon.LoadDropDownDefaultValue("PlayVideo", 38, "LoaderMsg", UserSession.UserCaptions);

            //  Show loader form
            var loader = new FormLoading();
            loader.StartPosition = FormStartPosition.CenterScreen;
            loader.SetMessage(loaderMsg);
            loader.Show(this); // "this" = parent form
            loader.Refresh(); // Force immediate paint
            //  Combine video in background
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
                        AlertMessage = ClsCommon.LoadAlertMessage("PlayVideo", 28, "FFmpegcombinefailed", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                      //  ShowAlert("PlayVideo", 29, "FFmpeg combine failed.");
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

    }
}
