using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Xml.Linq;

namespace AegentVMS.WPF.Windows
{
    public partial class ReserveVideoWindow : Window
    {
        private readonly ReserveGroupRequest _reserveDetails;
        private readonly AegentBusinessAccess _biz;

        // True when the record was successfully saved
        public bool WasSaved { get; private set; }

        private List<ReserveGroup> _allGroups;
        private List<Groups> _allCategories;
        private TextBox _groupFilterBox;
        private TextBox _categoryFilterBox;

        // ── Role gates ───────────────────────────────────────────────────────
        // This form does two separate jobs, and a role can be granted one without
        // the other (single source of truth: ClsRoleAccessControl):
        //
        //   AUTHOR  (Create) — type new evidence details, add a Category, and save a
        //                      brand new evidence record. Fields are editable.
        //   ATTACH  (Update) — pick one of the evidence records already drafted and
        //                      attach it to this video. Every detail field is shown
        //                      read-only; Submit still works, but it can only ever
        //                      persist the values already stored for that evidence.
        //
        // Read alone opens nothing here — the Search Video grid already greys the
        // Evidence button out in that case (SearchVideoView.CanUseEvidenceSearchVideo).

        /// <summary>May the user author/modify evidence content?</summary>
        private static bool CanAuthorEvidence =>
            ClsRoleAccessControl.CanCreate("SearchVideo") ||
            ClsRoleAccessControl.CanCreate("SearchReserveVideo");

        /// <summary>May the user attach an existing (drafted) evidence to this video?</summary>
        private static bool CanAttachEvidence =>
            CanAuthorEvidence ||
            ClsRoleAccessControl.CanUpdate("SearchVideo") ||
            ClsRoleAccessControl.CanUpdate("SearchReserveVideo");

        private bool _canAuthor;
        private bool _canAttach;

        public ReserveVideoWindow(ReserveGroupRequest details)
        {
            InitializeComponent();

            // Resolved here, not in Window_Loaded: filling the Evidence combo raises
            // SelectionChanged, which already needs to know whether this user may author.
            _canAuthor = CanAuthorEvidence;
            _canAttach = CanAttachEvidence;

            _reserveDetails = details;
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();
                FillGroupComboBox();
                FillCategoryComboBox();
                LoadSettings();

                ApplyRolePermissions();
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveVideoWindow Load: " + ex.Message);
                ModernAlert.Show("Error loading form: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Role permissions ──────────────────────────────────────────────────

        /// <summary>
        /// Puts the form into the right mode for the signed-in user's role. Called once
        /// after the combos are filled, so the read-only styling lands on populated fields.
        /// </summary>
        private void ApplyRolePermissions()
        {
            _canAuthor = CanAuthorEvidence;
            _canAttach = CanAttachEvidence;

            // Without Create the user may not invent evidence content: the detail fields
            // are read-only and the "add a new Category" shortcut is gone. The Evidence
            // dropdown deliberately stays usable — selecting a drafted evidence record is
            // the whole point of the Update-only mode.
            if (!_canAuthor)
            {
                btnAddCategory.Visibility = Visibility.Collapsed;
                SetFieldsReadOnly(true);
            }
            else if (SelectedGroupId() == 0)
            {
                // Author on a blank form (no evidence picked yet) — fully editable.
                btnAddCategory.Visibility = Visibility.Visible;
                SetFieldsReadOnly(false);
            }

            cbGroup.IsEnabled = true;

            // Submit stays available for both jobs; only a Read-only role loses it.
            btnSubmit.IsEnabled = _canAttach;
            if (!_canAttach)
                btnSubmit.ToolTip = "You do not have permission to save evidence for this video.";

            //if (UserSession.UserType == 5)
            //{
            //    btnAddCategory.Visibility = Visibility.Collapsed;
            //    SetFieldsReadOnly(true);
            //}
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "SearchVideosAddReserve");
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "SearchVideosAddReserve", "FormSearchVideosAddReserve", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
                string tip = ClsCommon.LoadDropDownDefaultValue("SearchVideosAddReserve", 38, "btnAddCategory", UserSession.UserCaptions);
                btnAddCategory.ToolTip = tip;
            }
            catch { /* non-fatal */ }
        }

