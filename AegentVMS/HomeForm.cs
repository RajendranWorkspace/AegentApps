using AegentCamApp;
using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Ribbon;
using ComponentFactory.Krypton.Toolkit;
using PortableDeviceApiLib;
using PortableDevices;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;
using System.Reflection.Emit;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Menu;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using System.Diagnostics;
using OpenCvSharp;
using Point = System.Drawing.Point;

namespace AegentVMS
{
    public partial class HomeForm : KryptonForm
    {
        private ContextMenuStrip menu;

        public HomeForm()
        {
            InitializeComponent();
            LoadCaption(this, UserSession.UserCaptions, "Home");
            string headervalue = ClsCommon.LoadFormHeaderValue("Home", 39, "FormHome", UserSession.UserCaptions);

            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            Ribbon.RibbonAppButton.AppButtonImage = Image.FromFile(homeimgPath);

            this.Text = headervalue;
            LoadMenuList();
            StartDeviceWatcher();
            // Initialize menu
            menu = new ContextMenuStrip();
            lbl_username.Cursor = Cursors.Hand;

            // Initialize menu
            menu = new ContextMenuStrip();

            // Sample icons (you can load your own real icons here)

            //Bitmap logoutIcon = Properties.Resources.logoutrounded;
            Bitmap logoutIcon = Properties.Resources.logout_24;
            Bitmap passwordIcon = Properties.Resources.password;

            // Menu items with icons
            string MenuChangePassword = ClsCommon.LoadDropDownDefaultValue("Home", 38, "MenuChangePassword", UserSession.UserCaptions);
            string MenuLogout = ClsCommon.LoadDropDownDefaultValue("Home", 38, "MenuLogout", UserSession.UserCaptions);
            var changePasswordItem = new ToolStripMenuItem(MenuChangePassword, passwordIcon);
            var logoutItem = new ToolStripMenuItem(MenuLogout, logoutIcon);
            logoutItem.ForeColor = Color.DarkRed;
            logoutItem.Font = new Font(logoutItem.Font, FontStyle.Bold);

            // Menu item events
            changePasswordItem.Click += ChangePasswordItem_Click;
            logoutItem.Click += LogoutItem_Click;

            // Add items + separator
            menu.Items.Add(changePasswordItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(logoutItem);


            // Attach the click event handler
            lbl_username.Click += lbl_username_Click;
            
        }


        public HomeForm(Login objLogin)
        {
            InitializeComponent();
            LoadCaption(this, UserSession.UserCaptions, "Home");
            string headervalue = ClsCommon.LoadFormHeaderValue("Home", 39, "FormHome", UserSession.UserCaptions);

            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            Ribbon.RibbonAppButton.AppButtonImage = Image.FromFile(homeimgPath);

            this.Text = headervalue;
            LoadMenuList();
            StartDeviceWatcher();
            // Initialize menu
            menu = new ContextMenuStrip();
            lbl_username.Cursor = Cursors.Hand;

            // Initialize menu
            menu = new ContextMenuStrip();

            // Sample icons (you can load your own real icons here)

            //Bitmap logoutIcon = Properties.Resources.logoutrounded;
            Bitmap logoutIcon = Properties.Resources.logout_24;
            Bitmap passwordIcon = Properties.Resources.password;

            // Menu items with icons
            string MenuChangePassword = ClsCommon.LoadDropDownDefaultValue("Home", 38, "MenuChangePassword", UserSession.UserCaptions);
            string MenuLogout = ClsCommon.LoadDropDownDefaultValue("Home", 38, "MenuLogout", UserSession.UserCaptions);
            var changePasswordItem = new ToolStripMenuItem(MenuChangePassword, passwordIcon);
            var logoutItem = new ToolStripMenuItem(MenuLogout, logoutIcon);
            logoutItem.ForeColor = Color.DarkRed;
            logoutItem.Font = new Font(logoutItem.Font, FontStyle.Bold);

            // Menu item events
            changePasswordItem.Click += ChangePasswordItem_Click;
            logoutItem.Click += LogoutItem_Click;

            // Add items + separator
            menu.Items.Add(changePasswordItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(logoutItem);


            // Attach the click event handler
            lbl_username.Click += lbl_username_Click;
            objLogin.Hide();
            btnFitt360.Visible = false;
            bool AIEnabled = Convert.ToBoolean(Convert.ToString(ConfigurationManager.AppSettings["AIEnabled"]));
            if (!AIEnabled)
            {
                btnAISettings.Visible = false;
            }
        }



        public static void LoadCaption(Form objForm, DataTable dtCaption, string ModuleType)
        {
            if (objForm == null || dtCaption == null)
            {
                return;
            }

            // Find the KryptonRibbon control inside objForm
            KryptonRibbon ribbon = objForm.Controls.OfType<KryptonRibbon>().FirstOrDefault();
            if (ribbon == null)
            {
                return;
            }

            // Filter the DataTable for the specified ModuleType
            DataRow[] filteredRows = dtCaption.Select($"ModuleType = '{ModuleType}' AND CaptionType = 27");

            try
            {
                foreach (DataRow row in filteredRows)
                {
                    string controlName = row["CaptionName"].ToString();
                    string captionText = row["CaptionValue"].ToString();

                    foreach (KryptonRibbonTab tab in ribbon.RibbonTabs)
                    {
                        // If the tab's Tag matches the controlName, update the tab text
                        if (tab.Tag != null && tab.Tag.ToString() == controlName)
                        {
                            tab.Text = captionText; // Change the tab name
                        }

                        foreach (KryptonRibbonGroup group in tab.Groups)
                        {
                            foreach (var container in group.Items)
                            {
                                if (container is KryptonRibbonGroupTriple triple)
                                {
                                    foreach (var item in triple.Items.OfType<KryptonRibbonGroupButton>())
                                    {
                                        if (item.Tag != null && item.Tag.ToString() == controlName)
                                        {
                                            item.TextLine1 = captionText;
                                        }
                                    }
                                }
                                else if (container is KryptonRibbonGroupLines lines)
                                {
                                    foreach (var item in lines.Items.OfType<KryptonRibbonGroupButton>())
                                    {
                                        if (item.Tag != null && item.Tag.ToString() == controlName)
                                        {
                                            item.TextLine1 = captionText;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            foreach (DataRow row in filteredRows)
            {
                try
                {
                    string controlName = row["CaptionName"].ToString();
                    string captionText = row["CaptionValue"].ToString();

                    // Find the control by name
                    Control[] controls = objForm.Controls.Find(controlName, true);
                    if (controls.Length > 0)
                    {

                        controls[0].Text = captionText; // Set the text of the found control
                    }
                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }
        }

        private void OnRestoreClicked(object sender, EventArgs e)
        {
            // Restore the form
            this.Show();
            this.WindowState = FormWindowState.Maximized;
            HomenotifyIcon.Visible = false; // Hide the NotifyIcon
        }

        private void OnExitClicked(object sender, EventArgs e)
        {
            //string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Key.txt");

            //if (File.Exists(filePath))
            //{
            //    File.Delete(filePath);
            //}
            // Exit the application
            HomenotifyIcon.Visible = false; // Hide the NotifyIcon
            Application.Exit();
        }

        private void HomenotifyIcon_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            // Restore the form on double-click
            this.Show();
            this.WindowState = FormWindowState.Maximized;
            HomenotifyIcon.Visible = false; // Hide the NotifyIcon
        }

        private async void HomeForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Minimize to the system tray instead of closing the form
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; // Cancel the form closing
                this.Hide(); // Hide the form
                             // Set up the NotifyIcon
                string headervalue = ClsCommon.LoadFormHeaderValue("Home", 39, "FormMiniMizeText", UserSession.UserCaptions);
                HomenotifyIcon.Text = headervalue;
                //HomenotifyIcon.Text = "AegentVMS";


                string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
                string imgHome = "icon.ico";
                string homeimgPath = Path.Combine(imgFolderPath, imgHome);
                HomenotifyIcon.Icon = new Icon(homeimgPath);

                // Add a context menu to the NotifyIcon
                var contextMenu = new ContextMenuStrip();
                contextMenu.Items.Add("Open", null, OnRestoreClicked);
                contextMenu.Items.Add("Exit", null, OnExitClicked);
                HomenotifyIcon.ContextMenuStrip = contextMenu;

                HomenotifyIcon.Visible = true; // Show the NotifyIcon

                if (_currentForm is LiveDetails liveDetails)
                {
                    bool isvalid = await liveDetails.StopAllRecordingsAsyncinCloseForm();
                    if (!isvalid)
                    {
                        return;
                    }
                }

                KillAllFFmpeg();
            }
        }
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
                        //Console.WriteLine($"Error killing ffmpeg PID {process.Id}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error stopping FFmpeg processes: {ex.Message}");
            }
        }


        public void OpenForm(Type typefrom)
        {

            foreach (var frm in MdiChildren.Where(frm => frm.GetType() == typefrom))
            {
                frm.Activate();
                return;
            }
            var form = (KryptonForm)(Activator.CreateInstance(typefrom));
            BeginInvoke(new Action(() =>
            {
                form.MdiParent = this;
                form.Show();
            }));
        }
        private async void LoadMenuList()
        {
            try
            {
                AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                // Fetch customer details
                var loginUser = new LoginUserDetails
                {
                    CustomerID = UserSession.CustomerID,
                    UserID = UserSession.UserID,
                };
                //var objModule = common.GetModuleByCustomerID(UserSession.CustomerID);

                //if (objModule != null)
                //{
                //    if (!string.IsNullOrWhiteSpace(objModule.ModuleName))
                //    {
                //        UserSession.ModuleName = objModule.ModuleName.ToString();
                //    }
                //}
                var customers = await common.GetLoginUserDetails(loginUser);
                var companyName = customers.FirstOrDefault()?.CompanyName ?? "Customer"; // Default title
                //var customerName = customers.FirstOrDefault()?.LastName ?? "";
                var customerName = customers.FirstOrDefault()?.CustomerName ?? "";

                lbl_username.Text = companyName + " - (" + customerName + ")"; // Set Tab Title to Company Name
                                                                               //DeviceListTab.Items.Clear(); // Clear existing ShellContent items

                //var userDeviceDetails = common.GetUserDeviceDetails(UserSession.CustomerID,UserSession.UserID);
                //   var userDeviceDetails = common.GetDevicesByID(UserSession.CustomerID, UserSession.UserID); // command by alagar

                if (UserSession.isLocalServer || UserSession.isRemoteServer || UserSession.isHybridServer)
                {
                    if (UserSession.UserType == 3)
                    {
                        AccessTab.Visible = true;
                        btnSearchDevice.Visible = true;
                        RegistrationTab.Visible = false;
                        btnRegDevice.Visible = true;
                        btn_Customer.Visible = true;
                        SettingsTab.Visible = true;
                        btnLiveDetails.Visible = true;
                        btnSearchDeviceList.Visible = true;
                    }
                    else if (UserSession.UserType == 4)
                    {
                        AccessTab.Visible = true;
                        btnSearchDevice.Visible = true;
                        RegistrationTab.Visible = false;
                        btnRegDevice.Visible = true;
                        btn_Customer.Visible = true;
                        SettingsTab.Visible = true;
                        btnLiveDetails.Visible = true;
                        btnSearchDeviceList.Visible = true;
                    }
                    else if (UserSession.UserType == 5)
                    {
                        AccessTab.Visible = false;
                        btnSearchDevice.Visible = false;
                        RegistrationTab.Visible = false;
                        btnRegDevice.Visible = false;
                        btn_Customer.Visible = false;
                        SettingsTab.Visible = false;
                        btnLiveDetails.Visible = false;
                        btnSearchDeviceList.Visible = false;
                    }
                }
                else
                {
                    AccessTab.Visible = false;
                    RegistrationTab.Visible = false;
                    btnSearchDevice.Visible = false;
                    SettingsTab.Visible = false;
                    btnLiveDetails.Visible = false;
                    btnSearchDeviceList.Visible = false;
                }
                //if (!string.IsNullOrWhiteSpace(UserSession.ModuleName))
                //{
                //    btnReserveVideo.TextLine1 = "Manage " + UserSession.ModuleName;
                //}
                //else
                //{
                //    btnReserveVideo.TextLine1 ="Manage Reserve";
                //}

            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        private Form _currentForm = null;

        public async void LoadChildForm(Form newForm)
        {
            // Stop all ongoing recordings in LiveDetails before switching forms
            if (_currentForm is LiveDetails liveDetails)
            {
                bool isvalid = await liveDetails.StopAllRecordingsAsync();
                if (!isvalid)
                {
                    return;
                }
                KillAllFFmpeg();
            }

            // Clean up current form if it supports ICleanupForm
            if (_currentForm is ICleanupForm cleanupForm)
            {
                cleanupForm.Cleanup();
            }
            mainpanel.Controls.Clear();
            _currentForm?.Dispose();

            // Load the new form
            newForm.TopLevel = false;
            newForm.FormBorderStyle = FormBorderStyle.None;
            newForm.Dock = DockStyle.Fill;

           
            mainpanel.Controls.Add(newForm);
            newForm.Show();

            _currentForm = newForm;
        }

        private void btnRegDevice_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new DeviceRegistration("DeviceRegistration", 0,"",""));
       
        }

        private void btnSearchVideo_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new SearchVideo());
         
        }

        private void btnSearchDevice_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new SearchDevice());
        
        }

        private void btnImportVideo_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new ImportVideosFromDevice());
         
        }

