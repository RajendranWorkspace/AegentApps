using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Views;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;
using Window = System.Windows.Window;
using WinForms = System.Windows.Forms;

namespace AegentVMS.WPF.Windows
{
    public partial class MainWindow : Window
    {
        private readonly NavigationService _nav = new NavigationService();
        private bool _sidebarVisible = true;
        private bool _isDarkTheme = true;
        private bool _navigating = false;
        private readonly AegentBusinessAccess _biz;

        /// <summary>Module key of the page currently hosted in MainContent (null on Home).</summary>
        private string? _currentModuleKey;

        public MainWindow()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            _nav.Initialize(MainContent);
            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;

            // Manage Roles saves call Refresh(), which raises this — keep the sidebar in step.
            ClsRoleAccessControl.PermissionsChanged += OnPermissionsChanged;
            Closed += (s, e) => ClsRoleAccessControl.PermissionsChanged -= OnPermissionsChanged;
        }

        // ── System tray (minimize-to-tray when closed without logging out) ──────

        private WinForms.NotifyIcon? _trayIcon;
        private bool _isExiting = false;
        private WindowState _restoreWindowState = WindowState.Maximized;

        /// <summary>
        /// Fired when the user clicks the title-bar [X] (or Alt+F4). Unless an explicit
        /// exit was requested (Logout or "Exit" from the tray menu), the close is cancelled
        /// and the window is minimized to the system tray instead.
        /// </summary>
        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            if (_isExiting)
            {
                DisposeTrayIcon();
                return;
            }