        // ── Custom fields visibility (mirrors WinForms LoadSettings) ──────────

        private void LoadSettings()
        {
            pnlCustomField1.Visibility = Visibility.Collapsed;
            pnlCustomField2.Visibility = Visibility.Collapsed;
            pnlCustomField3.Visibility = Visibility.Collapsed;

            try
            {
                string settingsData = UserSession.CustomerKeyData;
                if (string.IsNullOrWhiteSpace(settingsData)) return;

                string decrypted = AegentCommonLibrary.ClsAegentCommon.GenerateLogo(settingsData, 2);
                if (string.IsNullOrWhiteSpace(decrypted)) return;

                XDocument xml = XDocument.Parse(decrypted);
                var customFields = xml.Root?.Element("ServerDetails")?.Element("CustomFields");
                if (customFields == null) return;

                ApplyCustomField(customFields, "ReserveCustomField1", lblField1, pnlCustomField1);
                ApplyCustomField(customFields, "ReserveCustomField2", lblField2, pnlCustomField2);
                ApplyCustomField(customFields, "ReserveCustomField3", lblField3, pnlCustomField3);
            }
            catch (Exception ex) { _biz.LogError("LoadSettings: " + ex.Message); }
        }

        private static void ApplyCustomField(XElement customFields, string fieldName,
            System.Windows.Controls.TextBlock lbl,
            System.Windows.Controls.StackPanel pnl)
        {
            var el = customFields.Element(fieldName);
            if (el == null) return;
            bool enabled = bool.TryParse(el.Element(fieldName + "Enable")?.Value, out bool b) && b;
            if (!enabled) return;
            string caption = el.Element(fieldName + "Caption")?.Value;
            if (!string.IsNullOrWhiteSpace(caption)) lbl.Text = caption;
            pnl.Visibility = Visibility.Visible;
        }

        // ── Fill Evidence (Group) ComboBox ────────────────────────────────────

