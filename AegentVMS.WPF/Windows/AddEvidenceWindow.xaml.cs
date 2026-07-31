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
using System.Xml.Linq;

namespace AegentVMS.WPF.Windows
{
    public partial class AddEvidenceWindow : Window
    {
        private readonly AegentBusinessAccess _biz;
        private List<Groups> _allCategories;
        private TextBox _filterBox;

        /// <summary>True when a new evidence group was successfully saved.</summary>
        public bool WasSaved { get; private set; }

        public AddEvidenceWindow()
        {
            InitializeComponent();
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
                FillCategoryComboBox();
                LoadSettings();

                // Role-based: Add Category (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnAddCategory, "SearchReserveVideo", RoleAction.Create);
            }
            catch (Exception ex)
            {
                _biz.LogError("AddEvidenceWindow Load: " + ex.Message);
                ModernAlert.Show("Error loading form: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ReserveGroupAdd");
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "ReserveGroupAdd", "FormReserveGroupAdd", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
                string tip = ClsCommon.LoadDropDownDefaultValue("ReserveGroupAdd", 38, "btnAddCategory", UserSession.UserCaptions);
                btnAddCategory.ToolTip = tip;
            }
            catch { /* non-fatal */ }
        }

        // ── Fill Category ComboBox ────────────────────────────────────────────

        private void FillCategoryComboBox()
        {
            try
            {
                int categoryType = Convert.ToInt32(AegentConstants.Category);
                var groups = _biz.GetGroupsByType(categoryType, UserSession.CustomerID);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "ReserveGroupAdd", 38, "Category", UserSession.UserCaptions);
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

        // ── Custom fields visibility (mirrors WinForms LoadSettings) ──────────

        private void LoadSettings()
        {
            pnlCustomField1.Visibility = Visibility.Collapsed;
            pnlCustomField2.Visibility = Visibility.Collapsed;
            pnlCustomField3.Visibility = Visibility.Collapsed;

            try
            {
                string raw = UserSession.CustomerKeyData;
                if (string.IsNullOrWhiteSpace(raw)) return;

                string dec = AegentCommonLibrary.ClsAegentCommon.GenerateLogo(raw, 2);
                if (string.IsNullOrWhiteSpace(dec)) return;

                var xml = XDocument.Parse(dec);
                var cf  = xml.Root?.Element("ServerDetails")?.Element("CustomFields");
                if (cf == null) return;

                ApplyCustomField(cf, "ReserveCustomField1", lblField1, pnlCustomField1);
                ApplyCustomField(cf, "ReserveCustomField2", lblField2, pnlCustomField2);
                ApplyCustomField(cf, "ReserveCustomField3", lblField3, pnlCustomField3);
            }
            catch (Exception ex) { _biz.LogError("LoadSettings: " + ex.Message); }
        }

        private static void ApplyCustomField(XElement cf, string key,
            System.Windows.Controls.TextBlock lbl,
            System.Windows.Controls.StackPanel pnl)
        {
            var el = cf.Element(key);
            if (el == null) return;
            bool enabled = bool.TryParse(el.Element(key + "Enable")?.Value, out bool b) && b;
            if (!enabled) return;
            string? caption = el.Element(key + "Caption")?.Value;
            if (!string.IsNullOrWhiteSpace(caption)) lbl.Text = caption;
            pnl.Visibility = Visibility.Visible;
        }

        // ── Add Category ──────────────────────────────────────────────────────

        private void btnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            string category = AegentConstants.Category;
            var popup = new AddTypePopupWindow(category) { Owner = this };
            popup.ShowDialog();
            _filterBox = null;
            FillCategoryComboBox();
        }

        // ── Category ComboBox filter ──────────────────────────────────────────

        private void OnCategoryDropDownOpened(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_filterBox == null)
                {
                    _filterBox = cbCategory.Template.FindName("PART_FilterBox", cbCategory) as TextBox;
                    if (_filterBox != null)
                        _filterBox.TextChanged += OnCategoryFilterChanged;
                }
                if (_filterBox != null)
                {
                    _filterBox.Text = "";
                    _filterBox.Focus();
                }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void OnCategoryDropDownClosed(object sender, EventArgs e)
        {
            var view = CollectionViewSource.GetDefaultView(cbCategory.ItemsSource);
            if (view != null) view.Filter = null;
            if (_filterBox != null) _filterBox.Text = "";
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

        // ── Submit ────────────────────────────────────────────────────────────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                // Role gate re-checked here too — this window's opener (btnAddReserve on
                // SearchReserveVideoView) is already gated on Create, but check again so
                // this can never persist a new evidence group for a role without Create
                // on SearchReserveVideo.
                if (!ClsRoleAccessControl.CanCreate("SearchReserveVideo")) return;

                // Duplicate name check
                var existing = _biz.Get_AllReserveGroup(UserSession.CustomerID);
                if (existing?.Any(d => d.ReserveGroupName.Equals(
                    txtGroupName.Text, StringComparison.OrdinalIgnoreCase)) == true)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "GroupNameExists",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Evidence title already exists." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int categoryId = cbCategory.SelectedValue != null
                    ? Convert.ToInt32(cbCategory.SelectedValue) : 0;

                // Required-field validation
                if (string.IsNullOrWhiteSpace(txtGroupName.Text)  ||
                    string.IsNullOrWhiteSpace(txtReason.Text)      ||
                    string.IsNullOrWhiteSpace(txtReference.Text)   ||
                    string.IsNullOrWhiteSpace(txtLocation.Text)    ||
                    categoryId == 0)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "FillRequiredFields",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg)
                            ? "Please fill all required fields (Evidence Title, Reason, Case #, Category, Location)."
                            : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var details = new ReserveGroupRequest
                {
                    ReserveGroupID   = 0,
                    ReserveGroupName = txtGroupName.Text.Trim(),
                    Reason           = txtReason.Text.Trim(),
                    ReferenceNo      = txtReference.Text.Trim(),
                    Category         = categoryId,
                    Location         = txtLocation.Text.Trim(),
                    CustomField1     = txtCustomField1.Text,
                    CustomField2     = txtCustomField2.Text,
                    CustomField3     = txtCustomField3.Text,
                    UserID           = UserSession.UserID,
                    CustomerID       = UserSession.CustomerID,
                    FileID           = 0,
                    FilePath         = string.Empty
                };

                bool saved = _biz.SaveReserveGroup(details);
                if (saved)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "ReserveGroupSaved",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Evidence saved successfully." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                }

                // Audit log
                _biz.InsertDeviceLog(new DeviceLog
                {
                    UserID    = UserSession.UserID,
                    LogType   = 34, // Reserve Video
                    LogDate   = DateTime.Now,
                    LogNotes  = "Reserve Group Added",
                    LogAction = "Reserve Group Added",
                    FilePath  = string.Empty,
                    FileID    = 0
                });

                WasSaved     = true;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _biz.LogError("AddEvidenceWindow Submit: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "ReservingFileError",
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
            catch (Exception ex) { _biz.LogError("AddEvidenceWindow Cancel: " + ex.Message); }
        }
    }
}
