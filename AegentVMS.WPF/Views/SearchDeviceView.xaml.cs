using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;

namespace AegentVMS.WPF.Views
{
    internal class StatusComboItem
    {
        public string Name     { get; set; } = "";
        public bool?  Value    { get; set; }
        public override string ToString() => Name;
    }

    public partial class SearchDeviceView : System.Windows.Controls.UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private DataTable _fullResults;
        private int _currentPage = 1;
        private int _totalPages  = 1;
        private int _pageSize;

        public SearchDeviceView()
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
                dtpStartDate.SelectedDateTime = DateTime.Today;
                dtpEndDate.SelectedDateTime   = DateTime.Today.AddHours(23).AddMinutes(59).AddSeconds(59);

                var statusItems = new[]
                {
                    new StatusComboItem { Name = "All",      Value = null  },
                    new StatusComboItem { Name = "Active",   Value = true  },
                    new StatusComboItem { Name = "Inactive", Value = false }
                };
                cbStatus.ItemsSource   = statusItems;
                cbStatus.SelectedIndex = 0;

                // Role-based action visibility (single source: ClsRoleAccessControl).
                // Per the role spec: Issue Device stays visible whenever the module is
                // reachable (Enabled under Create, Disabled under Read); Receive only
                // has an Enabled state defined, so it's hidden without Create.
                ClsRoleAccessControl.ApplyActionVisibility(btnIssueDevice, "SearchDevice", RoleAction.Create, collapseWhenDenied: false);
                if (colReceiveDevice != null)
                    colReceiveDevice.Visibility = ClsRoleAccessControl.CanCreate("SearchDevice")
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                //SetStatus("Ready");
                LoadCaptions();
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchDeviceView Load: " + ex.Message);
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
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ManageDevice");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "ManageDevice", "FormManageDevice", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderSearchDevice != null)
                //    lblHeaderSearchDevice.Text = header;

