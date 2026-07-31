using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Linq;
using System.Windows;

namespace AegentVMS.WPF.Views
{
    /// <summary>
    /// WPF equivalent of WinForms AddTypePopup.
    /// Pass the AegentConstants type string (DeviceGroup, VehicleType, TagType, etc.)
    /// and the window will handle save/validation accordingly.
    /// After a successful save, SavedName is populated and DialogResult = true.
    /// </summary>
    public partial class AddTypePopupWindow : Window
    {
        private readonly string _type;
        private readonly AegentBusinessAccess _biz;

        public string SavedName { get; private set; } = string.Empty;

        public AddTypePopupWindow(string type)
        {
            InitializeComponent();
            _type = type;
            _biz  = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            LoadCaptions();
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // Common popup captions
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "AddTypePopup");

                // Header title from DB
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "AddTypePopup", "FormAddTypePopup", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title           = header;
                    lblHeader.Text  = header;
                }

                // Type-specific captions (override label text)
                string moduleType = GetModuleType();
                if (!string.IsNullOrWhiteSpace(moduleType))
                    ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, moduleType);
            }
            catch { /* non-fatal */ }
        }

        private string GetModuleType()
        {
            if (_type == AegentConstants.DeviceGroup)   return "AddGroupPopUp";
            if (_type == AegentConstants.TagType)       return "AddTagPopUp";
            if (_type == AegentConstants.Category)      return "AddCategoryPopUp";
            if (_type == AegentConstants.NoteType)      return "AddNoteTypePopUp";
            if (_type == AegentConstants.DocumentType)  return "AddDocTypePopUp";
            if (_type == AegentConstants.VehicleType)   return "AddVehicleTypePopUp";
            if (_type == AegentConstants.DeviceServerName) return "AddServerPopUp";
            return string.Empty;
        }

        // ── Save ──────────────────────────────────────────────────────────────

        private void btnPopupSave_Click(object sender, RoutedEventArgs e)
        {
            string alertCaption = string.Empty;
            string alertMessage = string.Empty;
            string typeName     = txtTypeName.Text.Trim();
            string moduleType   = GetModuleType();

            try
            {
                // ── DeviceGroup ───────────────────────────────────────────────
                if (_type == AegentConstants.DeviceGroup)
                {
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddGroupPopUp", 28, "ValidGroupName",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Please enter a Group Name.");
                        return;
                    }
                    int groupType = Convert.ToInt32(AegentConstants.DeviceGroup);
                    var existing  = _biz.GetGroupsByType(groupType, UserSession.CustomerID);
                    if (existing?.Any(g => g.GroupName.Equals(typeName, StringComparison.OrdinalIgnoreCase)) == true)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddGroupPopUp", 28, "GroupNameExist",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Group Name already exists.");
                        return;
                    }
                    if (_biz.SaveGroup(typeName, groupType))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddGroupPopUp", 28, "GroupNameAdded",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Group added successfully.", MessageBoxImage.Information);
                        SavedName    = typeName;
                        DialogResult = true;
                    }
                }

                // ── Server (DeviceServerName) ─────────────────────────────────
                else if (_type == AegentConstants.DeviceServerName)
                {
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddServerPopUp", 28, "ValidServerName",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Please enter a Server Name.");
                        return;
                    }
                    int serverType = Convert.ToInt32(AegentConstants.DeviceServerName);
                    var existing   = _biz.GetGroupsByType(serverType, UserSession.CustomerID);
                    if (existing?.Any(g => g.GroupName.Equals(typeName, StringComparison.OrdinalIgnoreCase)) == true)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddServerPopUp", 28, "ServerNameExist",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Server Name already exists.");
                        return;
                    }
                    if (_biz.SaveGroup(typeName, serverType))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddServerPopUp", 28, "ServerNameAdded",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Server added successfully.", MessageBoxImage.Information);
                        SavedName    = typeName;
                        DialogResult = true;
                    }
                }

                // ── VehicleType ───────────────────────────────────────────────
                else if (_type == AegentConstants.VehicleType)
                {
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddVehicleTypePopUp", 28, "VehicleTypeValidate",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Please enter a Vehicle Type.");
                        return;
                    }
                    int vehicleType = Convert.ToInt32(AegentConstants.VehicleType);
                    var existing    = _biz.GetGroupsByType(vehicleType, UserSession.CustomerID);
                    if (existing?.Any(g => g.GroupName.Equals(typeName, StringComparison.OrdinalIgnoreCase)) == true)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddVehicleTypePopUp", 28, "VehicleTypeExist",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Vehicle Type already exists.");
                        return;
                    }
                    if (_biz.SaveGroup(typeName, vehicleType))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddVehicleTypePopUp", 28, "VehicleTypeSave",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Vehicle Type saved.", MessageBoxImage.Information);
                        SavedName    = typeName;
                        DialogResult = true;
                    }
                }

                // ── TagType ───────────────────────────────────────────────────
                else if (_type == AegentConstants.TagType)
                {
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagnameEmpty",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Please enter a Tag Name.");
                        return;
                    }
                    var tags = _biz.GetFileTags(UserSession.CustomerID);
                    if (tags?.Any(t => t.TagDesc.Equals(typeName, StringComparison.OrdinalIgnoreCase)) == true)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagNameExist",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Tag Name already exists.");
                        return;
                    }
                    if (_biz.InsertTag(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagnameCreated",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Tag created.", MessageBoxImage.Information);
                        SavedName    = typeName;
                        DialogResult = true;
                    }
                }

                // ── Category ──────────────────────────────────────────────────
                else if (_type == AegentConstants.Category)
                {
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategoryNameEmpty",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Please enter a Category Name.");
                        return;
                    }
                    int category = Convert.ToInt32(AegentConstants.Category);
                    var existing = _biz.GetGroupsByType(category, UserSession.CustomerID);
                    if (existing?.Any(g => g.GroupName.Equals(typeName, StringComparison.OrdinalIgnoreCase)) == true)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategoryExists",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Category already exists.");
                        return;
                    }
                    if (_biz.SaveGroup(typeName, category))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategorySaved",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Category saved.", MessageBoxImage.Information);
                        SavedName    = typeName;
                        DialogResult = true;
                    }
                }

                // ── NoteType ──────────────────────────────────────────────────
                else if (_type == AegentConstants.NoteType)
                {
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeValidate",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Please enter a Note Type.");
                        return;
                    }
                    int noteType = Convert.ToInt32(AegentConstants.NoteType);
                    var existing = _biz.GetGroupsByType(noteType, UserSession.CustomerID);
                    if (existing?.Any(g => g.GroupName.Equals(typeName, StringComparison.OrdinalIgnoreCase)) == true)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeExist",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Note Type already exists.");
                        return;
                    }
                    if (_biz.SaveGroup(typeName, noteType))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeSaved",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Note Type saved.", MessageBoxImage.Information);
                        SavedName    = typeName;
                        DialogResult = true;
                    }
                }

                // ── DocumentType ──────────────────────────────────────────────
                else if (_type == AegentConstants.DocumentType)
                {
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocTypeNameValidate",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Please enter a Document Type.");
                        return;
                    }
                    int docType  = Convert.ToInt32(AegentConstants.DocumentType);
                    var existing = _biz.GetGroupsByType(docType, UserSession.CustomerID);
                    if (existing?.Any(g => g.GroupName.Equals(typeName, StringComparison.OrdinalIgnoreCase)) == true)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocTypeExist",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Document Type already exists.");
                        return;
                    }
                    if (_biz.SaveGroup(typeName, docType))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocumentTypeSave",
                                           UserSession.UserCaptions, ref alertCaption);
                        ShowAlert(alertMessage, alertCaption, "Document Type saved.", MessageBoxImage.Information);
                        SavedName    = typeName;
                        DialogResult = true;
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("AddTypePopup Save: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnPopupCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        // ── Helper ───────────────────────────────────────────────────────────

        private static void ShowAlert(string msg, string caption, string fallback,
            MessageBoxImage icon = MessageBoxImage.Warning)
        {
            if (string.IsNullOrWhiteSpace(msg)) msg = fallback;
            if (string.IsNullOrWhiteSpace(caption)) caption = "Validation";
            ModernAlert.Show(msg, caption, MessageBoxButton.OK, icon);
        }
    }
}
