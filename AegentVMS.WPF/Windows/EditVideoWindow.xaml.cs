using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Views;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Xml.Linq;

namespace AegentVMS.WPF.Windows
{
    public partial class EditVideoWindow : Window
    {
        // Set this before calling ShowDialog()
        public int FileID { get; set; }

        // True when the record was successfully updated (caller can reload grid)
        public bool WasUpdated { get; private set; }

        private readonly AegentBusinessAccess _biz;
        private List<Tag> _allTags;
        private TextBox _filterBox;

        public EditVideoWindow()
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
                LoadSettings();
                FillTagComboBox();
                LoadVideoDetails();

                // Role-based: Add Tag — per the role spec this stays visible whenever
                // the video can be viewed, only its enabled state depends on Create.
                ClsRoleAccessControl.ApplyActionVisibility(btnAddTag, "SearchVideo", RoleAction.Create, collapseWhenDenied: false);
            }
            catch (Exception ex)
            {
                _biz.LogError("EditVideoWindow Load: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "LoadingVideoDetails",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error loading video details: " + ex.Message;
                if (string.IsNullOrWhiteSpace(cap)) cap = "Error";
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "EditVideoForm");
                string tip = ClsCommon.LoadDropDownDefaultValue("EditVideoForm", 38, "btnAddTag", UserSession.UserCaptions);
                btnAddTag.ToolTip = tip;

                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "EditVideoForm", "FormEditVideoForm", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
            }
            catch { /* non-fatal */ }
        }

        // ── Custom fields visibility (mirrors WinForms LoadSettings) ──────────

        private void LoadSettings()
        {
            // Hide all custom field panels by default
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

                ApplyCustomField(customFields, "DeviceCustomField1", lblCustomField1, pnlCustomField1);
                ApplyCustomField(customFields, "DeviceCustomField2", lblCustomField2, pnlCustomField2);
                ApplyCustomField(customFields, "DeviceCustomField3", lblCustomField3, pnlCustomField3);
            }
            catch (Exception ex)
            {
                _biz.LogError("EditVideoWindow LoadSettings: " + ex.Message);
            }
        }

        private static void ApplyCustomField(XElement customFields, string fieldName,
            System.Windows.Controls.TextBlock lbl, System.Windows.Controls.StackPanel pnl)
        {
            var el = customFields.Element(fieldName);
            if (el == null) return;

            string enableKey = fieldName + "Enable";
            bool isEnabled = bool.TryParse(el.Element(enableKey)?.Value, out bool b) && b;
            if (!isEnabled) return;

            string caption = el.Element(fieldName + "Caption")?.Value;
            if (!string.IsNullOrWhiteSpace(caption))
                lbl.Text = caption;

            pnl.Visibility = Visibility.Visible;
        }

        // ── Fill Tag ComboBox ─────────────────────────────────────────────────
        private void SetButtonTip(System.Windows.Controls.Button btn, string captionName)
        {
            string tip = ClsCommon.LoadDropDownDefaultValue("EditVideoForm", 38, captionName, UserSession.UserCaptions);
            if (!string.IsNullOrWhiteSpace(tip))
                btn.ToolTip = tip;
        }
        private void FillTagComboBox()
        {
            try
            {
                List<Tag> tags = _biz.GetFileTags(UserSession.CustomerID);

                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "EditVideoForm", 38, "Tag", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Tag --";

                tags.Insert(0, new Tag { TagID = 0, TagDesc = placeholder });

                _allTags = tags;
                cbTag.ItemsSource       = _allTags;
                cbTag.SelectedValuePath = "TagID";
                cbTag.SelectedIndex     = 0;

                cbTag.DropDownOpened -= OnTagDropDownOpened;
                cbTag.DropDownOpened += OnTagDropDownOpened;
                cbTag.DropDownClosed -= OnTagDropDownClosed;
                cbTag.DropDownClosed += OnTagDropDownClosed;
            }
            catch (Exception ex)
            {
                _biz.LogError("EditVideoWindow FillTagComboBox: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "LoadingTags",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error loading tags: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Load existing video details ───────────────────────────────────────

        private void LoadVideoDetails()
        {
            VideoDetails details = _biz.GetVideoDetails(FileID);
            if (details == null) return;

            txtFileName.Text   = details.FileName  ?? string.Empty;
            txtFilePath.Text   = details.FilePath  ?? string.Empty;
            txtCustomField1.Text = details.CustomField1 ?? string.Empty;
            txtCustomField2.Text = details.CustomField2 ?? string.Empty;
            txtCustomField3.Text = details.CustomField3 ?? string.Empty;

            // Select the tag that was previously saved
            if (details.TagID > 0)
                cbTag.SelectedValue = details.TagID;
        }

        // ── Submit ────────────────────────────────────────────────────────────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Role gate re-checked here too — this window's opener (colEdit on
                // SearchVideoView) is already gated on Update, but check again so this
                // can never persist a change for a role without Update on SearchVideo.
                if (!ClsRoleAccessControl.CanUpdate("SearchVideo")) return;

                // Validate tag selection
                //if (cbTag.SelectedValue == null || Convert.ToInt32(cbTag.SelectedValue) == 0)
                //{
                //    ModernAlert.Show("Please select a Tag.", "Validation",
                //        MessageBoxButton.OK, MessageBoxImage.Warning);
                //    return;
                //}

                var videoDetails = new VideoDetails
                {
                    FileID       = this.FileID,
                    TagID        = Convert.ToInt32(cbTag.SelectedValue),
                    CustomField1 = txtCustomField1.Text,
                    CustomField2 = txtCustomField2.Text,
                    CustomField3 = txtCustomField3.Text
                };

                bool ok = _biz.UpdateVideoDetails(videoDetails);
                if (ok)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "VideoUpdated",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Video details updated successfully.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Success";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);

                    WasUpdated   = true;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "VideoFailed",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Failed to update video details.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Error";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("EditVideoWindow Submit: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // ── Add Tag ───────────────────────────────────────────────────────────

        private void btnAddTag_Click(object sender, RoutedEventArgs e)
        {
            string tagType = AegentConstants.TagType;
            var popup = new AddTypePopupWindow(tagType) { Owner = this };
            popup.ShowDialog();

            _filterBox = null; // reset so it re-binds after refresh
            FillTagComboBox();
        }

        // ── Tag ComboBox filter ───────────────────────────────────────────────

        private void OnTagDropDownOpened(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_filterBox == null)
                {
                    _filterBox = cbTag.Template.FindName("PART_FilterBox", cbTag) as TextBox;
                    if (_filterBox != null)
                        _filterBox.TextChanged += OnTagFilterChanged;
                }
                if (_filterBox != null)
                {
                    _filterBox.Text = "";
                    _filterBox.Focus();
                }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void OnTagDropDownClosed(object sender, EventArgs e)
        {
            var view = CollectionViewSource.GetDefaultView(cbTag.ItemsSource);
            if (view != null) view.Filter = null;
            if (_filterBox != null) _filterBox.Text = "";
        }

        private void OnTagFilterChanged(object sender, TextChangedEventArgs e)
        {
            string text = ((TextBox)sender).Text.Trim();
            var view = CollectionViewSource.GetDefaultView(cbTag.ItemsSource);
            if (view == null) return;

            view.Filter = string.IsNullOrEmpty(text)
                ? (Predicate<object>)null
                : o => o is Tag t && t.TagDesc.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