                // CaptionType=32 — grid column headers
                FormatGridColumns();
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadCaptions (SearchDeviceView): " + ex.Message);
            }
        }

        /// <summary>
        /// Mirrors WinForms: ClsCommon.LoadDataGridViewHeaders(DeviceGridview, "ManageDevice", 32, "SearchDevice", ...)
        /// </summary>
        private void FormatGridColumns()
        {
            try
            {
                if (UserSession.UserCaptions == null || deviceGrid == null) return;
                ClsCommon.LoadDataGridViewHeadersWPF(
                    deviceGrid, "ManageDevice", 32, "SearchDevice", UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchDeviceView FormatGridColumns: " + ex.Message);
            }
        }

        // ── Alert message helpers ─────────────────────────────────────────────

        private string GetAlertMessage(string captionName, string englishFallback)
        {
            string alertCaption = "";
            string msg = ClsCommon.LoadAlertMessage("ManageDevice", 28, captionName,
                UserSession.UserCaptions, ref alertCaption);
            return string.IsNullOrWhiteSpace(msg) ? englishFallback : msg;
        }

        // ── Search ───────────────────────────────────────────────────────────

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                var statusItem = cbStatus.SelectedItem as StatusComboItem;

                var request = new DeviceUserSearchRequest
                {
                    DeviceName       = string.IsNullOrWhiteSpace(txtDeviceName.Text) ? null : txtDeviceName.Text.Trim(),
                    InternalNo       = string.IsNullOrWhiteSpace(txtInternalNo.Text) ? null : txtInternalNo.Text.Trim(),
                    DisplayDeviceID  = null,
                    IsActive         = statusItem?.Value,
                    StartDate        = dtpStartDate.SelectedDateTime,
                    EndDate          = dtpEndDate.SelectedDateTime,
                    CustomerID       = UserSession.CustomerID
                };

                //SetStatus("Searching...");
                DataTable results = _biz.SearchDevice(request);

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
                    // SetStatus("No records found.");
                  
                    alertMsg = ClsCommon.LoadAlertMessage("ManageDevice", 28, "btnSearch", UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchDeviceView Search: " + ex.Message);

                alertMsg = ClsCommon.LoadAlertMessage("ManageDevice", 28, "InformationbtnSearch", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);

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

            string pageDesc = ClsCommon.LoadDropDownDefaultValue("ManageDevice", 27, "lblPageDesc", UserSession.UserCaptions);
            string pageof = ClsCommon.LoadDropDownDefaultValue("ManageDevice", 27, "lblPageof", UserSession.UserCaptions);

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

        // ── Row actions ──────────────────────────────────────────────────────

        // ── Row styling: gray out rows where EndDate is set ─────────────────────

        private void deviceGrid_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            try
            {
                if (e.Row.Item is DataRowView drv)
                {
                    var endDateVal = drv.Row["EndDate"];
                    if (endDateVal != DBNull.Value && endDateVal != null)
                    {
                        // Gray background + black text so values are readable on light background
                        e.Row.Background = System.Windows.Media.Brushes.LightGray;
                        e.Row.Foreground = System.Windows.Media.Brushes.Black;
                    }
                    else
                    {
                        e.Row.Background = System.Windows.Media.Brushes.Transparent;
                        e.Row.Foreground = (System.Windows.Media.Brush)FindResource("TextPrimaryBrush");
                    }

                }
            }
            catch { /* non-fatal */ }
        }

        private void btnReceiveDevice_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not System.Windows.Controls.Button btn) return;
                var drv = btn.Tag as DataRowView;
                if (drv == null) return;

                // If EndDate already set → device already received (mirrors WinForms check)
                var endDateVal = drv.Row["EndDate"];
                if (endDateVal != DBNull.Value && endDateVal != null)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("ManageDevice", 28, "InfoError",
                        UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "This device has already been returned." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Build ReceiveDeviceInfo from row and open the window
                var info = new AegentVMS.WPF.Windows.ReceiveDeviceInfo
                {
                    DeviceUserID = drv.Row["DeviceUserID"] != DBNull.Value
                                    ? Convert.ToInt32(drv.Row["DeviceUserID"]) : (int?)null,
                    DeviceItemID = Convert.ToInt32(drv.Row["DeviceItemID"]),
                    DeviceName   = Convert.ToString(drv.Row["DeviceName"]  ?? ""),
                    UserID       = Convert.ToInt32(drv.Row["UserID"]),
                    IssuedTo     = Convert.ToString(drv.Row["IssuedTo"]    ?? ""),
                    InternalNo   = Convert.ToString(drv.Row["InternalNo"]  ?? ""),
                    StartDate    = Convert.ToDateTime(drv.Row["StartDate"])
                };

                var receiveWin = new AegentVMS.WPF.Windows.ReceiveDeviceWindow(info)
                {
                    Owner = Window.GetWindow(this)
                };

                bool? result = receiveWin.ShowDialog();
                if (result == true)
                    btnSearch_Click(sender, e);   // Refresh grid after receive
            }
            catch (Exception ex)
            {
                _biz.LogError("ReceiveDevice: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Issue Device ──────────────────────────────────�─────────────────────────────────────────────────────────

        private void btnIssueDevice_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var win = new AegentVMS.WPF.Windows.IssueDeviceWindow
                {
                    Owner = Window.GetWindow(this)
                };

                bool? result = win.ShowDialog();

                // Refresh grid after a successful issue
                if (result == true && win.WasIssued)
                    btnSearch_Click(sender, e);
            }
            catch (Exception ex)
            {
                _biz.LogError("IssueDevice: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void ClearForm()
        {
            if (txtDeviceName != null) txtDeviceName.Text = string.Empty;
            if (txtInternalNo != null) txtInternalNo.Text = string.Empty;
            if (dtpStartDate  != null) dtpStartDate.SelectedDateTime = null;
            if (dtpEndDate    != null) dtpEndDate.SelectedDateTime   = null;
            if (cbStatus      != null && cbStatus.Items.Count > 0) cbStatus.SelectedIndex = 0;
            if (deviceGrid!= null) deviceGrid.ItemsSource = null;
            if (pnlPaging != null) pnlPaging.Visibility   = Visibility.Collapsed;
            _fullResults = null;
           // SetStatus("Ready.");
        }

        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }
    }
}