        private void btnReserveVideo_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new SearchReserveVideo());
         
        }

        private void btnSearchLog_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new SearchLog());

        }

        private void btnUserSearch_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new SearchUser());
         
        }

        private void btnUserCreation_Click(object sender, EventArgs e)
        {
            HighlightMenu((KryptonRibbonGroupButton)sender);
            LoadChildForm(new UserRegistration());
       
        }

        private void btnMapUserAccess_Click(object sender, EventArgs e)
        {
            HighlightMenu((KryptonRibbonGroupButton)sender);
            LoadChildForm(new MapUserAccess());
        
        }

        private void btnConfig_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new Settings());
          
        }

        private void btnCustomefld_Click(object sender, EventArgs e)
        {
            HighlightMenu((KryptonRibbonGroupButton)sender);
            LoadChildForm(new CustomFields());
           
        }

        private void btnRegistration_Click(object sender, EventArgs e)
        {
          
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {

            //string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Key.txt");

            //if (File.Exists(filePath))
            //{
            //    File.Delete(filePath);
            //}

        }

        private void btn_DeviceList_Click(object sender, EventArgs e)
        {
            HighlightMenu((KryptonRibbonGroupButton)sender);
            LoadChildForm(new LiveDetails());
          
        }

        private void btn_CustomerSetting_Click(object sender, EventArgs e)

        {
            HighlightMenu((KryptonRibbonGroupButton)sender);
            LoadChildForm(new CustomerDetails());
         
        }
        private void btnSearchDeviceList_Click(object sender, EventArgs e)
        {
            HighlightMenu((KryptonRibbonGroupButton)sender);
            LoadChildForm(new SearchDeviceList());
        }

        private void btnP3000Settings_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new FormP3000Setup());
        }
        private void btnGenerateDeviceList_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new FormGenerateDeviceList());
          

        }
        private void ReviewVideo_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new FormReviewVideo());
            //LoadChildForm(new VideoReview());
        }

        private void btnFitt360_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new FITT360());
        }
        private HashSet<string> knownDeviceIds = new HashSet<string>();
        //private static System.Timers.Timer _timer;
        private ManagementEventWatcher insertWatcher;
        private ManagementEventWatcher removeWatcher;
        private void StartDeviceWatcher()
        {
            // Device Insertion Watcher
            string insertQuery = @"SELECT * FROM __InstanceCreationEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_PnPEntity'";
            insertWatcher = new ManagementEventWatcher(new WqlEventQuery(insertQuery));
            insertWatcher.EventArrived += DeviceInsertedEvent;
            insertWatcher.Start();

            // Device Removal Watcher
            string removeQuery = @"SELECT * FROM __InstanceDeletionEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_PnPEntity'";
            removeWatcher = new ManagementEventWatcher(new WqlEventQuery(removeQuery));
            removeWatcher.EventArrived += DeviceRemovedEvent;
            removeWatcher.Start();
        }

        private void DeviceInsertedEvent(object sender, EventArrivedEventArgs e)
        {
            string AlertMessage = string.Empty;
            string AlertCaption = string.Empty;
            this.Invoke((MethodInvoker)delegate
            {
                ManagementBaseObject targetInstance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
                string deviceName = targetInstance["Name"]?.ToString() ?? "";
                string deviceId = targetInstance["DeviceID"]?.ToString() ?? "";
                if (!string.IsNullOrEmpty(deviceId) &&
                    deviceId.Contains("USB") &&
                    (deviceName.Contains("LF") || deviceName.Contains("PB")))
                {
                    string fullId = $"{deviceId} - {deviceName}";
                    if (!knownDeviceIds.Contains(fullId))
                    {
                        knownDeviceIds.Add(fullId);
                        var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        //var userOwnedDevices = common.GetUserOwnedDevicesByID(UserSession.CustomerID, UserSession.UserID);
                        var userOwnedDevices = common.GetDevicesByCustomerID(UserSession.CustomerID);
                        if (userOwnedDevices != null && userOwnedDevices.Rows.Count > 0)
                        {
                            string normalizedDeviceId = (deviceId ?? "").Trim().Replace(@"\\", @"\"); // just in case WMI gave double-backslashes

                            var matchingRow = userOwnedDevices.AsEnumerable().FirstOrDefault(row =>
                                                ((row.Field<string>("deviceid") ?? "").Trim().Replace(@"\\", @"\"))
                                                .Equals(normalizedDeviceId, StringComparison.OrdinalIgnoreCase));

                            if (matchingRow != null)
                            {

                                AlertMessage = ClsCommon.LoadAlertMessage("Home", 28, "CopyConfirmation", UserSession.UserCaptions, ref AlertCaption);
                                var result = MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

                                if (result == DialogResult.OK)
                                {
                                    string VideoFolder = matchingRow.Field<string>("VideoFolder");
                                    Int32 DeviceItemID = matchingRow.IsNull("DeviceItemID") ? 0 : Convert.ToInt32(matchingRow["DeviceItemID"]);
                                    Int32 DeviceTypeID = matchingRow.IsNull("DeviceTypeID") ? 0 : Convert.ToInt32(matchingRow["DeviceTypeID"]);
                                    UserSession.DeviceItemID = DeviceItemID;
                                    UserSession.DeviceTypeID = DeviceTypeID;
                                    PortableDeviceCollection devices = new PortableDeviceCollection();
                                    devices.Refresh();

                                    // Check if devices are available
                                    if (devices.Count > 0)
                                    {
                                        CopyDeviceFiles(devices, DeviceItemID, VideoFolder);
                                    }
                                }
                                else
                                {
                                    return;
                                }
                            }
                            else
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("Home", 28, "NoDevice", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                        }
                        else
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("Home", 28, "NoDevice", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                }
            });
        }

        Form progressDialog;
        System.Windows.Forms.ProgressBar progressBar;

        public async void CopyDeviceFiles(PortableDeviceCollection devices, int DeviceItemID, string VideoFolderPath)
        {
            try
            {
                bool isMappedDrive = false;
                //  string BackupFolder = ConfigurationManager.AppSettings["BackUpFolder"];
                string BackupFolder = VideoFolderPath;
                string TransferFolderPath = UserSession.LocalPath;
                if (UserSession.isLocalServer)
                {
                    TransferFolderPath = UserSession.RootFolderPath;
                    // Check if the destination directory exists
                    if (!Directory.Exists(TransferFolderPath))
                    {
                        try
                        {
                            ClsCommon.MapNetworkDrive(TransferFolderPath, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                            isMappedDrive = true;
                        }
                        catch (Exception ex)
                        {
                            string AlertCaption = string.Empty;
                            string AlertMessage = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return; // Exit if mapping fails
                        }
                    }
                }

                int copiedFilesCount = 0;
                int duplicateFilesCount = 0;
                int totalErrorFilesCount = 0;
                InitializeProgressDialog();

                HashSet<string> existingFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var deviceRequest = new DeviceFileRequest
                {
                    DeviceItemID = DeviceItemID,
                    //DeviceItemID = UserSession.DeviceItemID,
                    CustomerID = UserSession.CustomerID,
                    UserID = UserSession.UserID
                };

                var commons = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                try
                {
                    var fileNames = await commons.GetDeviceFileNamesAsync(deviceRequest);

                    if (fileNames != null && fileNames.Count > 0)
                    {
                        foreach (var file in fileNames)
                        {
                            existingFiles.Add(file);
                        }
                    }
                }
                catch
                {
                }


                // BackgroundWorker worker = new BackgroundWorker();
                worker = new BackgroundWorker();
                worker.WorkerReportsProgress = true;
                worker.WorkerSupportsCancellation = true;

                worker.DoWork += (s, eArgs) =>
                {
                    int totalFiles = 0;
                    // Second pass: Copy files
                    foreach (var device in devices)
                    {
                        string deviceID = Convert.ToString(device.DeviceId).ToLower();
                        if (deviceID != null) //&& deviceID.Contains(DisplayDeviceID)
                        {
                            device.Connect();
                            var rootfolder = device.Root;
                            IPortableDeviceContent content = device.getContents();
                            PortableDeviceFolder.EnumerateContents(ref content, rootfolder);
                            foreach (var fileItem in rootfolder.Files)
                            {
                                if (fileItem is PortableDeviceFolder childFolder)
                                {
                                    PortableDeviceFolder.EnumerateContents(ref content, childFolder);
                                    foreach (var childFile in childFolder.Files)
                                    {
                                        if (childFile.Name == BackupFolder)
                                        {
                                            if (childFile is PortableDeviceFolder configFolder)
                                            {
                                                PortableDeviceFolder.EnumerateContents(ref content, configFolder);

                                                //Define the video file extensions you want to filter
                                                HashSet<string> videoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                                                {
                                                    ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm"
                                                };
                                                // Filter the files to copy
                                                var filesToCopy = configFolder.Files.OfType<PortableDeviceFile>() // Filters and casts to PortableDeviceFile
                                                    .Where(file => !existingFiles.Contains(file.Name)) // Only copy non-duplicate files
                                                    .Where(file => videoExtensions.Contains(Path.GetExtension(file.Name))) // Filter for video files
                                                    .ToList();
                                                totalFiles = filesToCopy.Count();


                                                ((PortableDeviceFolder)configFolder).CopyFolderToPC(device, TransferFolderPath, filesToCopy, worker, totalFiles, ref totalErrorFilesCount);
                                                if (worker.CancellationPending)
                                                {
                                                    eArgs.Cancel = true;
                                                    return;
                                                }


                                                foreach (var file in filesToCopy)
                                                {
                                                    copiedFilesCount++;
                                                }
                                                // Track duplicate files that were skipped
                                                foreach (var file in configFolder.Files.OfType<PortableDeviceFile>())
                                                {
                                                    if (existingFiles.Contains(file.Name))
                                                    {
                                                        duplicateFilesCount++;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            device.Disconnect();
                        }
                    }
                };

                worker.ProgressChanged += (s, pArgs) =>
                {
                    if (progressBar != null)
                    {
                        if (pArgs.ProgressPercentage > 100)
                        {
                            progressBar.Value = 100;
                        }
                        else
                        {
                            progressBar.Value = pArgs.ProgressPercentage;
                        }

                    }
                };

                worker.RunWorkerCompleted += (s, eArgs) =>
                {
                    progressDialog.Close();
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;

                    if (eArgs.Cancelled)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("Home", 28, "Canceled", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        //MessageBox.Show("Copy operation was canceled by the user.", "Canceled", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied", UserSession.UserCaptions, ref AlertCaption);
                        AlertMessage = AlertMessage.Replace("{copiedFilesCount}", Convert.ToString(copiedFilesCount) + " " + "\n").Replace("{duplicateFilesCount}", Convert.ToString(duplicateFilesCount) + " " + "\n").Replace("{totalErrorFilesCount}", Convert.ToString(totalErrorFilesCount)); ;
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }

                    if (isMappedDrive)
                    {
                        // Optionally, disconnect the network drive
                        ClsCommon.DisconnectNetworkDrive(TransferFolderPath);
                    }
                };

                progressDialog.Show();
                worker.RunWorkerAsync();
            }
            catch (Exception ex)
            {

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred during file copy operation: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "CopyOperation", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }
        private BackgroundWorker worker;
        private void InitializeProgressDialog()
        {
            try
            {
                string ProgressDialogtxt = ClsCommon.LoadDropDownDefaultValue("ImportVideos", 38, "ProgressDialog", UserSession.UserCaptions);
                progressDialog = new Form()
                {
                    Width = 500,
                    Height = 100,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    Text = ProgressDialogtxt,
                    StartPosition = FormStartPosition.CenterScreen

                };

                progressBar = new System.Windows.Forms.ProgressBar()
                {
                    Width = 400,
                    Height = 10,
                    Visible = true,
                    Style = ProgressBarStyle.Continuous
                };

                progressDialog.Controls.Add(progressBar);

                // Center the ProgressBar both horizontally and vertically
                progressBar.Left = (progressDialog.Width - progressBar.Width) / 2;
                progressBar.Top = (progressDialog.Height - progressBar.Height) / 2 - 20; // Adjusted for top margin

                progressDialog.FormClosing += (s, e) =>
                {
                    if (worker != null && worker.IsBusy)
                    {
                        worker.CancelAsync();
                    }
                };

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while initializing the progress dialog: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "ProgressDialogError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void DeviceRemovedEvent(object sender, EventArrivedEventArgs e)
        {
            this.Invoke((MethodInvoker)delegate
            {
                ManagementBaseObject targetInstance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
                string deviceName = targetInstance["Name"]?.ToString() ?? "";
                string deviceId = targetInstance["DeviceID"]?.ToString() ?? "";

                string fullId = $"{deviceId} - {deviceName}";

                if (knownDeviceIds.Contains(fullId))
                {
                    knownDeviceIds.Remove(fullId);
                }
            });
        }
        private void StopDeviceWatchers()
        {
            insertWatcher?.Stop();
            insertWatcher?.Dispose();
            removeWatcher?.Stop();
            removeWatcher?.Dispose();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            Point location = lbl_username.PointToScreen(new Point(0, lbl_username.Height));
            menu.Show(location);
        }
        private void lbl_username_Click(object sender, EventArgs e)
        {
            Point location = lbl_username.PointToScreen(new Point(0, lbl_username.Height));
            menu.Show(location);
        }
        private void ChangePasswordItem_Click(object sender, EventArgs e)
        {
            ChangePassword objchangepwd = new ChangePassword();
            objchangepwd.ShowDialog();
        }

        private async void LogoutItem_Click(object sender, EventArgs e)
        {
            foreach (Form childForm in MdiChildren)
            {
                childForm.Close();
            }
            var deviceLog = new DeviceLog
            {
                UserID = UserSession.UserID,
                LogType = 44, // LogType for "Logout"
                LogDate = DateTime.Now,
                LogNotes = "Logout",
                LogAction = "Logout",
                FilePath = "",
                FileID = 0
            };

            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            commonService.InsertDeviceLog(deviceLog);
            this.Hide();
            Login loginForm = new Login();
            loginForm.Show();
            StopDeviceWatchers();

            if (_currentForm is LiveDetails liveDetails)
            {
                bool isvalid = await liveDetails.StopAllRecordingsAsyncinCloseForm();
                if (!isvalid)
                {
                    return;
                }
            }

            KillAllFFmpeg();
        }

        private void HomeForm_Load(object sender, EventArgs e)
        {
            btnRegDevice.ButtonType = GroupButtonType.Check;
            btnImportVideo.ButtonType = GroupButtonType.Check;
            btnSearchVideo.ButtonType = GroupButtonType.Check;
            btnSearchDevice.ButtonType = GroupButtonType.Check;
            btnReserveVideo.ButtonType = GroupButtonType.Check;
            btnSearchLog.ButtonType = GroupButtonType.Check;
            btnSearchDeviceList.ButtonType = GroupButtonType.Check;
            btnLiveDetails.ButtonType = GroupButtonType.Check;

            btnUserSearch.ButtonType = GroupButtonType.Check;
            btnUserCreation.ButtonType = GroupButtonType.Check;
            btnMapUserAccess.ButtonType = GroupButtonType.Check;

            btnRegistration.ButtonType = GroupButtonType.Check;

            btn_Customer.ButtonType = GroupButtonType.Check;
            btnConfig.ButtonType = GroupButtonType.Check;
            btnCustomefld.ButtonType = GroupButtonType.Check;
            btnP3000Settings.ButtonType = GroupButtonType.Check;
            btnGenerateDeviceList.ButtonType = GroupButtonType.Check;
            ReviewVideo.ButtonType = GroupButtonType.Check;


        }
        private void HighlightMenu(KryptonRibbonGroupButton selectedButton)
        {
            foreach (var tab in Ribbon.RibbonTabs)
            {
                foreach (var group in tab.Groups)
                {
                    foreach (var container in group.Items)
                    {
                        if (container is KryptonRibbonGroupTriple triple)
                        {
                            foreach (var item in triple.Items)
                            {
                                if (item is KryptonRibbonGroupButton btn)
                                    btn.Checked = false; // uncheck all
                            }
                        }
                    }
                }
            }

            // check only the clicked one
            selectedButton.Checked = true;
        }

        private void btnAISettings_Click(object sender, EventArgs e)
        {
            HighlightMenu(sender as KryptonRibbonGroupButton);
            LoadChildForm(new AISettings());
        }
    }
}
