using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Views;
namespace AegentVMS.WPF.Windows
{
    public partial class EditUserWindow : System.Windows.Window
    {
        // Built-in super-user account: its role set is fixed to "Admin" and the
        // Role Assignment section is locked so it cannot be edited away.
        private const string AdminUserName = "admin";
        private const string AdminRoleName = "Admin";

        private readonly AegentBusinessAccess _biz;
        private readonly int    _userId;
        private string _hashSalt  = "";
        private string _saltGuid  = "";
        private bool   _isUserDeactivated;
        private bool   _isRoleAssignmentLocked;

        public EditUserWindow(int userId)
        {
            InitializeComponent();
            _userId = userId;
            _biz    = new AegentBusinessAccess(
                UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            // Keep the wider layout usable on smaller displays.
            double maxWidth = SystemParameters.WorkArea.Width - 40;
            if (maxWidth > 0 && Width > maxWidth)
                Width = Math.Max(MinWidth, maxWidth);
        }

        // ── Load: populate all fields from DB (mirrors WinForms EditUser_Load) ─

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();

                // Role-based action visibility (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnEditUser, "SearchUser", RoleAction.Update);

                var details = _biz.GetUserDetails(_userId);
                if (details == null) { ShowMsg("Could not load user details.", "Error"); return; }

                if (txtLastname     != null) txtLastname.Text     = details.LastName     ?? "";
                if (txtFirstname    != null) txtFirstname.Text    = details.FirstName    ?? "";
                if (txtDesignation  != null) txtDesignation.Text  = details.JobTitle     ?? "";
                if (txtEmail        != null) txtEmail.Text        = details.Email        ?? "";
                if (txtStreetAddress!= null) txtStreetAddress.Text= details.StreetAddress?? "";
                if (txtCity         != null) txtCity.Text         = details.City         ?? "";
                if (txtState        != null) txtState.Text        = details.State        ?? "";
                if (txtZip          != null) txtZip.Text          = details.Zip          ?? "";
                if (txtPhone        != null) txtPhone.Text        = details.Phone        ?? "";
                if (txtUsername     != null) txtUsername.Text     = details.Username     ?? "";

                // The built-in "admin" account keeps a fixed Admin-only role set.
                _isRoleAssignmentLocked = string.Equals(
                    (details.Username ?? "").Trim(), AdminUserName, StringComparison.OrdinalIgnoreCase);

                // User type
                if (details.UserType == 4)
                { if (rdoAdmin != null) rdoAdmin.IsChecked = true; }
                else
                { if (rdoUser  != null) rdoUser.IsChecked  = true; }

                // Hide rdoUser for root admin (UserID == 1)
                if (_userId == 1 && rdoUser != null)
                    rdoUser.Visibility = Visibility.Collapsed;

                // Password fields disabled by default (enabled by chkIsPassword)
                if (txtPassword  != null) txtPassword.IsEnabled  = false;
                if (txtRetypePass!= null) txtRetypePass.IsEnabled = false;

                // Store hash/salt for update
                _hashSalt = details.HashSalt  ?? "";
                _saltGuid = details.SaltGuid.ToString() ?? "";

                // De-activate checkbox: checked = user is NOT active
                bool isActive = details.IsActive;
                if (chkDeActivate != null) chkDeActivate.IsChecked = !isActive;
                _isUserDeactivated = !isActive;

                // Individual / Company
                if (rdoIndividual != null) rdoIndividual.IsChecked = true;

                LoadSupervisors();
                LoadRoleAssignmentSection();
            }
            catch (Exception ex)
            {
                _biz.LogError("EditUserWindow Load: " + ex.Message);
                string cap = "";
                string msg = ClsCommon.LoadAlertMessage("EditUser", 28, "LoadingEditUserDetails",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error loading user: " + ex.Message;
                ShowMsg(msg, cap);
            }
        }

        // ── Supervisor dropdown ────────────────────────────────────────────────
        // Same GetUsers(customerID) list MapUserAccessView/UserRegistrationView
        // use, minus the user being edited (can't supervise yourself — also
        // enforced server-side by chk_userdetails_supervisor_not_self). A blank
        // "None" entry (Id = 0) lets Supervisor be cleared.
        private void LoadSupervisors()
        {
            try
            {
                var users = _biz.GetUsers(UserSession.CustomerID);
                var list = (users ?? Enumerable.Empty<UserDto>())
                           .Where(u => u.UserID != _userId)
                           .Select(u => new ComboItem { Id = u.UserID, Name = u.FullName ?? "" })
                           .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = "-- Select --" });

