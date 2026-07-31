using AegentDataLibrary.DataModels;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AegentVMS.WPF.Views
{
    public partial class SearchUserView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private List<CustomerDto> _allCustomers = new();
        private int _currentPage = 1;
        private int _totalPages  = 1;
        private int _pageSize => UserSession.GridPageSize > 0 ? UserSession.GridPageSize : 20;

        // Bound from the grid's "Update User" Button.IsEnabled (see XAML:
        // {Binding ElementName=root, Path=CanUpdateSearchUser}) — stays visible
        // per the role spec, just greyed out without Update.
        public bool CanUpdateSearchUser => ClsRoleAccessControl.CanUpdate("SearchUser");

        public SearchUserView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (borderResults != null) borderResults.Visibility = Visibility.Collapsed;

            // Role-based action visibility (single source: ClsRoleAccessControl).
            // Per the role spec, "Create User Button" is governed by User Search's
            // OWN Create permission (not User Creation's) and only has one state
            // defined, so it's hidden without it. "Update User Button" has both an
            // Enabled (Update) and Disabled (Read) state, so it stays visible and
            // is only greyed out — see colEdit's per-row Button.IsEnabled binding
            // in the XAML (CanUpdateSearchUser) instead of collapsing the column.
            ClsRoleAccessControl.ApplyActionVisibility(btnCreateUser, "SearchUser", RoleAction.Create);

            //SetStatus("Ready.");
            LoadCaptions();
        }

        // ── Caption loading ───────────────────────────────────────────────────
        // Mirrors: ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchUser")
        //      and ClsCommon.LoadFormHeaderValue("SearchUser", 39, "FormSearchUser", ...)

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "SearchUser");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "SearchUser", "FormSearchUser", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderSearchUser != null)
                //    lblHeaderSearchUser.Text = header;

                // CaptionType=32 — grid column headers
                FormatGridColumns();
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchUserView LoadCaptions: " + ex.Message);
            }
        }

        /// <summary>
        /// Mirrors WinForms: ClsCommon.LoadDataGridViewHeaders(Customergridview, "SearchUser", 32, "SearchUser", ...)
        /// </summary>
        private void FormatGridColumns()
        {
            try
            {
                if (UserSession.UserCaptions == null || Customergridview == null) return;
                ClsCommon.LoadDataGridViewHeadersWPF(
                    Customergridview, "SearchUser", 32, "SearchUser", UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchUserView FormatGridColumns: " + ex.Message);
            }
        }

        private async void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                //SetStatus("Searching...");
                var p = new CustomerSearchParameters
                {
                    CustomerID   = UserSession.CustomerID,
                    CustomerName = txtContactName?.Text?.Trim() ?? "",
                    Email        = txtEmail?.Text?.Trim()        ?? "",
                    Phone        = txtPhone?.Text?.Trim()        ?? ""
                };
                _allCustomers = await _biz.SearchUser(p);
                if (_allCustomers?.Count > 0)
                {
                    _totalPages  = (int)Math.Ceiling(_allCustomers.Count / (double)_pageSize);
                    _currentPage = 1;
                    LoadPage();
                    if (borderResults != null) borderResults.Visibility = Visibility.Visible;
                //    SetStatus($"{_allCustomers.Count} record(s) found.");
                }
                else
                {
                    if (Customergridview != null) Customergridview.ItemsSource = null;
                    if (borderResults    != null) borderResults.Visibility     = Visibility.Collapsed;
                    //SetStatus("No users found.");
                    ModernAlert.Show("No users found.", "Search Users", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchUser: " + ex.Message);
                //SetStatus("Error: " + ex.Message);
                string alertCap = string.Empty;
                string alertMsg = ClsCommon.LoadAlertMessage("SearchUser", 28, "SearchUserFiles",
                    UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error searching users: " + ex.Message;
                if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Error";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadPage()
        {
            if (Customergridview == null || _allCustomers == null) return;
            Customergridview.ItemsSource = _allCustomers
                .Skip((_currentPage - 1) * _pageSize)
                .Take(_pageSize)
                .ToList();

            string pageDesc = ClsCommon.LoadDropDownDefaultValue("SearchUser", 27, "lblPageDesc", UserSession.UserCaptions);
            string pageof = ClsCommon.LoadDropDownDefaultValue("SearchUser", 27, "lblPageof", UserSession.UserCaptions);

            if (lblPageInfo != null) lblPageInfo.Text = pageDesc + " " + _currentPage + " " + pageof + " " + _totalPages;


           // if (lblPageInfo != null) lblPageInfo.Text = $"Page {_currentPage} of {_totalPages}";
            if (btnFirst != null) btnFirst.IsEnabled = _currentPage > 1;
            if (btnPrev  != null) btnPrev.IsEnabled  = _currentPage > 1;
            if (btnNext  != null) btnNext.IsEnabled  = _currentPage < _totalPages;
            if (btnLast  != null) btnLast.IsEnabled  = _currentPage < _totalPages;
        }

        private void btnPrev_Click(object sender, RoutedEventArgs e)  { if (_currentPage > 1) { _currentPage--; LoadPage(); } }
        private void btnNext_Click(object sender, RoutedEventArgs e)  { if (_currentPage < _totalPages) { _currentPage++; LoadPage(); } }
        private void btnFirst_Click(object sender, RoutedEventArgs e) { _currentPage = 1; LoadPage(); }
        private void btnLast_Click(object sender, RoutedEventArgs e)  { _currentPage = _totalPages; LoadPage(); }

        // ── Edit user — mirrors WinForms: new EditUser { UserID=x }.ShowDialog() ──
        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not CustomerDto user) return;
                var win = new AegentVMS.WPF.Windows.EditUserWindow(user.UserID)
                {
                    Owner = Window.GetWindow(this)
                };
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                _biz.LogError("EditUser: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Create new user — mirrors WinForms: new UserRegistration().ShowDialog() ──
        private void btnCreateUser_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate user licence limit when entering the User Creation module
                if (!ClsCommon.ValidateUsersLimit()) return;

                // CaptionType=39 — page title
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "UserRegistration", "FormUserRegistration", UserSession.UserCaptions);
                // Open UserRegistrationView inside a popup Window (same as WinForms ShowDialog)
                var win = new Window
                {
                    Title           = header,
                    Width           = 1180,
                    Height          = 680,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner           = Window.GetWindow(this),
                    Tag             = "UserRegistrationDialog",
                    ResizeMode      = ResizeMode.CanResizeWithGrip,
                    Background      = (System.Windows.Media.Brush)Application.Current.Resources["PrimaryBgBrush"]
                };
                win.Content = new UserRegistrationView();
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                _biz.LogError("CreateUser: " + ex.Message);
                string alertCap = string.Empty;
                string alertMsg = ClsCommon.LoadAlertMessage("SearchUser", 28, "CreatingUserError",
                    UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error: " + ex.Message;
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void ClearForm()
        {
            if (txtContactName != null) txtContactName.Text = string.Empty;
            if (txtEmail       != null) txtEmail.Text       = string.Empty;
            if (txtPhone       != null) txtPhone.Text       = string.Empty;
            if (Customergridview != null) Customergridview.ItemsSource = null;
            if (borderResults    != null) borderResults.Visibility     = Visibility.Collapsed;
            _allCustomers.Clear();
            //SetStatus("Ready.");
        }

        private void SetStatus(string msg) { if (txtStatus != null) txtStatus.Text = msg; }
    }
}
