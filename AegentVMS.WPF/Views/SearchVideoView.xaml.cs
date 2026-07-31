using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System.Runtime.InteropServices;

namespace AegentVMS.WPF.Views
{
    internal class VideoComboItem
    {
        public int DeviceItemID { get; set; }
        public string DeviceName { get; set; } = "";
        public override string ToString() => DeviceName;
    }

    public partial class SearchVideoView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private DataTable? _fullResults;
        private DataTable? _pageTable;
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _pageSize => UserSession.GridPageSize > 0 ? UserSession.GridPageSize : 20;

        // Bound from each grid row's "Redact" Button.IsEnabled
        // (see XAML: {Binding ElementName=root, Path=CanCreateSearchVideo}). These
        // controls stay visible per the role spec — only their enabled state toggles.
        public bool CanCreateSearchVideo => ClsRoleAccessControl.CanCreate("SearchVideo");

        /// <summary>
        /// Enabled state of the grid's Evidence action (bound from the Evidence column's
        /// Button.IsEnabled in the XAML).
        ///
        /// Evidence is reachable with EITHER permission, because the form behind it serves
        /// two different jobs:
        ///   • Create — draft a brand new evidence record and attach it to this video.
        ///   • Update — attach one of the ALREADY drafted evidence records to this video,
        ///     with every evidence detail shown read-only (see ReserveVideoWindow).
        /// With Read alone the button stays visible but greyed out, matching the role spec's
        /// explicit Enabled/Disabled pair for this action.
        /// </summary>
        public bool CanUseEvidenceSearchVideo =>
            ClsRoleAccessControl.CanCreate("SearchVideo") ||
            ClsRoleAccessControl.CanUpdate("SearchVideo");