                if (cbSupervisor != null)
                {
                    cbSupervisor.ItemsSource = list;

                    int? currentSupervisorId = _biz.GetUserSupervisor(_userId);
                    cbSupervisor.SelectedValue = currentSupervisorId ?? 0;
                    if (cbSupervisor.SelectedIndex < 0) cbSupervisor.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("EditUserWindow LoadSupervisors: " + ex.Message);
            }
        }

        // ── Role Assignment dual list ────────────────────────────────────────
        // Same Available/Assigned dual-listbox pattern the old Device Access
        // section used, now driving multiple Role Types per user instead of
        // devices (see migration_multi_role_assignment.sql — user_role_assignment
        // now allows several rows per user).

        private void LoadRoleAssignmentSection()
        {
            try
            {
                var allRoles = _biz.GetRoleTypes(UserSession.CustomerID) ?? new List<ComboItem>();
                var assignedIds = _biz.GetUserRoles(_userId) ?? new List<int>();

                var assigned  = allRoles.Where(r => assignedIds.Contains(r.Id)).ToList();
                var available = allRoles.Where(r => !assignedIds.Contains(r.Id)).ToList();

                // "admin" account: force exactly one assigned role — Admin.
                if (_isRoleAssignmentLocked)
                {
                    var adminRole = allRoles.FirstOrDefault(
                        r => string.Equals((r.Name ?? "").Trim(), AdminRoleName, StringComparison.OrdinalIgnoreCase));

                    if (adminRole != null)
                    {
                        assigned  = new List<ComboItem> { adminRole };
                        available = allRoles.Where(r => r.Id != adminRole.Id).ToList();
                    }
                }
                else if (!ClsRoleAccessControl.IsAdministrator)
                {
                    // Non-admins may not hand out the Admin role, so it never appears in
                    // Available. If the user being edited already holds it, the whole
                    // section is locked instead of hiding the role — SaveUserRoles replaces
                    // the full set, so a hidden assigned role would be silently stripped.
                    if (assigned.Any(r => ClsRoleAccessControl.IsAdminRoleName(r.Name)))
                    {
                        _isRoleAssignmentLocked = true;
                    }
                    else
                    {
                        available = available.Where(r => !ClsRoleAccessControl.IsAdminRoleName(r.Name)).ToList();
                    }
                }

                if (listBoxAvailableRoles != null) listBoxAvailableRoles.ItemsSource = available;
                if (listBoxAssignedRoles  != null) listBoxAssignedRoles.ItemsSource  = assigned;

                if (_isRoleAssignmentLocked) LockRoleAssignmentSection();
            }
            catch (Exception ex)
            {
                _biz.LogError("EditUserWindow LoadRoleAssignmentSection: " + ex.Message);
            }
        }

        // Disables every Role Assignment control so the admin account's roles
        // cannot be changed from this screen.
        private void LockRoleAssignmentSection()
        {
            if (listBoxAvailableRoles != null)
            {
                listBoxAvailableRoles.UnselectAll();
                listBoxAvailableRoles.IsEnabled = false;
            }
            if (listBoxAssignedRoles != null)
            {
                listBoxAssignedRoles.UnselectAll();
                listBoxAssignedRoles.IsEnabled = false;
            }

            if (btnRoleAssign      != null) btnRoleAssign.IsEnabled      = false;
            if (btnRoleUnassign    != null) btnRoleUnassign.IsEnabled    = false;
            if (btnRoleAssignAll   != null) btnRoleAssignAll.IsEnabled   = false;
            if (btnRoleUnassignAll != null) btnRoleUnassignAll.IsEnabled = false;
        }

