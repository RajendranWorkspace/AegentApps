using AegentCamApp;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.DAL;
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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using static Azure.Core.HttpHeader;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace AegentVMS
{
    public partial class ImportVideosFromDevice : KryptonForm
    {
        Form progressDialog;
        System.Windows.Forms.ProgressBar progressBar;
        public string SelectedFolderPath { get; private set; }

        public bool IsMapDrive { get; set; }
        public ImportVideosFromDevice()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ImportVideos");
            string headervalue = ClsCommon.LoadFormHeaderValue("ImportVideos", 39, "FormImportVideos", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
         
            var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            var userOwnedDevices = common.GetUserOwnedDevicesByID(UserSession.CustomerID, UserSession.UserID);
            string settingsFileData = UserSession.CustomerKeyData;
            if (!string.IsNullOrWhiteSpace(settingsFileData))

            //      string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
            //   if (File.Exists(settingsFilePath))
            {
                Settings objSettings = new Settings();
                //    string encryptedContent = File.ReadAllText(settingsFilePath);
                string decryptedContent = objSettings.GenerateContent(settingsFileData);
                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(decryptedContent);

                var fileConfigurationNode = settingsXml.SelectSingleNode("/AegentCamSettings/FileConfigurationSettings");
                if (fileConfigurationNode != null)
                {
                    var deleteAfterCopyValue = fileConfigurationNode.SelectSingleNode("DeleteAfterCopy")?.InnerText;
                    chkDeleteAfterCopy.Checked = deleteAfterCopyValue == "true";
                }

            }

            if (userOwnedDevices != null && userOwnedDevices.Rows.Count > 0) // Ensure .Rows.Count is used correctly
            {
                // Convert the DataTable to a list of UserDeviceDto objects
                var userDeviceDetails = userOwnedDevices.AsEnumerable()
                     .Select(row => new UserDeviceDto
                     {
                         DeviceItemID = row.IsNull("deviceitemid") ? 0 : Convert.ToInt32(row["deviceitemid"]),
                         DeviceName = row.Field<string>("devicename"),
                         DeviceTypeID = row.IsNull("devicetypeid") ? 0 : Convert.ToInt32(row["devicetypeid"]),
                         IsPortable = row.IsNull("isportable") ? false : Convert.ToBoolean(row["isportable"]),
                         VideoFolder = row.Field<string>("videofolder"),
                         DeviceID = row.Field<string>("deviceid"),
                         DisplayDeviceID = row.Field<string>("displaydeviceid"),
                         SerialNumber = row.Field<string>("serialnumber")
                     }).ToList();

                // Bind the list to the Picker
                cbDevice.DataSource = null; // Clear any existing data
                cbDevice.DisplayMember = "DeviceName"; // Set the display member property for the ComboBox
                cbDevice.ValueMember = "DeviceItemID"; // Set the value member property for the ComboBox
                cbDevice.DataSource = userDeviceDetails; // Bind the list of devices to the ComboBox

                if (userDeviceDetails.Count > 0)
                {
                    // Select the first item by default
                    cbDevice.SelectedIndex = 0;

                    var initialSelectedDevice = userDeviceDetails[0];
                    UserSession.DeviceItemID = initialSelectedDevice.DeviceItemID;

                    // Handle UI visibility based on device type
                    //if (initialSelectedDevice.DeviceTypeID == 8)
                    if (initialSelectedDevice.IsPortable)
                    {
                        chkAutoDetect.Visible = true;
                        lblAutoDetect.Visible = true;
                        chkAutoDetect.Checked = true;
                        lblChooseFolder.Visible = false;
                        txtSourceFolderPath.Visible = false;
                        btnBrowse.Visible = false;
                        chkAutoDetect.Enabled = true;
                    }
                    else
                    {
                        chkAutoDetect.Visible = false;
                        lblAutoDetect.Visible = false;
                        lblChooseFolder.Visible = true;
                        txtSourceFolderPath.Visible = true;
                        btnBrowse.Visible = true;
                    }

                }
                else
                {
                    cbDevice.DataSource = null; // Clear the ComboBox if no data
                    chkAutoDetect.Visible = false;
                    lblAutoDetect.Visible = false;
                    lblChooseFolder.Visible = false;
                    txtSourceFolderPath.Visible = false;
                    btnBrowse.Visible = false;
                }
            }
            var deviceCustomerDetails = common.GetUserDeviceDetailsById(UserSession.CustomerID);
            if (deviceCustomerDetails != null && deviceCustomerDetails.Count > 0)
            {
                UserSession.DeviceTypeID = deviceCustomerDetails.First().DeviceTypeID;
            }

            if (UserSession.isLocalServer)
            {
                if (!string.IsNullOrWhiteSpace(UserSession.RootFolderPath))
                {
                    // Check if the destination directory exists
                    if (!Directory.Exists(UserSession.RootFolderPath))
                    {
                        try
                        {
                            ClsCommon.MapNetworkDrive(UserSession.RootFolderPath, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                            IsMapDrive = true;
                        }
                        catch (Exception ex)
                        {
                            string AlertMessage = string.Empty;
                            string AlertCaption = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage + UserSession.RootFolderPath + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
                
            }
            this.AutoScroll = true;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog folderBrowser = new FolderBrowserDialog())
            {
                if (folderBrowser.ShowDialog() == DialogResult.OK)
                {
                    txtSourceFolderPath.Text = folderBrowser.SelectedPath;
                }
            }
        }

        //private static string Decrypt(string value)
        //{
        //    try
        //    {
        //        var objDecrypt = new TnetEncrypt.ClsEncrypt();
        //        return objDecrypt.Decrypt(value);
        //    }
        //    catch (Exception ex)
        //    {

        //        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        //        commonService.LogError("Failed to decrypt value: " + ex.Message);
        //        string AlertCaption = string.Empty;
        //        string AlertMessage = string.Empty;
        //        AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

        //        return string.Empty;
        //    }
        //}

        private void BtnCopyFiles_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            UserSession.DeleteAfterCopy = chkDeleteAfterCopy.Checked;
            bool isChecked = chkAutoDetect.Checked;
            if (!isChecked)
            {
                if (string.IsNullOrEmpty(txtSourceFolderPath.Text))
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "SelectSourceFolder", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            if (String.IsNullOrWhiteSpace(UserSession.LocalPath))
            {
                //   string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
                //    string adminFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Key.txt");
                string settingsFileData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                //       if (File.Exists(settingsFilePath))
                {
                   // string encryptedContent = File.ReadAllText(settingsFileData);

                    string decryptedContent = ClsCommon.GenerateContent(settingsFileData);

                    XmlDocument xmlDoc = new XmlDocument();
                    xmlDoc.LoadXml(decryptedContent);

                    if (decryptedContent.Contains("<RootFolderSettings>"))
                    {
                        bool isUseDriveLabel = false;
                        string DriveLabelName = string.Empty;
                        bool isDriveLoaded = false;
                        XmlNode UseDriveLabelNode = xmlDoc.SelectSingleNode("//RootFolderSettings/UseDriveLabel");
                        if (UseDriveLabelNode != null)
                        {
                            isUseDriveLabel = Convert.ToBoolean(UseDriveLabelNode.InnerText);
                        }
                        if (isUseDriveLabel)
                        {
                            XmlNode DriveLabelNameNode = xmlDoc.SelectSingleNode("//RootFolderSettings/DriveLabelName");
                            string targetLabel = DriveLabelNameNode.InnerText;
                            DriveInfo[] allDrives = DriveInfo.GetDrives();

                            foreach (DriveInfo d in allDrives)
                            {
                                try
                                {
                                    if (d.VolumeLabel.ToLower().Trim() == targetLabel.ToLower().Trim() && d.IsReady == true)
                                    {
                                        isDriveLoaded = true;
                                        DriveLabelName = d.Name;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                                    commonService.LogError("Failed to load the storage drive: " + ex.Message);
                                }

                            }

                            if (isDriveLoaded == false)
                            {
                                //AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "Invalidexpirydate", UserSession.UserCaptions, ref AlertCaption);
                                AlertMessage = "Storage Drive is missing. Please connect the drive to proceed.";
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                                //Application.Exit();
                                return;

                            }
                        }

                        XmlNode folderPathNode = xmlDoc.SelectSingleNode("//RootFolderSettings/RootFolderPath");
                        if (folderPathNode != null)
                        {
                            string downloadsPath = AppDomain.CurrentDomain.BaseDirectory;
                            string destinationPath = Path.Combine(downloadsPath, "Videos");
                            UserSession.LocalPath = destinationPath;
                            if (isUseDriveLabel && !string.IsNullOrWhiteSpace(DriveLabelName))
                            {
                                UserSession.RootFolderPath = DriveLabelName + folderPathNode.InnerText;
                            }
                            else
                            {
                                UserSession.RootFolderPath = folderPathNode.InnerText;
                            }
                            
                        }

                        XmlNode NetworkUserNameNode = xmlDoc.SelectSingleNode("//RootFolderSettings/NetworkUserName");
                        if (NetworkUserNameNode != null)
                        {
                            UserSession.RootFolderUserName = NetworkUserNameNode.InnerText;
                        }
                        XmlNode NetworkPasswordNode = xmlDoc.SelectSingleNode("//RootFolderSettings/NetworkPassword");
                        if (NetworkPasswordNode != null)
                        {
                            UserSession.RootFolderPassword = NetworkPasswordNode.InnerText;
                        }

                        XmlNode DocPathNode = xmlDoc.SelectSingleNode("//RootFolderSettings/DocPath");
                        if (DocPathNode != null)
                        {
                            //UserSession.DocPath = DocPathNode.InnerText;
                            if (isUseDriveLabel && !string.IsNullOrWhiteSpace(DriveLabelName))
                            {
                                UserSession.DocPath = DriveLabelName + DocPathNode.InnerText;
                            }
                            else
                            {
                                UserSession.DocPath = DocPathNode.InnerText;
                            }
                        }

                        XmlNode apiUrlNode = xmlDoc.SelectSingleNode("//RootFolderSettings/URL");
                        if (apiUrlNode != null)
                        {
                            UserSession.ApiUrl = apiUrlNode.InnerText;
                        }
                    }
                    else
                    {
                        XmlNode folderPathNode = xmlDoc.SelectSingleNode("//LocalSettings/FolderPath");
                        if (folderPathNode != null)
                        {
                            string downloadsPath = AppDomain.CurrentDomain.BaseDirectory;
                            string destinationPath = Path.Combine(downloadsPath, "Videos");
                            UserSession.LocalPath = destinationPath;
                            UserSession.RootFolderPath = folderPathNode.InnerText;
                        }
                    }
                }

            }


            var selectedDevice = cbDevice.SelectedItem as UserDeviceDto;
            if (selectedDevice.IsPortable == false)
            //if (UserSession.DeviceTypeID == 9)
            {
                string sourceFolderPath = txtSourceFolderPath.Text;
                string destinationFolderPath = UserSession.LocalPath;
                if (UserSession.isLocalServer)
                {
                    destinationFolderPath = UserSession.RootFolderPath;
                    // Check if the destination directory exists
                    if (!Directory.Exists(destinationFolderPath))
                    {
                        try
                        {
                            ClsCommon.MapNetworkDrive(destinationFolderPath, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                            IsMapDrive = true;
                        }
                        catch (Exception ex)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return; // Exit if mapping fails
                        }
                    }
                }

                if (!string.IsNullOrEmpty(sourceFolderPath))
                {
                    DeviceRegistration objDevice = new DeviceRegistration((HomeForm)this.ParentForm);
                    objDevice.CopyFilesFromSourceToDestination(sourceFolderPath, destinationFolderPath, IsMapDrive);
                    var deviceLog = new DeviceLog
                    {
                        UserID = UserSession.UserID,
                        LogType = 6, // LogType 6 for Import Video
                        LogDate = DateTime.Now,
                        LogNotes = "Imported Folder:" + sourceFolderPath ,
                        LogAction = "Import Video",
                        FilePath = "",
                        FileID = 0
                    };
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.InsertDeviceLog(deviceLog);
                    //this.Hide();
                }
            }
            //else if (UserSession.DeviceTypeID == 8)
            else if (selectedDevice.IsPortable)
            {
                if (!string.IsNullOrWhiteSpace(txtSourceFolderPath.Text))
                {
                    string sourceFolderPath = txtSourceFolderPath.Text;
                    string destinationFolderPath = UserSession.LocalPath;
                    if (UserSession.isLocalServer)
                    {
                        destinationFolderPath = UserSession.RootFolderPath;
                        // Check if the destination directory exists
                        if (!Directory.Exists(destinationFolderPath))
                        {
                            try
                            {
                                ClsCommon.MapNetworkDrive(destinationFolderPath, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                                IsMapDrive = true;
                            }
                            catch (Exception ex)
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage + " " + destinationFolderPath + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                                return; // Exit if mapping fails
                            }
                        }
                    }
                    DeviceRegistration objDevice = new DeviceRegistration((HomeForm)this.ParentForm);
                    objDevice.CopyFilesFromSourceToDestination(sourceFolderPath, destinationFolderPath, IsMapDrive);
                    var deviceLog = new DeviceLog
                    {
                        UserID = UserSession.UserID,
                        LogType = 6, // LogType 6 for Import Video
                        LogDate = DateTime.Now,
                        LogNotes = "Imported Folder:" + sourceFolderPath,
                        LogAction = "Import Video",
                        FilePath = "",
                        FileID = 0
                    };
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.InsertDeviceLog(deviceLog);
                    //this.Hide();
                }
                else
                {
                    PortableDeviceCollection devices = new PortableDeviceCollection();
                    devices.Refresh();

                    // Check if devices are available
                    if (devices.Count > 0)
                    {
                        try
                        {
                            string VideosScanFolder = string.Empty;
                            if (!string.IsNullOrWhiteSpace(selectedDevice.VideoScanFolder))
                            {

                                VideosScanFolder = selectedDevice.VideoScanFolder;
                            }
                            else {
                                VideosScanFolder = selectedDevice.VideoFolder;
                            }
                                
                            CopyDeviceFiles(devices, selectedDevice.DeviceID.ToLower(), selectedDevice.VideoFolder, selectedDevice.VideoScanFolder);
                            var deviceLog = new DeviceLog
                            {
                                UserID = UserSession.UserID,
                                LogType = 6, // LogType 6 for Import Video
                                LogDate = DateTime.Now,
                                LogNotes = "Imported Folder: " + VideosScanFolder,
                                LogAction = "Import Video",
                                FilePath = "",
                                FileID = 0
                            };
                            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                            commonService.InsertDeviceLog(deviceLog);
                            //this.Hide();
                        }
                        catch (Exception ex)
                        {
                            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                            commonService.LogError("Error occurred while copying device files: " + ex.Message);
                            AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "CopyFilesError", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                        }
                    }
                    else
                    {
                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.LogError("No portable devices found.");
                        AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "NoPortableDevice", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

            }
            else
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Unsupported DeviceTypeID: " + UserSession.DeviceTypeID);
                AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "UnSupportedDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

        }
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
        public async void CopyDeviceFiles(PortableDeviceCollection devices, string DisplayDeviceID, string VideoFolder, string VideoScanFolder)
        {
            try
            {
                //string BackupFolder = ConfigurationManager.AppSettings["BackUpFolder"];
                string BackupFolder = VideoFolder;
                string TransferFolderPath = UserSession.LocalPath;
                UserSession.DeleteAfterCopy = chkDeleteAfterCopy.Checked;

                if (UserSession.isLocalServer)
                {
                    TransferFolderPath = UserSession.RootFolderPath;
                    // Check if the destination directory exists
                    if (!Directory.Exists(TransferFolderPath))
                    {
                        try
                        {
                            ClsCommon.MapNetworkDrive(TransferFolderPath, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                            IsMapDrive = true;
                        }
                        catch (Exception ex)
                        {
                            string AlertCaption = string.Empty;
                            string AlertMessage = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage + " " + TransferFolderPath + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                    DeviceItemID = UserSession.DeviceItemID,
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


                BackgroundWorker worker = new BackgroundWorker();
                worker.WorkerReportsProgress = true;
                worker.WorkerSupportsCancellation = true;

                worker.DoWork += (s, eArgs) =>
                {
                    int totalFiles = 0;


                    // Second pass: Copy files
                    foreach (var device in devices)
                    {
                        string deviceID = Convert.ToString(device.DeviceId).ToLower();
                        if (deviceID != null && deviceID.Contains(DisplayDeviceID))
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
                                                var filesToCopy = configFolder.Files
                                                    .OfType<PortableDeviceFile>() // Filters and casts to PortableDeviceFile
                                                    .Where(file => !existingFiles.Contains(file.Name)) // Only copy non-duplicate files
                                                    .Where(file => videoExtensions.Contains(Path.GetExtension(file.Name))) // Filter for video files
                                                    .ToList();

                                                totalFiles = filesToCopy.Count();


                                                ((PortableDeviceFolder)configFolder).CopyFolderToPC(device, TransferFolderPath, filesToCopy, worker, totalFiles, ref totalErrorFilesCount);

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
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied", UserSession.UserCaptions, ref AlertCaption);
                    AlertMessage = AlertMessage.Replace("{copiedFilesCount}", Convert.ToString(copiedFilesCount) + " " + "\n").Replace("{duplicateFilesCount}", Convert.ToString(duplicateFilesCount) + " " + "\n").Replace("{totalErrorFilesCount}", Convert.ToString(totalErrorFilesCount)); ;
                    MessageBox.Show(
                    AlertMessage,
                    AlertCaption,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                    if (IsMapDrive)
                    {
                        // Optionally, disconnect the network drive
                        ClsCommon.DisconnectNetworkDrive(TransferFolderPath);
                    }
                    this.Hide();  // Hide the form during the copying process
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


        private void BtnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void FileCopyForm_Load(object sender, EventArgs e)
        {



        }

        private void cbDevice_SelectedIndexChanged(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            if (cbDevice.SelectedItem == null)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "NoDeviceSelected", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedDevice = cbDevice.SelectedItem as UserDeviceDto;
            if (selectedDevice == null)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("ImportVideos", 28, "FailedToCast", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }

            UserSession.DeviceItemID = selectedDevice.DeviceItemID;

            //if (selectedDevice.DeviceTypeID == 8)
            if (selectedDevice.IsPortable)
            {
                chkAutoDetect.Visible = true;
                lblAutoDetect.Visible = true;
                chkAutoDetect.Enabled = true;
                chkAutoDetect.Checked = true;
                lblChooseFolder.Visible = false;
                txtSourceFolderPath.Visible = false;
                btnBrowse.Visible = false;
            }

            else
            {
                chkAutoDetect.Visible = false;
                lblAutoDetect.Visible = false;
                lblChooseFolder.Visible = true;
                txtSourceFolderPath.Visible = true;
                btnBrowse.Visible = true;

            }

            var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            var deviceCustomerDetails = common.GetUserDeviceDetailsById(UserSession.CustomerID);

            var selectedDeviceDetails = deviceCustomerDetails.FirstOrDefault(ud => ud.DeviceItemID == selectedDevice.DeviceItemID);

            if (selectedDeviceDetails != null)
            {
                UserSession.DeviceTypeID = selectedDeviceDetails.DeviceTypeID;
            }

        }

        private void OnCheckboxCheckedChanged(object sender, EventArgs e)
        {

            if (sender is KryptonCheckBox checkBox)
            {
                txtSourceFolderPath.Text = "";
                var isChecked = checkBox.Checked;
                if (isChecked)
                {
                    lblChooseFolder.Visible = false;
                    txtSourceFolderPath.Visible = false;
                    btnBrowse.Visible = false;
                }
                else
                {
                    lblChooseFolder.Visible = true;
                    txtSourceFolderPath.Visible = true;
                    btnBrowse.Visible = true;
                }
            }

        }

      
    }
}
