using AegentDataLibrary.DataModels;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace AegentVMS.WPF.Views
{
    public partial class UserRegistrationView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private string _unformattedPhoneNumber = string.Empty;

        public UserRegistrationView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (rdoIndividual != null) rdoIndividual.IsChecked = true;
            if (rdoUser != null) rdoUser.IsChecked = true;
            //SetStatus("Ready. Fill in the form and click Register User.");
            LoadCaptions();
            LoadSupervisors();
            LoadRoleAssignmentSection();

            // Role-based action visibility (single source: ClsRoleAccessControl)
            ClsRoleAccessControl.ApplyActionVisibility(btnCreateUser, "UserRegistration", RoleAction.Create);
        }

        // ── Supervisor dropdown ────────────────────────────────────────────────
        // Populated from the same GetUsers(customerID) list MapUserAccessView uses.
        // A blank/"None" entry (Id = 0) lets Supervisor stay unset, per requirement.
        private void LoadSupervisors()
        {
            try
            {
                var users = _biz.GetUsers(UserSession.CustomerID);
                var list = (users ?? Enumerable.Empty<UserDto>())
                           .Select(u => new ComboItem { Id = u.UserID, Name = u.FullName ?? "" })
                           .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = "-- Select --" });

                if (cbSupervisor != null)
                {
                    cbSupervisor.ItemsSource = list;
                    cbSupervisor.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("UserRegistrationView LoadSupervisors: " + ex.Message);
            }
        }

        // ── Role Assignment dual list ────────────────────────────────────────
        // Same Available/Assigned dual-listbox pattern the old Device Access
        // section used, now driving multiple Role Types per user instead of
        // devices. There's no UserID yet at this point, so Available Roles lists
        // every Role Type for the customer and Assigned Roles starts empty; the
        // picks are saved right after the new user is created (see
        // btnCreateUser_Click) via AegentBusinessAccess.SaveUserRoles.

        private void LoadRoleAssignmentSection()
        {
            try
            {
                // Only an administrator can hand out the "Admin" role — for anyone else it
                // is filtered out of Available Roles, so a non-admin cannot grant the role
                // that would let the new account manage every permission in the system.
                var allRoles = ClsRoleAccessControl.FilterRoleTypesForCurrentUser(
                    _biz.GetRoleTypes(UserSession.CustomerID));

                if (listBoxAvailableRoles != null) listBoxAvailableRoles.ItemsSource = allRoles.ToList();
                if (listBoxAssignedRoles  != null) listBoxAssignedRoles.ItemsSource  = new List<ComboItem>();
            }
            catch (Exception ex)
            {
                _biz.LogError("UserRegistrationView LoadRoleAssignmentSection: " + ex.Message);
            }
        }

        private void btnMoveRoleToAssigned_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var selected = listBoxAvailableRoles.SelectedItems.Cast<ComboItem>().ToList();
                if (selected.Count == 0)
                {
                    Show("Please select one or more roles from the Available Roles list.");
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
            catch (Exception ex) { _biz.LogError("UserRegistrationView MoveRoleToAssigned: " + ex.Message); }
        }

        private void btnMoveRoleToAvailable_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var selected = listBoxAssignedRoles.SelectedItems.Cast<ComboItem>().ToList();
                if (selected.Count == 0)
                {
                    Show("Please select one or more roles from the Assigned Roles list.");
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
            catch (Exception ex) { _biz.LogError("UserRegistrationView MoveRoleToAvailable: " + ex.Message); }
        }

        private void btnMoveAllRolesToAssigned_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var available = listBoxAvailableRoles.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                var assigned  = listBoxAssignedRoles.ItemsSource  as List<ComboItem> ?? new List<ComboItem>();
                assigned.AddRange(available);
                listBoxAvailableRoles.ItemsSource = new List<ComboItem>();
                listBoxAssignedRoles.ItemsSource  = assigned.ToList();
            }
            catch (Exception ex) { _biz.LogError("UserRegistrationView MoveAllRolesToAssigned: " + ex.Message); }
        }

        private void btnMoveAllRolesToAvailable_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxAvailableRoles == null || listBoxAssignedRoles == null) return;
                var available = listBoxAvailableRoles.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                var assigned  = listBoxAssignedRoles.ItemsSource  as List<ComboItem> ?? new List<ComboItem>();
                available.AddRange(assigned);
                listBoxAssignedRoles.ItemsSource  = new List<ComboItem>();
                listBoxAvailableRoles.ItemsSource = available.ToList();
            }
            catch (Exception ex) { _biz.LogError("UserRegistrationView MoveAllRolesToAvailable: " + ex.Message); }
        }

        // ── Caption loading ───────────────────────────────────────────────────
        // Mirrors: ClsCommon.LoadCaption(this, UserSession.UserCaptions, "UserRegistration")
        //      and ClsCommon.LoadFormHeaderValue("UserRegistration", 39, "FormUserRegistration", ...)

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "UserRegistration");

              
            
            }
            catch (Exception ex)
            {
                _biz.LogError("UserRegistrationView LoadCaptions: " + ex.Message);
            }
        }

        private void SetStatus(string message) { if (txtStatus != null) txtStatus.Text = message; }

        private void txtEmail_LostFocus(object sender, RoutedEventArgs e)
        {
            if (txtEmail == null || string.IsNullOrWhiteSpace(txtEmail.Text)) return;
            if (!System.Text.RegularExpressions.Regex.IsMatch(txtEmail.Text, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("UserRegistration", 28, "ValidEmail",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Please enter a valid email address.";
                if (string.IsNullOrWhiteSpace(cap)) cap = "Validation";
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        // ── Register ──────────────────────────────────────────────────────────

        private void btnCreateUser_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Note: user licence limit is validated when entering the User Creation
                // module (SearchUser's Create User button / Home / sidebar nav) — see
                // ClsCommon.ValidateUsersLimit(), called from SearchUserView and MainWindow.

                // 1. Read fields
                string firstName      = txtFirstname?.Text.Trim()     ?? string.Empty;
                string lastName       = txtLastname?.Text.Trim()      ?? string.Empty;
                string jobTitle       = txtDesignation?.Text.Trim()   ?? string.Empty;
                string email          = txtEmail?.Text.Trim()         ?? string.Empty;
                string phone          = txtPhone?.Text.Trim()         ?? string.Empty;
                string streetAddress  = txtStreetAddress?.Text.Trim() ?? string.Empty;
                string city           = txtCity?.Text.Trim()          ?? string.Empty;
                string state          = txtState?.Text.Trim()         ?? string.Empty;
                string zip            = txtZip?.Text.Trim()           ?? string.Empty;
                string username       = txtUsername?.Text.Trim()      ?? string.Empty;
                string password       = txtPassword?.Password         ?? string.Empty;
                string retypePass     = txtRetypePass?.Password       ?? string.Empty;

                // mirrors WinForms: if (string.IsNullOrWhiteSpace(unformattedPhoneNumber)) unformattedPhoneNumber = phone;
                if (string.IsNullOrWhiteSpace(_unformattedPhoneNumber))
                    _unformattedPhoneNumber = phone;

                // 2. Password match — checked FIRST (same order as WinForms)
                if (password != retypePass)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("UserRegistration", 28, "PasswordNotMatch",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Passwords do not match.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Validation";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 3. Required fields (mirrors WinForms single AllRequiredFields alert)
                if (string.IsNullOrWhiteSpace(firstName)  ||
                    string.IsNullOrWhiteSpace(lastName)   ||
                    string.IsNullOrWhiteSpace(email)      ||
                    string.IsNullOrWhiteSpace(username)   ||
                    string.IsNullOrWhiteSpace(password))
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("UserRegistration", 28, "AllRequiredFields",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Please fill in all required fields.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Validation";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                // 3b. Assigned roles
                if (!TryGetAssignedRoleIds(out var roleIds, out string roleError))
                {
                    ShowAlert("RolesRequired", roleError, MessageBoxImage.Warning);
                    listBoxAssignedRoles?.Focus();
                    return;
                }
                // 4. Duplicate username check
                if (_biz.CheckIfUsernameExists(username))
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("UserRegistration", 28, "ChooseDifferentUsername",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Username already exists. Please choose a different username.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Validation";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 5. Build model objects (mirrors WinForms exactly)
                int customerType = rdoIndividual?.IsChecked == true ? 2 : 1;
                int userType     = rdoAdmin?.IsChecked == true      ? 4 : 5;

                var customer = new Customer
                {
                    CustomerID    = UserSession.CustomerID,
                    FirstName     = firstName,
                    LastName      = lastName,
                    Email         = email,
                    Phone         = _unformattedPhoneNumber,
                    StreetAddress = streetAddress,
                    City          = city,
                    State         = state,
                    Zip           = zip,
                    TypeID        = customerType,
                    JobTitle      = jobTitle,
                    CreateDate    = DateTime.Now,
                    LastUpdate    = DateTime.Now
                };

                var userDetails = new UserDetails
                {
                    FirstName      = firstName,
                    LastName       = lastName,
                    JobTitle       = jobTitle,
                    Phone          = _unformattedPhoneNumber,
                    Email          = email,
                    StreetAddress  = streetAddress,
                    City           = city,
                    State          = state,
                    Zip            = zip,
                    InternalNumber = string.Empty,
                    Username       = username,
                    Password       = password,
                    HashSalt       = string.Empty,
                    UserType       = userType,
                    IsActive       = true,
                    CreateDate     = DateTime.Now,
                    LastUpdate     = DateTime.Now
                };

                var userLogin = new UserLogin
                {
                    SaltGuid   = string.Empty,
                    CreateDate = DateTime.Now,
                    LastUpdate = DateTime.Now
                };

                var customerRegister = new CustomerRegister
                {
                    customerDetails = customer,
                    userDetails     = userDetails,
                    userLogin       = userLogin
                };

                // 6. Save (inner try mirrors WinForms inner try)
                try
                {
                    _biz.InsertCustomerData(customerRegister);

                    // Save the chosen Supervisor (if any). InsertCustomerData only
                    // returns bool, not the new UserID, so resolve it by username
                    // (just validated unique above) and save separately.
                    try
                    {
                        int? supervisorId = (cbSupervisor?.SelectedValue == null || Convert.ToInt32(cbSupervisor.SelectedValue) == 0)
                            ? (int?)null
                            : Convert.ToInt32(cbSupervisor.SelectedValue);

                        int? newUserId = _biz.GetUserIDByUsername(username);
                        if (newUserId.HasValue)
                        {
                            _biz.UpdateUserSupervisor(newUserId.Value, supervisorId);

                            var assignedRoles = listBoxAssignedRoles?.ItemsSource as List<ComboItem> ?? new List<ComboItem>();
                            _biz.SaveUserRoles(newUserId.Value, assignedRoles.Select(r => r.Id).ToList());
                        }
                    }
                    catch (Exception ex)
                    {
                        _biz.LogError("UserRegistrationView SaveSupervisorAndAccess: " + ex.Message);
                    }

                    string alertCap = string.Empty;
                    string alertMsg = ClsCommon.LoadAlertMessage("UserRegistration", 28, "RegistrationSuccess",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "User registered successfully.";
                    if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Success";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                    ClearForm();
                    //SetStatus("User registered. Form cleared.");

                    // If opened as a popup dialog — close the dialog window.
                    // If opened from the menu inside MainWindow — navigate home.
                    CloseOrGoHome();
                }
                catch (Exception ex)
                {
                    string alertCap = string.Empty;
                    string alertMsg = ClsCommon.LoadAlertMessage("UserRegistration", 28, "InsertCustomerDataError",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error saving user.";
                    ModernAlert.Show(alertMsg + " " + ex.Message, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("Error occurred while creating user: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("UserRegistration", 28, "CreatingUserError",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error occurred while creating user.";
                ModernAlert.Show(msg + " " + ex.Message, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Shared: close dialog popup OR navigate home in MainWindow ────────
        // Opened as popup  → Tag == "UserRegistrationDialog" → close the Window
        // Opened from menu → Tag is not set               → ShowHome() in MainWindow
        private void CloseOrGoHome()
        {
            var win = Window.GetWindow(this);
            if (win != null && win.Tag?.ToString() == "UserRegistrationDialog")
                win.Close();
            else
                (win as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e) => CloseOrGoHome();
        private bool TryGetAssignedRoleIds(out List<int> roleIds, out string error)
        {
            roleIds = new List<int>();
            error = string.Empty;

            // IEnumerable, not List — ItemsSource may be an ObservableCollection,
            // a LINQ result, or a CollectionView. 'as List<ComboItem>' would give
            // null for all of those and silently save zero roles.
            var items = listBoxAssignedRoles?.ItemsSource as IEnumerable<ComboItem>;
            if (items == null)
            {
                error = "Unable to read the assigned roles list. Please reopen the form.";
                return false;
            }

            roleIds = items.Where(r => r != null && r.Id > 0)
                           .Select(r => r.Id)
                           .Distinct()
                           .ToList();

            if (roleIds.Count == 0)
            {
                error = "Please assign at least one role to the user.";
                return false;
            }
            return true;
        }

        private static void ShowAlert(string key, string fallback, MessageBoxImage icon, string defaultCaption = "Validation")
        {
            string cap = string.Empty;
            string msg = ClsCommon.LoadAlertMessage("UserRegistration", 28, key,
                UserSession.UserCaptions, ref cap);
            if (string.IsNullOrWhiteSpace(msg)) msg = fallback;
            if (string.IsNullOrWhiteSpace(cap)) cap = defaultCaption;
            ModernAlert.Show(msg, cap, MessageBoxButton.OK, icon);
        }
        private void ClearForm()
        {
            if (txtFirstname != null) txtFirstname.Text = string.Empty;
            if (txtLastname != null) txtLastname.Text = string.Empty;
            if (txtEmail != null) txtEmail.Text = string.Empty;
            if (txtPhone != null) txtPhone.Text = string.Empty;
            if (txtUsername != null) txtUsername.Text = string.Empty;
            if (txtPassword != null) txtPassword.Password = string.Empty;
            if (txtRetypePass != null) txtRetypePass.Password = string.Empty;
            if (txtStreetAddress != null) txtStreetAddress.Text = string.Empty;
            if (txtCity != null) txtCity.Text = string.Empty;
            if (txtState != null) txtState.Text = string.Empty;
            if (txtZip != null) txtZip.Text = string.Empty;
            if (cbSupervisor != null) cbSupervisor.SelectedIndex = 0;
            LoadRoleAssignmentSection();
            //SetStatus("Ready. Fill in the form and click Register User.");
        }

        private static void Show(string msg)
            => ModernAlert.Show(msg, "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);

        //private void rdoContactType_Changed(object sender, System.Windows.RoutedEventArgs e)
        //{
        //    bool isCompany = rdoCompany?.IsChecked == true;
        //    if (pnlCompany != null)
        //        pnlCompany.Visibility = isCompany
        //            ? System.Windows.Visibility.Visible
        //            : System.Windows.Visibility.Collapsed;



        private void btnClear_Click(object sender, System.Windows.RoutedEventArgs e) => ClearForm();
    }
}