        private void FillGroupComboBox()
        {
            try
            {
                var groups = _biz.Get_AllReserveGroup(UserSession.CustomerID);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "SearchVideosAddReserve", 38, "Group", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select --";

                var list = (groups ?? Enumerable.Empty<ReserveGroup>())
                    .Select(g => new ReserveGroup
                    {
                        ReserveGroupID   = g.ReserveGroupID,
                        ReserveGroupName = g.ReserveGroupName
                    }).ToList();

                list.Insert(0, new ReserveGroup { ReserveGroupID = 0, ReserveGroupName = placeholder });

                _allGroups = list;
                cbGroup.ItemsSource       = _allGroups;
                cbGroup.SelectedValuePath = "ReserveGroupID";
                cbGroup.SelectedIndex     = 0;

                cbGroup.DropDownOpened -= OnGroupDropDownOpened;
                cbGroup.DropDownOpened += OnGroupDropDownOpened;
                cbGroup.DropDownClosed -= OnGroupDropDownClosed;
                cbGroup.DropDownClosed += OnGroupDropDownClosed;
            }
            catch (Exception ex)
            {
                _biz.LogError("FillGroupComboBox: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "LoadingGroupError",
                    UserSession.UserCaptions, ref cap);
                ModernAlert.Show(string.IsNullOrWhiteSpace(msg) ? ex.Message : msg,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Fill Category ComboBox ────────────────────────────────────────────

        private void FillCategoryComboBox()
        {
            try
            {
                int categoryType = Convert.ToInt32(AegentConstants.Category);
                var groups       = _biz.GetGroupsByType(categoryType, UserSession.CustomerID);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "SearchVideosAddReserve", 38, "Category", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Category --";

                var list = (groups ?? Enumerable.Empty<Groups>())
                    .Select(g => new Groups { GroupID = g.GroupID, GroupName = g.GroupName })
                    .ToList();

                list.Insert(0, new Groups { GroupID = 0, GroupName = placeholder });

                _allCategories = list;
                cbCategory.ItemsSource       = _allCategories;
                cbCategory.SelectedValuePath = "GroupID";
                cbCategory.SelectedIndex     = 0;

                cbCategory.DropDownOpened -= OnCategoryDropDownOpened;
                cbCategory.DropDownOpened += OnCategoryDropDownOpened;
                cbCategory.DropDownClosed -= OnCategoryDropDownClosed;
                cbCategory.DropDownClosed += OnCategoryDropDownClosed;
            }
            catch (Exception ex)
            {
                _biz.LogError("FillCategoryComboBox: " + ex.Message);
            }
        }

        // ── Group selection changed ───────────────────────────────────────────

        private void cbGroup_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cbGroup.SelectedValue == null) return;

                int groupId = Convert.ToInt32(cbGroup.SelectedValue);

                if (groupId != 0)
                {
                    // Load existing group details → read-only
                    var obj = _biz.Get_ReserveGroupByID(groupId, UserSession.CustomerID);
                    if (obj?.ReserveGroupName != null)
                    {
                        txtGroupName1.Text  = obj.ReserveGroupName;
                        txtReason.Text      = obj.Reason;
                        txtReference.Text   = obj.ReferenceNo;
                        cbCategory.SelectedValue = obj.Category;
                        txtLocation.Text    = obj.Location;
                        txtCustomField1.Text = obj.CustomField1;
                        txtCustomField2.Text = obj.CustomField2;
                        txtCustomField3.Text = obj.CustomField3;

                        btnAddCategory.Visibility = Visibility.Collapsed;
                        SetFieldsReadOnly(true);
                    }
                }
                else
                {
                    // Placeholder selected — back to a blank form, editable only for
                    // roles that may author new evidence.
                    if (!_canAuthor)
                    {
                        btnAddCategory.Visibility = Visibility.Collapsed;
                        SetFieldsReadOnly(true);
                    }
                    else
                    {
                        ClearGroupDetails();
                        SetFieldsReadOnly(false);
                        btnAddCategory.Visibility = Visibility.Visible;
                    }
                }
            }
            catch (Exception ex) { _biz.LogError("cbGroup_SelectionChanged: " + ex.Message); }
        }

        // ── Read-only / editable toggle ───────────────────────────────────────

        /// <summary>Currently selected evidence record, or 0 for the "-- Select --" placeholder.</summary>
        private int SelectedGroupId() =>
            cbGroup?.SelectedValue != null ? Convert.ToInt32(cbGroup.SelectedValue) : 0;

        /// <summary>
        /// Locks/unlocks the evidence DETAIL fields. The greyed-out look comes from the
        /// TextBox template's IsReadOnly trigger (see XAML) rather than a background set
        /// here — this window's template paints its own border, so assigning
        /// TextBox.Background had no visible effect and left read-only fields looking
        /// editable. The Evidence dropdown (cbGroup) is intentionally not touched: even a
        /// fully locked form must still let the user pick a drafted evidence record.
        /// </summary>
        private void SetFieldsReadOnly(bool readOnly)
        {
            txtGroupName1.IsReadOnly   = readOnly;
            txtReason.IsReadOnly       = readOnly;
            txtReference.IsReadOnly    = readOnly;
            cbCategory.IsEnabled       = !readOnly;
            txtLocation.IsReadOnly     = readOnly;
            txtCustomField1.IsReadOnly = readOnly;
            txtCustomField2.IsReadOnly = readOnly;
            txtCustomField3.IsReadOnly = readOnly;
        }

        private void ClearGroupDetails()
        {
            txtGroupName1.Text  = string.Empty;
            txtReason.Text      = string.Empty;
            txtReference.Text   = string.Empty;
            cbCategory.SelectedIndex = 0;
            txtLocation.Text    = string.Empty;
            txtCustomField1.Text = string.Empty;
            txtCustomField2.Text = string.Empty;
            txtCustomField3.Text = string.Empty;
        }

