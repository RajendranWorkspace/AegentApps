using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using LibVLCSharp.Shared;

//using AXVLC;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using Vlc.DotNet.Core;
using Vlc.DotNet.Forms;
using static Azure.Core.HttpHeader;
using LibVLCSharp.WinForms;

namespace AegentVMS
{
    public partial class DeviceList : Form
    {
        private VideoView[] vlcControls = new VideoView[4];
        private ContextMenuStrip treeViewContextMenu;
        private TreeNode selectedNode;
        private int selectedDeviceItemID;
        private CancellationTokenSource _cancellationTokenSource;
        private LibVLC libVLC;

        public DeviceList()
        {
            try
            {
                InitializeComponent();
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "DeviceList");
                string headervalue = ClsCommon.LoadFormHeaderValue("DeviceList", 39, "FormDeviceList", UserSession.UserCaptions);
                this.Text = headervalue;
                string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
                string imgHome = "icon.ico";
                string homeimgPath = Path.Combine(imgFolderPath, imgHome);
                this.Icon = new Icon(homeimgPath);
                Core.Initialize();
                for (int i = 0; i < vlcControls.Length; i++)
                {
                    vlcControls[i] = new VideoView
                    {
                        Dock = DockStyle.Fill,
                        BackColor = Color.Black
                    };
                    // Add to corresponding panel or container
                    // Example: panel1.Controls.Add(vlcControls[i]);
                }
                InitializeContextMenu();
                Core.Initialize();
                libVLC = new LibVLC();
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "DeviceListInitialize", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message + " \n\n" + ex.StackTrace, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void ExpandButton_Click(object sender, EventArgs e)
        {
            if (sender is Button expandButton && expandButton.Tag is string tagString && int.TryParse(tagString, out int index) && index < vlcControls.Length)
            {
                VideoView videoView = vlcControls[index];

                // Ensure the VLC control exists and is playing a stream
                if (videoView?.MediaPlayer == null || !videoView.MediaPlayer.IsPlaying)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "ExpandButtonControl", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Get the current RTSP URL from the playing stream
                var currentMedia = videoView.MediaPlayer.Media?.Mrl;
                if (string.IsNullOrEmpty(currentMedia))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "CurrentMedia", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Get screen size and reduce by 10%
                int screenWidth = Screen.PrimaryScreen.WorkingArea.Width;
                int screenHeight = Screen.PrimaryScreen.WorkingArea.Height;
                int formWidth = (int)(screenWidth * 0.9);  // Reduce by 10%
                int formHeight = (int)(screenHeight * 0.9); // Reduce by 10%

                // Create popup window
                Form fullScreenForm = new Form
                {
                    Size = new Size(formWidth, formHeight), // Set new size
                    StartPosition = FormStartPosition.CenterScreen, // Center on screen
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    BackColor = Color.Black
                };

                // Create VLC control inside the form
                LibVLC libVLC = new LibVLC();
                MediaPlayer mediaPlayer = new MediaPlayer(libVLC);
                VideoView fullScreenView = new VideoView
                {
                    Dock = DockStyle.Fill,
                    MediaPlayer = mediaPlayer
                };
                fullScreenForm.Controls.Add(fullScreenView);

                mediaPlayer.Play(new Media(libVLC, currentMedia, FromType.FromLocation));

                //fullScreenView.BeginInit();
                //fullScreenForm.Controls.Add(fullScreenVlc);
                //fullScreenVlc.EndInit();
                //fullScreenForm.MinimizeBox = false;
                //fullScreenForm.MaximizeBox = false;
                //fullScreenForm.Text = "Live Video Stream - Aegent VMS";
                //// Play the same stream in the resized window
                //fullScreenVlc.Play(new Uri(currentMedia));
                //fullScreenVlc.Audio.IsMute = false;  // Mutes the audio
                // Create a close button
                Button closeButton = new Button
                {
                    Text = "X",
                    ForeColor = Color.White,
                    BackColor = Color.Red,
                    Font = new Font("Arial", 12, FontStyle.Bold),
                    Size = new Size(40, 40),
                    Location = new Point(formWidth - 50, 10),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };

                closeButton.Click += (s, ev) => fullScreenForm.Close();
                fullScreenForm.Controls.Add(closeButton);

                // Show as a popup
                fullScreenForm.ShowDialog();
            }
        }

        private void InitializeContextMenu()
        {
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("DeviceList", 38, "Edit", UserSession.UserCaptions);
            treeViewContextMenu = new ContextMenuStrip();
            ToolStripMenuItem editMenuItem = new ToolStripMenuItem(dropdowndefault);
            editMenuItem.Click += EditMenuItem_Click;
            treeViewContextMenu.Items.Add(editMenuItem);
            treeView1.ContextMenuStrip = treeViewContextMenu;
            treeView1.NodeMouseClick += TreeView1_NodeMouseClick;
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
                EditDevice editDeviceForm = new EditDevice(deviceItemID);
                editDeviceForm.ShowDialog();
            }
            else if (selectedNode != null && selectedNode.Level == 0)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "SelectDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                selectedDeviceItemID = 0;
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "ValidateUser", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void LoadTreeView(int customerID)
        {
            treeView1.Nodes.Clear();
            treeView1.ImageList = imageList1;

            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int DeviceGroup = Convert.ToInt32(ConfigurationManager.AppSettings["DeviceGroup"]);
            int DeviceGroup = Convert.ToInt32(AegentConstants.DeviceGroup);
            int CustomerID = UserSession.CustomerID;
            int UserID = UserSession.UserID;
            var groups = _commonService.GetGroupsByType(DeviceGroup, CustomerID);
            var devices = _commonService.GetDevices(customerID, UserID);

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
                        string rtspUrl = ExtractRtspUrl(deviceItemInfo?.LiveDetails);

                        int imageIndex = isLiveFeed ? 0 : 1;

                        TreeNode deviceNode = new TreeNode(device.DeviceName)
                        {
                            Tag = device.DeviceItemID,
                            ImageIndex = imageIndex,
                            SelectedImageIndex = imageIndex
                        };

                        groupNode.Nodes.Add(deviceNode);

                        // Run live stream check asynchronously
                        if (!string.IsNullOrEmpty(rtspUrl))
                        {
                            _ = Task.Run(async () =>
                            {
                                bool isLive = await CheckIfStreamIsLiveAsync(rtspUrl);
                                if (isLive)
                                {
                                    this.Invoke((MethodInvoker)delegate
                                    {
                                        deviceNode.Text = $"{device.DeviceName} Live ";

                                        deviceNode.BackColor = Color.Red;
                                        deviceNode.ForeColor = Color.White;

                                    });
                                }
                            });
                        }
                    }

                    treeView1.Nodes.Add(groupNode);
                }
            }

