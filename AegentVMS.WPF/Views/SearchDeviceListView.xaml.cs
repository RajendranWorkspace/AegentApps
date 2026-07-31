using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;          // MainWindow — explicit to avoid System.Windows ambiguity
using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;

namespace AegentVMS.WPF.Views
{
    // ComboItem is defined in DeviceRegistrationView.xaml.cs for this namespace.
    // Reuse it — no redeclaration needed.

    public partial class SearchDeviceListView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private DataTable _fullResults;
        private int _currentPage = 1;
        private int _totalPages  = 1;
        private int _pageSize;

        public SearchDeviceListView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
            _pageSize = UserSession.GridPageSize > 0 ? UserSession.GridPageSize : 20;
        }

        // ── Startup ──────────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                dtpStartDate.SelectedDateTime = DateTime.Today.AddYears(-1).Date;            // 12:00 AM
                dtpEndDate.SelectedDateTime   = DateTime.Today.Date.AddHours(23).AddMinutes(59); // 11:59 PM

                LoadDeviceTypeCombo();
                FillGroupComboBox();

                // Role-based action visibility (single source: ClsRoleAccessControl)
                if (colEdit != null)
                    colEdit.Visibility = ClsRoleAccessControl.CanUpdate("SearchDeviceList")
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                //SetStatus("Ready");
                LoadCaptions();
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchDeviceListView Load: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "SearchDeviceList");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "SearchDeviceList", "FormSearchDeviceList", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderSearchDevice != null)
                //    lblHeaderSearchDevice.Text = header;

                // CaptionType=32 — grid column headers
                FormatGridColumns();
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadCaptions (SearchDeviceListView): " + ex.Message);
            }
        }

        /// <summary>
        /// Mirrors WinForms: ClsCommon.LoadDataGridViewHeaders(DeviceGridview, "SearchDeviceList", 32, "SearchDevice", ...)
        /// </summary>
        private void FormatGridColumns()
        {
            try
            {
                if (UserSession.UserCaptions == null || deviceGrid == null) return;
                ClsCommon.LoadDataGridViewHeadersWPF(
                    deviceGrid, "SearchDeviceList", 32, "SearchDevice", UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchDeviceListView FormatGridColumns: " + ex.Message);
            }
        }

        // ── Alert message helpers ─────────────────────────────────────────────

        private string GetAlertMessage(string captionName, string englishFallback)
        {
            string alertCaption = "";
            string msg = ClsCommon.LoadAlertMessage("SearchDeviceList", 28, captionName,
                UserSession.UserCaptions, ref alertCaption);
            return string.IsNullOrWhiteSpace(msg) ? englishFallback : msg;
        }

        private void LoadDeviceTypeCombo()
        {
            try
            {
                var entries = _biz.GetDictionaryEntryByCategory(AegentConstants.DeviceType);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "SearchDeviceList", 38, "DeviceType", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Device Type --";
                var list = (entries ?? Enumerable.Empty<DictionaryEntry>())
                    .Select(en => new ComboItem { Id = en.DictionaryEntryID, Name = en.DictionaryEntryName ?? "" })
                    .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                cbDeviceType.ItemsSource   = list;
                cbDeviceType.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadDeviceTypeCombo: " + ex.Message);
            }
        }

        private void FillGroupComboBox()
        {
            try
            {
                int groupType = Convert.ToInt32(AegentConstants.DeviceGroup);
                var groups = _biz.GetGroupsByType(groupType, UserSession.CustomerID);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "SearchDeviceList", 38, "DeviceGroup", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Group --";
                var list = (groups ?? Enumerable.Empty<Groups>())
                    .Select(g => new ComboItem { Id = g.GroupID, Name = g.GroupName ?? "" })
                    .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                cbGroup.ItemsSource   = list;
                cbGroup.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                _biz.LogError("FillGroupComboBox: " + ex.Message);
            }
        }

        // ── Search ───────────────────────────────────────────────────────────

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var groupItem      = cbGroup.SelectedItem      as ComboItem;
                var deviceTypeItem = cbDeviceType.SelectedItem as ComboItem;

                var request = new DeviceListSearchRequest
                {
                    DeviceGroupID = groupItem?.Id      ?? 0,
                    DeviceTypeID  = deviceTypeItem?.Id ?? 0,
                    DeviceName    = string.IsNullOrWhiteSpace(txtDeviceName.Text) ? null : txtDeviceName.Text.Trim(),
                    InternalID    = string.IsNullOrWhiteSpace(txtInternalID.Text) ? null : txtInternalID.Text.Trim(),
                    StartDate     = dtpStartDate.SelectedDateTime,
                    EndDate       = dtpEndDate.SelectedDateTime,
                    CustomerID    = UserSession.CustomerID
                };

                //SetStatus("Searching...");
                DataTable results = _biz.SearchDeviceList(request);

                if (results != null && results.Rows.Count > 0)
                {
                    _fullResults = results;
                    _totalPages  = (int)Math.Ceiling(_fullResults.Rows.Count / (double)_pageSize);
                    _currentPage = 1;
                    LoadPage(1);
                    pnlGrid.Visibility   = Visibility.Visible;
                    pnlPaging.Visibility = Visibility.Visible;
                    //SetStatus($"{results.Rows.Count} record(s) found.");
                }
                else
                {
                    _fullResults = null;
                    pnlGrid.Visibility   = Visibility.Collapsed;
                    pnlPaging.Visibility = Visibility.Collapsed;
                    deviceGrid.ItemsSource = null;
                    //SetStatus("No records found.");
                    ModernAlert.Show(GetAlertMessage("btnSearch", "No records found."),
                        "Search", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchDeviceListView Search: " + ex.Message);
                //SetStatus("Search error.");
                ModernAlert.Show(GetAlertMessage("btnSearch", "Error searching: ") + ex.Message,
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Pagination ───────────────────────────────────────────────────────

        private void LoadPage(int pageNumber)
        {
            if (_fullResults == null || _fullResults.Rows.Count == 0) return;

            int start = (pageNumber - 1) * _pageSize;
            int end   = Math.Min(start + _pageSize, _fullResults.Rows.Count);

            var page = _fullResults.Clone();
            for (int i = start; i < end; i++)
                page.ImportRow(_fullResults.Rows[i]);

            deviceGrid.ItemsSource = page.DefaultView;
            string pageDesc = ClsCommon.LoadDropDownDefaultValue("SearchDeviceList", 27, "lblPageDesc", UserSession.UserCaptions);
            string pageof = ClsCommon.LoadDropDownDefaultValue("SearchDeviceList", 27, "lblPageof", UserSession.UserCaptions);

            if (lblPageInfo != null) lblPageInfo.Text = pageDesc + " " + _currentPage + " " + pageof + " " + _totalPages;
            //lblPageInfo.Text   = $"Page {_currentPage} of {_totalPages}";
            btnFirst.IsEnabled = _currentPage > 1;
            btnPrev.IsEnabled  = _currentPage > 1;
            btnNext.IsEnabled  = _currentPage < _totalPages;
            btnLast.IsEnabled  = _currentPage < _totalPages;
        }

        private void btnFirst_Click(object sender, RoutedEventArgs e)
        {
            _currentPage = 1; LoadPage(_currentPage);
        }

        private void btnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1) { _currentPage--; LoadPage(_currentPage); }
        }

        private void btnNext_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage < _totalPages) { _currentPage++; LoadPage(_currentPage); }
        }

        private void btnLast_Click(object sender, RoutedEventArgs e)
        {
            _currentPage = _totalPages; LoadPage(_currentPage);
        }

        // ── Row actions ─�─────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void ClearForm()
        {
            if (txtDeviceName  != null) txtDeviceName.Text  = string.Empty;
            if (txtInternalID  != null) txtInternalID.Text  = string.Empty;
            if (cbDeviceType   != null && cbDeviceType.Items.Count  > 0) cbDeviceType.SelectedIndex  = 0;
            if (cbGroup  != null && cbGroup.Items.Count > 0) cbGroup.SelectedIndex = 0;
            if (deviceGrid != null) deviceGrid.ItemsSource = null;
            if (pnlPaging  != null) pnlPaging.Visibility   = Visibility.Collapsed;
            _fullResults = null;
           // SetStatus("Ready.");
        }

        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }

        private void btnEditDevice_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            try
            {
                if (sender is not System.Windows.Controls.Button btn) return;

                // Read deviceItemID from the row's DataContext (DataRowView).
                // The get_devicelist stored proc returns "deviceitemid" (all lowercase).
                int deviceItemID = 0;
                if (btn.DataContext is System.Data.DataRowView row)
                    deviceItemID = Convert.ToInt32(row["deviceitemid"]);

                if (deviceItemID <= 0)
                {
                    ModernAlert.Show("Could not determine device ID. Please try again.", "Validation",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    return;
                }

                // Open DeviceRegistration as a dialog popup — mirrors WinForms:
                // DeviceRegistration editDeviceForm = new DeviceRegistration("EditDevice", deviceItemID, "", "");
                // editDeviceForm.ShowDialog();
                OpenEditDeviceDialog(deviceItemID);
            }
            catch (Exception ex)
            {
                _biz.LogError($"btnEditDevice_Click: {ex.Message}");
                ModernAlert.Show("Error opening device editor: " + ex.Message, "Error",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        private void OpenEditDeviceDialog(int deviceItemID)
        {
            // Host DeviceRegistrationView inside a modal Window dialog
            // "SearchDeviceList" so the popup's Submit button is gated on Device
            // List's own Update permission, not DeviceRegistration's.
            var editView = new DeviceRegistrationView("EditDevice", deviceItemID, "SearchDeviceList");
         
            string headervalue = ClsCommon.LoadFormHeaderValue("EditDevice", 39, "FormEditDevice", UserSession.UserCaptions);
            var dialog = new System.Windows.Window
            {
                Title                   = headervalue,
                Width                   = 1200,
                Height                  = 720,
                MinWidth                = 1100,
                MinHeight               = 600,
                WindowStartupLocation   = System.Windows.WindowStartupLocation.CenterOwner,
                Owner                   = System.Windows.Window.GetWindow(this),
                ResizeMode              = System.Windows.ResizeMode.CanResizeWithGrip,
                ShowInTaskbar           = false,
                Background              = (System.Windows.Media.Brush)
                                          System.Windows.Application.Current.Resources["PrimaryBgBrush"],
                Content                 = editView
            };

            // Close dialog when save or cancel completes inside the view.
            editView.SaveCompleted += (_, __) => dialog.Close();

            dialog.ShowDialog();

            // Refresh grid after edit so changes are reflected
            //SetStatus("Edit complete. Run Search again to see updated data.");
        }
    }
}