        /// <summary>
        /// Reloads the stored details of an existing evidence record into the payload about
        /// to be saved. Used by the Update-only path so a user without Create rights can
        /// attach that evidence to the video while its content stays exactly as drafted.
        /// Returns false (and tells the user) when the record can no longer be read.
        /// </summary>
        private bool ApplyStoredEvidenceDetails(int reserveGroupId)
        {
            try
            {
                var stored = _biz.Get_ReserveGroupByID(reserveGroupId, UserSession.CustomerID);
                if (stored?.ReserveGroupName == null)
                {
                    ModernAlert.Show("The selected evidence could no longer be loaded. "
                                     + "Please refresh and try again.",
                        "Evidence not found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                _reserveDetails.ReserveGroupName = stored.ReserveGroupName;
                _reserveDetails.Reason           = stored.Reason;
                _reserveDetails.ReferenceNo      = stored.ReferenceNo;
                _reserveDetails.Category         = Convert.ToInt32(stored.Category);
                _reserveDetails.Location         = stored.Location;
                _reserveDetails.CustomField1     = stored.CustomField1;
                _reserveDetails.CustomField2     = stored.CustomField2;
                _reserveDetails.CustomField3     = stored.CustomField3;
                return true;
            }
            catch (Exception ex)
            {
                _biz.LogError("ApplyStoredEvidenceDetails: " + ex.Message);
                ModernAlert.Show("Could not load the selected evidence: " + ex.Message,
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // ── Submit ────────────────────────────────────────────────────────────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                // ── Role gate ────────────────────────────────────────────────
                // Read-only role: nothing here may be saved at all. (Submit is already
                // disabled for them — this is the belt-and-braces server-side of the UI.)
                if (!_canAttach)
                {
                    ModernAlert.Show(
                        "You do not have permission to save evidence for this video.",
                        "Not permitted", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // ReserveGroupID is int? on the request model — keep the plain int here
                // and hand that to everything expecting a non-nullable id.
                int selectedGroupId = SelectedGroupId();
                _reserveDetails.ReserveGroupID = selectedGroupId;

                if (!_canAuthor)
                {
                    // Update-only role: may ATTACH one of the already drafted evidence
                    // records to this video, never draft a new one.
                    if (selectedGroupId == 0)
                    {
                        ModernAlert.Show(
                            "Select an existing evidence record to save. Creating new evidence "
                            + "requires the Create permission for this module.",
                            "Select evidence", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Take the details straight from the stored record rather than from the
                    // on-screen fields, so this path can never rewrite evidence content —
                    // whatever the form happens to be showing.
                    if (!ApplyStoredEvidenceDetails(selectedGroupId)) return;
                }
                else
                {
                    // If new group, check for duplicate name
                    if (selectedGroupId == 0)
                    {
                        var existing = _biz.Get_AllReserveGroup(UserSession.CustomerID);
                        if (existing?.Any(d => d.ReserveGroupName.Equals(
                            txtGroupName1.Text, StringComparison.OrdinalIgnoreCase)) == true)
                        {
                            alertMsg = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "GroupExists",
                                UserSession.UserCaptions, ref alertCap);
                            ModernAlert.Show(
                                string.IsNullOrWhiteSpace(alertMsg) ? "Group name already exists." : alertMsg,
                                alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    _reserveDetails.ReserveGroupName = txtGroupName1.Text.Trim();
                    _reserveDetails.Reason           = txtReason.Text.Trim();
                    _reserveDetails.ReferenceNo      = txtReference.Text.Trim();
                    _reserveDetails.Category         = cbCategory.SelectedValue != null
                        ? Convert.ToInt32(cbCategory.SelectedValue) : 0;
                    _reserveDetails.Location         = txtLocation.Text.Trim();
                    _reserveDetails.CustomField1     = txtCustomField1.Text;
                    _reserveDetails.CustomField2     = txtCustomField2.Text;
                    _reserveDetails.CustomField3     = txtCustomField3.Text;
                }

                _reserveDetails.UserID           = UserSession.UserID;
                _reserveDetails.CustomerID       = UserSession.CustomerID;

                // Validate required fields
                if (string.IsNullOrWhiteSpace(_reserveDetails.ReserveGroupName) ||
                    string.IsNullOrWhiteSpace(_reserveDetails.Reason)           ||
                    string.IsNullOrWhiteSpace(_reserveDetails.ReferenceNo)      ||
                    string.IsNullOrWhiteSpace(_reserveDetails.Location)         ||
                    _reserveDetails.Category == 0)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "AllRequiredFields",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg)
                            ? "Please fill all required fields (Evidence Title, Reason, Case #, Category, Location)."
                            : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool saved = _biz.SaveReserveGroup(_reserveDetails);
                if (saved)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "ReserveGroupsaved",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Evidence saved successfully." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                }

                // Log the reserve action
                var log = new DeviceLog
                {
                    UserID     = UserSession.UserID,
                    LogType    = 34,
                    LogDate    = DateTime.Now,
                    LogNotes   = $"FileID: {_reserveDetails.FileID} | FilePath: {_reserveDetails.FilePath}",
                    LogAction  = "Reserve Group Added",
                    FilePath   = _reserveDetails.FilePath,
                    FileID     = Convert.ToInt32(_reserveDetails.FileID)
                };
                _biz.InsertDeviceLog(log);

                WasSaved     = true;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveVideoWindow Submit: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "ReservingFileError",
                    UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(alertMsg) ? "Error: " : alertMsg + " ") + ex.Message,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DialogResult = false;
                Close();
            }
            catch (Exception ex) { _biz.LogError("ReserveVideoWindow Cancel: " + ex.Message); }
        }

        // ── Add Category ──────────────────────────────────────────────────────

        private void btnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            string category = AegentConstants.Category;
            var popup = new AddTypePopupWindow(category) { Owner = this };
            popup.ShowDialog();
            _categoryFilterBox = null;
            FillCategoryComboBox();
        }

        // ── ComboBox filters ──────────────────────────────────────────────────

        private void OnGroupDropDownOpened(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_groupFilterBox == null)
                {
                    _groupFilterBox = cbGroup.Template.FindName("PART_FilterBox", cbGroup) as TextBox;
                    if (_groupFilterBox != null)
                        _groupFilterBox.TextChanged += OnGroupFilterChanged;
                }
                if (_groupFilterBox != null) { _groupFilterBox.Text = ""; _groupFilterBox.Focus(); }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void OnGroupDropDownClosed(object sender, EventArgs e)
        {
            var view = CollectionViewSource.GetDefaultView(cbGroup.ItemsSource);
            if (view != null) view.Filter = null;
            if (_groupFilterBox != null) _groupFilterBox.Text = "";
        }

        private void OnGroupFilterChanged(object sender, TextChangedEventArgs e)
        {
            string text = ((TextBox)sender).Text.Trim();
            var view = CollectionViewSource.GetDefaultView(cbGroup.ItemsSource);
            if (view == null) return;
            view.Filter = string.IsNullOrEmpty(text)
                ? (Predicate<object>)null
                : o => o is ReserveGroup rg && rg.ReserveGroupName.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OnCategoryDropDownOpened(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_categoryFilterBox == null)
                {
                    _categoryFilterBox = cbCategory.Template.FindName("PART_FilterBox", cbCategory) as TextBox;
                    if (_categoryFilterBox != null)
                        _categoryFilterBox.TextChanged += OnCategoryFilterChanged;
                }
                if (_categoryFilterBox != null) { _categoryFilterBox.Text = ""; _categoryFilterBox.Focus(); }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void OnCategoryDropDownClosed(object sender, EventArgs e)
        {
            var view = CollectionViewSource.GetDefaultView(cbCategory.ItemsSource);
            if (view != null) view.Filter = null;
            if (_categoryFilterBox != null) _categoryFilterBox.Text = "";
        }

        private void OnCategoryFilterChanged(object sender, TextChangedEventArgs e)
        {
            string text = ((TextBox)sender).Text.Trim();
            var view = CollectionViewSource.GetDefaultView(cbCategory.ItemsSource);
            if (view == null) return;
            view.Filter = string.IsNullOrEmpty(text)
                ? (Predicate<object>)null
                : o => o is Groups g && g.GroupName.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
