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
using System.Management;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

namespace AegentVMS.WPF.Views
{
    public partial class HomeView : UserControl
    {
        public event Action<string>? NavigateRequested;
        private readonly AegentBusinessAccess _biz;

        // ── Device watcher state ─────────────────────────────────────────────
        private readonly HashSet<string> _knownDeviceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private ManagementEventWatcher _insertWatcher;
        private ManagementEventWatcher _removeWatcher;
        private BackgroundWorker _worker;
        private ModernProgressWindow _progressDialog;

        public HomeView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            Loaded += HomeView_Loaded;
            Unloaded += HomeView_Unloaded;
        }

        private void HomeView_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCaptions();
            //lblWelcome.Text = string.IsNullOrEmpty(UserSession.Username)
            //    ? "Welcome back"
            //    : $"Welcome back, {UserSession.Username}";
            ApplyRoleVisibility();
            ClsRoleAccessControl.PermissionsChanged += OnPermissionsChanged;
            StartDeviceWatcher();
        }

        private void HomeView_Unloaded(object sender, RoutedEventArgs e)
        {
            // Stop watchers when this Home instance is removed from the visual tree
            // (a new HomeView is created on every navigation back to Home).
            ClsRoleAccessControl.PermissionsChanged -= OnPermissionsChanged;
            StopDeviceWatchers();
        }

        // All show/hide logic now lives in ClsRoleAccessControl (Common/ClsRoleAccessControl.cs) —
        // this method just applies it to the Home screen's tile panels and section headers.
        private void ApplyRoleVisibility()
        {
            // Same source of truth — and the same module Sort Order — as the sidebar,
            // so Home and the left navigation always show the identical module set.
            // Device tiles span two rows but are ordered as one list.
            ClsRoleAccessControl.ApplyOrderedGroup(deviceRow1, deviceRow2);
            ClsRoleAccessControl.ApplyTileVisibility(accessTilesPanel, settingsTilesPanel);

            // A section with no accessible tiles is hidden along with its header.
            ClsRoleAccessControl.ApplyGroupVisibility(DeviceTab,   deviceRow1, deviceRow2);
            ClsRoleAccessControl.ApplyGroupVisibility(AccessTab,   accessTilesPanel);
            ClsRoleAccessControl.ApplyGroupVisibility(SettingsTab, settingsTilesPanel);
        }

        /// <summary>Re-applies tile visibility when permissions change mid-session
        /// (a Manage Roles save calls ClsRoleAccessControl.Refresh).</summary>
        private void OnPermissionsChanged()
        {
            // Queued, never inline — see MainWindow.OnPermissionsChanged for why.
            Dispatcher.BeginInvoke(new Action(ReapplyPermissions),
                                   System.Windows.Threading.DispatcherPriority.Background);
        }

        private void ReapplyPermissions()
        {
            try { ApplyRoleVisibility(); }
            catch (Exception ex) { _biz.LogError("HomeView ReapplyPermissions: " + ex.Message); }
        }

        private void Tile_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tag)
            {
                // Defensive: a hidden tile should never be clickable, but never
                // navigate to a module the role cannot read.
                if (!ClsRoleAccessControl.IsModuleVisible(tag)) return;
                NavigateRequested?.Invoke(tag);
            }
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "Home");

            }
            catch (Exception ex)
            {
                _biz.LogError("ImportVideosView LoadCaptions: " + ex.Message);
            }
        }

        // ── Device watcher (auto-detect on USB insertion) ────────────────────
        // Ported from the WinForms HomeForm.StartDeviceWatcher/DeviceInsertedEvent/
        // DeviceRemovedEvent/CopyDeviceFiles. Reuses the same PortableDeviceCollection /
        // PortableDeviceFolder.CopyFolderToPC infrastructure already used by ImportVideosView.

        private void StartDeviceWatcher()
        {
            try
            {
                // Device Insertion Watcher
                string insertQuery = @"SELECT * FROM __InstanceCreationEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_PnPEntity'";
                _insertWatcher = new ManagementEventWatcher(new WqlEventQuery(insertQuery));
                _insertWatcher.EventArrived += DeviceInsertedEvent;
                _insertWatcher.Start();

                // Device Removal Watcher
                string removeQuery = @"SELECT * FROM __InstanceDeletionEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_PnPEntity'";
                _removeWatcher = new ManagementEventWatcher(new WqlEventQuery(removeQuery));
                _removeWatcher.EventArrived += DeviceRemovedEvent;
                _removeWatcher.Start();
            }
            catch (Exception ex)
            {
                _biz.LogError("StartDeviceWatcher: " + ex.Message);
            }
        }

        private void StopDeviceWatchers()
        {
            try
            {
                if (_insertWatcher != null)
                {
                    _insertWatcher.EventArrived -= DeviceInsertedEvent;
                    _insertWatcher.Stop();
                    _insertWatcher.Dispose();
                    _insertWatcher = null;
                }
                if (_removeWatcher != null)
                {
                    _removeWatcher.EventArrived -= DeviceRemovedEvent;
                    _removeWatcher.Stop();
                    _removeWatcher.Dispose();
                    _removeWatcher = null;
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("StopDeviceWatchers: " + ex.Message);
            }
        }

        private void DeviceInsertedEvent(object sender, EventArrivedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    var targetInstance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
                    string deviceName = targetInstance["Name"]?.ToString() ?? "";
                    string deviceId = targetInstance["DeviceID"]?.ToString() ?? "";

                    if (string.IsNullOrEmpty(deviceId) ||
                        !deviceId.Contains("USB") ||
                        !(deviceName.Contains("LF") || deviceName.Contains("PB")))
                        return;

                    string fullId = $"{deviceId} - {deviceName}";
                    if (_knownDeviceIds.Contains(fullId)) return;
                    _knownDeviceIds.Add(fullId);

                    string capNo = string.Empty;
                    string msgNo;

                    var userOwnedDevices = _biz.GetDevicesByCustomerID(UserSession.CustomerID);
                    if (userOwnedDevices == null || userOwnedDevices.Rows.Count == 0)
                    {
                        msgNo = ClsCommon.LoadAlertMessage("Home", 28, "NoDevice", UserSession.UserCaptions, ref capNo);
                        if (string.IsNullOrWhiteSpace(msgNo)) msgNo = "No matching registered device found.";
                        ModernAlert.Show(msgNo, string.IsNullOrWhiteSpace(capNo) ? "Warning" : capNo,
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    //string normalizedDeviceId = deviceId.Trim().Replace(@"\\", @"\");
                    //var matchingRow = userOwnedDevices.AsEnumerable().FirstOrDefault(row =>
                    //    ((row.Field<string>("deviceid") ?? "").Trim().Replace(@"\\", @"\"))
                    //        .Equals(normalizedDeviceId, StringComparison.OrdinalIgnoreCase));

                    string instanceId = deviceId.Split('\\').Last();

                    var matchingRow = userOwnedDevices.AsEnumerable()
                        .FirstOrDefault(row =>
                            string.Equals(
                                (row.Field<string>("deviceid") ?? "").Trim(),
                                instanceId,
                                StringComparison.OrdinalIgnoreCase));

                    if (matchingRow == null)
                    {
                        msgNo = ClsCommon.LoadAlertMessage("Home", 28, "NoDevice", UserSession.UserCaptions, ref capNo);
                        if (string.IsNullOrWhiteSpace(msgNo)) msgNo = "No matching registered device found.";
                        ModernAlert.Show(msgNo, string.IsNullOrWhiteSpace(capNo) ? "Warning" : capNo,
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string videoFolder = matchingRow.Field<string>("VideoFolder");
                    int deviceItemID = matchingRow.IsNull("DeviceItemID") ? 0 : Convert.ToInt32(matchingRow["DeviceItemID"]);
                    int deviceTypeID = matchingRow.IsNull("DeviceTypeID") ? 0 : Convert.ToInt32(matchingRow["DeviceTypeID"]);

                    string capConfirm = string.Empty;
                    string msgConfirm = ClsCommon.LoadAlertMessage("Home", 28, "CopyConfirmation", UserSession.UserCaptions, ref capConfirm);
                    if (string.IsNullOrWhiteSpace(msgConfirm)) msgConfirm = "A registered device was connected. Copy files now?";
                    if (string.IsNullOrWhiteSpace(capConfirm)) capConfirm = "Device Detected";

                    var result = ModernAlert.Show(msgConfirm, capConfirm, MessageBoxButton.OKCancel, MessageBoxImage.Question);
                    if (result != MessageBoxResult.OK) return;

                    UserSession.DeviceItemID = deviceItemID;
                    UserSession.DeviceTypeID = deviceTypeID;

                    var devices = new PortableDeviceCollection();
                    devices.Refresh();

                    if (devices.Count > 0)
                    {
                        _ = CopyDeviceFilesAsync(devices, deviceItemID, videoFolder);
                    }
                }
                catch (Exception ex)
                {
                    _biz.LogError("DeviceInsertedEvent: " + ex.Message);
                }
            });
        }

        private void DeviceRemovedEvent(object sender, EventArrivedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                try
                {
                    var targetInstance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
                    string deviceName = targetInstance["Name"]?.ToString() ?? "";
                    string deviceId = targetInstance["DeviceID"]?.ToString() ?? "";
                    string fullId = $"{deviceId} - {deviceName}";

                    _knownDeviceIds.Remove(fullId);
                }
                catch (Exception ex)
                {
                    _biz.LogError("DeviceRemovedEvent: " + ex.Message);
                }
            });
        }

        private async Task CopyDeviceFilesAsync(PortableDeviceCollection devices, int deviceItemID, string videoFolderPath)
        {
            try
            {
                bool isMappedDrive = false;
                string backupFolder = videoFolderPath;
                string transferFolderPath = UserSession.LocalPath;

                if (UserSession.isLocalServer)
                {
                    transferFolderPath = UserSession.RootFolderPath;
                    if (!Directory.Exists(transferFolderPath))
                    {
                        try
                        {
                            ClsCommon.MapNetworkDrive(transferFolderPath, UserSession.RootFolderUserName, UserSession.RootFolderPassword);
                            isMappedDrive = true;
                        }
                        catch (Exception ex)
                        {
                            string capMap = string.Empty;
                            string msgMap = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive", UserSession.UserCaptions, ref capMap);
                            if (string.IsNullOrWhiteSpace(msgMap)) msgMap = "Could not map network drive.";
                            ModernAlert.Show(msgMap + " " + ex.Message, string.IsNullOrWhiteSpace(capMap) ? "Warning" : capMap,
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            return;
                        }
                    }
                }

                int copiedFilesCount = 0;
                int duplicateFilesCount = 0;
                int totalErrorFilesCount = 0;

                InitializeProgressDialog();

                var existingFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var deviceRequest = new DeviceFileRequest
                {
                    DeviceItemID = deviceItemID,
                    CustomerID = UserSession.CustomerID,
                    UserID = UserSession.UserID
                };

                try
                {
                    var fileNames = await _biz.GetDeviceFileNamesAsync(deviceRequest);
                    if (fileNames != null)
                        foreach (var f in fileNames) existingFiles.Add(f);
                }
                catch { /* non-fatal */ }

                _worker = new BackgroundWorker { WorkerReportsProgress = true, WorkerSupportsCancellation = true };

                _worker.DoWork += (s, eArgs) =>
                {
                    foreach (var device in devices)
                    {
                        string deviceID = Convert.ToString(device.DeviceId)?.ToLower();
                        if (string.IsNullOrEmpty(deviceID)) continue;

                        device.Connect();
                        var rootfolder = device.Root;
                        IPortableDeviceContent content = device.getContents();
                        PortableDeviceFolder.EnumerateContents(ref content, rootfolder);

                        foreach (var fileItem in rootfolder.Files)
                        {
                            if (fileItem is not PortableDeviceFolder childFolder) continue;
                            PortableDeviceFolder.EnumerateContents(ref content, childFolder);

                            foreach (var childFile in childFolder.Files)
                            {
                                if (childFile.Name != backupFolder) continue;
                                if (childFile is not PortableDeviceFolder configFolder) continue;

                                PortableDeviceFolder.EnumerateContents(ref content, configFolder);

                                var videoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                                {
                                    ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm"
                                };

                                var filesToCopy = configFolder.Files.OfType<PortableDeviceFile>()
                                    .Where(f => !existingFiles.Contains(f.Name))
                                    .Where(f => videoExtensions.Contains(Path.GetExtension(f.Name)))
                                    .ToList();

                                int totalFiles = filesToCopy.Count;

                                configFolder.CopyFolderToPC(device, transferFolderPath, filesToCopy, _worker, totalFiles, ref totalErrorFilesCount);

                                if (_worker.CancellationPending)
                                {
                                    eArgs.Cancel = true;
                                    return;
                                }

                                copiedFilesCount += filesToCopy.Count;
                                duplicateFilesCount += configFolder.Files.OfType<PortableDeviceFile>()
                                    .Count(f => existingFiles.Contains(f.Name));
                            }
                        }
                        device.Disconnect();
                    }
                };

                _worker.ProgressChanged += (s, pArgs) =>
                {
                    int percent = Math.Min(100, Math.Max(0, pArgs.ProgressPercentage));
                    _progressDialog?.SetProgress(percent);
                };

                _worker.RunWorkerCompleted += (s, eArgs) =>
                {
                    _progressDialog?.SetProgress(100);
                    _progressDialog?.Close();

                    string capDone = string.Empty;
                    string msgDone;

                    if (eArgs.Cancelled)
                    {
                        msgDone = ClsCommon.LoadAlertMessage("Home", 28, "Canceled", UserSession.UserCaptions, ref capDone);
                        if (string.IsNullOrWhiteSpace(msgDone)) msgDone = "Copy operation was canceled.";
                        ModernAlert.Show(msgDone, string.IsNullOrWhiteSpace(capDone) ? "Canceled" : capDone,
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        msgDone = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied", UserSession.UserCaptions, ref capDone);
                        if (string.IsNullOrWhiteSpace(msgDone))
                            msgDone = $"Import completed.\n{copiedFilesCount} file(s) copied.\n{duplicateFilesCount} duplicate(s) skipped.\n{totalErrorFilesCount} error(s).";
                        else
                            msgDone = msgDone.Replace("{copiedFilesCount}", copiedFilesCount + "\n")
                                              .Replace("{duplicateFilesCount}", duplicateFilesCount + "\n")
                                              .Replace("{totalErrorFilesCount}", totalErrorFilesCount.ToString());
                        ModernAlert.Show(msgDone, string.IsNullOrWhiteSpace(capDone) ? "Import Complete" : capDone,
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }

                    if (isMappedDrive)
                        ClsCommon.DisconnectNetworkDrive(transferFolderPath);
                };

                _progressDialog.Show();
                _worker.RunWorkerAsync();
            }
            catch (Exception ex)
            {
                _biz.LogError("CopyDeviceFilesAsync: " + ex.Message);
                string capErr = string.Empty;
                string msgErr = ClsCommon.LoadAlertMessage("ImportVideos", 28, "CopyOperation", UserSession.UserCaptions, ref capErr);
                if (string.IsNullOrWhiteSpace(msgErr)) msgErr = "Error during copy operation.";
                ModernAlert.Show(msgErr + " " + ex.Message, string.IsNullOrWhiteSpace(capErr) ? "Error" : capErr,
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InitializeProgressDialog()
        {
            try
            {
                string progressDialogTxt = ClsCommon.LoadDropDownDefaultValue("ImportVideos", 38, "ProgressDialog", UserSession.UserCaptions);

                _progressDialog = new ModernProgressWindow(
                    string.IsNullOrWhiteSpace(progressDialogTxt) ? "Copying files..." : progressDialogTxt)
                {
                    Owner = ModernAlert.GetOwner()
                };

                _progressDialog.CancelRequested += () =>
                {
                    if (_worker != null && _worker.IsBusy)
                        _worker.CancelAsync();
                };
            }
            catch (Exception ex)
            {
                _biz.LogError("InitializeProgressDialog: " + ex.Message);
            }
        }
    }
}