        public SearchVideoView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dtpDateFrom != null) dtpDateFrom.SelectedDateTime = DateTime.Today.Date;
                if (dtpDateTo != null) dtpDateTo.SelectedDateTime = DateTime.Today.Date.AddHours(23).AddMinutes(59);

                LoadDeviceCombo();

                // Apply caption-table headers to the grid
                FormatGridColumns();

                // Role-based: Delete/Edit/Notes/Evidence/Redact columns
                ApplyDeleteVisibility();

                // Load all captions + page header from database
                LoadCaptions();
                LoadCustomFields();
                //SetStatus("Ready");
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchVideoView Load: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }


        /// <summary>
        /// Mirrors WinForms FormatGridColumns / LoadDataGridViewHeaders.
        /// Applies captions (header text, width, visibility, read-only) from the
        /// caption table to the WPF DataGrid using CaptionType 32.
        /// </summary>
        private void FormatGridColumns()
        {
            try
            {
                if (UserSession.UserCaptions == null || videoGrid == null) return;
                ClsCommon.LoadDataGridViewHeadersWPF(
                    videoGrid,
                    "SearchVideos",
                    32,
                    "SearchVideos",
                    UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchVideoView FormatGridColumns: " + ex.Message);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────
        // Mirrors: ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchVideos")
        //      and ClsCommon.LoadFormHeaderValue("SearchVideos", 39, "FormSearchVideos", ...)

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "SearchVideos");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "SearchVideos", "FormSearchVideos", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderSearchVideos != null)
                //    lblHeaderSearchVideos.Text = header;
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchVideoView LoadCaptions: " + ex.Message);
            }
        }

        // ── Device combo ──────────────────────────────────────────────────────

        private void LoadDeviceCombo()
        {
            try
            {
                List<VideoComboItem> list;
                try
                {
                    var devices = _biz.GetDevices(UserSession.CustomerID, UserSession.UserID);
                    list = (devices ?? Enumerable.Empty<DeviceDetails>())
                        .Select(d => new VideoComboItem { DeviceItemID = d.DeviceItemID, DeviceName = d.DeviceName ?? "" })
                        .GroupBy(d => d.DeviceItemID)
                        .Select(g => g.First())
                        .ToList();
                }
                catch
                {
                    list = new List<VideoComboItem>();
                    var dt = _biz.GetDevicesByID(UserSession.CustomerID, UserSession.UserID);
                    if (dt != null)
                        foreach (DataRow r in dt.Rows)
                            list.Add(new VideoComboItem
                            {
                                DeviceItemID = r.IsNull("deviceitemid") ? 0 : Convert.ToInt32(r["deviceitemid"]),
                                DeviceName = r.IsNull("devicename") ? "" : Convert.ToString(r["devicename"]) ?? ""
                            });
                }

                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "SearchVideos", 38, "Device", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- All Devices --";

                // Multi-select: no placeholder item — nothing checked means "all devices".
                var options = list
                    .Select(d => new MultiSelectOption { Value = d.DeviceItemID, Text = d.DeviceName })
                    .ToList();
                if (cbDevice != null)
                {
                    cbDevice.AllItemsText = placeholder;
                    cbDevice.ItemsSource = options;
                }

                //if (list.Count <= 1)
                //SetStatus($"No devices found (CustomerID={UserSession.CustomerID})");
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadDeviceCombo: " + ex.Message);
                //SetStatus("Device load error: " + ex.Message);
            }
        }

        // ── Custom fields ─────────────────────────────────────────────────────

        private void LoadCustomFields()
        {
            try
            {
                string settingsData = UserSession.CustomerKeyData;
                if (string.IsNullOrWhiteSpace(settingsData)) return;

                string decrypted = AegentCommonLibrary.ClsAegentCommon.GenerateLogo(settingsData, 2);
                if (string.IsNullOrWhiteSpace(decrypted)) return;

                XDocument xml = XDocument.Parse(decrypted);
                var customFields = xml.Root?.Element("ServerDetails")?.Element("CustomFields");
                if (customFields == null) return;

                ApplyCustomField(customFields, "DeviceCustomField1", lblCustomField1, txtCustomField1, pnlCustomField1);
                ApplyCustomField(customFields, "DeviceCustomField2", lblCustomField2, txtCustomField2, pnlCustomField2);
                ApplyCustomField(customFields, "DeviceCustomField3", lblCustomField3, txtCustomField3, pnlCustomField3);
            }
            catch (Exception ex) { _biz.LogError("LoadCustomFields: " + ex.Message); }
        }

        private static void ApplyCustomField(XElement customFields, string fieldName,
            TextBlock? lbl, TextBox? txt, StackPanel? pnl)
        {
            if (lbl == null || txt == null || pnl == null) return;
            var el = customFields.Element(fieldName);
            if (el == null) return;
            bool include = bool.TryParse(el.Element(fieldName + "IncludeInSearch")?.Value, out bool b) && b;
            if (!include) return;
            lbl.Text = el.Element(fieldName + "Caption")?.Value ?? fieldName;
            pnl.Visibility = Visibility.Visible;
        }

        // ── Search ────────────────────────────────────────────────────────────

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dtpDateFrom?.SelectedDateTime == null || dtpDateTo?.SelectedDateTime == null)
                {
                    string valCap = string.Empty;
                    string valMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "LoadingVideoData",
                        UserSession.UserCaptions, ref valCap);
                    if (string.IsNullOrWhiteSpace(valMsg)) valMsg = "Please select both Date From and Date To.";
                    if (string.IsNullOrWhiteSpace(valCap)) valCap = "Validation";
                    ModernAlert.Show(valMsg, valCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Multi-select: comma-separated device IDs (empty = all devices),
                // passed straight through to the stored procedure / API.
                string selectedDeviceIds = string.Join(",",
                    (cbDevice?.CheckedValues ?? Enumerable.Empty<object?>())
                    .OfType<int>().Where(id => id > 0).Distinct());

                var request = new SearchVideoRequest
                {
                    DateFrom = dtpDateFrom.SelectedDateTime,
                    DateTo = dtpDateTo.SelectedDateTime,
                    //DeviceItemID = cbDevice.SelectedValue as int?,
                    DeviceItemIDs = selectedDeviceIds,
                    UserID = UserSession.UserID,
                    FileName = string.IsNullOrWhiteSpace(txtFilename?.Text) ? null : txtFilename.Text.Trim(),
                    Tag = string.IsNullOrWhiteSpace(txtTag?.Text) ? null : txtTag.Text.Trim(),
                    CustomField1 = txtCustomField1?.Text ?? "",
                    CustomField2 = txtCustomField2?.Text ?? "",
                    CustomField3 = txtCustomField3?.Text ?? "",
                    SearchLiveRecord = chkSearchLiveRecord?.IsChecked == true
                };

                //SetStatus("Searching...");
                DataTable? results = _biz.SearchUserDeviceFileDetails(request);

                // Mirror WinForms: convert IsReserve to bool column
                if (results != null && results.Columns.Contains("IsReserve"))
                {
                    var col = results.Columns.Add("IsReserve_Bool", typeof(bool));
                    foreach (DataRow row in results.Rows)
                        row[col] = Convert.ToBoolean(row["IsReserve"] ?? false);
                    results.Columns.Remove("IsReserve");
                    col.ColumnName = "IsReserve";
                }

                if (results != null && results.Rows.Count > 0)
                {
                    _fullResults = results;
                    _totalPages = (int)Math.Ceiling(_fullResults.Rows.Count / (double)_pageSize);
                    _currentPage = 1;
                    LoadPage(1);
                    if (pnlGrid != null) pnlGrid.Visibility = Visibility.Visible;
                    if (pnlPaging != null) pnlPaging.Visibility = Visibility.Visible;
                    //SetStatus($"{results.Rows.Count} record(s) found.");
                }
                else
                {
                    _fullResults = null;
                    if (pnlGrid != null) pnlGrid.Visibility = Visibility.Collapsed;
                    if (pnlPaging != null) pnlPaging.Visibility = Visibility.Collapsed;
                    if (videoGrid != null) videoGrid.ItemsSource = null;
                    string alertCap = string.Empty;
                    string alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "NoDataAvailable", UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchVideo Search: " + ex.Message);
                //SetStatus("Search error: " + ex.Message);
                string alertCap = string.Empty;
                string alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "SearchRequestError",
                    UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error searching videos: " + ex.Message;
                if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Error";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Pagination ────────────────────────────────────────────────────────

        private void LoadPage(int pageNumber)
        {
            if (_fullResults == null || videoGrid == null) return;

            int start = (pageNumber - 1) * _pageSize;
            int end = Math.Min(start + _pageSize, _fullResults.Rows.Count);

            _pageTable = _fullResults.Clone();
            for (int i = start; i < end; i++)
                _pageTable.ImportRow(_fullResults.Rows[i]);

            videoGrid.ItemsSource = _pageTable.DefaultView;

            ApplyRowStyling();
            ApplyDeleteVisibility();
            string pageDesc = ClsCommon.LoadDropDownDefaultValue("SearchVideos", 27, "lblPageDesc", UserSession.UserCaptions);
            string pageof = ClsCommon.LoadDropDownDefaultValue("SearchVideos", 27, "lblPageof", UserSession.UserCaptions);

            if (lblPageInfo != null) lblPageInfo.Text = pageDesc + " " + _currentPage + " " + pageof + " " + _totalPages;
            //if (lblPageSizeValue != null) lblPageSizeValue.Text = _pageSize.ToString();
            if (btnFirst != null) btnFirst.IsEnabled = _currentPage > 1;
            if (btnPrev != null) btnPrev.IsEnabled = _currentPage > 1;
            if (btnNext != null) btnNext.IsEnabled = _currentPage < _totalPages;
            if (btnLast != null) btnLast.IsEnabled = _currentPage < _totalPages;
        }

        // Mirror WinForms: red row for filenames starting with "E"
        private void ApplyRowStyling()
        {
            if (videoGrid == null || _pageTable == null) return;
            videoGrid.UpdateLayout();
            foreach (var item in videoGrid.Items)
            {
                if (item is DataRowView drv)
                {
                    string fn = Convert.ToString(drv.Row["FileName"] ?? "") ?? "";
                    var row = videoGrid.ItemContainerGenerator.ContainerFromItem(item) as DataGridRow;
                    if (row == null) continue;

                    if (!string.IsNullOrEmpty(fn) && fn.StartsWith("E", StringComparison.Ordinal))
                    {
                        row.Background = new SolidColorBrush(Color.FromRgb(180, 30, 30));
                        row.Foreground = Brushes.White;
                    }
                    else
                    {
                        row.Background = Brushes.Transparent;
                        row.Foreground = (System.Windows.Media.Brush)FindResource("TextPrimaryBrush");
                    }
                }
            }
        }

        // Role-based column visibility (via ClsRoleAccessControl — the single place
        // that decides what a user can see/do in this module). Per the Sheet2 role
        // spec: Edit/Delete only have an "Enabled" state defined for them, so they're
        // hidden outright without the right permission. "Add New Evidence" and
        // "Redact" have BOTH an Enabled (Create) and Disabled (Read) state defined —
        // those stay visible and are greyed out instead (see CanCreateSearchVideo,
        // bound from each row's Button.IsEnabled in the XAML). Notes opens Add Notes,
        // which creates a new note record, so it follows Create — its own per-row
        // IsReserve DataTrigger still applies on top of this column-level gate.
        private void ApplyDeleteVisibility()
        {
            if (colDelete != null)
                colDelete.Visibility = ClsRoleAccessControl.CanDelete("SearchVideo")
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            if (colEdit != null)
                colEdit.Visibility = ClsRoleAccessControl.CanUpdate("SearchVideo")
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            //if (colNotes != null)
            //    colNotes.Visibility = ClsRoleAccessControl.CanCreate("SearchVideo")
            //        ? Visibility.Visible
            //        : Visibility.Collapsed;

            if (colRedact != null)
                colRedact.Visibility = UserSession.FaceRedact
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            //if (UserSession.UserType == 5)
            //{
            //    colDelete.Visibility = Visibility.Collapsed;
            //    colEdit.Visibility = Visibility.Collapsed;
            //    colRedact.Visibility = Visibility.Collapsed;
            //}
        }

        private void btnFirst_Click(object sender, RoutedEventArgs e) { _currentPage = 1; LoadPage(_currentPage); }
        private void btnPrev_Click(object sender, RoutedEventArgs e) { if (_currentPage > 1) { _currentPage--; LoadPage(_currentPage); } }
        private void btnNext_Click(object sender, RoutedEventArgs e) { if (_currentPage < _totalPages) { _currentPage++; LoadPage(_currentPage); } }
        private void btnLast_Click(object sender, RoutedEventArgs e) { _currentPage = _totalPages; LoadPage(_currentPage); }

        // ── Double-click → Play video (mirrors WinForms CellContentDoubleClick) ──

        // Double-click disabled — Play button (single click only) is the sole trigger.
        // private void videoGrid_MouseDoubleClick(...) { }

        private void PlayVideo(DataRow row)
        {
            string filePath = Convert.ToString(row["FilePath"] ?? "") ?? "";
            string fileName = Convert.ToString(row["FileName"] ?? "") ?? "";
            string restoreDate = Convert.ToString(row["RestoreDate"] ?? "") ?? "";
            int deviceTypeID = row.Table.Columns.Contains("DeviceTypeID")
                                  ? Convert.ToInt32(row["DeviceTypeID"] ?? 0) : 0;
            int fileID = row.Table.Columns.Contains("FileID")
                                  ? Convert.ToInt32(row["FileID"] ?? 0) : 0;

            if (string.IsNullOrWhiteSpace(fileName))
            { ModernAlert.Show("No file to play.", "Play Video", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            // Build full path — same logic as WinForms
            string shareRoot = string.IsNullOrWhiteSpace(restoreDate)
                ? (UserSession.isLocalServer ? UserSession.RootFolderPath : UserSession.LocalPath)
                : UserSession.RootFolderPath;

            string fullPath = Path.Combine(shareRoot, filePath, fileName);

            // Find the row index within the current page only.
            // PlayVideoWindow playlist = only what's visible on screen, not all pages.
            int rowIndex = 0;
            if (_pageTable != null)
            {
                for (int i = 0; i < _pageTable.Rows.Count; i++)
                {
                    if (Convert.ToInt32(_pageTable.Rows[i]["FileID"] ?? 0) == fileID)
                    { rowIndex = i; break; }
                }
            }

            // Open PlayVideoWindow as modal dialog — blocks background clicks
            // and prevents multiple windows opening from rapid clicking.
            var win = new AegentVMS.WPF.Windows.PlayVideoWindow(
                fullPath, fileID, deviceTypeID, restoreDate,
                _pageTable ?? new System.Data.DataTable(),
                rowIndex);
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();
        }

        // ── Grid action buttons ───────────────────────────────────────────────

        private void btnPlay_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;
                PlayVideo(drv.Row);
            }
            catch (Exception ex) { _biz.LogError("Play: " + ex.Message); }
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;

                int fileID = Convert.ToInt32(drv.Row["FileID"]);

                var editWin = new AegentVMS.WPF.Windows.EditVideoWindow
                {
                    FileID = fileID,
                    Owner = Window.GetWindow(this)
                };

                bool? result = editWin.ShowDialog();

                // Reload the current page so the updated tag/custom fields are reflected
                if (result == true && editWin.WasUpdated)
                    LoadPage(_currentPage);
            }
            catch (Exception ex) { _biz.LogError("Edit: " + ex.Message); }
        }

        private void btnNotes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;

                // Mirror WinForms: block notes if video is reserved
                bool isReserved = Convert.ToBoolean(drv.Row["IsReserve"] ?? false);
                if (isReserved)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "ReservedNotes",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "This video is reserved. Notes cannot be added.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Reserved";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                int fileID = Convert.ToInt32(drv.Row["FileID"]);

                var notesWin = new AegentVMS.WPF.Windows.NotesWindow(fileID)
                {
                    Owner = Window.GetWindow(this)
                };
                notesWin.ShowDialog();
            }
            catch (Exception ex) { _biz.LogError("Notes: " + ex.Message); }
        }

        // Evidence — opens Reserve form (mirrors WinForms Reserve column click).
        // Always opens regardless of IsReserve — multiple evidence records are allowed.
        private void btnEvidence_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;

                int fileID = Convert.ToInt32(drv.Row["FileID"]);
                string filePath = Convert.ToString(drv.Row["FilePath"] ?? "") ?? "";
                string fileName = Convert.ToString(drv.Row["FileName"] ?? "") ?? "";
                string restoreDate = Convert.ToString(drv.Row["RestoreDate"] ?? "") ?? "";

                // Build the full server path (mirrors WinForms logic)
                string shareRoot = string.IsNullOrWhiteSpace(restoreDate)
                    ? (UserSession.isLocalServer ? UserSession.RootFolderPath : UserSession.LocalPath)
                    : UserSession.RootFolderPath;
                string fullPath = Path.Combine(shareRoot, filePath, fileName);

                var request = new AegentDataLibrary.DataModels.ReserveGroupRequest
                {
                    FileID = fileID,
                    FilePath = fullPath
                };

                var reserveWin = new AegentVMS.WPF.Windows.ReserveVideoWindow(request)
                {
                    Owner = Window.GetWindow(this)
                };

                bool? result = reserveWin.ShowDialog();

                // Update the in-memory DataTable so the grid reflects the change
                // without needing a full re-search.
                if (result == true && reserveWin.WasSaved)
                {
                    if (_fullResults != null)
                    {
                        var rows = _fullResults.Select($"FileID = {fileID}");
                        foreach (var r in rows)
                            r["IsReserve"] = true;
                        _fullResults.AcceptChanges();
                    }
                    LoadPage(_currentPage);
                }
            }
            catch (Exception ex) { _biz.LogError("Evidence: " + ex.Message); }
        }

        // Info — opens evidence details (visible only when IsReserve=true)
        private void btnInfo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;

                int fileID = Convert.ToInt32(drv.Row["FileID"]);

                var groupWin = new AegentVMS.WPF.Windows.GroupListWindow(fileID)
                {
                    Owner = Window.GetWindow(this)
                };
                groupWin.ShowDialog();
            }
            catch (Exception ex) { _biz.LogError("Info: " + ex.Message); }
        }

        private async void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                if (sender is not Button btn) return;
                if (btn.Tag is not DataRowView drv) return;

                // ── Read row values (mirrors WinForms) ────────────────────────
                int fileID = Convert.ToInt32(drv.Row["FileID"]);
                string filePath = Convert.ToString(drv.Row["FilePath"] ?? "") ?? "";
                string fileName = Convert.ToString(drv.Row["FileName"] ?? "") ?? "";
                string restoreDate = Convert.ToString(drv.Row["RestoreDate"] ?? "") ?? "";

                // ── Block delete if reserved ──────────────────────────────────
                bool isReserved = Convert.ToBoolean(drv.Row["IsReserve"] ?? false);
                if (isReserved)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "CheckDeviceReserveDelete",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "This video is reserved and cannot be deleted.";
                    if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Reserved";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // ── Confirm message — with or without notes ───────────────────
                string confirmMsg;
                try
                {
                    var notes = await _biz.GetNotesByFileID(fileID);
                    if (notes != null && notes.Any())
                        confirmMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteRecordWithNotes",
                            UserSession.UserCaptions, ref alertCap);
                    else
                        confirmMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteRecord",
                            UserSession.UserCaptions, ref alertCap);
                }
                catch
                {
                    confirmMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteRecord",
                        UserSession.UserCaptions, ref alertCap);
                }
                if (string.IsNullOrWhiteSpace(confirmMsg)) confirmMsg = "Are you sure you want to delete this record?";

                string confirmCap = ClsCommon.LoadAlertMessage("SearchVideos", 38, "ConfirmDelete",
                    UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(confirmCap)) confirmCap = "Confirm Delete";

                if (ModernAlert.Show(confirmMsg, confirmCap,
                        MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;

                // ── Build full file path (mirrors WinForms exactly) ───────────
                string shareRoot = UserSession.RootFolderPath;
                if (string.IsNullOrWhiteSpace(restoreDate))
                {
                    shareRoot = UserSession.LocalPath;
                    if (UserSession.isLocalServer) shareRoot = UserSession.RootFolderPath;
                }

                string deleteFullPath;
                if (UserSession.isLocalServer)
                {
                    deleteFullPath = Path.Combine(shareRoot, filePath, fileName);
                }
                else
                {
                    bool awsSetup = IsAWSSetup();
                    deleteFullPath = awsSetup
                        ? Path.Combine(filePath, fileName)                        // AWS: path already absolute
                        : Path.Combine(shareRoot, filePath, fileName);            // network share
                }

                // ── Delete DB record ──────────────────────────────────────────
                var log = new DeviceLog { UserID = UserSession.UserID, FilePath = deleteFullPath, FileID = fileID };
                bool ok = _biz.DeleteDeviceFileDetails(log);

                if (UserSession.isLocalServer)
                {
                    if (ok)
                    {
                        if (File.Exists(deleteFullPath))
                        {
                            try { File.Delete(deleteFullPath); } catch { /* log but continue */ }

                            alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteSuccess",
                                UserSession.UserCaptions, ref alertCap);
                            if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Record deleted successfully.";
                            if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Delete";
                            ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteError",
                                UserSession.UserCaptions, ref alertCap);
                            if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "File not found. It may have already been deleted.";
                            if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Warning";
                            ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        RemoveRowAndRefresh(fileID);
                    }
                }
                else // remote / hybrid
                {
                    if (ok)
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteSuccess",
                            UserSession.UserCaptions, ref alertCap);
                        if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Record deleted successfully.";
                        if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Delete";
                        ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                        RemoveRowAndRefresh(fileID);
                    }
                    else
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteError",
                            UserSession.UserCaptions, ref alertCap);
                        if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Delete failed.";
                        if (string.IsNullOrWhiteSpace(alertCap)) alertCap = "Error";
                        ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchVideo btnDelete: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Removes a deleted row from the in-memory DataTable and refreshes the grid.</summary>
        private void RemoveRowAndRefresh(int fileID)
        {
            if (_fullResults != null)
            {
                var rows = _fullResults.Select($"FileID = {fileID}");
                foreach (var r in rows) r.Delete();
                _fullResults.AcceptChanges();
            }

            if (_fullResults != null && _fullResults.Rows.Count > 0)
            {
                _totalPages = (int)Math.Ceiling(_fullResults.Rows.Count / (double)_pageSize);
                if (_currentPage > _totalPages) _currentPage = _totalPages;
                LoadPage(_currentPage);
            }
            else
            {
                if (pnlGrid != null) pnlGrid.Visibility = Visibility.Collapsed;
                if (pnlPaging != null) pnlPaging.Visibility = Visibility.Collapsed;
            }
        }

        // ── Face Redact ───────────────────────────────────────────────────────

        private System.Diagnostics.Process? _faceRedactorProcess;

        private void btnRedact_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;
                string videoFilePath = BuildVideoFilePath(drv.Row);
                LaunchFaceRedactor(videoFilePath);
            }
            catch (Exception ex) { _biz.LogError("Redact: " + ex.Message); }
        }

        private string BuildVideoFilePath(DataRow row)
        {
            string restoreDate = Convert.ToString(row["RestoreDate"] ?? "") ?? "";
            string filePath = Convert.ToString(row["FilePath"] ?? "") ?? "";
            string fileName = Convert.ToString(row["FileName"] ?? "") ?? "";

            string shareRoot = string.IsNullOrWhiteSpace(restoreDate)
                ? (UserSession.isLocalServer ? UserSession.RootFolderPath : UserSession.LocalPath)
                : UserSession.RootFolderPath;

            if (UserSession.isLocalServer || !IsAWSSetup())
                return Path.Combine(shareRoot, filePath, fileName);

            // AWS / remote — pass the raw path
            return Path.Combine(filePath, fileName);
        }

        private void LaunchFaceRedactor(string videoFilePath)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                if (_faceRedactorProcess != null && !_faceRedactorProcess.HasExited)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "FaceRedactorOpen",
                          UserSession.UserCaptions, ref alertCap);

                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                    var hwnd = _faceRedactorProcess.MainWindowHandle;
                    if (hwnd != IntPtr.Zero)
                    {
                        NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
                        NativeMethods.SetForegroundWindow(hwnd);
                    }
                    return;
                }

                string exePath = System.Configuration.ConfigurationManager.AppSettings["FaceRedactorExePath"] ?? "";
                if (string.IsNullOrWhiteSpace(exePath))
                    exePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FaceRedactorWPF.exe");

                if (!File.Exists(exePath))
                {
                    string alertMsg1 = string.Empty;
                    alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "FaceRedactorNotFound",
                         UserSession.UserCaptions, ref alertCap);
                    alertMsg1 = ClsCommon.LoadAlertMessage("SearchVideos", 28, "FaceRedactorAppConfig",
                        UserSession.UserCaptions, ref alertCap);

                    ModernAlert.Show(alertMsg +"\n"+ exePath + "\n" + alertMsg1, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                string redactedOutputPath = System.Configuration.ConfigurationManager.AppSettings["RedactedOutputPath"] ?? "";

                string token = Convert.ToBase64String(
                    System.Security.Cryptography.SHA256.HashData(
                        System.Text.Encoding.UTF8.GetBytes(
                            "AegentVMS_FR_" + DateTime.Today.ToString("yyyyMMdd"))));

                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = $"\"{videoFilePath}\" \"{redactedOutputPath}\" \"{token}\"",
                    UseShellExecute = true
                };

                _faceRedactorProcess = System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                _biz.LogError("LaunchFaceRedactor: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("SearchVideos", 28, "FaceRedactorError",
                       UserSession.UserCaptions, ref alertCap);

                ModernAlert.Show(alertMsg + ex.Message,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>Returns true when AWS storage is configured for this user (mirrors WinForms IsAWSSetup).</summary>
        private bool IsAWSSetup()
        {
            try
            {
                var dt = _biz.GetUserSettingsByID(UserSession.CustomerID, UserSession.UserID);
                return dt?.Rows.Count > 0 && !string.IsNullOrEmpty(Convert.ToString(dt.Rows[0]["Data1"]));
            }
            catch { return false; }
        }
        private void ClearForm()
        {
            if (txtFilename != null) txtFilename.Text = string.Empty;
            if (txtTag != null) txtTag.Text = string.Empty;
            if (dtpDateFrom != null) dtpDateFrom.SelectedDateTime = DateTime.Today.AddDays(-7);
            if (dtpDateTo != null) dtpDateTo.SelectedDateTime = DateTime.Today.Date.AddHours(23).AddMinutes(59);
            cbDevice?.ClearSelection();
            if (pnlGrid != null) pnlGrid.Visibility = Visibility.Collapsed;
            if (pnlPaging != null) pnlPaging.Visibility = Visibility.Collapsed;
            if (videoGrid != null) videoGrid.ItemsSource = null;
            _fullResults = null;
            //SetStatus("Ready.");
        }

        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }
        private void btnCancel_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

    }
}


