using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using PortableDeviceApiLib;
using PortableDevices;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using WinForms = System.Windows.Forms;


namespace AegentVMS.WPF.Views
{
    public partial class ImportVideosView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private List<UserDeviceDto> _devices = new();
        private bool _isMapDrive = false;

        public ImportVideosView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        // ── Loaded ────────────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadDevices();
                LoadDeleteAfterCopySetting();

                // Role-based action visibility (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnCopyFiles, "ImportVideos", RoleAction.Create);
                EnsureLocalPath();
                LoadCaptions();

                // Map network drive if local server (mirrors WinForms constructor)
                if (UserSession.isLocalServer && !string.IsNullOrWhiteSpace(UserSession.RootFolderPath)
                    && !Directory.Exists(UserSession.RootFolderPath))
                {
                    try
                    {
                        MapNetworkDrive(UserSession.RootFolderPath, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                        _isMapDrive = true;
                    }
                    catch (Exception ex)
                    {
                        _biz.LogError("Map drive on load: " + ex.Message);
                        //SetStatus("Warning: Could not map network drive — " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ImportVideosView Load: " + ex.Message);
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
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ImportVideos");

                // CaptionType=39 — page header
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "ImportVideos", "FormImportVideos", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderImportVideos != null)
                //    lblHeaderImportVideos.Text = header;
            }
            catch (Exception ex)
            {
                _biz.LogError("ImportVideosView LoadCaptions: " + ex.Message);
            }
        }

        // ── Load devices ──────────────────────────────────────────────────────

        private void LoadDevices()
        {
            var dt = _biz.GetUserOwnedDevicesByID(UserSession.CustomerID, UserSession.UserID);
            _devices.Clear();

            if (dt != null && dt.Rows.Count > 0)
            {
                _devices = dt.AsEnumerable().Select(row => new UserDeviceDto
                {
                    DeviceItemID    = row.IsNull("deviceitemid")  ? 0     : Convert.ToInt32(row["deviceitemid"]),
                    DeviceName      = Convert.ToString(row["devicename"])  ?? "",
                    DeviceTypeID    = row.IsNull("devicetypeid")  ? 0     : Convert.ToInt32(row["devicetypeid"]),
                    IsPortable      = row.IsNull("isportable")    ? false : Convert.ToBoolean(row["isportable"]),
                    VideoFolder     = Convert.ToString(row["videofolder"]) ?? "",
                    VideoScanFolder = row.Table.Columns.Contains("videoscanfolder")
                                        ? Convert.ToString(row["videoscanfolder"]) ?? ""
                                        : "",
                    DeviceID        = Convert.ToString(row["deviceid"]) ?? "",
                    DisplayDeviceID = row.Table.Columns.Contains("displaydeviceid")
                                        ? Convert.ToString(row["displaydeviceid"]) ?? ""
                                        : "",
                    SerialNumber    = row.Table.Columns.Contains("serialnumber")
                                        ? Convert.ToString(row["serialnumber"]) ?? ""
                                        : ""
                }).ToList();
            }

            cbDevice.ItemsSource   = _devices;
            cbDevice.SelectedIndex = _devices.Count > 0 ? 0 : -1;

            if (_devices.Count > 0)
            {
                ApplyDeviceUI(_devices[0]);
                UserSession.DeviceItemID = _devices[0].DeviceItemID;
            }
            else
            {
                if (gridAutoDetect   != null) gridAutoDetect.Visibility   = Visibility.Collapsed;
                if (gridSourceFolder != null) gridSourceFolder.Visibility = Visibility.Collapsed;
            }

            // Refresh DeviceTypeID
            try
            {
                var details = _biz.GetUserDeviceDetailsById(UserSession.CustomerID);
                if (details?.Any() == true)
                    UserSession.DeviceTypeID = details.First().DeviceTypeID;
            }
            catch { /* non-fatal */ }
        }

        // ── Load DeleteAfterCopy from settings XML ────────────────────────────

