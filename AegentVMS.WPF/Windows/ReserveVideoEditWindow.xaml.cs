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
    /// <summary>
    /// WPF equivalent of WinForms ReserveVideoEdit.
    /// Opens with an existing ReserveGroupID; loads and edits that group.
    /// </summary>
    public partial class ReserveVideoEditWindow : Window
    {
        private readonly ReserveGroupRequest _reserveDetails;
        private readonly AegentBusinessAccess _biz;

        public bool WasSaved { get; private set; }

        private List<Groups> _allCategories;
        private List<ReserveGroup> _allGroups;
        private TextBox _categoryFilterBox;
        private TextBox _groupFilterBox;

        public ReserveVideoEditWindow(ReserveGroupRequest details)
        {
            InitializeComponent();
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
                LoadSettings();
                FillCategoryComboBox();
                FillGroupComboBox();   // fills cbGroup before loading details

                // Load existing reserve group details
                var objGroup = _biz.Get_ReserveGroupByID(
                    (int)_reserveDetails.ReserveGroupID, UserSession.CustomerID);

                if (objGroup?.ReserveGroupName != null)
                {
                    txtGroupName1.Text  = objGroup.ReserveGroupName;
                    txtReason.Text      = objGroup.Reason;
                    txtReference.Text   = objGroup.ReferenceNo;
                    cbCategory.SelectedValue = objGroup.Category;
                    txtLocation.Text    = objGroup.Location;
                    txtCustomField1.Text = objGroup.CustomField1;
                    txtCustomField2.Text = objGroup.CustomField2;
                    txtCustomField3.Text = objGroup.CustomField3;

                    // Select matching group in combo and lock it (mirrors WinForms cbGroup.Enabled = false)
                    if (!string.IsNullOrEmpty(objGroup.ReserveGroupName))
                    {
                        var match = (cbGroup.ItemsSource as System.Collections.IEnumerable)?
                            .Cast<ReserveGroup>()
                            .FirstOrDefault(g => g.ReserveGroupName == objGroup.ReserveGroupName);
                        if (match != null) cbGroup.SelectedItem = match;
                    }
                    if (objGroup.Category != 0)
                        cbCategory.SelectedValue = objGroup.Category;

                    cbGroup.IsEnabled = false;   // lock — mirrors WinForms cbGroup.Enabled = false
                }
                else
                {
                    // No group found → disable all fields
                    SetAllFieldsEnabled(false);
                }

                // Role-based: Add Category — stays visible, just greyed out without
                // Create (per the role spec's Enabled/Disabled pair for this control).
                // (Previously called once for Update then immediately again for Create —
                // ApplyActionVisibility fully overwrites IsEnabled/Visibility each call,
                // so the Update check was dead code; Create is the one that governs
                // "adding" a lookup value, matching btnAddType/btnDocType/btnAddTag.)
                ClsRoleAccessControl.ApplyActionVisibility(btnAddCategory, "SearchReserveVideo", RoleAction.Create, collapseWhenDenied: false);
                //if (UserSession.UserType == 5)
                //{
                //    btnAddCategory.Visibility = Visibility.Collapsed;
                //}
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveVideoEditWindow Load: " + ex.Message);
                ModernAlert.Show("Error loading form: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Captions ─────────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ReserveVideoEdit");
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "ReserveVideoEdit", "FormReserveVideoEdit", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
                string tip = ClsCommon.LoadDropDownDefaultValue("ReserveVideoEdit", 38, "btnAddCategory", UserSession.UserCaptions);
                btnAddCategory.ToolTip = tip;
            }
            catch { /* non-fatal */ }
        }

        // ── Custom fields (ReserveCustomField1/2/3) ───────────────────────────

        private void LoadSettings()
        {
            pnlCustomField1.Visibility = Visibility.Collapsed;
            pnlCustomField2.Visibility = Visibility.Collapsed;
            pnlCustomField3.Visibility = Visibility.Collapsed;

            try
            {
                string data = UserSession.CustomerKeyData;
                if (string.IsNullOrWhiteSpace(data)) return;
                string dec = AegentCommonLibrary.ClsAegentCommon.GenerateLogo(data, 2);
                if (string.IsNullOrWhiteSpace(dec)) return;
                XDocument xml = XDocument.Parse(dec);
                var cf = xml.Root?.Element("ServerDetails")?.Element("CustomFields");
                if (cf == null) return;
                ApplyCustomField(cf, "ReserveCustomField1", lblField1, pnlCustomField1);
                ApplyCustomField(cf, "ReserveCustomField2", lblField2, pnlCustomField2);
                ApplyCustomField(cf, "ReserveCustomField3", lblField3, pnlCustomField3);
            }
            catch (Exception ex) { _biz.LogError("LoadSettings: " + ex.Message); }
        }

        private static void ApplyCustomField(XElement cf, string fieldName,
            System.Windows.Controls.TextBlock lbl,
            System.Windows.Controls.StackPanel pnl)
        {
            var el = cf.Element(fieldName);
            if (el == null) return;
            bool enabled = bool.TryParse(el.Element(fieldName + "Enable")?.Value, out bool b) && b;
            if (!enabled) return;
            string caption = el.Element(fieldName + "Caption")?.Value;
            if (!string.IsNullOrWhiteSpace(caption)) lbl.Text = caption;
            pnl.Visibility = Visibility.Visible;
        }

        // ── Fill Group ComboBox ───────────────────────────────────────────────

        private void FillGroupComboBox()
        {
            try
            {
                var groups = _biz.Get_AllReserveGroup(UserSession.CustomerID);
                var list = (groups ?? Enumerable.Empty<ReserveGroup>())
                    .Select(g => new ReserveGroup
                    {
                        ReserveGroupID   = g.ReserveGroupID,
                        ReserveGroupName = g.ReserveGroupName
                    }).ToList();

                list.Insert(0, new ReserveGroup { ReserveGroupID = 0, ReserveGroupName = "-- Select Group --" });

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
                string msg = ClsCommon.LoadAlertMessage("ReserveVideoEdit", 28, "LoadingGroupError",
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
                    "ReserveVideoEdit", 38, "Category", UserSession.UserCaptions);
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
            catch (Exception ex) { _biz.LogError("FillCategoryComboBox: " + ex.Message); }
        }

        // ── Group selection changed (allows re-selecting a different group) ───

        private void cbGroup_SelectionChanged(object sender,
            System.Windows.Controls.SelectionChangedEventArgs e)
        {
            try
            {
                if (cbGroup.SelectedValue == null) return;
                int groupId = Convert.ToInt32(cbGroup.SelectedValue);
                if (groupId == 0) return;

                var obj = _biz.Get_ReserveGroupByID(groupId, UserSession.CustomerID);
                if (obj?.ReserveGroupName != null)
                {
                    txtGroupName1.Text   = obj.ReserveGroupName;
                    txtReason.Text       = obj.Reason;
                    txtReference.Text    = obj.ReferenceNo;
                    cbCategory.SelectedValue = obj.Category;
                    txtLocation.Text     = obj.Location;
                    txtCustomField1.Text = obj.CustomField1;
                    txtCustomField2.Text = obj.CustomField2;
                    txtCustomField3.Text = obj.CustomField3;
                    if (obj.Category != 0) cbCategory.SelectedValue = obj.Category;
                }
            }
            catch (Exception ex) { _biz.LogError("cbGroup_SelectionChanged: " + ex.Message); }
        }

        // ── Enable / disable all editable fields ─────────────────────────────

        private void SetAllFieldsEnabled(bool enabled)
        {
            var bg = enabled
                ? (Brush)SystemColors.WindowBrush
                : (Brush)new SolidColorBrush(Color.FromRgb(245, 245, 245));

            txtGroupName1.IsReadOnly  = !enabled;  txtGroupName1.Background  = bg;
            txtReason.IsReadOnly      = !enabled;  txtReason.Background      = bg;
            txtReference.IsReadOnly   = !enabled;  txtReference.Background   = bg;
            cbCategory.IsEnabled      = enabled;
            txtLocation.IsReadOnly    = !enabled;  txtLocation.Background    = bg;
            txtCustomField1.IsReadOnly = !enabled; txtCustomField1.Background = bg;
            txtCustomField2.IsReadOnly = !enabled; txtCustomField2.Background = bg;
            txtCustomField3.IsReadOnly = !enabled; txtCustomField3.Background = bg;
        }

        // ── Submit ────────────────────────────────────────────────────────────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                // Role gate re-checked here too — this window's opener (colEdit on
                // SearchReserveVideoView) is already gated on Update, but check again so
                // this can never persist a change for a role without Update on
                // SearchReserveVideo.
                if (!ClsRoleAccessControl.CanUpdate("SearchReserveVideo")) return;

                _reserveDetails.ReserveGroupID   = cbGroup.SelectedValue != null
                    ? Convert.ToInt32(cbGroup.SelectedValue) : 0;
                _reserveDetails.ReserveGroupName = txtGroupName1.Text.Trim();
                _reserveDetails.Reason           = txtReason.Text.Trim();
                _reserveDetails.ReferenceNo      = txtReference.Text.Trim();
                _reserveDetails.Category         = cbCategory.SelectedValue != null
                    ? Convert.ToInt32(cbCategory.SelectedValue) : 0;
                _reserveDetails.Location         = txtLocation.Text.Trim();
                _reserveDetails.CustomField1     = txtCustomField1.Text;
                _reserveDetails.CustomField2     = txtCustomField2.Text;
                _reserveDetails.CustomField3     = txtCustomField3.Text;
                _reserveDetails.UserID           = UserSession.UserID;
                _reserveDetails.CustomerID       = UserSession.CustomerID;
                _reserveDetails.FileID           = 0;  // editing group, not linking a file

                // Validate required fields
                if (string.IsNullOrWhiteSpace(_reserveDetails.ReserveGroupName) ||
                    string.IsNullOrWhiteSpace(_reserveDetails.Reason)           ||
                    string.IsNullOrWhiteSpace(_reserveDetails.ReferenceNo)      ||
                    string.IsNullOrWhiteSpace(_reserveDetails.Location)         ||
                    _reserveDetails.Category == 0)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReserveVideoEdit", 28, "AllRequiredFields",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg)
                            ? "Please fill all required fields (Group Name, Reason, Case #, Category, Location)."
                            : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool saved = _biz.SaveReserveGroup(_reserveDetails);
                if (saved)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReserveVideoEdit", 28, "ReserveGroupsaved",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Reserve group saved successfully." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                }

                // Log the edit action
                var log = new DeviceLog
                {
                    UserID    = UserSession.UserID,
                    LogType   = 34,
                    LogDate   = DateTime.Now,
                    LogNotes  = "Reserve Group Edited",
                    LogAction = "Reserve Group Edited",
                    FilePath  = string.Empty,
                    FileID    = 0
                };
                _biz.InsertDeviceLog(log);

                WasSaved     = true;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveVideoEditWindow Submit: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("ReserveVideoEdit", 28, "ReservingFileError",
                    UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(alertMsg) ? "Error: " : alertMsg + " ") + ex.Message,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; Close(); }
            catch (Exception ex) { _biz.LogError("ReserveVideoEditWindow Cancel: " + ex.Message); }
        }

        // ── Add Category ──────────────────────────────────────────────────────

        private void btnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            var popup = new AddTypePopupWindow(AegentConstants.Category) { Owner = this };
            popup.ShowDialog();
            _categoryFilterBox = null;
            FillCategoryComboBox();
        }

        // ── ComboBox filters ──────────────────────────────────────────────────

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
    }
}
