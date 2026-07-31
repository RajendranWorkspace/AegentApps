using AegentDataLibrary.Common;
using AegentDataLibrary.DataModels;
using AegentVMS;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.DAL;
using AegentVMS.Properties;
using ComponentFactory.Krypton.Toolkit;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Permissions;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;


namespace AegentCamApp
{
    public partial class Login : KryptonForm
    {
        private static System.Timers.Timer _timer;
        static bool IsUploadRunning = false;
        static bool IsLiveUploadRunning = false;
        private int keyCustomerID;
        private LibVLC _libVLC;
        public Login()
        {
            InitializeComponent();
            txtPassword.PasswordChar = '*';
            lnkRenew.Visible = false;
            UpdateUserSession();

            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");

            string imgHome = "home.png";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            HomepictureBox.Image = Image.FromFile(homeimgPath);
            HomepictureBox.SizeMode = PictureBoxSizeMode.Zoom; // Optional


            string imglogo = "logo.png";
            string imglogoPath = Path.Combine(imgFolderPath, imglogo);
            LogopictureBox.Image = Image.FromFile(imglogoPath);
            LogopictureBox.SizeMode = PictureBoxSizeMode.Zoom; // Optional


            string imgicon = "icon.ico";
            string imgiconPath = Path.Combine(imgFolderPath, imgicon);
            this.Icon = new Icon(imgiconPath);


            string customerkey = Convert.ToString(ConfigurationManager.AppSettings["CustomerKey"]);
            Int16 captionlanguage = 35;
            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            DataTable dtsettings = _commonService.Get_SettingsByCustomerKey(customerkey);
            if (dtsettings != null)
            {
                if (dtsettings.Rows.Count > 0)
                {
                    UserSession.CustomerKeyData = Convert.ToString(dtsettings.Rows[0]["keydata"]);
                    UserSession.Data1 = Convert.ToString(dtsettings.Rows[0]["Data1"]);
                    UserSession.Data2 = Convert.ToString(dtsettings.Rows[0]["Data2"]);
                    UserSession.Data3 = Convert.ToString(dtsettings.Rows[0]["Data3"]);
                    UserSession.Data4 = Convert.ToString(dtsettings.Rows[0]["Data4"]);
                    UserSession.Data5 = Convert.ToString(dtsettings.Rows[0]["Data5"]);
                    keyCustomerID = Convert.ToInt16(dtsettings.Rows[0]["CustomerID"]);
                    captionlanguage = Convert.ToInt16(dtsettings.Rows[0]["CaptionLanguage"]);
                    UserSession.Language = captionlanguage;
                }
                else
                {
                    DataTable dtCaperror = _commonService.Get_CaptionsByCustomerID(1, 35);
                    if (dtCaperror != null)
                    {
                        if (dtCaperror.Rows.Count > 0)
                        {
                            UserSession.UserCaptions = dtCaperror;
                        }
                    }
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "ValidCustomerKey", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    lblNoAccount.Visible = false;
                    lnkRegister.Visible = false;
                    lnkResetPassowrd.Visible = false;
                    Application.Exit();
                    Environment.Exit(0);
                }
            }

            DataTable dtCap = _commonService.Get_CaptionsByCustomerID(keyCustomerID, captionlanguage);
            //DataTable dtCap = _commonService.Get_CaptionsByCustomerKey(customerkey, "35");
            if (dtCap != null)
            {
                if (dtCap.Rows.Count > 0)
                {
                    UserSession.UserCaptions = dtCap;
                    ClsCommon.LoadCaption(this, UserSession.UserCaptions, "Login");
                    string headervalue = ClsCommon.LoadFormHeaderValue("Login", 39, "FormLogin", UserSession.UserCaptions);
                    this.Text = headervalue;
                }
            }

            if (UserSession.Language == 36)
            {
                // Set Korean culture
                CultureInfo koreanCulture = new CultureInfo("ko-KR");
                Thread.CurrentThread.CurrentCulture = koreanCulture;
                Thread.CurrentThread.CurrentUICulture = koreanCulture;
            }
            else if (UserSession.Language == 37)
            {
                // Set Japanese culture
                CultureInfo japaneseCulture = new CultureInfo("ja-JP");
                Thread.CurrentThread.CurrentCulture = japaneseCulture;
                Thread.CurrentThread.CurrentUICulture = japaneseCulture;
            }
            else
            {
                // Default to English (US)
                CultureInfo englishCulture = new CultureInfo("en-US");
                Thread.CurrentThread.CurrentCulture = englishCulture;
                Thread.CurrentThread.CurrentUICulture = englishCulture;
            }

            lblNoAccount.Visible = false;
            lnkRegister.Visible = false;
            lnkResetPassowrd.Visible = false;
        }
        private void Login_Load(object sender, EventArgs e)
        {

            try
            {
                lnkRegister.Visible = false;
                lblNoAccount.Visible = false;
                txtUsername.TabIndex = 0;
                txtPassword.TabIndex = 1;
                btnLogin.TabIndex = 2;

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to load LoginForm: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "LoginLoad", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        public void UpdateUserSession()
        {
            try
            {
                int ServerType = 0;
                ServerType = Convert.ToInt16(ConfigurationManager.AppSettings["ServerType"]);
                UserSession.isLocalServer = false;
                UserSession.isRemoteServer = false;
                UserSession.isHybridServer = false;

                switch (ServerType)
                {
                    case 21:
                        UserSession.isLocalServer = true;
                        break;
                    case 22:
                        UserSession.isRemoteServer = true;
                        UserSession.ApiUrl = ConfigurationManager.AppSettings["APIURL"];
                        break;
                    case 23:
                        UserSession.isHybridServer = true;
                        break;
                }

                if (UserSession.isRemoteServer || UserSession.isRemoteServer)
                {
                    UserSession.ApiUrl = Convert.ToString(ConfigurationManager.AppSettings["APIURL"]);
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to Update User Session: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "UserSessionUpdate", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                base.OnFormClosing(e);
                Application.Exit();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to execute OnFormClosing: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "OnFormClosing", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }

        private async void InitializeDeleteExistingAVIVideos()
        {
            try
            {
                Core.Initialize();
                _libVLC = new LibVLC();

                string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
                var files = Directory.GetFiles(folderPath);
                if (files.Length == 0)
                {
                    return;
                }
                await Task.Run(() =>
                {
                    Parallel.ForEach(files, file =>
                    {
                        try
                        {
                            File.Delete(file);
                        }
                        catch (Exception ex)
                        {
                            //Console.WriteLine($"Failed to delete: {ex.Message}");
                        }
                    });
                });


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Failed to delete Error: {ex.Message}");
            }

        }
        private async void InitializeCleanUp()
        {
            try
            {

                await Task.Run(() => InitializeDeleteExistingAVIVideos());

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to execute OnFormClosing: " + ex.Message);
            }

        }

        private void btnlogin_Click(object sender, EventArgs e)
        {
            try
            {

                var username = txtUsername.Text.Trim();
                var password = txtPassword.Text.Trim();

                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "BlankAlert", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                XDocument xmlDoc = new XDocument(
                    new XElement("CustomerData",
                        new XElement("Username", username),
                        new XElement("Password", password)
                    )
                );

                //string xmlContent;
                //using (StringWriter sw = new StringWriter())
                //{
                //    xmlDoc.Save(sw);
                //    xmlContent = sw.ToString();
                //}

                //string encryptedContent = Encrypt(xmlContent);

                //string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Key.txt");//Aegent_Key


                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                LoginRequest loginRequest = new LoginRequest
                {
                    Username = username,
                    Password = password
                };
                var userLoginDetails = commonService.ValidateUser(loginRequest);

                if (userLoginDetails != null)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    if (userLoginDetails.CustomerID == 0)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "InvalidCredentials", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    UserSession.CustomerID = userLoginDetails.CustomerID;
                    UserSession.UserID = userLoginDetails.UserID;
                    UserSession.UserType = userLoginDetails.UserType;

                    AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                    //string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
                    string settingsFileData = UserSession.CustomerKeyData;
                    string ServerSettingsData = UserSession.Data1;
                    //string adminFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Key.txt");
                    if (string.IsNullOrWhiteSpace(settingsFileData))
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "Configurationfile", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        Application.Exit();
                    }

                    if (!string.IsNullOrWhiteSpace(ServerSettingsData))
                    {
                        string objencryptedContent = ServerSettingsData;
                        string objdecryptedContent = ClsCommon.GenerateContent(objencryptedContent);
                        XmlDocument objxmlDoc = new XmlDocument();
                        objxmlDoc.LoadXml(objdecryptedContent);
                        string KeyExpiryDate = string.Empty;
                        var serverDetailsNode = objxmlDoc.SelectSingleNode("/AegentVMS/ServerDetails");
                        string ApplicationCustomerKey = string.Empty;
                        string customerkey = Convert.ToString(ConfigurationManager.AppSettings["CustomerKey"]);

                        if (serverDetailsNode != null)
                        {
                            KeyExpiryDate = serverDetailsNode.SelectSingleNode("KeyExpiryDate")?.InnerText?.Trim();
                            ApplicationCustomerKey = serverDetailsNode.SelectSingleNode("CustomerKey")?.InnerText?.Trim();
                            UserSession.CustomerKey = ApplicationCustomerKey;
                            UserSession.NoofDevices = Convert.ToInt16(serverDetailsNode.SelectSingleNode("NoofDevices")?.InnerText?.Trim());
                            UserSession.NoofUsers = Convert.ToInt16(serverDetailsNode.SelectSingleNode("NoofUsers")?.InnerText?.Trim());
                            UserSession.P3000AccessToken = Convert.ToString(serverDetailsNode.SelectSingleNode("P3000AccessToken")?.InnerText?.Trim());
                        }
                        if (!string.IsNullOrEmpty(ApplicationCustomerKey) && (!string.IsNullOrWhiteSpace(customerkey)))
                        {
                            if (keyCustomerID != UserSession.CustomerID)
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "ValidCustomerKey", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                                Application.Exit();
                                return;
                            }
                            if (ApplicationCustomerKey != customerkey)
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "ValidCustomerKey", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                                Application.Exit();
                                return;
                            }
                        }
                        else
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "CustomerKeyNotFound", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Application.Exit();
                            return;

                        }
                        DateTime ExpiryDate;
                        DateTime CurrentDate = DateTime.Today;  // Set MinDate to the current date

                        if (!DateTime.TryParse(KeyExpiryDate, out ExpiryDate))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "Invalidexpirydate", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Application.Exit();
                            return;
                        }

                        // Compare only the date parts to avoid time component mismatches
                        if (CurrentDate > ExpiryDate.Date)
                        {
                            lnkRenew.Visible = true;
                            AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "ProductkeyExpired", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            //Application.Exit();
                            return;
                        }
                    }


                    if (!string.IsNullOrWhiteSpace(settingsFileData))
                    {
                        string objencryptedContent = settingsFileData;

                        string objdecryptedContent = ClsCommon.GenerateContent(objencryptedContent);


                        XmlDocument objxmlDoc = new XmlDocument();
                        objxmlDoc.LoadXml(objdecryptedContent);

                        string KeyExpiryDate = string.Empty;
                        var serverDetailsNode = objxmlDoc.SelectSingleNode("/AegentCamSettings/ServerDetails");
                        if (serverDetailsNode != null)
                        {
                            UserSession.GridPageSize = Convert.ToInt16(serverDetailsNode.SelectSingleNode("GridPageSize")?.InnerText?.Trim());
                            UserSession.SubGridPageSize = Convert.ToInt16(serverDetailsNode.SelectSingleNode("SubGridPageSize")?.InnerText?.Trim());
                        }


                        if (UserSession.isRemoteServer || UserSession.isHybridServer)
                        {
                            XmlNode RootFolderPathNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/RootFolderPath");
                            if (RootFolderPathNode != null)
                            {
                                string downloadsPath = AppDomain.CurrentDomain.BaseDirectory;
                                string destinationPath = Path.Combine(downloadsPath, "Videos");
                                UserSession.LocalPath = destinationPath;
                                UserSession.RootFolderPath = RootFolderPathNode.InnerText;
                            }
                            XmlNode NetworkUserNameNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/NetworkUserName");
                            if (NetworkUserNameNode != null)
                            {
                                UserSession.RootFolderUserName = NetworkUserNameNode.InnerText;
                            }
                            XmlNode NetworkPasswordNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/NetworkPassword");
                            if (NetworkPasswordNode != null)
                            {
                                UserSession.RootFolderPassword = NetworkPasswordNode.InnerText;
                            }

                            XmlNode DocPathNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/DocPath");
                            if (DocPathNode != null)
                            {
                                UserSession.DocPath = DocPathNode.InnerText;
                            }

                            //XmlNode apiUrlNode = objxmlDoc.SelectSingleNode("//ServerSettings/APIURL");
                            //if (apiUrlNode != null)
                            //{
                            //    UserSession.ApiUrl = apiUrlNode.InnerText;
                            //}
                        }
                        else
                        {
                            bool isUseDriveLabel = false;
                            string DriveLabelName = string.Empty;
                            bool isDriveLoaded = false;
                            XmlNode UseDriveLabelNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/UseDriveLabel");
                            if (UseDriveLabelNode != null)
                            {
                                isUseDriveLabel = Convert.ToBoolean(UseDriveLabelNode.InnerText);
                            }
                            if (isUseDriveLabel)
                            {
                                XmlNode DriveLabelNameNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/DriveLabelName");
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

                                XmlNode folderPathNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/RootFolderPath");
                            if (folderPathNode != null)
                            {
                                string downloadsPath = AppDomain.CurrentDomain.BaseDirectory;
                                string destinationPath = Path.Combine(downloadsPath, "Videos");
                                UserSession.LocalPath = destinationPath;
                                if (isUseDriveLabel && !string.IsNullOrWhiteSpace(DriveLabelName))
                                {
                                    UserSession.RootFolderPath = DriveLabelName +folderPathNode.InnerText;
                                }
                                else {
                                    UserSession.RootFolderPath = folderPathNode.InnerText;
                                }
                                    
                            }
                            XmlNode NetworkUserNameNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/NetworkUserName");
                            if (NetworkUserNameNode != null)
                            {
                                UserSession.RootFolderUserName = NetworkUserNameNode.InnerText;
                            }
                            XmlNode NetworkPasswordNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/NetworkPassword");
                            if (NetworkPasswordNode != null)
                            {
                                UserSession.RootFolderPassword = NetworkPasswordNode.InnerText;
                            }

                            XmlNode DocPathNode = objxmlDoc.SelectSingleNode("//RootFolderSettings/DocPath");
                            if (DocPathNode != null)
                            {
                                if (isUseDriveLabel && !string.IsNullOrWhiteSpace(DriveLabelName))
                                {
                                    UserSession.DocPath = DriveLabelName + DocPathNode.InnerText;
                                }
                                else
                                {
                                    UserSession.DocPath = DocPathNode.InnerText;
                                }

                               
                            }
                            XmlNode faceRedactNode = objxmlDoc.SelectSingleNode("//FileConfigurationSettings/FaceRedact");
                            if (faceRedactNode != null)
                            {
                                //UserSession.FaceRedact = faceRedactNode.InnerText == "true";
                            }
                        }
                    }

                    var deviceLog = new DeviceLog
                    {
                        UserID = UserSession.UserID,
                        LogType = 43, // LogType for "Login"
                        LogDate = DateTime.Now,
                        LogNotes = "Login",
                        LogAction = "Login",
                        FilePath = "",
                        FileID = 0
                    };

                    commonService.InsertDeviceLog(deviceLog);
                    //DataTable dtAccessSettings = new DataTable();
                    //dtAccessSettings = commonService.GetUserSettingsByID(UserSession.CustomerID, UserSession.UserID);
                    //if (dtAccessSettings != null)
                    //{
                    //    if (dtAccessSettings.Rows.Count > 0)
                    //    {
                    //        if (!string.IsNullOrEmpty(Convert.ToString(dtAccessSettings.Rows[0]["Data1"])))
                    //        {
                    bool IsTestMode = Convert.ToBoolean(ConfigurationManager.AppSettings["IsTestMode"]);
                    if (!IsTestMode)
                    {
                        //CopyFilesForServerMode();
                        Thread copyFilesThread = new Thread(new ThreadStart(InitializeTimer));
                        copyFilesThread.IsBackground = true; // Set as background thread
                        copyFilesThread.Start();

                        Thread copyLiveFilesThread = new Thread(new ThreadStart(InitializeLiveVideoTimer));
                        copyLiveFilesThread.IsBackground = true; // Set as background thread
                        copyLiveFilesThread.Start();

                    }

                    // 🟢 Show loader form
                    var loader = new FormLoading();
                    loader.StartPosition = FormStartPosition.CenterScreen;
                    loader.SetMessage("Logging In. Please wait..");
                    loader.Show(this); // "this" = parent form
                    loader.Refresh(); // Force immediate paint
                    InitializeCleanUp();
                    loader.Close(); // Done processing — close loader
                    //File.WriteAllText(filePath, encryptedContent);
                    //this.Hide();
                    HomeForm objhome = new HomeForm(this);
                    objhome.Show();
                }
                else
                {
                    if (UserSession.CustomerID == 0)
                    {
                        AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        _commonService.LogError("Failed Login button click");
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "InvalidCredentials", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        _commonService.LogError("Failed Login button click");
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "InvalidCredentials", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }

                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed Login button click: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "InvalidCredentials", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }


        }
        private void lnkRegister_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                //CustomerRegistration objreg = new CustomerRegistration();
                //objreg.Show();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to open UserCreation form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "UserCreationForm", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void lnkResetPassowrd_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                ForgotPassword userCreationForm = new ForgotPassword();
                userCreationForm.ShowDialog();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to open UserCreation form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "ResetPasswordLink", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        //private async void ExitApplication()
        //{
        //    if (UserSession.IsUploadRunning)
        //    {
        //        MessageBox.Show("Upload is in progress. Waiting for it to complete before exiting.", "Upload in Progress", MessageBoxButtons.OK, MessageBoxIcon.Information);