        private void LoadDeleteAfterCopySetting()
        {
            string raw = UserSession.CustomerKeyData;
            if (string.IsNullOrWhiteSpace(raw)) return;
            try
            {
                string dec = ClsCommon.GenerateContent(raw);
                var xml = new XmlDocument(); xml.LoadXml(dec);
                var node = xml.SelectSingleNode("/AegentCamSettings/FileConfigurationSettings/DeleteAfterCopy");
                if (chkDeleteAfterCopy != null)
                    chkDeleteAfterCopy.IsChecked = node?.InnerText == "true";
            }
            catch { /* leave unchecked */ }
        }

        // ── Device selection changed ──────────────────────────────────────────

        private void cbDevice_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = cbDevice.SelectedItem as UserDeviceDto;
            if (item == null) return;

            UserSession.DeviceItemID = item.DeviceItemID;
            // ApplyDeviceUI resets txtSourceFolderPath and chkAutoDetect for the new device
            ApplyDeviceUI(item);

            try
            {
                var details = _biz.GetUserDeviceDetailsById(UserSession.CustomerID);
                var found   = details?.FirstOrDefault(d => d.DeviceItemID == item.DeviceItemID);
                if (found != null) UserSession.DeviceTypeID = found.DeviceTypeID;
            }
            catch { /* non-fatal */ }
        }

        private void ApplyDeviceUI(UserDeviceDto device)
        {
            if (device == null || gridAutoDetect == null || gridSourceFolder == null) return;

            if (device.IsPortable)
            {
                gridAutoDetect.Visibility   = Visibility.Visible;
                if (chkAutoDetect != null) chkAutoDetect.IsChecked = true;
                gridSourceFolder.Visibility = Visibility.Collapsed;
                if (txtSourceFolderPath != null) txtSourceFolderPath.Text = string.Empty;
            }
            else
            {
                gridAutoDetect.Visibility   = Visibility.Collapsed;
                // Reset auto-detect so the empty-folder validation fires correctly for non-portable
                if (chkAutoDetect != null) chkAutoDetect.IsChecked = false;
                gridSourceFolder.Visibility = Visibility.Visible;
                if (txtSourceFolderPath != null) txtSourceFolderPath.Text = string.Empty;
            }
        }

        // ── Auto-detect checkbox ──────────────────────────────────────────────

        private void chkAutoDetect_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (txtSourceFolderPath == null || gridSourceFolder == null) return;
            bool on = chkAutoDetect.IsChecked == true;
            txtSourceFolderPath.Text    = string.Empty;
            gridSourceFolder.Visibility = on ? Visibility.Collapsed : Visibility.Visible;
        }

        // ── Browse ────────────────────────────────────────────────────────────

        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new WinForms.FolderBrowserDialog();
            if (dlg.ShowDialog() == WinForms.DialogResult.OK)
                txtSourceFolderPath.Text = dlg.SelectedPath;
        }

        // ── Copy Files ────────────────────────────────────────────────────────

        private async void btnCopyFiles_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                btnCopyFiles.IsEnabled = false;
                progressBar.Value      = 0;
                //SetStatus("Starting...");

                UserSession.DeleteAfterCopy = chkDeleteAfterCopy.IsChecked == true;
                bool autoDetect = chkAutoDetect.IsChecked == true;

                var selected = cbDevice.SelectedItem as UserDeviceDto;
                if (selected == null)
                {
                    ModernAlert.Show("Please select a device.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate source folder for non-auto-detect cases
                if (!autoDetect && string.IsNullOrWhiteSpace(txtSourceFolderPath.Text))
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("ImportVideos", 28, "SelectSourceFolder",
                                     UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Please select a source folder.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Validation";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                EnsureLocalPath();

                string destination = UserSession.isLocalServer
                    ? UserSession.RootFolderPath
                    : UserSession.LocalPath;

                if (string.IsNullOrWhiteSpace(destination))
                {
                    ModernAlert.Show("Destination path is not configured. Please check Settings.", "Warning",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Map network drive if needed (mirrors WinForms BtnCopyFiles_Click)
                if (UserSession.isLocalServer && !Directory.Exists(destination))
                {
                    try
                    {
                        MapNetworkDrive(destination, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                        _isMapDrive = true;
                    }
                    catch (Exception ex)
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive",
                                         UserSession.UserCaptions, ref cap);
                        if (string.IsNullOrWhiteSpace(msg)) msg = "Could not map network drive:\n" + ex.Message;
                        if (string.IsNullOrWhiteSpace(cap)) cap = "Warning";
                        ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                string sourceFolderPath = txtSourceFolderPath.Text.Trim();
                string logNotes;

                if (!selected.IsPortable)
                {
                    // ── Non-portable: folder copy ─────────────────────────────
                    if (string.IsNullOrWhiteSpace(sourceFolderPath))
                    {
                        string cap2 = string.Empty;
                        string msg2 = ClsCommon.LoadAlertMessage("ImportVideos", 28, "SelectSourceFolder",
                                         UserSession.UserCaptions, ref cap2);
                        if (string.IsNullOrWhiteSpace(msg2)) msg2 = "Please select a source folder.";
                        if (string.IsNullOrWhiteSpace(cap2)) cap2 = "Validation";
                        ModernAlert.Show(msg2, cap2, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    if (!Directory.Exists(sourceFolderPath))
                    {
                        ModernAlert.Show("Source folder does not exist:\n" + sourceFolderPath,
                            "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    // Fetch existing file names from DB to skip duplicates (mirrors WinForms)
                    var existingFiles1 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        var req1 = new DeviceFileRequest { DeviceItemID = UserSession.DeviceItemID, CustomerID = UserSession.CustomerID, UserID = UserSession.UserID };
                        var names1 = await _biz.GetDeviceFileNamesAsync(req1);
                        if (names1 != null) foreach (var n in names1) existingFiles1.Add(n);
                    }
                    catch { /* non-fatal — copy will still skip disk duplicates */ }

                    //SetStatus("Copying files from folder...");
                    progressBar.Value = 20;

                    int[] stats1 = new int[3]; // [0]=copied, [1]=duplicates, [2]=errors
                    await Task.Run(() => CopyFilesFromFolder(sourceFolderPath, destination, existingFiles1, ref stats1[0], ref stats1[1], ref stats1[2]));
                    int copied = stats1[0], duplicates1 = stats1[1], errors = stats1[2];

                    progressBar.Value = 100;
                    logNotes = "Imported Folder:" + sourceFolderPath;
                    //SetStatus($"Completed. {copied} copied, {duplicates1} duplicate(s) skipped, {errors} error(s).");
                    LogDeviceAction(logNotes);
                    {
                        string cap4 = string.Empty;
                        string msg4 = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied",
                                          UserSession.UserCaptions, ref cap4);
                        msg4 = msg4.Replace("{copiedFilesCount}", copied + "\n")
                                   .Replace("{duplicateFilesCount}", duplicates1 + "\n")
                                   .Replace("{totalErrorFilesCount}", errors.ToString());
                        if (string.IsNullOrWhiteSpace(msg4)) msg4 = $"Import completed.\n{copied} file(s) copied.\n{duplicates1} duplicate(s) skipped.\n{errors} error(s).";
                        if (string.IsNullOrWhiteSpace(cap4)) cap4 = "Import Complete";
                        ModernAlert.Show(msg4, cap4, MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(sourceFolderPath))
                {
                    // ── Portable with manual path ─────────────────────────────
                    if (!Directory.Exists(sourceFolderPath))
                    {
                        ModernAlert.Show("Source folder does not exist:\n" + sourceFolderPath,
                            "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    // Re-map network drive for portable manual path if needed (mirrors WinForms BtnCopyFiles_Click)
                    if (UserSession.isLocalServer && !Directory.Exists(destination))
                    {
                        try
                        {
                            MapNetworkDrive(destination, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                            _isMapDrive = true;
                        }
                        catch (Exception ex)
                        {
                            string cap3 = string.Empty;
                            string msg3 = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive",
                                             UserSession.UserCaptions, ref cap3);
                            if (string.IsNullOrWhiteSpace(msg3)) msg3 = "Could not map network drive:\n" + destination + " " + ex.Message;
                            if (string.IsNullOrWhiteSpace(cap3)) cap3 = "Warning";
                            ModernAlert.Show(msg3, cap3, MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }
                    // Fetch existing file names from DB to skip duplicates (mirrors WinForms)
                    var existingFiles2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        var req2 = new DeviceFileRequest { DeviceItemID = UserSession.DeviceItemID, CustomerID = UserSession.CustomerID, UserID = UserSession.UserID };
                        var names2 = await _biz.GetDeviceFileNamesAsync(req2);
                        if (names2 != null) foreach (var n in names2) existingFiles2.Add(n);
                    }
                    catch { /* non-fatal */ }

                    //SetStatus("Copying files from specified folder...");
                    progressBar.Value = 20;

                    int[] stats2 = new int[3]; // [0]=copied, [1]=duplicates, [2]=errors
                    await Task.Run(() => CopyFilesFromFolder(sourceFolderPath, destination, existingFiles2, ref stats2[0], ref stats2[1], ref stats2[2]));
                    int copied = stats2[0], duplicates2 = stats2[1], errors = stats2[2];

                    progressBar.Value = 100;
                    logNotes = "Imported Folder:" + sourceFolderPath;
                    //SetStatus($"Completed. {copied} copied, {duplicates2} duplicate(s) skipped, {errors} error(s).");
                    LogDeviceAction(logNotes);
                    {
                        string cap5 = string.Empty;
                        string msg5 = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied",
                                          UserSession.UserCaptions, ref cap5);
                        msg5 = msg5.Replace("{copiedFilesCount}", copied + "\n")
                                   .Replace("{duplicateFilesCount}", duplicates2 + "\n")
                                   .Replace("{totalErrorFilesCount}", errors.ToString());
                        if (string.IsNullOrWhiteSpace(msg5)) msg5 = $"Import completed.\n{copied} file(s) copied.\n{duplicates2} duplicate(s) skipped.\n{errors} error(s).";
                        if (string.IsNullOrWhiteSpace(cap5)) cap5 = "Import Complete";
                        ModernAlert.Show(msg5, cap5, MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    // ── Portable auto-detect: use PortableDeviceCollection ────
                    //SetStatus("Auto-detecting portable device...");
                    progressBar.Value = 10;

                    await CopyPortableDeviceFilesAsync(selected, destination);

                    logNotes = "Imported from portable device: " + selected.VideoFolder;
                    LogDeviceAction(logNotes);
                }

                if (_isMapDrive)
                    DisconnectNetworkDrive(destination);
            }
            catch (Exception ex)
            {
                _biz.LogError("ImportVideos CopyFiles: " + ex.Message);
                //SetStatus("Error: " + ex.Message);
                string capEx = string.Empty;
                string msgEx = ClsCommon.LoadAlertMessage("ImportVideos", 28, "CopyOperation",
                                   UserSession.UserCaptions, ref capEx);
                if (string.IsNullOrWhiteSpace(msgEx)) msgEx = "Error during copy operation.";
                if (string.IsNullOrWhiteSpace(capEx)) capEx = "Error";
                ModernAlert.Show(msgEx + " " + ex.Message, capEx, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnCopyFiles.IsEnabled = true;
            }
        }

        // ── Actual folder-to-folder copy (mirrors CopyFilesFromSourceToDestination) ──

        /// <summary>
        /// Copies video files from source to destination, skipping duplicates already in DB or on disk.
        /// Mirrors WinForms DeviceRegistration.CopyFilesFromSourceToDestination logic exactly.
        /// </summary>
        private void CopyFilesFromFolder(
            string source, string destination,
            HashSet<string> existingFiles,
            ref int copied, ref int duplicates, ref int errors)
        {
            string[] videoExts = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv", ".webm" };
            string dateDest    = Path.Combine(destination, DateTime.Now.ToString("yyyyMMdd"));
            Directory.CreateDirectory(dateDest);

            var files = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
                                 .Where(f => videoExts.Contains(Path.GetExtension(f).ToLower())
                                          && new FileInfo(f).Length > 0
                                          && !Path.GetFileName(f).StartsWith("Temp_", StringComparison.OrdinalIgnoreCase))
                                 .ToList();

            int localCopied = 0, localDuplicates = 0, localErrors = 0;
            int totalFiles  = files.Count;

            foreach (string file in files)
            {
                try
                {
                    string fileName = Path.GetFileName(file);
                    string dest     = Path.Combine(dateDest, fileName);

                    // ── Duplicate check 1: already imported into DB ───────────
                    if (existingFiles.Contains(fileName))
                    {
                        localDuplicates++;
                        continue;
                    }

                    // ── Duplicate check 2: file already exists on disk ────────
                    if (File.Exists(dest))
                    {
                        localDuplicates++;
                        continue;
                    }

                    // ── Lock check (mirrors WinForms FileStream open) ─────────
                    try
                    {
                        using var fs = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                    }
                    catch
                    {
                        localErrors++;
                        continue;
                    }

                    bool isError = false;
                    DateTime fileDate = AegentVMS.WPF.Common.BackgroundServices
                                         .GetFileCreationTime(file, UserSession.DeviceTypeID, ref isError);

                    if (isError)
                    {
                        localErrors++;
                        continue;
                    }

                    string relPath = dateDest.Replace(destination + "\\", "");
                    var details = new DeviceFiles
                    {
                        FileName     = fileName,
                        FilePath     = relPath,
                        FileDate     = fileDate,
                        FileType     = Path.GetExtension(file).TrimStart('.'),
                        FileLength   = new FileInfo(file).Length,
                        CustomerID   = UserSession.CustomerID,
                        UserID       = UserSession.UserID,
                        DeviceItemID = UserSession.DeviceItemID,
                        RestoreDate  = null,
                        IsReserve    = false,
                        IsActive     = true,
                        IsLiveRecord = false
                    };

                    // ── Copy or Move (mirrors WinForms: Move when DeleteAfterCopy) ──
                    if (UserSession.DeleteAfterCopy)
                        File.Move(file, dest);
                    else
                        File.Copy(file, dest);   // no overwrite — duplicate check already done above

                    _biz.InsertDeviceFile(details);
                    localCopied++;

                    int snapshot = localCopied;
                    Dispatcher.Invoke(() =>
                    {
                        progressBar.Value = Math.Min(95, 20 + (int)(75.0 * snapshot / totalFiles));
                        //SetStatus($"Copying... {snapshot}/{totalFiles}");
                    });
                }
                catch (Exception ex)
                {
                    localErrors++;
                    _biz.LogError($"Copy file {file}: {ex.Message}");
                }
            }

            copied     = localCopied;
            duplicates = localDuplicates;
            errors     = localErrors;
        }

        // ── Portable device auto-detect copy ─────────────────────────────────

        private async Task CopyPortableDeviceFilesAsync(UserDeviceDto selected, string destination)
        {
            try
            {
                // Get already-imported file names to skip duplicates
                var existingFiles = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    var req = new DeviceFileRequest
                    {
                        DeviceItemID = UserSession.DeviceItemID,
                        CustomerID   = UserSession.CustomerID,
                        UserID       = UserSession.UserID
                    };
                    var names = await _biz.GetDeviceFileNamesAsync(req);
                    if (names != null)
                        foreach (var n in names)
                            existingFiles.Add(n);
                }
                catch { /* non-fatal */ }

                //SetStatus($"Connecting to portable device: {selected.DisplayDeviceID}...");
                progressBar.Value = 20;

                // VideoFolder  = the backup/root folder on the device (e.g. "Backup")
                // VideoScanFolder = subfolder inside VideoFolder where video files live (e.g. "video")
                // Mirrors WinForms: CopyDeviceFiles(devices, DeviceID, VideoFolder, VideoScanFolder)
                string backupFolder    = selected.VideoFolder;
                string videoScanFolder = !string.IsNullOrWhiteSpace(selected.VideoScanFolder)
                                            ? selected.VideoScanFolder
                                            : selected.VideoFolder;
                string deviceIDLower   = selected.DeviceID.ToLower();

                int copied = 0, duplicates = 0, errors = 0;
                bool showCompletionAlert = false;

                await Task.Run(() =>
                {
                    try
                    {
                        PortableDeviceCollection devCollection = new PortableDeviceCollection();
                        devCollection.Refresh();

                        if (devCollection.Count == 0)
                        {
                            _biz.LogError("No portable devices found.");
                            Dispatcher.Invoke(() =>
                            {
                                //SetStatus("No portable devices found.");
                                string capNP = string.Empty;
                                string msgNP = ClsCommon.LoadAlertMessage("ImportVideos", 28, "NoPortableDevice",
                                                  UserSession.UserCaptions, ref capNP);
                                if (string.IsNullOrWhiteSpace(msgNP)) msgNP = "No portable devices detected.";
                                if (string.IsNullOrWhiteSpace(capNP)) capNP = "Not Found";
                                ModernAlert.Show(msgNP, capNP, MessageBoxButton.OK, MessageBoxImage.Warning);
                            });
                            return;
                        }

                        foreach (var device in devCollection)
                        {
                            string devId = Convert.ToString(device.DeviceId).ToLower();
                            if (!devId.Contains(deviceIDLower)) continue;

                            device.Connect();
                            var root    = device.Root;
                            var content = device.getContents();
                            PortableDevices.PortableDeviceFolder.EnumerateContents(ref content, root);

                            foreach (var item in root.Files)
                            {
                                if (item is not PortableDevices.PortableDeviceFolder folder) continue;
                                PortableDevices.PortableDeviceFolder.EnumerateContents(ref content, folder);

                                foreach (var child in folder.Files)
                                {
                                    // ── Step 1: find VideoFolder (e.g. "Backup") ──────────────
                                    if (child.Name != backupFolder) continue;
                                    if (child is not PortableDevices.PortableDeviceFolder backupDir) continue;
                                    PortableDevices.PortableDeviceFolder.EnumerateContents(ref content, backupDir);

                                    // ── Step 2: navigate into VideoScanFolder (e.g. "video") ──
                                    // Mirrors WinForms CopyDeviceFiles which uses VideoScanFolder
                                    // to find the actual subfolder containing video files.
                                    PortableDevices.PortableDeviceFolder scanFolder = backupDir;

                                    if (!string.Equals(videoScanFolder, backupFolder, StringComparison.OrdinalIgnoreCase))
                                    {
                                        // Look for VideoScanFolder subfolder inside VideoFolder
                                        foreach (var scanChild in backupDir.Files)
                                        {
                                            if (string.Equals(scanChild.Name, videoScanFolder, StringComparison.OrdinalIgnoreCase)
                                                && scanChild is PortableDevices.PortableDeviceFolder sf)
                                            {
                                                PortableDevices.PortableDeviceFolder.EnumerateContents(ref content, sf);
                                                scanFolder = sf;
                                                break;
                                            }
                                        }
                                    }

                                    // ── Step 3: collect files to copy ─────────────────────────
                                    string[] videoExts = { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm" };
                                    var filesToCopy = scanFolder.Files
                                        .OfType<PortableDevices.PortableDeviceFile>()
                                        .Where(f => !existingFiles.Contains(f.Name)
                                                 && videoExts.Contains(Path.GetExtension(f.Name).ToLower()))
                                        .ToList();

                                    // Track duplicates (already-imported files we are skipping)
                                    duplicates += scanFolder.Files
                                        .OfType<PortableDevices.PortableDeviceFile>()
                                        .Count(f => existingFiles.Contains(f.Name));

                                    if (filesToCopy.Count == 0) continue;

                                    // ── Step 4: copy files to PC ──────────────────────────────
                                    // CopyFolderToPC handles: file transfer, DeleteAfterCopy,
                                    // DB insert (InsertDeviceFile), and progress reporting.
                                    // Mirrors WinForms CopyDeviceFiles → CopyFolderToPC logic.
                                    var worker = new BackgroundWorker { WorkerReportsProgress = true };
                                    worker.ProgressChanged += (s, pe) =>
                                        Dispatcher.Invoke(() => progressBar.Value = Math.Min(95, 20 + pe.ProgressPercentage * 75 / 100));

                                    scanFolder.CopyFolderToPC(device, destination, filesToCopy, worker, filesToCopy.Count, ref errors);

                                    // copied = files attempted minus errors (CopyFolderToPC already inserted to DB)
                                    copied += filesToCopy.Count - errors;
                                }
                            }
                            device.Disconnect();
                        }
                        showCompletionAlert = true;
                    }
                    catch (Exception ex)
                    {
                        _biz.LogError("PortableDevice copy: " + ex.Message);
                        Dispatcher.Invoke(() =>
                        {
                            //SetStatus("Error: " + ex.Message);
                            string capCF = string.Empty;
                            string msgCF = ClsCommon.LoadAlertMessage("ImportVideos", 28, "CopyFilesError",
                                               UserSession.UserCaptions, ref capCF);
                            if (string.IsNullOrWhiteSpace(msgCF)) msgCF = "Error occurred while copying device files.";
                            if (string.IsNullOrWhiteSpace(capCF)) capCF = "Error";
                            ModernAlert.Show(msgCF + " " + ex.Message, capCF, MessageBoxButton.OK, MessageBoxImage.Error);
                        });
                    }
                });

                progressBar.Value = 100;
                if (showCompletionAlert)
                {
                    //SetStatus($"Completed. {copied} copied, {duplicates} duplicates skipped, {errors} errors.");
                    string capFC = string.Empty;
                    string msgFC = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied",
                                       UserSession.UserCaptions, ref capFC);
                    msgFC = msgFC.Replace("{copiedFilesCount}", copied + "\n")
                                 .Replace("{duplicateFilesCount}", duplicates + "\n")
                                 .Replace("{totalErrorFilesCount}", errors.ToString());
                    if (string.IsNullOrWhiteSpace(msgFC))
                        msgFC = $"Import completed.\n{copied} file(s) copied.\n{duplicates} duplicate(s) skipped.\n{errors} error(s).";
                    if (string.IsNullOrWhiteSpace(capFC)) capFC = "Import Complete";
                    ModernAlert.Show(msgFC, capFC, MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("CopyPortableDeviceFilesAsync: " + ex.Message);
                //SetStatus("Error: " + ex.Message);
                string capCO = string.Empty;
                string msgCO = ClsCommon.LoadAlertMessage("ImportVideos", 28, "CopyOperation",
                                   UserSession.UserCaptions, ref capCO);
                if (string.IsNullOrWhiteSpace(msgCO)) msgCO = "Error during copy operation.";
                if (string.IsNullOrWhiteSpace(capCO)) capCO = "Error";
                ModernAlert.Show(msgCO + " " + ex.Message, capCO, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void LogDeviceAction(string notes)
        {
            try
            {
                _biz.InsertDeviceLog(new DeviceLog
                {
                    UserID    = UserSession.UserID,
                    LogType   = 6,
                    LogDate   = DateTime.Now,
                    LogNotes  = notes,
                    LogAction = "Import Video",
                    FilePath  = "",
                    FileID    = 0
                });
            }
            catch { /* non-fatal */ }
        }

        private void SetStatus(string msg)
        {
            if (lblStatus      != null) lblStatus.Text      = msg;
            if (lblProgressText != null) lblProgressText.Text = msg;
        }

        /// <summary>
        /// Resolves LocalPath and RootFolderPath from settings XML if not yet set.
        /// Mirrors WinForms BtnCopyFiles_Click LocalPath resolution block.
        /// </summary>
        private void EnsureLocalPath()
        {
            if (!string.IsNullOrWhiteSpace(UserSession.LocalPath)) return;

            string raw = UserSession.CustomerKeyData;
            if (string.IsNullOrWhiteSpace(raw)) return;
            try
            {
                string dec = ClsCommon.GenerateContent(raw);
                var xml    = new XmlDocument(); xml.LoadXml(dec);

                bool useDriveLabel = false;
                string driveName   = string.Empty;

                if (dec.Contains("<RootFolderSettings>"))
                {
                    var dlNode = xml.SelectSingleNode("//RootFolderSettings/UseDriveLabel");
                    if (dlNode != null) useDriveLabel = Convert.ToBoolean(dlNode.InnerText);

                    if (useDriveLabel)
                    {
                        string targetLabel = xml.SelectSingleNode("//RootFolderSettings/DriveLabelName")?.InnerText ?? "";
                        foreach (var drive in DriveInfo.GetDrives())
                        {
                            try
                            {
                                if (drive.IsReady && drive.VolumeLabel.Trim()
                                        .Equals(targetLabel.Trim(), StringComparison.OrdinalIgnoreCase))
                                { driveName = drive.Name; break; }
                            }
                            catch { }
                        }
                        if (string.IsNullOrWhiteSpace(driveName))
                        {
                            ModernAlert.Show("Storage drive is missing. Please connect the drive.",
                                "Drive Missing", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                    }

                    var fpNode = xml.SelectSingleNode("//RootFolderSettings/RootFolderPath");
                    if (fpNode != null)
                    {
                        UserSession.LocalPath      = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Videos");
                        UserSession.RootFolderPath = useDriveLabel && !string.IsNullOrWhiteSpace(driveName)
                                                       ? driveName + fpNode.InnerText
                                                       : fpNode.InnerText;
                    }
                    UserSession.RootFolderUserName = xml.SelectSingleNode("//RootFolderSettings/NetworkUserName")?.InnerText ?? "";
                    UserSession.RootFolderPassword = xml.SelectSingleNode("//RootFolderSettings/NetworkPassword")?.InnerText ?? "";
                    var docNode = xml.SelectSingleNode("//RootFolderSettings/DocPath");
                    if (docNode != null)
                        UserSession.DocPath = useDriveLabel && !string.IsNullOrWhiteSpace(driveName)
                                               ? driveName + docNode.InnerText
                                               : docNode.InnerText;
                    UserSession.ApiUrl = xml.SelectSingleNode("//RootFolderSettings/URL")?.InnerText ?? "";
                }
                else
                {
                    var fpNode = xml.SelectSingleNode("//LocalSettings/FolderPath");
                    if (fpNode != null)
                    {
                        UserSession.LocalPath      = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Videos");
                        UserSession.RootFolderPath = fpNode.InnerText;
                    }
                }
            }
            catch (Exception ex) { _biz.LogError("EnsureLocalPath: " + ex.Message); }
        }

        private static void MapNetworkDrive(string path, string user, string pass)
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "net", Arguments = $"use \"{path}\" /user:{user} \"{pass}\"",
                RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, CreateNoWindow = true
            };
            using var p = System.Diagnostics.Process.Start(psi)!;
            p.WaitForExit();
            if (p.ExitCode != 0)
                throw new Exception("net use failed: " + p.StandardError.ReadToEnd());
        }

        private static void DisconnectNetworkDrive(string path)
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "net", Arguments = $"use \"{path}\" /delete",
                RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, CreateNoWindow = true
            };
            using var p = System.Diagnostics.Process.Start(psi)!;
            p.WaitForExit();
        }
    }
}
