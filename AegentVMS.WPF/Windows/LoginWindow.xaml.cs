using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using WinForms = System.Windows.Forms;
using System.Xml;
using BackgroundServices = AegentVMS.WPF.Common.BackgroundServices;

namespace AegentVMS.WPF.Windows
{
    public partial class LoginWindow : Window, INotifyPropertyChanged
    {
        // ── INotifyPropertyChanged ────────────────────────────────────────────
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(name);
            return true;
        }

        // ── Bindable properties ───────────────────────────────────────────────
        private string _username = string.Empty;
        public string Username { get => _username; set => Set(ref _username, value); }

        private string _password = string.Empty;
        public string Password { get => _password; set => Set(ref _password, value); }

        private bool _isLoading;
        public bool IsLoading { get => _isLoading; set => Set(ref _isLoading, value); }

        private string _errorMessage = string.Empty;
        public string ErrorMessage
        {
            get => _errorMessage;
            set { Set(ref _errorMessage, value); OnPropertyChanged(nameof(HasError)); }
        }
        public bool HasError => !string.IsNullOrEmpty(_errorMessage);

        // ── Commands ──────────────────────────────────────────────────────────
        public RelayCommand LoginCommand         { get; }
        public RelayCommand ForgotPasswordCommand { get; }

        // keyCustomerID loaded from Get_SettingsByCustomerKey (before user logs in)
        private int _keyCustomerID;

        // ── Constructor ───────────────────────────────────────────────────────
        public LoginWindow()
        {
            InitializeComponent();
            DataContext = this;

            LoginCommand          = new RelayCommand(async _ => await LoginAsync(), _ => !IsLoading);
            ForgotPasswordCommand = new RelayCommand(_ => OpenForgotPassword());

            // Load customer settings on startup (mirrors WinForms Login constructor)
            LoadCustomerSettings();
        }

        // ── Window chrome handlers ────────────────────────────────────────────
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                if (e.ClickCount == 2)
                    ToggleMaximize();
                else
                    DragMove();
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState.Minimized;

        private void Maximize_Click(object sender, RoutedEventArgs e)
            => ToggleMaximize();

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            btnMaximize.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
            => Application.Current.Shutdown();

        private void txtPassword_PasswordChanged(object sender, RoutedEventArgs e)
            => Password = txtPassword.Password;