        //        await Task.Run(() =>
        //        {
        //            while (UserSession.IsUploadRunning)
        //            {
        //                Thread.Sleep(1000); // Check every 1 second
        //            }
        //        });
        //    }

        //    //notifyIcon1.Dispose();
        //    Application.ExitThread();
        //    Process.GetCurrentProcess().Kill();
        //}
        //private string Decrypt(string value)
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
        //        AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return string.Empty;
        //    }
        //}
        //private string Encrypt(string value)
        //{
        //    try
        //    {
        //        var objEncrypt = new TnetEncrypt.ClsEncrypt();
        //        return objEncrypt.Encrypt(value);
        //    }
        //    catch (Exception ex)
        //    {
        //        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        //        commonService.LogError("Failed to encrypt value: " + ex.Message);

        //        string AlertCaption = string.Empty;
        //        string AlertMessage = string.Empty;
        //        AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "EncryptError", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return string.Empty;
        //    }
        //}
        private static void InitializeTimer()
        {
            _timer = new System.Timers.Timer();
            _timer.Interval = 600000; // 5 minutes 300000
            _timer.Elapsed += OnTimedEvent;
            _timer.AutoReset = true;
            _timer.Start();
        }
        private static void InitializeLiveVideoTimer()
        {
            _timer = new System.Timers.Timer();
            _timer.Interval = 600000; // 5 minutes 300000
            _timer.Elapsed += OnLiveCopyTimedEvent;
            _timer.AutoReset = true;
            _timer.Start();
        }
        private static void OnTimedEvent(object sender, ElapsedEventArgs e)
        {
            bool isFileExist = false;
            if (Directory.Exists(UserSession.LocalPath))
            {
                isFileExist = CheckForVideoFiles(UserSession.LocalPath);

                //// Get all subdirectories
                //string[] directories = Directory.GetDirectories(UserSession.LocalPath);
                //foreach (string directory in directories)
                //{
                //    if (Directory.GetFiles(directory).Length > 0)
                //    {
                //        isFileExist = true;
                //    }
                //}
            }

            if (isFileExist)
            {
                if (UserSession.isRemoteServer || UserSession.isHybridServer)
                {
                    if (IsUploadRunning == false)
                    {
                        CopyFilesForServerMode();
                    }
                }
                else if (UserSession.isLocalServer)
                {
                    if (IsUploadRunning == false)
                    {
                        CopyFilesForLocalMode();
                    }

                }
            }

        }