        private void btnMoveRoleToAssigned_Click(object sender, RoutedEventArgs e)
        {
            if (_isRoleAssignmentLocked) return;
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var selected = listBoxAvailableRoles.SelectedItems.Cast<ComboItem>().ToList();
                if (selected.Count == 0)
                {
                    ShowMsg("Please select one or more roles from the Available Roles list.", "Role Assignment");
                    return;
                }

                var available = listBoxAvailableRoles.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                var assigned  = listBoxAssignedRoles.ItemsSource  as List<ComboItem> ?? new List<ComboItem>();
                foreach (var item in selected)
                {
                    available.Remove(item);
                    assigned.Add(item);
                }
                listBoxAvailableRoles.ItemsSource = available.ToList();
                listBoxAssignedRoles.ItemsSource  = assigned.ToList();
            }
            catch (Exception ex) { _biz.LogError("EditUserWindow MoveRoleToAssigned: " + ex.Message); }
        }

        private void btnMoveRoleToAvailable_Click(object sender, RoutedEventArgs e)
        {
            if (_isRoleAssignmentLocked) return;
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var selected = listBoxAssignedRoles.SelectedItems.Cast<ComboItem>().ToList();
                if (selected.Count == 0)
                {
                    ShowMsg("Please select one or more roles from the Assigned Roles list.", "Role Assignment");
                    return;
                }

                var available = listBoxAvailableRoles.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                var assigned  = listBoxAssignedRoles.ItemsSource  as List<ComboItem> ?? new List<ComboItem>();
                foreach (var item in selected)
                {
                    assigned.Remove(item);
                    available.Add(item);
                }
                listBoxAvailableRoles.ItemsSource = available.ToList();
                listBoxAssignedRoles.ItemsSource  = assigned.ToList();
            }
            catch (Exception ex) { _biz.LogError("EditUserWindow MoveRoleToAvailable: " + ex.Message); }
        }

        private void btnMoveAllRolesToAssigned_Click(object sender, RoutedEventArgs e)
        {
            if (_isRoleAssignmentLocked) return;
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var available = listBoxAvailableRoles.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                var assigned  = listBoxAssignedRoles.ItemsSource  as List<ComboItem> ?? new List<ComboItem>();
                assigned.AddRange(available);
                listBoxAvailableRoles.ItemsSource = new List<ComboItem>();
                listBoxAssignedRoles.ItemsSource  = assigned.ToList();
            }
            catch (Exception ex) { _biz.LogError("EditUserWindow MoveAllRolesToAssigned: " + ex.Message); }
        }

        private void btnMoveAllRolesToAvailable_Click(object sender, RoutedEventArgs e)
        {
            if (_isRoleAssignmentLocked) return;
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var available = listBoxAvailableRoles.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                var assigned  = listBoxAssignedRoles.ItemsSource  as List<ComboItem> ?? new List<ComboItem>();
                available.AddRange(assigned);
                listBoxAssignedRoles.ItemsSource  = new List<ComboItem>();
                listBoxAvailableRoles.ItemsSource = available.ToList();
            }
            catch (Exception ex) { _biz.LogError("EditUserWindow MoveAllRolesToAvailable: " + ex.Message); }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "EditUser");

                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "EditUser", "FormEditUser", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
            }
            catch { }
        }

        // ── Email validation on lose focus ────────────────────────────────────

        private void txtEmail_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtEmail?.Text)) return;
            if (!Regex.IsMatch(txtEmail.Text, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                string cap = "";
                string msg = ClsCommon.LoadAlertMessage("EditUser", 28, "ValidEmail",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Please enter a valid email address.";
                ShowMsg(msg, cap);
            }
        }

        // ── Change Credential checkbox ────────────────────────────────────────

        private void chkIsPassword_CheckedChanged(object sender, RoutedEventArgs e)
        {
            bool enable = chkIsPassword?.IsChecked == true;
            if (txtPassword  != null) txtPassword.IsEnabled  = enable;
            if (txtRetypePass!= null) txtRetypePass.IsEnabled = enable;
            if (!enable)
            {
                if (txtPassword  != null) txtPassword.Password  = "";
                if (txtRetypePass!= null) txtRetypePass.Password = "";
            }
        }

        // ── Update User (mirrors WinForms btnCreateUser_Click) ─────────────────

        private void btnUpdateUser_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = "", alertMsg = "";
            try
            {
                // Validate user limit only if re-activating
                bool nowActive = chkDeActivate?.IsChecked != true;
                if (_isUserDeactivated && nowActive)
                {
                    if (!ValidateUsersLimit()) { Close(); return; }
                }

                string firstName = txtFirstname?.Text?.Trim()    ?? "";
                string lastName  = txtLastname?.Text?.Trim()     ?? "";
                string email     = txtEmail?.Text?.Trim()        ?? "";
                string phone     = txtPhone?.Text?.Trim()        ?? "";
                string jobTitle  = txtDesignation?.Text?.Trim()  ?? "";
                string address   = txtStreetAddress?.Text?.Trim()?? "";
                string city      = txtCity?.Text?.Trim()         ?? "";
                string state     = txtState?.Text?.Trim()        ?? "";
                string zip       = txtZip?.Text?.Trim()          ?? "";
                string username  = txtUsername?.Text?.Trim()     ?? "";
                string password  = txtPassword?.Password         ?? "";
                string retype    = txtRetypePass?.Password       ?? "";

                // Required fields
                if (string.IsNullOrWhiteSpace(firstName) ||
                    string.IsNullOrWhiteSpace(lastName)  ||
                    string.IsNullOrWhiteSpace(email))
                {
                    alertMsg = ClsCommon.LoadAlertMessage("EditUser", 28, "AllRequiredFields",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "First name, last name, and email are required.";
                    ShowMsg(alertMsg, alertCap); return;
                }

                // If changing credentials
                if (chkIsPassword?.IsChecked == true)
                {
                    if (password != retype)
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("EditUser", 28, "PasswordNotMatch",
                            UserSession.UserCaptions, ref alertCap);
                        if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Passwords do not match.";
                        ShowMsg(alertMsg, alertCap); return;
                    }
                    if (string.IsNullOrWhiteSpace(password))
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("EditUser", 28, "AllRequiredFields",
                            UserSession.UserCaptions, ref alertCap);
                        if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Password is required when changing credentials.";
                        ShowMsg(alertMsg, alertCap); return;
                    }
                }

                var updateDetail = new UpdateUserDetail
                {
                    UserID        = _userId,
                    FirstName     = firstName,
                    LastName      = lastName,
                    Username      = username,
                    JobTitle      = jobTitle,
                    Email         = email,
                    StreetAddress = address,
                    City          = city,
                    State         = state,
                    Zip           = zip,
                    Phone         = phone,
                    UserType      = rdoAdmin?.IsChecked == true ? 4 : 5,
                    HashSalt      = _hashSalt,
                    SaltGuid      = _saltGuid,
                    Password      = password,
                    IsPassword    = chkIsPassword?.IsChecked == true,
                    IsActive      = chkDeActivate?.IsChecked != true
                };

                try
                {
                    _biz.UpdateUserDetails(updateDetail);

                    int? supervisorId = (cbSupervisor?.SelectedValue == null || Convert.ToInt32(cbSupervisor.SelectedValue) == 0)
                        ? (int?)null
                        : Convert.ToInt32(cbSupervisor.SelectedValue);
                    _biz.UpdateUserSupervisor(_userId, supervisorId);

                    try
                    {
                        var assignedRoles = listBoxAssignedRoles?.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                        _biz.SaveUserRoles(_userId, assignedRoles.Select(r => r.Id).ToList());

                        // If the edited user is the one currently logged in, their
                        // permissions may have just changed — reload immediately
                        // rather than waiting for their next login.
                        if (_userId == UserSession.UserID)
                            ClsRoleAccessControl.Refresh();
                    }
                    catch (Exception ex)
                    {
                        _biz.LogError("EditUserWindow SaveRoleAssignment: " + ex.Message);
                    }

                    alertMsg = ClsCommon.LoadAlertMessage("EditUser", 28, "EditUserSuccess",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "User updated successfully.";
                    if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Success";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                    Close();
                }
                catch (Exception ex)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("EditUser", 28, "UpdateUserDataError",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error updating user: " + ex.Message;
                    ShowMsg(alertMsg, alertCap);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("EditUserWindow Update: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("EditUser", 28, "UpdateUserError",
                    UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error: " + ex.Message;
                ShowMsg(alertMsg, alertCap);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e) => Close();

        // ── Validate user limit (mirrors WinForms ValidateUsersLimit) ─────────

        private bool ValidateUsersLimit()
        {
            try
            {
                var dt = _biz.ValidateDeviceUserLimit(UserSession.CustomerID);
                if (dt != null && dt.Rows.Count > 0)
                {
                    int noofUsers = Convert.ToInt32(dt.Rows[0]["NoofUsers"] ?? 0);
                    if (UserSession.NoofUsers <= noofUsers)
                    {
                        string cap = "";
                        string msg = ClsCommon.LoadAlertMessage("UserRegistration", 28,
                            "ValidateNoofUsers", UserSession.UserCaptions, ref cap);
                        ShowMsg(msg, cap);
                        return false;
                    }
                }
            }
            catch (Exception ex) { _biz.LogError("ValidateUsersLimit: " + ex.Message); }
            return true;
        }

        private static void ShowMsg(string msg, string cap = "")
        {
            if (string.IsNullOrWhiteSpace(cap)) cap = "Edit User";
            ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