        // ── Load customer settings on startup ─────────────────────────────────
        // Mirrors WinForms Login() constructor: Get_SettingsByCustomerKey → UserSession
        private void LoadCustomerSettings()
        {
            try
            {
                UpdateUserSession(); // set server type first

                string customerKey = ConfigurationManager.AppSettings["CustomerKey"] ?? "";
                var biz = new AegentBusinessAccess(
                    UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                Int16 captionLang = 35;
                var dtSettings = biz.Get_SettingsByCustomerKey(customerKey);
                if (dtSettings != null && dtSettings.Rows.Count > 0)
                {
                    var row = dtSettings.Rows[0];
                    UserSession.CustomerKeyData = Convert.ToString(row["keydata"])   ?? "";
                    UserSession.Data1           = Convert.ToString(row["Data1"])     ?? "";
                    UserSession.Data2           = Convert.ToString(row["Data2"])     ?? "";
                    UserSession.Data3           = Convert.ToString(row["Data3"])     ?? "";
                    UserSession.Data4           = Convert.ToString(row["Data4"])     ?? "";
                    UserSession.Data5           = Convert.ToString(row["Data5"])     ?? "";
                    _keyCustomerID              = Convert.ToInt32(row["CustomerID"]);
                    captionLang                 = Convert.ToInt16(row["CaptionLanguage"]);
                    UserSession.Language        = captionLang;

                    // Load captions
                    var dtCap = biz.Get_CaptionsByCustomerID(_keyCustomerID, captionLang);
                    if (dtCap != null && dtCap.Rows.Count > 0)
                    {
                        UserSession.UserCaptions = dtCap;
                        ClsCommon.LoadCaptionWPF(this, dtCap, "Login");
                    }

                    // Apply culture
                    System.Globalization.CultureInfo culture = captionLang switch
                    {
                        36 => new System.Globalization.CultureInfo("ko-KR"), // Korean
                        37 => new System.Globalization.CultureInfo("ja-JP"), // Japanese
                        _  => new System.Globalization.CultureInfo("en-US")  // English
                    };
                    System.Threading.Thread.CurrentThread.CurrentCulture   = culture;
                    System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
                }
              
            }
            catch (Exception ex)
            {
                var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                biz.LogError("Failed to load LoginForm: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "LoginLoad", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── UpdateUserSession — mirrors WinForms Login.UpdateUserSession() ─────
        private static void UpdateUserSession()
        {
            try
            {
                int serverType = Convert.ToInt16(ConfigurationManager.AppSettings["ServerType"] ?? "0");

                UserSession.isLocalServer  = false;
                UserSession.isRemoteServer = false;
                UserSession.isHybridServer = false;

                switch (serverType)
                {
                    case 21:
                        UserSession.isLocalServer  = true;
                        break;
                    case 22:
                        UserSession.isRemoteServer = true;
                        UserSession.ApiUrl = ConfigurationManager.AppSettings["APIURL"] ?? "";
                        break;
                    case 23:
                        UserSession.isHybridServer = true;
                        UserSession.ApiUrl = ConfigurationManager.AppSettings["APIURL"] ?? "";
                        break;
                    default:
                        // Fallback: read individual booleans for backward compatibility
                        UserSession.isLocalServer = true;
                        break;
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to Update User Session: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "UserSessionUpdate", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Login logic ───────────────────────────────────────────────────────
        private async Task LoginAsync()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
              
                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "BlankAlert", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsLoading    = true;
                ErrorMessage = string.Empty;

                // ── Step 0: Set server type from config (21=Local, 22=Remote, 23=Hybrid) ──
                UpdateUserSession();

                bool localServer  = UserSession.isLocalServer;
                bool remoteServer = UserSession.isRemoteServer;
                bool hybridServer = UserSession.isHybridServer;

                // ── Step 1: Validate credentials ──────────────────────────────
                var result = await Task.Run(() =>
                {
                    var biz     = new AegentBusinessAccess(localServer, remoteServer, hybridServer);
                    var request = new LoginRequest { Username = Username.Trim(), Password = Password };
                    return biz.ValidateUser(request);
                });

                if (result == null || result.CustomerID == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "InvalidCredentials", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // ── Step 2: Set core session ──────────────────────────────────
                UserSession.UserID     = result.UserID;
                UserSession.CustomerID = result.CustomerID;
                UserSession.UserType   = result.UserType;

                // Load this user's Role Type + module permissions once for the session.
                // Every screen's show/hide decisions read from this cache from here on.
                ClsRoleAccessControl.Refresh();

                var biz2 = new AegentBusinessAccess(localServer, remoteServer, hybridServer);

                string settingsFileData   = UserSession.CustomerKeyData;
                string serverSettingsData = UserSession.Data1;

                // ── Step 3: Validate CustomerKeyData exists ───────────────────
                if (string.IsNullOrWhiteSpace(settingsFileData))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "Configurationfile", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // ── Step 4: Process Data1 (server/key settings) ───────────────
                if (!string.IsNullOrWhiteSpace(serverSettingsData))
                {
                    string decrypted = ClsCommon.GenerateContent(serverSettingsData);
                    var xmlDoc = new XmlDocument();
                    xmlDoc.LoadXml(decrypted);

                    var serverNode = xmlDoc.SelectSingleNode("/AegentVMS/ServerDetails");
                    if (serverNode != null)
                    {
                        string keyExpiryDate = serverNode.SelectSingleNode("KeyExpiryDate")?.InnerText?.Trim()    ?? "";
                        string appCustomerKey = serverNode.SelectSingleNode("CustomerKey")?.InnerText?.Trim()      ?? "";
                        string noofDevicesStr = serverNode.SelectSingleNode("NoofDevices")?.InnerText?.Trim()      ?? "0";
                        string noofUsersStr   = serverNode.SelectSingleNode("NoofUsers")?.InnerText?.Trim()        ?? "0";
                        string p3000Token     = serverNode.SelectSingleNode("P3000AccessToken")?.InnerText?.Trim() ?? "";

                        UserSession.CustomerKey      = appCustomerKey;
                        UserSession.NoofDevices      = Convert.ToInt16(noofDevicesStr);
                        UserSession.NoofUsers        = Convert.ToInt16(noofUsersStr);
                        UserSession.P3000AccessToken = p3000Token;

                        // Validate CustomerKey — mirror WinForms: keyCustomerID check + key match
                        string configCustomerKey = ConfigurationManager.AppSettings["CustomerKey"] ?? "";
                        if (!string.IsNullOrEmpty(appCustomerKey) && !string.IsNullOrWhiteSpace(configCustomerKey))
                        {
                            if (_keyCustomerID != 0 && _keyCustomerID != UserSession.CustomerID)
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "ValidCustomerKey", UserSession.UserCaptions, ref AlertCaption);
                                ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                                return;
                               
                            }
                            if (appCustomerKey != configCustomerKey)
                            {
                                AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "ValidCustomerKey", UserSession.UserCaptions, ref AlertCaption);
                                ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                                return;
                            }
                        }
                        else if (string.IsNullOrEmpty(appCustomerKey))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("Login", 28, "CustomerKeyNotFound", UserSession.UserCaptions, ref AlertCaption);
                            ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        // Validate key expiry
                        if (!string.IsNullOrWhiteSpace(keyExpiryDate))
                        {
                            if (!DateTime.TryParse(keyExpiryDate, out DateTime expiryDate))
                            {
                                ErrorMessage = "Invalid expiry date in configuration. Please contact your administrator.";
                                return;
                            }
                            if (DateTime.Today > expiryDate.Date)
                            {
                                ErrorMessage = "Your product key has expired. Please renew your licence.";
                                return;
                            }
                        }
                    }
                }

                // ── Step 5: Process CustomerKeyData (settings file) ───────────
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                {
                    string decrypted = ClsCommon.GenerateContent(settingsFileData);
                    var xmlDoc = new XmlDocument();
                    xmlDoc.LoadXml(decrypted);

                    // Grid page sizes
                    var serverDetailsNode = xmlDoc.SelectSingleNode("/AegentCamSettings/ServerDetails");
                    if (serverDetailsNode != null)
                    {
                        string gridPageSize    = serverDetailsNode.SelectSingleNode("GridPageSize")?.InnerText?.Trim()    ?? "20";
                        string subGridPageSize = serverDetailsNode.SelectSingleNode("SubGridPageSize")?.InnerText?.Trim() ?? "20";
                        UserSession.GridPageSize    = Convert.ToInt16(gridPageSize);
                        UserSession.SubGridPageSize = Convert.ToInt16(subGridPageSize);
                    }

                    if (remoteServer || hybridServer)
                    {
                        // Remote / Hybrid — read network paths
                        var folderPathNode = xmlDoc.SelectSingleNode("//RootFolderSettings/RootFolderPath");
                        if (folderPathNode != null)
                        {
                            string localVideos = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Videos");
                            UserSession.LocalPath      = localVideos;
                            UserSession.RootFolderPath = folderPathNode.InnerText;
                        }
                        UserSession.RootFolderUserName = xmlDoc.SelectSingleNode("//RootFolderSettings/NetworkUserName")?.InnerText ?? "";
                        UserSession.RootFolderPassword = xmlDoc.SelectSingleNode("//RootFolderSettings/NetworkPassword")?.InnerText ?? "";
                        UserSession.DocPath            = xmlDoc.SelectSingleNode("//RootFolderSettings/DocPath")?.InnerText          ?? "";
                        UserSession.ApiUrl             = xmlDoc.SelectSingleNode("//ServerSettings/APIURL")?.InnerText               ?? "";
                    }
                    else
                    {
                        // Local server — drive label support
                        bool useDriveLabel = false;
                        string driveName   = string.Empty;

                        var useDriveLabelNode = xmlDoc.SelectSingleNode("//RootFolderSettings/UseDriveLabel");
                        if (useDriveLabelNode != null)
                            useDriveLabel = Convert.ToBoolean(useDriveLabelNode.InnerText);

                        if (useDriveLabel)
                        {
                            string targetLabel = xmlDoc.SelectSingleNode("//RootFolderSettings/DriveLabelName")?.InnerText ?? "";
                            bool found = false;
                            foreach (var drive in DriveInfo.GetDrives())
                            {
                                try
                                {
                                    if (drive.IsReady &&
                                        drive.VolumeLabel.Trim().Equals(targetLabel.Trim(), StringComparison.OrdinalIgnoreCase))
                                    {
                                        driveName = drive.Name;
                                        found     = true;
                                        break;
                                    }
                                }
                                catch { /* drive not ready */ }
                            }
                            if (!found)
                            {
                                ErrorMessage = "Storage drive is missing. Please connect the drive and try again.";
                                return;
                            }
                        }

                        var folderPathNode = xmlDoc.SelectSingleNode("//RootFolderSettings/RootFolderPath");
                        if (folderPathNode != null)
                        {
                            string localVideos = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Videos");
                            UserSession.LocalPath      = localVideos;
                            UserSession.RootFolderPath = useDriveLabel && !string.IsNullOrWhiteSpace(driveName)
                                                          ? driveName + folderPathNode.InnerText
                                                          : folderPathNode.InnerText;
                        }

                        UserSession.RootFolderUserName = xmlDoc.SelectSingleNode("//RootFolderSettings/NetworkUserName")?.InnerText ?? "";
                        UserSession.RootFolderPassword = xmlDoc.SelectSingleNode("//RootFolderSettings/NetworkPassword")?.InnerText ?? "";

                        var docPathNode = xmlDoc.SelectSingleNode("//RootFolderSettings/DocPath");
                        if (docPathNode != null)
                        {
                            UserSession.DocPath = useDriveLabel && !string.IsNullOrWhiteSpace(driveName)
                                                   ? driveName + docPathNode.InnerText
                                                   : docPathNode.InnerText;
                        }
                        XmlNode faceRedactNode = xmlDoc.SelectSingleNode("//FileConfigurationSettings/FaceRedact");
                        if (faceRedactNode != null)
                        {
                            UserSession.FaceRedact = faceRedactNode.InnerText == "true";
                        }
                    }
                }

                // ── Step 6: Log the login ─────────────────────────────────────
                try
                {
                    await Task.Run(() => biz2.InsertDeviceLog(new DeviceLog
                    {
                        UserID    = UserSession.UserID,
                        LogType   = 43,
                        LogDate   = DateTime.Now,
                        LogNotes  = "Login",
                        LogAction = "Login",
                        FilePath  = "",
                        FileID    = 0
                    }));
                }
                catch { /* non-fatal */ }

                // ── Step 7: Cleanup temp videos (mirrors WinForms InitializeCleanUp) ──
                await Task.Run(() => BackgroundServices.CleanUpDownloadVideos());

                // ── Step 8: Start background timers (mirrors WinForms thread start) ──
                bool isTestMode = Convert.ToBoolean(ConfigurationManager.AppSettings["IsTestMode"] ?? "false");
                if (!isTestMode)
                    BackgroundServices.StartAll();

                // ── Step 9: Open MainWindow ───────────────────────────────────
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    var main = new MainWindow();
                    main.Show();
                    this.Close();
                });
            }
            catch (Exception ex)
            {
                var biz = new AegentBusinessAccess(
                    UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                biz.LogError("Login error: " + ex.Message);
                ErrorMessage = "Login failed: " + ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void OpenForgotPassword()
        {
            ModernAlert.Show("Please contact your administrator to reset your password.",
                "Forgot Password", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