        private static bool CheckForVideoFiles(string directoryPath)
        {
            // Check if the directory exists
            if (!Directory.Exists(directoryPath))
            {
                Console.WriteLine("The specified directory does not exist. Directory :" + directoryPath);
                return false;
            }

            // Define video file extensions
            string[] videoExtensions = { ".mp4", ".avi", ".mov", ".mkv" };

            // Enumerate through all video file extensions
            foreach (var extension in videoExtensions)
            {
                // Use EnumerateFiles to search in all subdirectories
                if (Directory.EnumerateFiles(directoryPath, "*" + extension, SearchOption.AllDirectories).Any())
                {
                    return true; // Found at least one video file
                }
            }

            // No video files found
            return false;
        }
        private static void OnLiveCopyTimedEvent(object sender, ElapsedEventArgs e)
        {
            AegentBusinessAccess objacc = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                if (!IsLiveUploadRunning)
                {
                    bool isFileExist = false;
                    string CopyLiveVideoFilePath = Path.Combine(UserSession.LocalPath, "Live_Recordings");
                    DataTable dtLiveDevices = GetLiveDeviceList(UserSession.CustomerID);
                    if (dtLiveDevices != null)
                    {
                        if (dtLiveDevices.Rows.Count > 0)
                        {
                            foreach (DataRow dr in dtLiveDevices.Rows)
                            {
                                string DeviceFolderPath = Convert.ToString(dr["DeviceName"]);
                                int UserID = Convert.ToInt16(dr["UserID"]);
                                int DeviceTypeID = Convert.ToInt16(dr["DeviceTypeID"]);
                                int DeviceItemID = Convert.ToInt16(dr["DeviceItemID"]);
                                if (Directory.Exists(CopyLiveVideoFilePath))
                                {
                                    isFileExist = FindFolderFiles(CopyLiveVideoFilePath, DeviceFolderPath);
                                }
                                if (isFileExist)
                                {
                                    StartLiveDataImportProcess(CopyLiveVideoFilePath, DeviceFolderPath, UserID, DeviceTypeID, DeviceItemID);
                                }
                            }
                        }
                    }
                    IsLiveUploadRunning = false;
                }
            }
            catch (Exception ex)
            {
                IsLiveUploadRunning = false;
                objacc.LogError("OnLiveCopyTimedEvent: " + ex.Message);
            }

        }
        private static DataTable GetLiveDeviceList(int customerID)
        {
            DataTable dtLiveDevices = new DataTable();
            AegentBusinessAccess objacc = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                dtLiveDevices = objacc.GetLiveDeviceList(customerID);
            }
            catch (Exception ex)
            {
                objacc.LogError("Error disconnecting network drive: " + ex.Message);

            }
            return dtLiveDevices;
        }

        private static bool StartLiveDataImportProcess(string CopyLiveVideoFilePath, string DeviceFolderPath, int UserID, int DeviceTypeID, int DeviceItemID)
        {
            UserSession.IsLiveUploadRunning = true;
            IsLiveUploadRunning = true;
            AegentBusinessAccess objacc = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {

                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                // Specify the base directory where the date-named folder is located
                string baseDirectory = CopyLiveVideoFilePath;

                //string DestinationPath = Convert.ToString(ConfigurationManager.AppSettings["RootFolderPath"]);
                string DestinationPath = UserSession.RootFolderPath;

                // Search for the folder and copy files
                FindAndCopyFiles(baseDirectory, DeviceFolderPath, DestinationPath, UserID, DeviceTypeID, DeviceItemID);

                IsLiveUploadRunning = false;

            }
            catch (Exception ex)
            {
                objacc.LogError("StartLiveDataImportProcess: " + ex.Message);
            }
            return true;
        }

        static bool FindFolderFiles(string sourceDirectory, string folderNameToFind)
        {
            AegentBusinessAccess objacc = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                // Check if the source directory itself matches the folder name
                if (Path.GetFileName(sourceDirectory).Equals(folderNameToFind, StringComparison.OrdinalIgnoreCase))
                {
                    // Define video file extensions
                    string[] videoExtensions = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv" };

                    // Check for video files in this directory (recursively)
                    bool hasVideos = videoExtensions.Any(ext =>
                        Directory.EnumerateFiles(sourceDirectory, $"*{ext}", SearchOption.AllDirectories).Any()
                    );

                    if (hasVideos)
                    {
                        // Optional: Log success
                        // objacc.LogInfo($"Found videos in matching folder: {sourceDirectory}");
                        return true;
                    }
                }

                // If sourceDirectory doesn't exist or has no subdirs, return false early
                if (!Directory.Exists(sourceDirectory))
                {
                    // Optional: Log
                    // objacc.LogWarning($"Source directory does not exist: {sourceDirectory}");
                    return false;
                }

                // Get all subdirectories
                string[] subdirectories = Directory.GetDirectories(sourceDirectory);

                foreach (string subdirectory in subdirectories)
                {
                    // Check if the current subdirectory matches the folder name
                    if (Path.GetFileName(subdirectory).Equals(folderNameToFind, StringComparison.OrdinalIgnoreCase))
                    {
                        // Define video file extensions
                        string[] videoExtensions = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv" };

                        // Check for video files in this matching subdirectory (recursively)
                        //bool hasVideos = videoExtensions.Any(ext =>
                        //    Directory.EnumerateFiles(subdirectory, $"*{ext}", SearchOption.AllDirectories).Any()
                        //);

                        bool hasVideos = videoExtensions.Any(ext =>
                        Directory.EnumerateFiles(subdirectory, "*" + ext, SearchOption.AllDirectories)
                           .Where(file => !Path.GetFileName(file).StartsWith("Temp_", StringComparison.OrdinalIgnoreCase))
                           .Any()
                        );

                        if (hasVideos)
                        {
                            // Optional: Log success
                            // objacc.LogInfo($"Found videos in matching folder: {subdirectory}");
                            return true; // Found matching folder with videos
                        }
                        // If no videos, continue searching deeper (but don't return false yet)
                    }

                    // Always recurse into subdirectories to search deeper levels
                    if (FindFolderFiles(subdirectory, folderNameToFind))
                    {
                        return true; // Deeper search found a match with videos
                    }
                }

                // No matching folder with videos found
                return false;
            }
            catch (Exception ex)
            {
                objacc.LogError("FindFolderFiles: " + ex.Message);
                return false;
            }
        }

        static void FindAndCopyFiles(string sourceDirectory, string folderNameToFind, string destinationDirectory, int UserID, int DeviceTypeID, int DeviceItemID)
        {
            AegentBusinessAccess objacc = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                // Check if source directory exists
                if (!Directory.Exists(sourceDirectory))
                {
                    objacc.LogError($"Source directory does not exist: {sourceDirectory}");
                    return;
                }



                // Check if the source directory itself matches the folder name
                if (Path.GetFileName(sourceDirectory).Equals(folderNameToFind, StringComparison.OrdinalIgnoreCase))
                {
                    // Optional: Log
                    // objacc.LogInfo($"Found matching folder at root: {sourceDirectory}");
                    CopyFilesFromFolder(sourceDirectory, destinationDirectory, folderNameToFind, UserID, DeviceTypeID, DeviceItemID);
                }

                // Get all subdirectories
                string[] subdirectories;
                try
                {
                    subdirectories = Directory.GetDirectories(sourceDirectory);
                }
                catch (UnauthorizedAccessException uae)
                {
                    objacc.LogError($"Access denied to subdirectories in {sourceDirectory}: {uae.Message}");
                    return; // Skip this branch
                }
                if (subdirectories.Length == 0)
                {
                    // Optional: Log for empty dirs
                    // objacc.LogInfo($"No subdirectories in {sourceDirectory}");
                    return;
                }


                // Loop through each subdirectory
                foreach (string subdirectory in subdirectories)
                {
                    try
                    {
                        // Check if the current subdirectory matches the folder name
                        if (Path.GetFileName(subdirectory).Equals(folderNameToFind, StringComparison.OrdinalIgnoreCase))
                        {
                            // Optional: Log
                            // objacc.LogInfo($"Found matching folder: {subdirectory}");
                            // Copy files from this matching folder
                            CopyFilesFromFolder(subdirectory, destinationDirectory, folderNameToFind, UserID, DeviceTypeID, DeviceItemID);
                        }
                        // Always recurse into subdirectories to search deeper (even if matched, to find nested matches)
                        FindAndCopyFiles(subdirectory, folderNameToFind, destinationDirectory, UserID, DeviceTypeID, DeviceItemID);
                    }
                    catch (Exception innerEx)
                    {
                        objacc.LogError($"Error processing subdirectory {subdirectory}: {innerEx.Message}");
                        // Continue to next subdirectory instead of failing the whole method
                    }
                }
            }
            catch (Exception ex)
            {
                objacc.LogError("FindAndCopyFiles: " + ex.Message);
            }

        }
        private static void CopyFilesForServerMode()
        {
            try
            {
                UserSession.IsUploadRunning = true;
                IsUploadRunning = true;
                int userId = UserSession.UserID;
                int customerId = UserSession.CustomerID;
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                IEnumerable<DeviceFiles> deviceFiles = commonService.GetDeviceFiles(userId);
                foreach (var file in deviceFiles)
                {
                    string fullPath = Path.Combine(UserSession.LocalPath, file.FilePath, file.FileName);

                    if (File.Exists(fullPath))
                    {
                        using (var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
                        {
                            if (fileStream != null && fileStream.Length > 0)
                            {
                                string returnedFilePath = UploadDocument(file.FileName, fileStream, userId, customerId);

                                if (!string.IsNullOrEmpty(returnedFilePath))
                                {
                                    //string directoryPath = Path.GetDirectoryName(returnedFilePath);

                                    file.FilePath = returnedFilePath; // directoryPath;
                                    file.RestoreDate = DateTime.Now;
                                    commonService.UpdateDeviceFile(file);
                                    File.Delete(fullPath);
                                }
                            }

                        }
                    }

                }
                IsUploadRunning = false;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred during moving files: " + ex.Message);
                IsUploadRunning = false;
            }
            finally
            {
                IsUploadRunning = false;
                UserSession.IsUploadRunning = false;
            }
        }
        private static string UploadDocument(string fileName, Stream fileStream, int userid, int customerid)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            var apiBaseUrl = UserSession.ApiUrl;
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(apiBaseUrl);
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                client.Timeout = TimeSpan.FromMinutes(60);

                using (var content = new MultipartFormDataContent())
                {
                    var streamContent = new StreamContent(fileStream);
                    streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    streamContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
                    {
                        Name = "file",
                        FileName = fileName,

                    };

                    content.Add(streamContent, "file", fileName);

                    content.Add(new StringContent(fileName), "fileName");
                    content.Add(new StringContent(customerid.ToString()), "customerId");
                    content.Add(new StringContent(userid.ToString()), "userId");

                    var requestUri = apiBaseUrl + "/File/UploadDocument";
                    try
                    {
                        var response = client.PostAsync(requestUri, content).Result;

                        if (response.IsSuccessStatusCode)
                        {
                            var responseBody = response.Content.ReadAsStringAsync().Result;
                            var responseJson = JsonDocument.Parse(responseBody);
                            string returnedFilePath = responseJson.RootElement.GetProperty("filePath").GetString();
                            return returnedFilePath;
                        }
                        else
                        {
                            commonService.LogError($"Failed to upload file {fileName}. Status code: {response.StatusCode}, Reason: {response.ReasonPhrase}");
                            return null;
                        }
                    }
                    catch (Exception ex)
                    {
                        commonService.LogError($"Exception occurred: {ex.Message}");
                        return null;
                    }
                }
            }
        }

        private static void CopyFilesForLocalMode()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            string DestinationPath = string.Empty;
            string RootFolderPath = string.Empty;
            try
            {
                UserSession.IsUploadRunning = true;
                IsUploadRunning = true;
                int userId = UserSession.UserID;
                int customerId = UserSession.CustomerID;
                RootFolderPath = UserSession.RootFolderPath;
                string NetworkUserName = UserSession.RootFolderUserName;
                string NetworkPassword = UserSession.RootFolderPassword;
                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                DestinationPath = Path.Combine(RootFolderPath, currentDate);
                if (userId == 0 || customerId == 0)
                {
                    commonService.LogError($"UserId / CustomerID is 0. Unable to start the upload process.");
                    IsUploadRunning = false;
                }

                // Map the network drive
                MapNetworkDrive(RootFolderPath, NetworkUserName, NetworkPassword);

                // Ensure the network folder exists
                if (!Directory.Exists(DestinationPath))
                {
                    // Optionally create the network folder if it doesn't exist
                    Directory.CreateDirectory(DestinationPath);
                }

                IEnumerable<DeviceFiles> deviceFiles = commonService.GetDeviceFiles(userId);
                foreach (var file in deviceFiles)
                {
                    string sourcefilePath = Path.Combine(file.FilePath, file.FileName);
                    string destinationfilepath = Path.Combine(DestinationPath, file.FileName);


                    if (File.Exists(sourcefilePath))
                    {
                        File.Copy(sourcefilePath, destinationfilepath, true);
                        if (!string.IsNullOrEmpty(destinationfilepath))
                        {
                            //string directoryPath = Path.GetDirectoryName(destinationfilepath);
                            string directoryPath = DestinationPath.Replace(RootFolderPath + "\\", "");

                            file.FilePath = directoryPath;
                            file.RestoreDate = DateTime.Now;
                            commonService.UpdateDeviceFile(file);
                            File.Delete(sourcefilePath);
                        }
                    }
                    else
                    {
                        commonService.LogError($"File {sourcefilePath} does not exist.");
                    }
                }

                // Optionally, disconnect the network drive
                DisconnectNetworkDrive(RootFolderPath);

                IsUploadRunning = false;
            }
            catch (DirectoryNotFoundException dirEx)
            {
                commonService.LogError($"Error: The directory was not found.{dirEx.Message}");
                IsUploadRunning = false;
            }
            catch (FileNotFoundException fileEx)
            {
                commonService.LogError($"Error: The file was not found. {fileEx.Message}");
                IsUploadRunning = false;
            }
            catch (UnauthorizedAccessException authEx)
            {
                commonService.LogError($"Error: Access denied. {authEx.Message}");
                IsUploadRunning = false;
            }
            catch (IOException ioEx)
            {
                commonService.LogError($"Error: An I/O error occurred. {ioEx.Message}");
                IsUploadRunning = false;
            }
            catch (Exception ex)
            {
                commonService.LogError("Error occurred during moving files: " + ex.Message);
                IsUploadRunning = false;
            }
            finally
            {
                IsUploadRunning = false;
                UserSession.IsUploadRunning = false;
            }
        }

        private static void MapNetworkDrive(string networkPath, string username, string password)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "net",
                Arguments = $"use \"{networkPath}\" /user:{username} \"{password}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(psi))
            {
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string error = process.StandardError.ReadToEnd();
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError("Error mapping network drive: " + error);
                    throw new Exception($"Error mapping network drive: {error}");
                }
            }
        }

        private static void DisconnectNetworkDrive(string networkPath)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "net",
                Arguments = $"use \"{networkPath}\" /delete",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(psi))
            {
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string error = process.StandardError.ReadToEnd();
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError("Error disconnecting network drive: " + error);
                }
            }
        }

        private void lnkRenew_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            RenewCustomerKey RenewCustomerKeyForm = new RenewCustomerKey();
            RenewCustomerKeyForm.ShowDialog();
        }

        private static void CopyLiveFilesForServerMode()
        {
            try
            {
                UserSession.IsLiveUploadRunning = true;
                IsLiveUploadRunning = true;
                int userId = UserSession.UserID;
                int customerId = UserSession.CustomerID;
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                IEnumerable<DeviceFiles> deviceFiles = commonService.GetDeviceFiles(userId);
                foreach (var file in deviceFiles)
                {
                    string fullPath = Path.Combine(UserSession.LocalPath, file.FilePath, file.FileName);

                    if (File.Exists(fullPath))
                    {
                        using (var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
                        {
                            if (fileStream != null && fileStream.Length > 0)
                            {
                                string returnedFilePath = UploadDocument(file.FileName, fileStream, userId, customerId);

                                if (!string.IsNullOrEmpty(returnedFilePath))
                                {
                                    //string directoryPath = Path.GetDirectoryName(returnedFilePath);

                                    file.FilePath = returnedFilePath; // directoryPath;
                                    file.RestoreDate = DateTime.Now;
                                    commonService.UpdateDeviceFile(file);
                                    File.Delete(fullPath);
                                }
                            }

                        }
                    }

                }
                IsLiveUploadRunning = false;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred during moving files: " + ex.Message);
                IsLiveUploadRunning = false;
            }
            finally
            {
                IsLiveUploadRunning = false;
                UserSession.IsLiveUploadRunning = false;
            }
        }

        private static void CopyLiveFilesForLocalMode()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            string DestinationPath = string.Empty;
            string RootFolderPath = string.Empty;
            try
            {
                UserSession.IsLiveUploadRunning = true;
                IsLiveUploadRunning = true;
                int userId = UserSession.UserID;
                int customerId = UserSession.CustomerID;
                RootFolderPath = UserSession.RootFolderPath;
                string NetworkUserName = UserSession.RootFolderUserName;
                string NetworkPassword = UserSession.RootFolderPassword;
                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                DestinationPath = Path.Combine(RootFolderPath, currentDate);
                if (userId == 0 || customerId == 0)
                {
                    commonService.LogError($"UserId / CustomerID is 0. Unable to start the upload process.");
                    IsLiveUploadRunning = false;
                }

                // Map the network drive
                MapNetworkDrive(RootFolderPath, NetworkUserName, NetworkPassword);

                // Ensure the network folder exists
                if (!Directory.Exists(DestinationPath))
                {
                    // Optionally create the network folder if it doesn't exist
                    Directory.CreateDirectory(DestinationPath);
                }

                IEnumerable<DeviceFiles> deviceFiles = commonService.GetDeviceFiles(userId);
                foreach (var file in deviceFiles)
                {
                    string sourcefilePath = Path.Combine(file.FilePath, file.FileName);
                    string destinationfilepath = Path.Combine(DestinationPath, file.FileName);


                    if (File.Exists(sourcefilePath))
                    {
                        File.Copy(sourcefilePath, destinationfilepath, true);
                        if (!string.IsNullOrEmpty(destinationfilepath))
                        {
                            //string directoryPath = Path.GetDirectoryName(destinationfilepath);
                            string directoryPath = DestinationPath.Replace(RootFolderPath + "\\", "");

                            file.FilePath = directoryPath;
                            file.RestoreDate = DateTime.Now;
                            commonService.UpdateDeviceFile(file);
                            File.Delete(sourcefilePath);
                        }
                    }
                    else
                    {
                        commonService.LogError($"File {sourcefilePath} does not exist.");
                    }
                }

                // Optionally, disconnect the network drive
                DisconnectNetworkDrive(RootFolderPath);

                IsLiveUploadRunning = false;
            }
            catch (DirectoryNotFoundException dirEx)
            {
                commonService.LogError($"Error: The directory was not found.{dirEx.Message}");
                IsLiveUploadRunning = false;
            }
            catch (FileNotFoundException fileEx)
            {
                commonService.LogError($"Error: The file was not found. {fileEx.Message}");
                IsLiveUploadRunning = false;
            }
            catch (UnauthorizedAccessException authEx)
            {
                commonService.LogError($"Error: Access denied. {authEx.Message}");
                IsLiveUploadRunning = false;
            }
            catch (IOException ioEx)
            {
                commonService.LogError($"Error: An I/O error occurred. {ioEx.Message}");
                IsLiveUploadRunning = false;
            }
            catch (Exception ex)
            {
                commonService.LogError("Error occurred during moving files: " + ex.Message);
                IsLiveUploadRunning = false;
            }
            finally
            {
                IsLiveUploadRunning = false;
                UserSession.IsLiveUploadRunning = false;
            }
        }

        static void CopyFilesFromFolder(string sourceFolder, string destinationDirectory, string foldername, int UserID, int DeviceTypeID, int DeviceItemID)
        {
            AegentBusinessAccess objacc = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                string destinationPath = UserSession.RootFolderPath;
                string networkUserName = UserSession.RootFolderUserName;
                string networkPassword = UserSession.RootFolderPassword;

                bool isMappedDrive = false;
                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                string dateWiseFolderPath = Path.Combine(destinationPath, currentDate);

                if (!UserSession.isLocalServer)
                {
                    // Start copying files from the source folder and its subfolders
                    CopyFilesRecursively(sourceFolder, dateWiseFolderPath, foldername, UserID, DeviceTypeID, DeviceItemID);
                }
                else
                {
                    // Check if the destination directory exists
                    if (!Directory.Exists(destinationDirectory))
                    {
                        try
                        {
                            MapNetworkDrive(destinationPath, networkUserName, networkPassword);
                            isMappedDrive = true;
                        }
                        catch (Exception ex)
                        {
                            objacc.LogError("Error mapping network drive: " + ex.Message);
                            return; // Exit if mapping fails
                        }
                    }

                    // Start copying files from the source folder and its subfolders
                    CopyFilesRecursively(sourceFolder, dateWiseFolderPath, foldername, UserID, DeviceTypeID, DeviceItemID);

                    if (isMappedDrive)
                    {
                        // Optionally, disconnect the network drive
                        DisconnectNetworkDrive(destinationPath);
                    }
                }


            }
            catch (Exception ex)
            {
                objacc.LogError("CopyFilesFromFolder Exception: " + ex.Message);
            }
        }

        static void CopyFilesRecursively(string sourceFolder, string destinationFolder, string foldername, int UserID, int DeviceTypeID, int DeviceItemID)
        {
            // Get all files in the current folder
            string[] sourceFiles = Directory.GetFiles(sourceFolder);
            string[] videoExtensions = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv", ".webm" };

            //string[] videoFiles = sourceFiles
            //    .Where(file => videoExtensions.Contains(Path.GetExtension(file).ToLower()))
            //    .ToArray();

            //string[] videoFiles = sourceFiles
            //    .Where(file =>
            //        videoExtensions.Contains(Path.GetExtension(file).ToLower()) &&
            //        new FileInfo(file).Length > 0  // Filter out empty files
            //    )
            //    .ToArray();

            string[] videoFiles = sourceFiles
               .Where(file =>
                   videoExtensions.Contains(Path.GetExtension(file).ToLower()) &&  // Check for video extension
                   new FileInfo(file).Length > 0 &&  // Filter out empty files
                   !Path.GetFileName(file).StartsWith("Temp_", StringComparison.OrdinalIgnoreCase)  // Exclude files starting with "temp_"
               )
               .ToArray();

            foreach (string file in videoFiles)
            {
                string fileName = Path.GetFileName(file);
                var fileData = new FileInfo(file);
                string fileType = Path.GetExtension(fileName);
                string fullPath = fileData.FullName;

                //string destinationPath = ConfigurationManager.AppSettings["RootFolderPath"];

                string destinationPath = UserSession.RootFolderPath;

                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                string dateWiseFolderPath = Path.Combine(destinationPath, currentDate);


                if (!UserSession.isLocalServer)
                {
                    HandleFileMetadata(fullPath, foldername, fileData, dateWiseFolderPath, fileType, UserID, DeviceTypeID, DeviceItemID);
                }
                else
                {
                    // Create the destination path for the file
                    string destinationFilePath = Path.Combine(dateWiseFolderPath, fileName);

                    // Create the date-wise folder if it doesn't exist
                    if (!Directory.Exists(dateWiseFolderPath))
                    {
                        Directory.CreateDirectory(dateWiseFolderPath);
                    }

                    // Copy the file to the destination folder
                    File.Copy(fullPath, destinationFilePath, true);

                    string strFilePath = dateWiseFolderPath.Replace(destinationPath + "\\", "");

                    // Handle file metadata and database insertion as needed
                    HandleFileMetadata(fullPath, foldername, fileData, strFilePath, fileType, UserID, DeviceTypeID, DeviceItemID);
                }

            }

            // Recursively copy files from subdirectories
            string[] subdirectories = Directory.GetDirectories(sourceFolder);
            foreach (string subdirectory in subdirectories)
            {
                // Get the name of the subdirectory to create a corresponding folder in the destination
                string subdirectoryName = Path.GetFileName(subdirectory);
                string newDestinationFolder = Path.Combine(destinationFolder, subdirectoryName);

                // Recursively copy files from the subdirectory
                CopyFilesRecursively(subdirectory, newDestinationFolder, foldername, UserID, DeviceTypeID, DeviceItemID);
            }
        }


        public static DateTime GetFileCreationTime(string sourceFile, int deviceTypeID, ref bool IsError)
        {
            // Default to current time if file creation time cannot be determined
            DateTime fileCreationDate = DateTime.Now;

            // Get the filename from the source path
            string filename = Path.GetFileName(sourceFile);
            var fileInfo = new FileInfo(sourceFile);

            // Handle different device types
            switch (deviceTypeID)
            {
                case 14:
                    // Get CreationTime and LastWriteTime
                    DateTime creationTime = fileInfo.CreationTime;
                    DateTime lastWriteTime = fileInfo.LastWriteTime;

                    // Take the earlier of the two times
                    fileCreationDate = (creationTime < lastWriteTime) ? creationTime : lastWriteTime;
                    break;
                case 11:
                case 12:
                case 13:
                    try
                    {
                        // Split the filename by underscores
                        string[] parts = filename.Split('_');

                        // Check if the parts array has enough elements
                        if (parts.Length >= 3)
                        {
                            // Extract the date and time parts
                            string datePart = parts[1]; // "20250401"
                            string timePart = string.Empty;
                            string mstimePart = "001";
                            // Combine date and time into a single string
                            string dateTimeString = string.Empty;

                            if (parts[2].Length == 6)
                            {
                                timePart = parts[2].Trim().Substring(0, 6);
                                dateTimeString = $"{datePart} {timePart}{mstimePart}";
                            }
                            else if (parts[2].Length == 9)
                            {
                                timePart = parts[2].Trim().Substring(0, 9);
                                dateTimeString = $"{datePart} {timePart}";
                            }


                            // Try to parse the date and time
                            if (DateTime.TryParseExact(dateTimeString, "yyyyMMdd HHmmssfff", null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                            {
                                fileCreationDate = parsedDate;
                            }
                            else
                            {
                                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                                commonService.LogError("Unable to get the file creation date from the file name for the file :" + filename);
                                IsError = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.LogError($"{ex.Message}");
                        IsError = true;
                    }

                    break;

                default:
                    // Unsupported device type, return current time
                    DateTime defcreationTime = fileInfo.CreationTime;
                    DateTime deflastWriteTime = fileInfo.LastWriteTime;

                    // Take the earlier of the two times
                    fileCreationDate = (defcreationTime < deflastWriteTime) ? defcreationTime : deflastWriteTime;
                    break;
            }

            return fileCreationDate;
        }

        static void HandleFileMetadata(string fullPath, string foldername, FileInfo fileData, string destinationFolder, string fileType, int UserID, int DeviceTypeID, int DeviceItemID)
        {
            AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            // Get CreationTime and LastWriteTime
            DateTime creationTime = fileData.CreationTime;
            DateTime lastWriteTime = fileData.LastWriteTime;

            if (!UserSession.isLocalServer)
            {
                if (File.Exists(fullPath))
                {
                    using (var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
                    {
                        if (fileStream != null && fileStream.Length > 0)
                        {
                            string returnedFilePath = UploadDocument(fileData.Name, fileStream, UserID, UserSession.CustomerID);

                            if (!string.IsNullOrEmpty(returnedFilePath))
                            {
                                destinationFolder = returnedFilePath;
                            }
                        }

                    }
                }
                //    }
                //}
            }
            // Compare the two times and take the least
            DateTime leastTime = (creationTime < lastWriteTime) ? creationTime : lastWriteTime;
            bool isDateTimeError = false;
            DateTime FileCreationDate = GetFileCreationTime(fullPath, DeviceTypeID, ref isDateTimeError);
            if (!isDateTimeError)
            {
                var fileDetails = new DeviceFiles
                {
                    FileName = fileData.Name,
                    FilePath = destinationFolder,
                    FileDate = FileCreationDate, //leastTime,
                    FileType = fileType.TrimStart('.'),
                    FileLength = fileData.Length,
                    CustomerID = UserSession.CustomerID,
                    UserID = UserID,
                    DeviceItemID = DeviceItemID,
                    RestoreDate = DateTime.Now,
                    IsReserve = false,
                    ReserveDate = null,
                    IsActive = true,
                    IsLiveRecord = true
                };

                bool IsSuccess = common.InsertDeviceFile(fileDetails);
                if (IsSuccess)
                {
                    File.Delete(fullPath);
                }
            }
            else
            {
                common.LogError("HandleFileMetadata :" + "Error in reading the file creation date for the file:" + fileData.Name);
            }

        }

    }
}