            treeView1.ExpandAll();
        }
        private void TreeView1_DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            string text = e.Node.Text;
            Font defaultFont = e.Node.NodeFont ?? e.Node.TreeView.Font;
            Brush textBrush = Brushes.Black;
            Brush liveTextBrush = Brushes.White; // "LIVE" text in white
            Brush liveBackgroundBrush = Brushes.Red; // "LIVE" background in red

            e.Graphics.FillRectangle(SystemBrushes.Window, e.Bounds); // Clear background

            int liveIndex = text.IndexOf("Live");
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
                    SizeF liveSizeAgain = e.Graphics.MeasureString("Live", defaultFont);
                    Point afterLivePosition = new Point(e.Bounds.Left + (int)beforeSize.Width + (int)liveSizeAgain.Width, e.Bounds.Top);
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

        //private async Task<bool> CheckIfStreamIsLiveAsync(string rtspUrl)
        //{
        //    if (string.IsNullOrEmpty(rtspUrl)) return false;

        //    try
        //    {
        //        using (var libVLC = new VlcMediaPlayer(new DirectoryInfo(@"C:\Program Files\VideoLAN\VLC"),
        //                      new[] { "--intf", "dummy", "--vout", "dummy", "--no-video", "--quiet" }))
        //        {
        //            libVLC.SetMedia(new Uri(rtspUrl));
        //            libVLC.Play();

        //            await Task.Delay(3000); // Wait for stream to initialize

        //            bool isPlaying = libVLC.IsPlaying();

        //            libVLC.Stop(); // Stop after checking

        //            return isPlaying;
        //        }
        //    }
        //    catch
        //    {
        //        return false;
        //    }
        //}


        private async Task<bool> CheckIfStreamIsLiveAsync(string rtspUrl)
        {
            if (string.IsNullOrWhiteSpace(rtspUrl))
                return false;

            Core.Initialize(); // Required for LibVLCSharp

            var libVLC = new LibVLC("--intf", "dummy", "--vout", "dummy", "--no-video", "--quiet");
            var mediaPlayer = new MediaPlayer(libVLC);
            var media = new Media(libVLC, rtspUrl, FromType.FromLocation);

            mediaPlayer.Media = media;

            var tcs = new TaskCompletionSource<bool>();

            // Subscribe to playing and error events
            mediaPlayer.Playing += (s, e) => tcs.TrySetResult(true);
            mediaPlayer.EncounteredError += (s, e) => tcs.TrySetResult(false);

            mediaPlayer.Play();

            // Wait up to 5 seconds for either success or error
            var completedTask = await Task.WhenAny(tcs.Task, Task.Delay(5000));

            mediaPlayer.Stop();

            return completedTask == tcs.Task && tcs.Task.Result;
        }

        private void DeviceList_Load(object sender, EventArgs e)
        {
            LoadTreeView(UserSession.CustomerID);
            treeView1.DrawMode = TreeViewDrawMode.OwnerDrawText;
        }
        private void Form_Closing(object sender, FormClosingEventArgs e)
        {
            if (_cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
            }
        }
        private void TreeView1_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {

            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "NoStream", UserSession.UserCaptions, ref AlertCaption);
            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            //return;

            if (e.Node != null && e.Node.Level == 1 && e.Node.Tag is int deviceItemID)
            {

                var deviceItemInfo = _commonService.GetDeviceItemInfo(deviceItemID);
                bool isLiveFeed = deviceItemInfo?.IsLiveFeed ?? false;

                if (!isLiveFeed)
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "Nolivedetails", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string rtspUrl = ExtractRtspUrl(deviceItemInfo?.LiveDetails);

                if (string.IsNullOrEmpty(rtspUrl))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "LivestreamNotFound", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string deviceName = deviceItemInfo?.DeviceName ?? "Unknown Device"; // Get device name

                for (int i = 0; i < vlcControls.Length; i++)
                {
                    if (vlcControls[i] != null && vlcControls[i].MediaPlayer != null && vlcControls[i].MediaPlayer.IsPlaying)
                    {
                        var currentMedia = vlcControls[i].MediaPlayer.Media?.Mrl; // Get current media URL
                        if (!string.IsNullOrEmpty(currentMedia) && currentMedia.Equals(rtspUrl, StringComparison.OrdinalIgnoreCase))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "StreamPlaying", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                    }


                }
                MediaPlayer player = new MediaPlayer(libVLC)
                {
                    Mute = true
                };
                // Assign to the first empty VLC control and update the corresponding label
                for (int i = 0; i < vlcControls.Length; i++)
                {
                    if (vlcControls[i] != null && vlcControls[i].MediaPlayer != null && vlcControls[i].MediaPlayer.IsPlaying)
                    {
                        var media = new Media(libVLC, rtspUrl, FromType.FromLocation);
                        vlcControls[i].MediaPlayer.Play(media);

                        // Mute the video
                        vlcControls[i].MediaPlayer.Mute = true;

                        // Update the corresponding label with the device name
                        switch (i)
                        {
                            case 0:
                                cameraBox1.Text = deviceName;
                                break;
                            case 1:
                                cameraBox2.Text = deviceName;
                                break;
                            case 2:
                                cameraBox3.Text = deviceName;
                                break;
                            case 3:
                                cameraBox4.Text = deviceName;
                                break;
                        }

                        return; // Stop searching after assigning to the first available control
                    }

                }

                // If all VLC controls are occupied, show a message

                AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "PlayersInUse", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private string ExtractRtspUrl(string liveDetailsXml)
        {
            if (string.IsNullOrEmpty(liveDetailsXml)) return null;

            try
            {
                XElement liveDetails = XElement.Parse(liveDetailsXml);
                return liveDetails.Element("URL")?.Value;
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "ExtractRtspUrl", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }
        private void CancelButton_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            if (sender is Button cancelButton)
            {
                if (cancelButton.Tag == null)
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "CancelButton", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Try parsing Tag safely to an integer
                if (!int.TryParse(cancelButton.Tag.ToString(), out int index))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "CancelButtonTagType", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + Convert.ToString(cancelButton.Tag.GetType()) + "Value:" + Convert.ToString(cancelButton.Tag), AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (index < 0 || index >= vlcControls.Length)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "Invalidindex", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                VideoView vlcControl = vlcControls[index];

                if (vlcControl.MediaPlayer != null)
                {
                    if (vlcControl.MediaPlayer.IsPlaying)
                    {
                        vlcControl.MediaPlayer.Stop();
                        vlcControl.MediaPlayer.Mute = true;      // optional redundancy
                        vlcControl.MediaPlayer.Volume = 0;
                    }
                 
                }
                string streamMessage = "No Stream Available";
                streamMessage = ClsCommon.LoadAlertMessage("DeviceList", 28, "NoStream", UserSession.UserCaptions, ref AlertCaption);

                switch (index)
                {
                    case 0:
                        cameraBox1.Text = streamMessage;
                        break;
                    case 1:
                        cameraBox2.Text = streamMessage;
                        break;
                    case 2:
                        cameraBox3.Text = streamMessage;
                        break;
                    case 3:
                        cameraBox4.Text = streamMessage;
                        break;
                }

            }
        }

    }
}
