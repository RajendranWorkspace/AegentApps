using AegentDataLibrary.DataModels;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.Win32;

namespace AegentVMS.WPF.Views
{
    // ReserveGroupRow, ComboItem defined in SharedViewTypes.cs

    public partial class SearchReserveVideoView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private bool _isAWSSetup = false;

        // Main grid pagination
        private DataTable? _fullResults;
        private int _currentPage = 1;
        private int _totalPages  = 1;
        private int _pageSize => UserSession.GridPageSize > 0 ? UserSession.GridPageSize : 20;

        // Sub-grid state
        private DataTable? _subgridResults;
        private int _selectedGroupID = 0;
        private string _selectedGroupName = "";
        private string _selectedRefNo = "";

        public SearchReserveVideoView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dtpFromResDate != null) dtpFromResDate.SelectedDateTime = DateTime.Today;
                if (dtpToResDate != null) dtpToResDate.SelectedDateTime = DateTime.Today.Date.AddHours(23).AddMinutes(59);
                LoadDevices();
                LoadCategories();
               
                LoadCaptions();
                LoadCustomFields();

                // Role-based action visibility (single source: ClsRoleAccessControl).
                // Add New Evidence stays visible whenever the module is reachable —
                // Enabled under Create, Disabled (greyed) under Read only.
                ClsRoleAccessControl.ApplyActionVisibility(btnAddReserve, "SearchReserveVideo", RoleAction.Create, collapseWhenDenied: false);
                if (colEdit != null)
                    colEdit.Visibility = ClsRoleAccessControl.CanUpdate("SearchReserveVideo")
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                // Document/Notes columns open Add Document / Add Notes — both create new
                // records against the evidence group, so they follow Create same as
                // "Add New Evidence" above (previously these two columns had no role gate).
                bool canCreateReserve = ClsRoleAccessControl.CanCreate("SearchReserveVideo");
                //if (colDocument != null)
                //    colDocument.Visibility = canCreateReserve ? Visibility.Visible : Visibility.Collapsed;
                //if (colNotes != null)
                //    colNotes.Visibility = canCreateReserve ? Visibility.Visible : Visibility.Collapsed;

                // Check AWS setup
                try
                {
                    var dt = _biz.GetUserSettingsByID(UserSession.CustomerID, UserSession.UserID);
                    _isAWSSetup = dt != null && dt.Rows.Count > 0 &&
                                  !string.IsNullOrEmpty(Convert.ToString(dt.Rows[0]["Data1"]));
                }
                catch { _isAWSSetup = false; }

                //if (UserSession.UserType == 5)
                //{
                //    btnAddReserve.Visibility = Visibility.Collapsed;
                //}
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchReserveVideoView Load: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }

        // ── Data loading ──────────────────────────────────────────────────────

        private void LoadDevices()
        {
            try
            {
                var devices = _biz.GetDevices(UserSession.CustomerID, UserSession.UserID);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "ManageReserve", 38, "Device", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- All Devices --";

                // Multi-select: no placeholder item — nothing checked means "all devices".
                var options = (devices ?? Enumerable.Empty<DeviceDetails>())
                            .GroupBy(d => d.DeviceItemID).Select(g => g.First())
                            .Select(d => new MultiSelectOption { Value = (int)d.DeviceItemID, Text = d.DeviceName ?? "" })
                            .ToList();
                if (cbDevice != null)
                {
                    cbDevice.AllItemsText = placeholder;
                    cbDevice.ItemsSource = options;
                }
            }
            catch (Exception ex) { _biz.LogError("LoadDevices: " + ex.Message); }
        }

        private void LoadCategories()
        {
            try
            {
                int catType = Convert.ToInt32(AegentConstants.Category);
                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("ManageReserve", 38, "Category", UserSession.UserCaptions);
                var groups  = _biz.GetGroupsByType(catType, UserSession.CustomerID);
                var list = (groups ?? Enumerable.Empty<Groups>())
                            .Select(g => new ComboItem { Id = g.GroupID, Name = g.GroupName ?? "" })
                            .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = dropdowndefault });
                if (cbCategory != null) { cbCategory.ItemsSource = list; cbCategory.SelectedIndex = 0; }
            }
            catch (Exception ex) { _biz.LogError("LoadCategories: " + ex.Message); }
        }

        private void LoadCustomFields()
        {
            try
            {
                string raw = UserSession.CustomerKeyData;
                if (string.IsNullOrWhiteSpace(raw)) return;
                string dec = AegentCommonLibrary.ClsAegentCommon.GenerateLogo(raw, 2);
                if (string.IsNullOrWhiteSpace(dec)) return;
                var xml = XDocument.Parse(dec);
                var cf  = xml.Root?.Element("ServerDetails")?.Element("CustomFields");
                if (cf == null) return;
                ApplyCustomField(cf, "ReserveCustomField1", lblCustomField1, txtCustomField1, pnlCustomField1);
                ApplyCustomField(cf, "ReserveCustomField2", lblCustomField2, txtCustomField2, pnlCustomField2);
                ApplyCustomField(cf, "ReserveCustomField3", lblCustomField3, txtCustomField3, pnlCustomField3);
            }
            catch (Exception ex) { _biz.LogError("LoadCustomFields: " + ex.Message); }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ManageReserve");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "ManageReserve", "FormManageReserve", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderSearchReserveVideo != null)
                //    lblHeaderSearchReserveVideo.Text = header;

                // CaptionType=32 — grid column headers
                FormatGridColumns();
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadCaptions (SearchReserveVideoView): " + ex.Message);
            }
        }

        /// <summary>
        /// Mirrors WinForms: ClsCommon.LoadDataGridViewHeaders(ReserveGridView, "ManageReserve", 32, "SearchReserveMainGrid", ...)
        /// Replaces the previous per-column SetColHeader approach.
        /// </summary>
        private void FormatGridColumns()
        {
            try
            {
                if (UserSession.UserCaptions == null || ReserveGridView == null) return;
                ClsCommon.LoadDataGridViewHeadersWPF(
                    ReserveGridView, "ManageReserve", 32, "SearchReserveMainGrid", UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchReserveVideoView FormatGridColumns: " + ex.Message);
            }
        }

        // ── Alert message helpers ─────────────────────────────────────────────

        private string GetAlertMessage(string captionName, string englishFallback)
        {
            string alertCaption = "";
            string msg = ClsCommon.LoadAlertMessage("ManageReserve", 28, captionName,
                UserSession.UserCaptions, ref alertCaption);
            return string.IsNullOrWhiteSpace(msg) ? englishFallback : msg;
        }

        private static void ApplyCustomField(XElement cf, string key, TextBlock? lbl, TextBox? txt, StackPanel? pnl)
        {
            if (lbl == null || txt == null || pnl == null) return;
            var el = cf.Element(key);
            if (el == null) return;
            bool include = bool.TryParse(el.Element(key + "IncludeInSearch")?.Value, out bool b) && b;
            if (!include) return;
            lbl.Text = el.Element(key + "Caption")?.Value ?? key;
            pnl.Visibility = Visibility.Visible;
        }

        // ── Search ────────────────────────────────────────────────────────────

        private void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Collapse any expanded row detail when new search runs
                _expandedGroupID = -1;

                var req = new SearchReserveGroupParameters
                {
                    FromReserveDate  = dtpFromResDate?.SelectedDateTime,
                    ToReserveDate    = dtpToResDate?.SelectedDateTime,
                    //DeviceItemID   = GetSelectedId(cbDevice),
                    DeviceItemIDs    = GetSelectedDeviceIds(),   // empty = all devices
                    UserID           = UserSession.UserID as int?,
                    ReserveGroupName = txtReserveGroup?.Text?.Trim() ?? "",
                    ReferenceNo      = txtReferenceNo?.Text?.Trim()  ?? "",
                    Reason           = txtReason?.Text?.Trim()        ?? "",
                    Category         = GetSelectedId(cbCategory),
                    Location         = txtLocation?.Text?.Trim()     ?? "",
                    CustomField1     = txtCustomField1?.Text?.Trim() ?? "",
                    CustomField2     = txtCustomField2?.Text?.Trim() ?? "",
                    CustomField3     = txtCustomField3?.Text?.Trim() ?? ""
                };

                //SetStatus("Searching...");
                _fullResults = _biz.SearchReserveGroup(req);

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
                    if (pnlGrid  != null) pnlGrid.Visibility  = Visibility.Collapsed;
                    if (ReserveGridView != null) ReserveGridView.ItemsSource = null;
                    //SetStatus("No records found.");

                    string alertCap = string.Empty;
                    string alertMsg = string.Empty;
                    alertMsg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "btnSearchError", UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SearchReserve Search: " + ex.Message);
                //SetStatus("Error: " + ex.Message);
                ModernAlert.Show(GetAlertMessage("LoadingDataError", "Error: ") + ex.Message,
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static int GetSelectedId(ComboBox? cb)
        {
            if (cb?.SelectedItem is ComboItem ci && ci.Id > 0) return ci.Id;
            return 0;
        }

        /// <summary>Checked device IDs as a comma-separated string; empty = all devices (mirrors WinForms).</summary>
        private string GetSelectedDeviceIds()
        {
            var ids = (cbDevice?.CheckedValues ?? Enumerable.Empty<object?>())
                .OfType<int>()
                .Where(id => id != 0)          // 0 meant "no filter" — don't send it
                .Distinct();
            return string.Join(",", ids);
        }

        // ── Pagination ────────────────────────────────────────────────────────

        private void LoadPage()
        {
            if (_fullResults == null || ReserveGridView == null) return;
            int start = (_currentPage - 1) * _pageSize;
            int end   = Math.Min(start + _pageSize, _fullResults.Rows.Count);

            var list = new List<ReserveGroupRow>();
            for (int i = start; i < end; i++)
            {
                var r = _fullResults.Rows[i];
                list.Add(new ReserveGroupRow
                {
                    ReserveGroupID   = r.IsNull("ReserveGroupID")   ? 0  : Convert.ToInt32(r["ReserveGroupID"]),
                    ReserveGroupName = r.IsNull("ReserveGroupName") ? "" : Convert.ToString(r["ReserveGroupName"]) ?? "",
                    ReferenceNo      = r.IsNull("ReferenceNo")      ? "" : Convert.ToString(r["ReferenceNo"])      ?? "",
                    Reason           = r.IsNull("Reason")           ? "" : Convert.ToString(r["Reason"])           ?? "",
                    CategoryName     = r.IsNull("CategoryName")     ? "" : Convert.ToString(r["CategoryName"])     ?? "",
                    Location         = r.IsNull("Location")         ? "" : Convert.ToString(r["Location"])         ?? "",
                    CustomField1     = r.IsNull("CustomField1")     ? "" : Convert.ToString(r["CustomField1"])     ?? "",
                    CustomField2     = r.IsNull("CustomField2")     ? "" : Convert.ToString(r["CustomField2"])     ?? "",
                    CustomField3     = r.IsNull("CustomField3")     ? "" : Convert.ToString(r["CustomField3"])     ?? "",
                    FileID           = r.IsNull("FileID")           ? 0  : Convert.ToInt32(r["FileID"])
                });
            }

            ReserveGridView.ItemsSource = list;

            string pageDesc = ClsCommon.LoadDropDownDefaultValue("ManageReserve", 27, "lblPageDesc", UserSession.UserCaptions);
            string pageof = ClsCommon.LoadDropDownDefaultValue("ManageReserve", 27, "lblPageof", UserSession.UserCaptions);

            if (lblPageInfo != null) lblPageInfo.Text = pageDesc + " " + _currentPage + " " + pageof + " " + _totalPages;


            //if (lblPageInfo != null) lblPageInfo.Text = $"Page {_currentPage} of {_totalPages}";
            if (btnPrev  != null) btnPrev.IsEnabled  = _currentPage > 1;
            if (btnNext  != null) btnNext.IsEnabled  = _currentPage < _totalPages;
            if (btnFirst != null) btnFirst.IsEnabled = _currentPage > 1;
            if (btnLast  != null) btnLast.IsEnabled  = _currentPage < _totalPages;
        }

        private void btnFirst_Click(object sender, RoutedEventArgs e) { _currentPage = 1; LoadPage(); }
        private void btnPrev_Click(object sender, RoutedEventArgs e)  { if (_currentPage > 1) { _currentPage--; LoadPage(); } }
        private void btnNext_Click(object sender, RoutedEventArgs e)  { if (_currentPage < _totalPages) { _currentPage++; LoadPage(); } }
        private void btnLast_Click(object sender, RoutedEventArgs e)  { _currentPage = _totalPages; LoadPage(); }

        // ── Action buttons ────────────────────────────────────────────────────

        private void btnEditReserve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not ReserveGroupRow row) return;

                var request = new AegentDataLibrary.DataModels.ReserveGroupRequest
                {
                    ReserveGroupID = row.ReserveGroupID,
                    FilePath       = string.Empty,
                    FileID         = 0
                };

                var editWin = new AegentVMS.WPF.Windows.ReserveVideoEditWindow(request)
                {
                    Owner = Window.GetWindow(this)
                };

                bool? result = editWin.ShowDialog();

                // Refresh grid so updated group name/details are reflected
                if (result == true && editWin.WasSaved)
                    LoadPage();
            }
            catch (Exception ex)
            {
                _biz.LogError("btnEditReserve_Click: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnDownload_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not ReserveGroupRow row) return;
            try
            {
                // ── 1. Ask user where to save the zip ─────────────────────────
                var dlg = new SaveFileDialog
                {
                    Title    = "Select download location",
                    FileName = row.ReserveGroupName + " " + row.ReferenceNo + ".zip",
                    Filter   = "Zip files (*.zip)|*.zip"
                };
                if (dlg.ShowDialog() != true) return;
                string zipDest = dlg.FileName;

                ShowLoader("Preparing download...");
                //SetStatus("Downloading... (0%)");

                await Task.Run(async () =>
                {
                    // Column widths for report (mirrors WinForms)
                    const int snoW    = 6;
                    const int dateW   = 30;
                    const int addedW  = 40;
                    const int notesW  = 150;

                    string tmpFolder  = Path.Combine(Path.GetTempPath(),
                        "AegentReserve_" + row.ReserveGroupID);
                    if (Directory.Exists(tmpFolder)) Directory.Delete(tmpFolder, true);
                    Directory.CreateDirectory(tmpFolder);

                    // ── 2. Notes section ──────────────────────────────────────
                    string notesSec = "Notes :" + Environment.NewLine +
                        "S.No".PadRight(snoW) + "Date".PadRight(dateW) +
                        "AddedBy".PadRight(addedW) + "Notes".PadRight(notesW) +
                        Environment.NewLine + Environment.NewLine;

                    int sno = 1;
                    var notesList = await _biz.GetNotesByReserveGroupID(row.ReserveGroupID);
                    if (notesList != null)
                        foreach (var n in notesList.Where(n => !string.IsNullOrEmpty(n.Notes)))
                        {
                            notesSec +=
                                sno.ToString().PadRight(snoW) +
                                n.NotesDate.ToString().PadRight(dateW) +
                                (n.AddedBy ?? "").PadRight(addedW) +
                                n.Notes.PadRight(notesW) + Environment.NewLine;
                            sno++;
                        }

                    //Dispatcher.Invoke(() => SetStatus("Downloading... (25%)"));

                    // ── 3. Documents section + copy files ─────────────────────
                    string docsSec = Environment.NewLine + "Document :" + Environment.NewLine +
                        "S.No".PadRight(snoW) + "Date".PadRight(dateW) +
                        "AddedBy".PadRight(addedW) + "DocumentName".PadRight(notesW) +
                        Environment.NewLine + Environment.NewLine;

                    string docFolder = Path.Combine(tmpFolder, "Documents");
                    Directory.CreateDirectory(docFolder);
                    int docSno = 1;
                    var docs = await _biz.Get_ReserveDocsByGroupID(row.ReserveGroupID);
                    if (docs != null)
                        foreach (var doc in docs.Where(d => !string.IsNullOrEmpty(d.DocPath)))
                        {
                            try
                            {
                                string srcPath;
                                if (UserSession.isLocalServer)
                                    srcPath = Path.Combine(UserSession.DocPath, doc.DocPath, doc.DocName);
                                else
                                    srcPath = await DownloadDocumentAsync(
                                        Path.Combine(doc.DocPath, doc.DocName), doc.DocName);

                                if (!string.IsNullOrEmpty(srcPath) && File.Exists(srcPath))
                                    File.Copy(srcPath, Path.Combine(docFolder, doc.DocName), true);

                                docsSec +=
                                    docSno.ToString().PadRight(snoW) +
                                    doc.CreateDate.ToString().PadRight(dateW) +
                                    (doc.AddedBy ?? "").PadRight(addedW) +
                                    doc.DocName.PadRight(notesW) + Environment.NewLine;
                                docSno++;
                            }
                            catch { /* skip individual doc errors */ }
                        }

                    //Dispatcher.Invoke(() => SetStatus("Downloading... (50%)"));

                    // ── 4. Videos section + copy files ────────────────────────
                    string selectedDeviceIds = string.Empty;
                    Dispatcher.Invoke(() => { selectedDeviceIds = GetSelectedDeviceIds(); });

                    DataTable videos = _biz.Get_DeviceReserveDetails(
                        row.ReserveGroupID, selectedDeviceIds, UserSession.UserID);

                    string vidSec = docsSec.Length > 0 ? Environment.NewLine : string.Empty;
                    vidSec += "Video :" + Environment.NewLine +
                        "S.No".PadRight(snoW) + "FileDate".PadRight(dateW) +
                        "FileName".PadRight(notesW) +
                        Environment.NewLine + Environment.NewLine;

                    string vidFolder = Path.Combine(tmpFolder, "Video");
                    Directory.CreateDirectory(vidFolder);
                    int vidSno = 1;
                    if (videos != null)
                        foreach (DataRow vr in videos.Rows)
                        {
                            string fileName    = Convert.ToString(vr["FileName"]    ?? "") ?? "";
                            string filePath    = Convert.ToString(vr["FilePath"]    ?? "") ?? "";
                            string fileDate    = Convert.ToString(vr["FileDate"]    ?? "") ?? "";
                            string restoreDate = Convert.ToString(vr["RestoreDate"] ?? "") ?? "";

                            string srcPath = string.Empty;
                            try
                            {
                                if (UserSession.isLocalServer)
                                {
                                    srcPath = Path.Combine(UserSession.RootFolderPath, filePath, fileName);
                                }
                                else if (UserSession.isHybridServer || UserSession.isRemoteServer)
                                {
                                    if (!string.IsNullOrWhiteSpace(restoreDate))
                                        srcPath = await DownloadVideoFromServerAsync(
                                            Path.Combine(filePath, fileName));
                                    else
                                        srcPath = Path.Combine(UserSession.RootFolderPath, filePath, fileName);
                                }

                                if (!string.IsNullOrEmpty(srcPath) && File.Exists(srcPath))
                                    File.Copy(srcPath, Path.Combine(vidFolder, fileName), true);
                            }
                            catch { /* skip individual video errors */ }

                            vidSec +=
                                vidSno.ToString().PadRight(snoW) +
                                fileDate.PadRight(dateW) +
                                fileName.PadRight(notesW) + Environment.NewLine;
                            vidSno++;
                        }

                    //Dispatcher.Invoke(() => SetStatus("Downloading... (75%)"));

                    // ── 5. Write Report.txt ───────────────────────────────────
                    File.WriteAllText(
                        Path.Combine(tmpFolder, "Report.txt"),
                        notesSec + docsSec + vidSec);

                    //Dispatcher.Invoke(() => SetStatus("Downloading... (80%)"));

                    // ── 6. Zip to selected destination ────────────────────────
                    if (File.Exists(zipDest)) File.Delete(zipDest);
                    ZipFile.CreateFromDirectory(tmpFolder, zipDest, CompressionLevel.Fastest, false);
                    Directory.Delete(tmpFolder, true);

                    // ── 7. Log ────────────────────────────────────────────────
                    _biz.InsertDeviceLog(new DeviceLog
                    {
                        UserID    = UserSession.UserID,
                        LogType   = 33,
                        LogDate   = DateTime.Now,
                        LogNotes  = "Download Report",
                        LogAction = "ManageReserve",
                        FilePath  = "",
                        FileID    = 0
                    });
                });

                HideLoader();
                //SetStatus("Download complete.");
                string alertCap = string.Empty;
                string alertMsg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DownloadComplete",
                    UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(alertMsg) ? "Download complete: " : alertMsg + " ") + zipDest,
                    string.IsNullOrWhiteSpace(alertCap) ? "Download" : alertCap,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                HideLoader();
                _biz.LogError("Download: " + ex.Message);
                ModernAlert.Show("Download error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                //SetStatus("Download error.");
            }
        }

        // ── Download video from remote/hybrid server ──────────────────────────
        private async Task<string> DownloadVideoFromServerAsync(string videoFilePath)
        {
            try
            {
                string baseApiUrl = UserSession.ApiUrl;
                int    customerId = UserSession.CustomerID;
                int    userId     = UserSession.UserID;

                // Determine endpoint (AWS vs network share)
                bool isAws = false;
                try
                {
                    var settings = _biz.GetUserSettingsByID(customerId, userId);
                    isAws = settings != null && settings.Rows.Count > 0 &&
                            !string.IsNullOrEmpty(Convert.ToString(settings.Rows[0]["Data1"]));
                }
                catch { /* default false */ }

                string url = isAws
                    ? $"{baseApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(videoFilePath)}&customerId={customerId}&userId={userId}"
                    : $"{baseApiUrl}/File/DownloadNetworkVideo?filePath={Uri.EscapeDataString(videoFilePath)}";

                string fileName    = Path.GetFileName(videoFilePath);
                string localFolder = UserSession.LocalPath;
                Directory.CreateDirectory(localFolder);
                string tempFile    = Path.Combine(localFolder, fileName);

                using var client = new System.Net.Http.HttpClient
                    { Timeout = TimeSpan.FromMinutes(30) };
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    throw new Exception($"Server returned {response.StatusCode}");

                await using var fs = new FileStream(
                    tempFile, FileMode.Create, FileAccess.Write, FileShare.None);
                await response.Content.CopyToAsync(fs);
                return tempFile;
            }
            catch (Exception ex)
            {
                _biz.LogError("DownloadVideoFromServerAsync: " + ex.Message);
                return string.Empty;
            }
        }

        private void btnDocument_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not ReserveGroupRow row) return;

                var docWin = new AegentVMS.WPF.Windows.AddDocumentWindow(row.ReserveGroupID)
                {
                    Owner = Window.GetWindow(this)
                };
                docWin.ShowDialog();
            }
            catch (Exception ex)
            {
                _biz.LogError("btnDocument_Click: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnNotes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not ReserveGroupRow row) return;

                var notesWin = new AegentVMS.WPF.Windows.ReserveNotesWindow(row.ReserveGroupID)
                {
                    Owner = Window.GetWindow(this)
                };
                notesWin.ShowDialog();
            }
            catch (Exception ex)
            {
                _biz.LogError("btnNotes_Click: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Tracks which group is currently expanded (-1 = none)
        private int _expandedGroupID = -1;

        // ── Subgrid caption loading ───────────────────────────────────────────
        // The inner DataGrid lives inside a DataTemplate so it has no x:Name.
        // RowDetailsVisibilityChanged fires after the visual tree is built;
        // we walk it to find the DataGrid and apply captions once.

        private void ReserveGridView_RowDetailsVisibilityChanged(
            object sender, DataGridRowDetailsEventArgs e)
        {
            if (e.Row.DetailsVisibility != Visibility.Visible) return;
            if (UserSession.UserCaptions == null) return;

            // DetailsElement is the root of the expanded row details visual tree
            var innerGrid = FindVisualChild<DataGrid>(e.DetailsElement);
            if (innerGrid != null)
            {
                ClsCommon.LoadDataGridViewHeadersWPF(
                    innerGrid, "ManageReserve", 32, "SearchReserveSubGrid",
                    UserSession.UserCaptions);

                // Role-based: Delete button in the sub-grid
                var deleteCol = innerGrid.Columns.FirstOrDefault(c => c.SortMemberPath == "Delete");
                if (deleteCol != null)
                    deleteCol.Visibility = ClsRoleAccessControl.CanDelete("SearchReserveVideo")
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                //if (UserSession.UserType == 5)
                //{
                //    deleteCol.Visibility = Visibility.Collapsed;
                //}
            }
        }

        private static T FindVisualChild<T>(System.Windows.DependencyObject parent)
            where T : System.Windows.DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T match) return match;
                var result = FindVisualChild<T>(child);
                if (result != null) return result;
            }
            return null;
        }

        private void btnExpandFiles_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not ReserveGroupRow row) return;
            try
            {
                var dgRow = ReserveGridView.ItemContainerGenerator.ContainerFromItem(row) as DataGridRow;

                // Toggle: same row clicked again → collapse
                if (_expandedGroupID == row.ReserveGroupID && dgRow?.DetailsVisibility == Visibility.Visible)
                {
                    if (dgRow != null) dgRow.DetailsVisibility = Visibility.Collapsed;
                    row.IsExpanded   = false;
                    _expandedGroupID = -1;
                    return;
                }

                // Collapse previously expanded row
                if (_expandedGroupID >= 0)
                {
                    var prevItem = ReserveGridView.Items.OfType<ReserveGroupRow>()
                                      .FirstOrDefault(r => r.ReserveGroupID == _expandedGroupID);
                    if (prevItem != null)
                    {
                        prevItem.IsExpanded = false;
                        var prevRow = ReserveGridView.ItemContainerGenerator.ContainerFromItem(prevItem) as DataGridRow;
                        if (prevRow != null) prevRow.DetailsVisibility = Visibility.Collapsed;
                    }
                }

                // Load files for the selected row
                _selectedGroupID   = row.ReserveGroupID;
                _selectedGroupName = row.ReserveGroupName;
                _selectedRefNo     = row.ReferenceNo;

                _subgridResults = _biz.Get_DeviceReserveDetails(
                    row.ReserveGroupID, GetSelectedDeviceIds(), UserSession.UserID);

                if (_subgridResults == null || _subgridResults.Rows.Count == 0)
                {
                    string alertCap = string.Empty;
                    string alertMsg = string.Empty;
                    alertMsg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "NoFilesfoundSubgrid", UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                    _expandedGroupID = -1;
                    return;
                }

                // Set data directly on the row object (bound via RowDetailsTemplate)
                string files = ClsCommon.LoadDropDownDefaultValue(
        "ManageReserve", 38, "Files", UserSession.UserCaptions);

                row.SubTitle = $"{row.ReserveGroupName} ({_subgridResults.Rows.Count} {files})";
                row.SubFiles = _subgridResults.DefaultView;

                if (dgRow != null) dgRow.DetailsVisibility = Visibility.Visible;
                row.IsExpanded   = true;
                _expandedGroupID = row.ReserveGroupID;
            }
            catch (Exception ex)
            {
                _biz.LogError("ExpandFiles: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Sub-grid is now inline via RowDetailsTemplate — no separate LoadSubPage needed.

        // ── Sub-grid Play ─────────────────────────────────────────────────────

        private void btnSubGridPlay_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;

                string restoreDate  = Convert.ToString(drv.Row["RestoreDate"] ?? "") ?? "";
                int    fileID       = _subgridResults?.Columns.Contains("FileID") == true
                                      ? Convert.ToInt32(drv.Row["FileID"] ?? 0) : 0;
                int    deviceTypeID = _subgridResults?.Columns.Contains("DeviceTypeID") == true
                                      ? Convert.ToInt32(drv.Row["DeviceTypeID"] ?? 0) : 0;

                string fullPath = BuildVideoPath(drv.Row);

                //if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
                //{
                //    ModernAlert.Show($"File not found:\n{fullPath}", "Play",
                //        MessageBoxButton.OK, MessageBoxImage.Warning);
                //    return;
                //}

                // Find row index in sub-grid for the playlist
                int rowIndex = 0;
                if (_subgridResults != null)
                    for (int i = 0; i < _subgridResults.Rows.Count; i++)
                        if (Convert.ToInt32(_subgridResults.Rows[i]["FileID"] ?? 0) == fileID)
                        { rowIndex = i; break; }

                // Modal dialog — blocks background clicks, prevents double-open
                var win = new AegentVMS.WPF.Windows.PlayVideoWindow(
                    fullPath, fileID, deviceTypeID, restoreDate,
                    _subgridResults ?? new DataTable(), rowIndex)
                {
                    Owner = Window.GetWindow(this)
                };
                win.ShowDialog();
            }
            catch (Exception ex)
            {
                _biz.LogError("SubGridPlay: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Sub-grid Delete ───────────────────────────────────────────────────

        private async void btnSubGridDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.Tag is not DataRowView drv) return;

                // ── Read row values ───────────────────────────────────────────
                int    fileID      = Convert.ToInt32(drv.Row["FileID"]);
                string filePath    = Convert.ToString(drv.Row["FilePath"]    ?? "") ?? "";
                string fileName    = Convert.ToString(drv.Row["FileName"]    ?? "") ?? "";
                string restoreDate = Convert.ToString(drv.Row["RestoreDate"] ?? "") ?? "";

                // ── Check notes + reserve membership ─────────────────────────
                var notes     = await _biz.GetNotesByFileID(fileID);
                int inReserve = _biz.ValidateFileinReserveGroup(_selectedGroupID, fileID);

                // ── Build confirm message (mirrors WinForms logic) ────────────
                string alertCaption = string.Empty;
                string msg;
                if (notes != null && notes.Any() && inReserve != 0)
                    msg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecordGroupWithNotes",
                              UserSession.UserCaptions, ref alertCaption);
                else if (notes != null && notes.Any())
                    msg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecordWithNotes",
                              UserSession.UserCaptions, ref alertCaption);
                else if (inReserve != 0)
                    msg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecordWithGroups",
                              UserSession.UserCaptions, ref alertCaption);
                else
                    msg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecord",
                              UserSession.UserCaptions, ref alertCaption);

                if (string.IsNullOrWhiteSpace(msg)) msg = "Are you sure you want to delete this record?";

                // ── Confirm caption from caption table ────────────────────────
                string confirmCap = string.Empty;
                string confirmTitle = ClsCommon.LoadAlertMessage("ManageReserve", 38, "ConfirmDelete",
                                         UserSession.UserCaptions, ref confirmCap);
                if (string.IsNullOrWhiteSpace(confirmTitle)) confirmTitle = "Confirm Delete";

                if (ModernAlert.Show(msg, confirmTitle,
                        MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

                // ── Build full delete path (mirrors WinForms path logic) ──────
                string shareRoot;
                if (string.IsNullOrWhiteSpace(restoreDate))
                {
                    shareRoot = UserSession.isLocalServer
                        ? UserSession.RootFolderPath
                        : UserSession.LocalPath;
                }
                else
                {
                    shareRoot = UserSession.RootFolderPath;
                }

                string deleteFullPath;
                if (UserSession.isLocalServer)
                {
                    deleteFullPath = Path.Combine(shareRoot, filePath, fileName);
                }
                else
                {
                    deleteFullPath = _isAWSSetup
                        ? Path.Combine(filePath, fileName)
                        : Path.Combine(shareRoot, filePath, fileName);
                }

                // ── Delete DB record ──────────────────────────────────────────
                bool ok = _biz.DeleteReserveFileByID(new DeviceLog
                {
                    UserID   = UserSession.UserID,
                    FilePath = deleteFullPath,
                    FileID   = fileID
                });

                string alertMsg;
                if (ok)
                {
                    // Delete physical file on local server only
                    if (UserSession.isLocalServer && File.Exists(deleteFullPath))
                        try { File.Delete(deleteFullPath); } catch { /* non-fatal */ }

                    // Remove row from in-memory sub-grid table (DataView binding refreshes automatically)
                    if (_subgridResults != null)
                    {
                        var rowsToDelete = _subgridResults.Select($"FileID = {fileID}");
                        foreach (var r in rowsToDelete) r.Delete();
                        _subgridResults.AcceptChanges();
                    }

                    // Update the subtitle file count on the expanded group row
                    var expandedRow = ReserveGridView.Items.OfType<ReserveGroupRow>()
                                          .FirstOrDefault(r => r.ReserveGroupID == _expandedGroupID);
                    string files = ClsCommon.LoadDropDownDefaultValue(
               "ManageReserve", 38, "Files", UserSession.UserCaptions);

                    if (expandedRow != null)
                        expandedRow.SubTitle =
                            $"{expandedRow.ReserveGroupName} ({_subgridResults?.Rows.Count ?? 0} {files})";
                   
                    alertMsg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteSuccess",
                                   UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Record deleted successfully.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Success";
                    ModernAlert.Show(alertMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteError",
                                   UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Delete failed. Please try again.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Error";
                    ModernAlert.Show(alertMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("SubGridDelete: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Add Reserve ───────────────────────────────────────────────────────

        private void btnAddReserve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var win = new AegentVMS.WPF.Windows.AddEvidenceWindow
                {
                    Owner = Window.GetWindow(this)
                };

                bool? result = win.ShowDialog();

                // Refresh current search results so the new evidence appears
                if (result == true && win.WasSaved)
                    btnSearch_Click(sender, e);
            }
            catch (Exception ex)
            {
                _biz.LogError("btnAddReserve_Click: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel / Clear ────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }
        private void SetStatus(string msg)
        {
            if (lblStatus != null) lblStatus.Text = msg;
            // Also update the download overlay if it is visible
            if (loadingOverlay?.Visibility == System.Windows.Visibility.Visible &&
                lblLoadingStatus != null)
                lblLoadingStatus.Text = msg;
        }

        private void ShowLoader(string message = "Preparing download...")
        {
            //if (lblLoadingStatus != null) lblLoadingStatus.Text = message;
            if (loadingOverlay   != null) loadingOverlay.Visibility = System.Windows.Visibility.Visible;
        }

        private void HideLoader()
        {
            if (loadingOverlay != null) loadingOverlay.Visibility = System.Windows.Visibility.Collapsed;
        }

        // ── DownloadDocumentAsync — mirrors WinForms DownloadDocument ─────────
        private async Task<string> DownloadDocumentAsync(string fullPath, string docName)
        {
            try
            {
                string videoDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                Directory.CreateDirectory(videoDirectory);
                string tempFilePath = Path.Combine(videoDirectory, docName);

                using var httpClient = new System.Net.Http.HttpClient
                { BaseAddress = new Uri(UserSession.ApiUrl) };
                var response = await httpClient.GetAsync(
                    $"File/DownloadReserveDocument?filePath={Uri.EscapeDataString(fullPath)}");
                if (!response.IsSuccessStatusCode)
                    throw new Exception($"Download failed: {response.ReasonPhrase}");

                using var fs = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                await response.Content.CopyToAsync(fs);
                return tempFilePath;
            }
            catch (Exception ex)
            {
                _biz.LogError("DownloadDocumentAsync: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("AddDocument", 28, "FileOpenError",
                                 UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error downloading document: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                return string.Empty;
            }
        }

        // ── BuildVideoPath — builds full file path for a video DataRow ────────
        private static string BuildVideoPath(DataRow row)
        {
            try
            {
                string rootPath = UserSession.isLocalServer
                    ? UserSession.RootFolderPath : UserSession.LocalPath;
                string filePath = Convert.ToString(row["FilePath"]) ?? "";
                string fileName = Convert.ToString(row["FileName"]) ?? "";
                return Path.Combine(rootPath, filePath, fileName);
            }
            catch { return string.Empty; }
        }

    }
}
    