            e.Cancel = true;
            MinimizeToTray();
        }

        private void MinimizeToTray()
        {
            _restoreWindowState = WindowState == WindowState.Minimized ? WindowState.Normal : WindowState;
            Hide();

            if (_trayIcon == null)
            {
                _trayIcon = new WinForms.NotifyIcon
                {
                    Icon    = LoadAppIcon(),
                    Visible = true,
                    Text    = "AegentVMS"
                };
                _trayIcon.DoubleClick += (s, e) => RestoreFromTray();

                var menu = new WinForms.ContextMenuStrip();
                menu.Items.Add("Open", null, (s, e) => RestoreFromTray());
                menu.Items.Add(new WinForms.ToolStripSeparator());
                menu.Items.Add("Exit", null, (s, e) => ExitApplication());
                _trayIcon.ContextMenuStrip = menu;
            }
            else
            {
                _trayIcon.Visible = true;
            }

            try
            {
                _trayIcon.ShowBalloonTip(2000, "AegentVMS",
                    "AegentVMS is still running in the background.", WinForms.ToolTipIcon.Info);
            }
            catch { /* balloon tips are best-effort */ }
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = _restoreWindowState;
            Activate();
            DisposeTrayIcon();
        }

        /// <summary>Real, full application exit — triggered only from the tray menu.</summary>
        private void ExitApplication()
        {
            _isExiting = true;
            DisposeTrayIcon();
            Application.Current.Shutdown();
        }

        private void DisposeTrayIcon()
        {
            if (_trayIcon == null) return;
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }

        private static System.Drawing.Icon LoadAppIcon()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                return System.Drawing.Icon.ExtractAssociatedIcon(exePath) ?? System.Drawing.SystemIcons.Application;
            }
            catch
            {
                return System.Drawing.SystemIcons.Application;
            }
        }

        // ── Startup ───────────────────────────────────────────────────────────

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            string CompanyName =  "";
            string UserName =  "";
          
            try
            {
                var biz = new AegentBusinessAccess(
                    UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                var req = new AegentDataLibrary.DataModels.LoginUserDetails
                {
                    CustomerID = UserSession.CustomerID,
                    UserID     = UserSession.UserID,
                };

                var customers = await biz.GetLoginUserDetails(req);
                var first     = System.Linq.Enumerable.FirstOrDefault(customers);

                if (first != null)
                {
                    CompanyName = first.CompanyName ?? "";
                    UserName = first.CustomerName ?? "";
                }
            }
            catch { /* non-fatal */ }

            UpdateUserInfo(CompanyName, UserName);
            ApplyRoleVisibility();
            RestoreSavedTheme();
            ShowHome();
            LoadCaptions();
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "Home");
                string header = ClsCommon.LoadFormHeaderValue("Home", 39, "FormHome", UserSession.UserCaptions);
                this.Title = header;

                string MenuChangePassword = ClsCommon.LoadDropDownDefaultValue("Home", 38, "MenuChangePassword", UserSession.UserCaptions);
                string MenuLogout = ClsCommon.LoadDropDownDefaultValue("Home", 38, "MenuLogout", UserSession.UserCaptions);
                //btnChangePassword.Content = MenuChangePassword;
                //btnLogout.Content = MenuLogout;
                btnChangePassword.Content = "🔑  " + MenuChangePassword;
                btnLogout.Content = "🚪  " + MenuLogout;
            }
            catch (Exception ex)
            {
                _biz.LogError("ImportVideosView LoadCaptions: " + ex.Message);
            }
        }
        private void UpdateUserInfo(string CompanyName,string UserName)
        {
            string company = CompanyName;
            string user    = UserName;

            lblUserInfo.Text    = !string.IsNullOrEmpty(user)    ? user    : "AegentVMS";
            lblUserInitial.Text = !string.IsNullOrEmpty(user)    ? user[0].ToString().ToUpper() : "U";
            lblCompanyName.Text= !string.IsNullOrEmpty(CompanyName) ? CompanyName : "Aegent Enterprise";
            // lblCompanyName removed — logo image is now used in sidebar instead of text

            bool isAdmin = UserSession.UserType == 3 || UserSession.UserType == 4;
            //lblRoleName.Text = isAdmin ? "Administrator" : "User";
        }

        // ── Role visibility ───────────────────────────────────────────────────
        // Mirrors WinForms LoadMenuList:
        //   UserType 3/4 (admin) + server → full access
        //   UserType 5 (user)    + server → device media only (no reg/search/access/settings)
        //   No server            (any)    → device media only, no server-dependent items

        // All show/hide logic now lives in ClsRoleAccessControl (Common/ClsRoleAccessControl.cs) —
        // this method just applies it to the sidebar's nav panels and section headers.
        private void ApplyRoleVisibility()
        {
            // Orders (module Sort Order) and shows/hides every nav item from the
            // signed-in user's role permissions.
            ClsRoleAccessControl.ApplyNavigationVisibility(deviceSubMenu, accessSubMenu, settingsSubMenu);

            // A group whose child modules are all hidden is hidden as well.
            SyncNavGroup(DeviceTab,   deviceSubMenu);
            SyncNavGroup(AccessTab,   accessSubMenu);
            SyncNavGroup(SettingsTab, settingsSubMenu);
        }

        /// <summary>
        /// Hides a nav group whose modules are all inaccessible, and keeps the group's
        /// expanded/collapsed state consistent with its toggle so the next click on it
        /// does the expected thing.
        /// </summary>
        private void SyncNavGroup(System.Windows.Controls.Primitives.ToggleButton groupTab, StackPanel subMenu)
        {
            bool anyVisible = ClsRoleAccessControl.ApplyGroupVisibility(groupTab, subMenu);

            if (!anyVisible)
            {
                groupTab.IsChecked = false;          // also collapses subMenu via Unchecked
                subMenu.Visibility = Visibility.Collapsed;
                return;
            }

            subMenu.Visibility = groupTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Re-applies nav visibility when permissions change mid-session (e.g. a Manage Roles
        /// save calls ClsRoleAccessControl.Refresh). Marshalled onto the UI thread because
        /// Refresh can be invoked from anywhere.
        /// </summary>
        private void OnPermissionsChanged()
        {
            // Always queue rather than run inline: Refresh() can be raised from inside
            // ClsRoleAccessControl's own lazy load, and re-entering the visibility code
            // while it is walking a panel's children would mutate that collection mid-walk.
            Dispatcher.BeginInvoke(new Action(ReapplyPermissions),
                                   System.Windows.Threading.DispatcherPriority.Background);
        }

        private void ReapplyPermissions()
        {
            try
            {
                ApplyRoleVisibility();

                // If the module on screen just became inaccessible, drop back to Home —
                // unless the page is mid-recording, which must not be torn down silently.
                if (!string.IsNullOrWhiteSpace(_currentModuleKey) &&
                    !ClsRoleAccessControl.IsModuleVisible(_currentModuleKey) &&
                    !(_nav.CurrentPage is LiveDetailsView ldv && ldv.HasActiveRecording()))
                {
                    ShowHome();
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("MainWindow OnPermissionsChanged: " + ex.Message);
            }
        }

        // ── Theme toggle ──────────────────────────────────────────────────────

        private const string ThemeRegistryKey  = @"Software\AegentVMS";
        private const string ThemeRegistryValue = "IsDarkTheme";

        private void ThemeLight_Checked(object sender, RoutedEventArgs e) => ApplyTheme(isDark: false);
        private void ThemeDark_Checked(object sender, RoutedEventArgs e)  => ApplyTheme(isDark: true);

        private void ApplyTheme(bool isDark, bool savePreference = true)
        {
            if (_isDarkTheme == isDark) return;
            _isDarkTheme = isDark;

            var dicts = Application.Current.Resources.MergedDictionaries;
            if (dicts.Count > 0) dicts.RemoveAt(0);

            var uri = isDark
                ? new Uri("pack://application:,,,/Resources/Colors.xaml")
                : new Uri("pack://application:,,,/Resources/LightColors.xaml");
            dicts.Insert(0, new ResourceDictionary { Source = uri });

            if (savePreference)
            {
                try
                {
                    using var key = Microsoft.Win32.Registry.CurrentUser
                                        .CreateSubKey(ThemeRegistryKey);
                    key?.SetValue(ThemeRegistryValue, isDark ? 1 : 0,
                                  Microsoft.Win32.RegistryValueKind.DWord);
                }
                catch { /* non-fatal */ }
            }
        }

        private void RestoreSavedTheme()
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser
                                    .OpenSubKey(ThemeRegistryKey);
                if (key?.GetValue(ThemeRegistryValue) is int saved)
                {
                    bool isDark = saved != 0;
                    _isDarkTheme = !isDark; // force ApplyTheme to run
                    ApplyTheme(isDark, savePreference: false);

                    // Update the toggle buttons without triggering Checked handlers
                    rbDark.Checked  -= ThemeDark_Checked;
                    rbLight.Checked -= ThemeLight_Checked;
                    rbDark.IsChecked  = isDark;
                    rbLight.IsChecked = !isDark;
                    rbDark.Checked  += ThemeDark_Checked;
                    rbLight.Checked += ThemeLight_Checked;
                }
            }
            catch { /* non-fatal — defaults to dark */ }
        }

        // ── Sidebar toggle ────────────────────────────────────────────────────

        private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            _sidebarVisible = !_sidebarVisible;
            SidebarPanel.Visibility = _sidebarVisible ? Visibility.Visible : Visibility.Collapsed;
            SidebarCol.Width = _sidebarVisible ? new GridLength(240) : new GridLength(0);
        }

        private void HideSidebar()
        {
            _sidebarVisible = false;
            SidebarPanel.Visibility = Visibility.Collapsed;
            SidebarCol.Width = new GridLength(0);
        }

        // Lets a hosted view (e.g. ReviewVideoView's per-tile fullscreen) temporarily
        // hide the nav sidebar without permanently changing the user's own toggle
        // preference — callers should read this before hiding and restore it
        // afterwards rather than assuming the sidebar should always end up visible.
        public bool IsSidebarVisible => _sidebarVisible;

        public void SetSidebarVisible(bool visible)
        {
            _sidebarVisible = visible;
            SidebarPanel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SidebarCol.Width = visible ? new GridLength(240) : new GridLength(0);
        }

        // ── Top Home button ───────────────────────────────────────────────────

        private async void BtnTopHome_Click(object sender, RoutedEventArgs e)
        {
            if (!await ConfirmCanLeaveCurrentPageAsync()) return;

            // Ensure sidebar is visible when going Home
            if (!_sidebarVisible)
            {
                _sidebarVisible = true;
                SidebarPanel.Visibility = Visibility.Visible;
                SidebarCol.Width = new GridLength(240);
            }
            ShowHome();
        }

        /// <summary>
        /// Checks whether the currently displayed module allows navigating away right now.
        /// LiveDetailsView blocks navigation (with a Yes/No confirmation) while a recording
        /// is in progress; every other module allows navigation unconditionally.
        /// </summary>
        private async Task<bool> ConfirmCanLeaveCurrentPageAsync()
        {
            if (_nav.CurrentPage is LiveDetailsView ldv && ldv.HasActiveRecording())
                return await ldv.ConfirmCanNavigateAwayAsync();
            return true;
        }

        /// <summary>Re-checks the RadioButton matching the page still on screen after a cancelled navigation.</summary>
        private void RevertNavSelectionToCurrentPage()
        {
            _navigating = true;
            try
            {
                if (_nav.CurrentPage is LiveDetailsView && btnLiveDetails != null)
                    btnLiveDetails.IsChecked = true;
                else if (_nav.CurrentPage is HomeView)
                    navHome.IsChecked = true;
            }
            finally { _navigating = false; }
        }

        /// <summary>Sets the Home button's visual active/inactive state.</summary>
        private void SetTopHomeActive(bool isActive)
        {
            if (btnTopHome != null)
                btnTopHome.Tag = isActive ? "active" : null;
        }

        // ── Nav group expand/collapse ─────────────────────────────────────────

        private void ToggleDevice_Checked(object sender, RoutedEventArgs e)
            => deviceSubMenu.Visibility = Visibility.Visible;
        private void ToggleDevice_Unchecked(object sender, RoutedEventArgs e)
            => deviceSubMenu.Visibility = Visibility.Collapsed;

        private void ToggleAccess_Checked(object sender, RoutedEventArgs e)
            => accessSubMenu.Visibility = Visibility.Visible;
        private void ToggleAccess_Unchecked(object sender, RoutedEventArgs e)
            => accessSubMenu.Visibility = Visibility.Collapsed;

        private void ToggleSettings_Checked(object sender, RoutedEventArgs e)
            => settingsSubMenu.Visibility = Visibility.Visible;
        private void ToggleSettings_Unchecked(object sender, RoutedEventArgs e)
            => settingsSubMenu.Visibility = Visibility.Collapsed;

        // ── Sidebar nav ───────────────────────────────────────────────────────

        private async void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (_navigating) return;
            if (sender is RadioButton rb && rb.Tag is string tag)
            {
                if (!await ConfirmCanLeaveCurrentPageAsync()) { RevertNavSelectionToCurrentPage(); return; }
                NavigateTo(tag);
                HideSidebar();
            }
        }

        private async void NavHome_Checked(object sender, RoutedEventArgs e)
        {
            if (_navigating) return;
            if (!await ConfirmCanLeaveCurrentPageAsync()) { RevertNavSelectionToCurrentPage(); return; }
            ShowHome();
            HideSidebar();
        }

        // Click fires even when navHome is already checked (Checked does not re-fire)
        private async void NavHome_Click(object sender, RoutedEventArgs e)
        {
            if (_navigating) return;
            if (!await ConfirmCanLeaveCurrentPageAsync()) { RevertNavSelectionToCurrentPage(); return; }
            ShowHome();
            HideSidebar();
        }

        public void ShowHome()
        {
            if (_navigating) return;
            _navigating = true;
            try
            {
                foreach (var rb in GetAllNavButtons()) rb.IsChecked = false;
                navHome.IsChecked = true;
            }
            finally { _navigating = false; }

            SetTopHomeActive(true);   // highlight the top Home button
            _currentModuleKey = null; // Home itself is never role-gated

            var home = new HomeView();
            home.NavigateRequested += tag =>
            {
                // Try to find and check the matching RadioButton
                foreach (var rb in GetAllNavButtons())
                    if (rb.Tag is string t && t == tag) { rb.IsChecked = true; return; }
                NavigateTo(tag);
            };
            _nav.NavigateTo(home);
        }

        private IEnumerable<RadioButton> GetAllNavButtons()
        {
            // Collect all RadioButtons from fixed locations
            yield return navHome;
            foreach (var rb in GetSubMenuButtons(deviceSubMenu))   yield return rb;
            foreach (var rb in GetSubMenuButtons(accessSubMenu))   yield return rb;
            foreach (var rb in GetSubMenuButtons(settingsSubMenu)) yield return rb;
        }

        private IEnumerable<RadioButton> GetSubMenuButtons(StackPanel panel)
        {
            foreach (var child in panel.Children)
                if (child is RadioButton rb) yield return rb;
        }

        // ── Navigation ────────────────────────────────────────────────────────

        /// <summary>
        /// Navigate to a pre-configured UserControl (e.g. DeviceRegistrationView in EditDevice mode).
        /// </summary>
        public void NavigateTo(UserControl page)
        {
            // Pre-configured page (e.g. DeviceRegistrationView in Edit mode) — the caller
            // owns the gating, so clear the tracked key rather than leaving a stale one.
            _currentModuleKey = null;
            _nav.NavigateTo(page);
        }

        public void NavigateTo(string tag)
        {
            // Role gate: a module the user cannot read is not reachable, even if
            // something tried to navigate there programmatically.
            if (!string.IsNullOrWhiteSpace(tag) && !ClsRoleAccessControl.IsModuleVisible(tag))
            {
                RevertNavSelectionToCurrentPage();
                return;
            }

            // Validate user licence limit when entering the User Creation module
            // (covers both the Home tile and the sidebar "User Registration" nav item).
            if (tag == "UserRegistration" && !ClsCommon.ValidateUsersLimit())
            {
                RevertNavSelectionToCurrentPage();
                return;
            }

            // Validate device licence limit when entering the Device Registration module
            // (covers both the Home tile and the sidebar "Register Device" nav item).
            if (tag == "DeviceRegistration" && !ClsCommon.ValidateDevicesLimit())
            {
                RevertNavSelectionToCurrentPage();
                return;
            }

            SetTopHomeActive(false);  // leaving Home — clear highlight

            // Auto-expand the relevant group
            if (tag is "DeviceRegistration" or "ImportVideos" or "SearchVideo" or
                "SearchReserveVideo" or "SearchLog" or "SearchDeviceList" or
                "LiveDetails" or "ReviewVideo")
            {
                DeviceTab.IsChecked = true;
            }
            else if (tag is "SearchUser" or "UserRegistration" or "MapUserAccess" or "ManageRoles")
            {
                AccessTab.IsChecked = true;
            }
            else if (tag is "CustomFields" or "Settings" or "AISettings" or
                     "P3000Setup" or "CustomerDetails")
            {
                SettingsTab.IsChecked = true;
            }

            UserControl? page = tag switch
            {
                "SearchVideo"        => new SearchVideoView(),
                "ImportVideos"       => new ImportVideosView(),
                "SearchReserveVideo" => new SearchReserveVideoView(),
                "ReviewVideo"        => new ReviewVideoView(),
                "DeviceRegistration" => new DeviceRegistrationView(),
                "SearchDevice"       => new SearchDeviceView(),
                "SearchDeviceList"   => new SearchDeviceListView(),
                "LiveDetails"        => new LiveDetailsView(),
                "SearchUser"         => new SearchUserView(),
                "UserRegistration"   => new UserRegistrationView(),
                "MapUserAccess"      => new MapUserAccessView(),
                "ManageRoles"        => new ManageRolesView(),
                "Settings"           => new SettingsView(),
                "CustomFields"       => new CustomFieldsView(),
                "CustomerDetails"    => new CustomerDetailsView(),
                "AISettings"         => new AISettingsView(),
                "SearchLog"          => new SearchLogView(),
                "GenerateDeviceList" => new GenerateDeviceListView(),
                "P3000Setup"         => new P3000SetupView(),
                "FITT360"            => new FITT360View(),
                _                    => null
            };

            if (page != null)
            {
                _currentModuleKey = tag;
                _nav.NavigateTo(page);
            }
        }

        // ── User popup ────────────────────────────────────────────────────────

        private void btnUser_Click(object sender, RoutedEventArgs e)
            => userPopup.IsOpen = !userPopup.IsOpen;

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            userPopup.IsOpen = false;
            new ChangePasswordDialog { Owner = this }.ShowDialog();
        }

        private async void Logout_Click(object sender, RoutedEventArgs e)
        {
            userPopup.IsOpen = false;
            try
            {
                var biz = new AegentBusinessAccess(
                    UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var log = new AegentDataLibrary.DataModels.DeviceLog
                {
                    UserID    = UserSession.UserID,
                    LogType   = 44,
                    LogDate   = DateTime.Now,
                    LogNotes  = "Logout",
                    LogAction = "Logout",
                    FilePath  = "",
                    FileID    = 0
                };
                await System.Threading.Tasks.Task.Run(() => biz.InsertDeviceLog(log));
            }
            catch { }

            _isExiting = true;
            DisposeTrayIcon();

            new LoginWindow().Show();
            Close();
        }
    }
}