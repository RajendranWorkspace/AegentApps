using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;

namespace AegentVMS.WPF.Views
{
    public partial class SearchLogView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private DataTable? _fullResults;
        private int _currentPage = 1;
        private int _totalPages  = 1;
        private int _pageSize => UserSession.GridPageSize > 0 ? UserSession.GridPageSize : 20;

        public SearchLogView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // From = start of today (12:00 AM), To = end of today (11:59 PM)
                if (FromDTP != null) FromDTP.SelectedDateTime = DateTime.Today.Date;
                if (ToDTP   != null) ToDTP.SelectedDateTime   = DateTime.Today.Date.AddHours(23).AddMinutes(59);

                LoadUsers();
                LoadDevices();
                LoadLogTypes();
                //SetStatus("Ready");
                LoadCaptions();
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchLogView Load: " + ex.Message);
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
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "SearchLog");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "SearchLog", "FormSearchLog", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderSearchLog != null)
                //    lblHeaderSearchLog.Text = header;

                // CaptionType=32 — grid column headers
                FormatGridColumns();
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadCaptions (SearchLogView): " + ex.Message);
            }
        }

        /// <summary>
        /// Mirrors WinForms: ClsCommon.LoadDataGridViewHeaders(DeviceGridview, "SearchLog", 32, "SearchLog", ...)
        /// </summary>
        private void FormatGridColumns()
        {
            try
            {
                if (UserSession.UserCaptions == null || DeviceGridview == null) return;
                ClsCommon.LoadDataGridViewHeadersWPF(
                    DeviceGridview, "SearchLog", 32, "SearchLog", UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchLogView FormatGridColumns: " + ex.Message);
            }
        }

        private void LoadUsers()
        {
            try
            {
                // Step 1 — exact WinForms pattern: GetUserDeviceDetails → distinct anonymous list
                var userDeviceDetails = _biz.GetUserDeviceDetails(UserSession.CustomerID, UserSession.UserID);
                var rawList = userDeviceDetails
                                  .Select(ud => new { ud.UserID, ud.FullName })
                                  .Distinct()
                                  .ToList();

                // Step 2 — project to ComboItem for WPF binding
                var list = rawList
                               .Select(ud => new ComboItem { Id = ud.UserID, Name = ud.FullName ?? "" })
                               .ToList();


                if (cbUser != null) { cbUser.ItemsSource = list; cbUser.SelectedIndex = 0; }
            }
            catch (Exception ex) { _biz.LogError("LoadUsers: " + ex.Message); }
        }

        private void LoadDevices()
        {
            try
            {
                var dt = _biz.GetDevicesByID(UserSession.CustomerID, UserSession.UserID);
                string devicePlaceholder = ClsCommon.LoadDropDownDefaultValue(
                    "SearchLog", 38, "Device", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(devicePlaceholder)) devicePlaceholder = "-- All Devices --";
                var list = new List<ComboItem> { new ComboItem { Id = 0, Name = devicePlaceholder } };
                if (dt != null)
                    foreach (DataRow row in dt.Rows)
                        list.Add(new ComboItem
                        {
                            Id   = row.IsNull("deviceitemid") ? 0 : Convert.ToInt32(row["deviceitemid"]),
                            Name = row.IsNull("devicename")   ? "" : Convert.ToString(row["devicename"]) ?? ""
                        });
                if (cbDevice != null) { cbDevice.ItemsSource = list; cbDevice.SelectedIndex = 0; }
            }
            catch (Exception ex) { _biz.LogError("LoadDevices: " + ex.Message); }
        }

        private void LoadLogTypes()
        {
            try
            {
                var entries = _biz.GetDictionaryEntryByCategory(AegentConstants.LogType);
                string logTypePlaceholder = ClsCommon.LoadDropDownDefaultValue(
                    "SearchLog", 38, "LogType", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(logTypePlaceholder)) logTypePlaceholder = "-- All Log Types --";
                var list = (entries ?? Enumerable.Empty<DictionaryEntry>())
                            .Select(en => new ComboItem { Id = en.DictionaryEntryID, Name = en.DictionaryEntryName ?? "" })
                            .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = logTypePlaceholder });
                if (cbLogType != null) { cbLogType.ItemsSource = list; cbLogType.SelectedIndex = 0; }
            }
            catch (Exception ex) { _biz.LogError("LoadLogTypes: " + ex.Message); }
        }

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                //SetStatus("Searching...");

                // Use SelectedItem (not SelectedValue) — ItemsSource is List<ComboItem>
                int logTypeId  = (cbLogType?.SelectedItem  as ComboItem)?.Id ?? 0;
                int deviceId   = (cbDevice?.SelectedItem   as ComboItem)?.Id ?? 0;
                int userId     = (cbUser?.SelectedItem     as ComboItem)?.Id ?? 0;

                var req = new DeviceLogSearchRequest
                {
                    FromDate     = FromDTP?.SelectedDateTime ?? DateTime.Today.Date,
                    ToDate       = ToDTP?.SelectedDateTime   ?? DateTime.Today.Date.AddHours(23).AddMinutes(59),
                    LogType      = logTypeId,
                    DeviceItemID = deviceId,
                    UserID       = userId
                };

                _fullResults = _biz.SearchLog(req);
                if (_fullResults != null && _fullResults.Rows.Count > 0)
                {
                    _totalPages  = (int)Math.Ceiling(_fullResults.Rows.Count / (double)_pageSize);
                    _currentPage = 1;
                    LoadPage();
                    if (pnlGrid != null) pnlGrid.Visibility = Visibility.Visible;
                    //SetStatus($"{_fullResults.Rows.Count} record(s) found.");
                }
                else
                {
                    if (DeviceGridview != null) DeviceGridview.ItemsSource = null;
                    if (pnlGrid        != null) pnlGrid.Visibility         = Visibility.Collapsed;
                    //SetStatus("No records found.");
                    ModernAlert.Show("No log records found for the selected criteria.",
                        "Search Log", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchLog btnSearch: " + ex.Message);
                //SetStatus("Error: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadPage()
        {
            if (_fullResults == null || DeviceGridview == null) return;

            int start = (_currentPage - 1) * _pageSize;
            int end   = Math.Min(start + _pageSize, _fullResults.Rows.Count);

            // Use DataTable page → DefaultView for [ColumnName] binding
            DataTable pageTable = _fullResults.Clone();
            for (int i = start; i < end; i++)
                pageTable.ImportRow(_fullResults.Rows[i]);

            DeviceGridview.ItemsSource = pageTable.DefaultView;
            string pageDesc = ClsCommon.LoadDropDownDefaultValue("SearchLog", 27, "lblPageDesc", UserSession.UserCaptions);
            string pageof = ClsCommon.LoadDropDownDefaultValue("SearchLog", 27, "lblPageof", UserSession.UserCaptions);

            if (lblPageInfo != null) lblPageInfo.Text = pageDesc + " " + _currentPage + " " + pageof + " " + _totalPages;

            //if (lblPageInfo != null) lblPageInfo.Text = $"Page {_currentPage} of {_totalPages}";
            if (btnFirst != null) btnFirst.IsEnabled = _currentPage > 1;
            if (btnPrev  != null) btnPrev.IsEnabled  = _currentPage > 1;
            if (btnNext  != null) btnNext.IsEnabled  = _currentPage < _totalPages;
            if (btnLast  != null) btnLast.IsEnabled  = _currentPage < _totalPages;
        }

        private void btnPrev_Click(object sender, RoutedEventArgs e)  { if (_currentPage > 1) { _currentPage--; LoadPage(); } }
        private void btnNext_Click(object sender, RoutedEventArgs e)  { if (_currentPage < _totalPages) { _currentPage++; LoadPage(); } }
        private void btnFirst_Click(object sender, RoutedEventArgs e) { _currentPage = 1; LoadPage(); }
        private void btnLast_Click(object sender, RoutedEventArgs e)  { _currentPage = _totalPages; LoadPage(); }
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void ClearForm()
        {
            if (FromDTP != null) FromDTP.SelectedDateTime = DateTime.Today.Date;
            if (ToDTP   != null) ToDTP.SelectedDateTime   = DateTime.Today.Date.AddHours(23).AddMinutes(59);
            if (cbDevice   != null && cbDevice.Items.Count   > 0) cbDevice.SelectedIndex   = 0;
            if (cbLogType  != null && cbLogType.Items.Count  > 0) cbLogType.SelectedIndex  = 0;
            if (cbUser     != null && cbUser.Items.Count     > 0) cbUser.SelectedIndex     = 0;
            if (DeviceGridview != null) DeviceGridview.ItemsSource = null;
            if (pnlGrid        != null) pnlGrid.Visibility        = Visibility.Collapsed;
            _fullResults = null;
            //SetStatus("Ready.");
        }

        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }
    }
}
