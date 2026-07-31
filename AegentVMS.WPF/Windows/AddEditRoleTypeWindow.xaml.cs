using System;
using System.Windows;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;

namespace AegentVMS.WPF.Windows
{
    public partial class AddEditRoleTypeWindow : Window
    {
        private readonly AegentBusinessAccess _biz;
        private readonly int? _roleTypeId;
        private readonly int _customerId;

        /// <summary>The RoleTypeID that was created/updated, set after a successful Save.</summary>
        public int? SavedRoleTypeId { get; private set; }

        public AddEditRoleTypeWindow(int? roleTypeId, string existingName, bool existingIsActive, int customerId)
        {
            InitializeComponent();
            _biz        = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            _roleTypeId = roleTypeId;
            _customerId = customerId;
            string AddRoleTypeTitle = ClsCommon.LoadDropDownDefaultValue("AddEditRoleType", 38, "AddRoleTypeTitle", UserSession.UserCaptions);
            string EditRoleTypeTitle = ClsCommon.LoadDropDownDefaultValue("AddEditRoleType", 38, "EditRoleTypeTitle", UserSession.UserCaptions);
            string AddRoleTypeHeader = ClsCommon.LoadDropDownDefaultValue("AddEditRoleType", 38, "AddRoleTypeHeader", UserSession.UserCaptions);
            string EditRoleTypeHeader = ClsCommon.LoadDropDownDefaultValue("AddEditRoleType", 38, "EditRoleTypeHeader", UserSession.UserCaptions);

            Title = roleTypeId.HasValue ? EditRoleTypeTitle : AddRoleTypeTitle;
            if (lblHeader != null) lblHeader.Text = roleTypeId.HasValue ? EditRoleTypeHeader : AddRoleTypeHeader;

            if (txtRoleTypeName != null) txtRoleTypeName.Text = existingName ?? string.Empty;
            if (chkIsActive     != null) chkIsActive.IsChecked = existingIsActive;
            LoadCaptions();
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "AddEditRoleType");

            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRoles LoadCaptions: " + ex.Message);
            }
        }
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                // Role gate re-checked here too — this window's opener (btnAddRoleType /
                // btnEditRoleType on ManageRolesView) is already gated on Create/Update,
                // but check again so a future caller can't reach this without permission.
                bool isEditingExisting = _roleTypeId.HasValue;
                if (isEditingExisting ? !ClsRoleAccessControl.CanUpdate("ManageRoles")
                                      : !ClsRoleAccessControl.CanCreate("ManageRoles"))
                    return;

                string name = txtRoleTypeName?.Text?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(name))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddEditRoleType", 28, "RoleTypeNameRequired", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Security: "Admin" is a reserved name — ClsRoleAccessControl decides who
                // holds administrator privileges purely by matching a role's name against
                // it (IsAdminRoleName). Without this check, any user with Create/Update on
                // ManageRoles could name (or rename) a role "Admin" and self-assign it to
                // become a full administrator, bypassing every other permission in the app.
                if (ClsRoleAccessControl.IsAdminRoleName(name) && !ClsRoleAccessControl.IsAdministrator)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddEditRoleType", 28, "AdminNameReserved", UserSession.UserCaptions, ref AlertCaption);

                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool isActive = chkIsActive?.IsChecked == true;
                int? newId = _biz.SaveRoleType(_roleTypeId, _customerId, name, isActive);

                if (!newId.HasValue)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddEditRoleType", 28, "ErrorSavingRoleType", UserSession.UserCaptions, ref AlertCaption);

                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                SavedRoleTypeId = newId;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _biz.LogError("AddEditRoleTypeWindow Save: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("AddEditRoleType", 28, "ErrorSavingRoleTypeException", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
