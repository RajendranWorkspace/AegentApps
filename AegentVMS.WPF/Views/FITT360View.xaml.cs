using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AegentDataLibrary.DataModels;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using UserSession = AegentDataLibrary.DataModels.UserSession;

namespace AegentVMS.WPF.Views
{
    public partial class FITT360View : UserControl
    {
        // ── ComboItem helper — no DisplayMemberPath needed ──────────────────────
        private class ComboItem
        {
            public int    Id   { get; set; }
            public string Name { get; set; } = "";
            public override string ToString() => Name;
        }

        // ── Device file row ────────────────────────────────────────────────────
        private class DeviceFileRow
        {
            public bool     IsSelected  { get; set; }
            public string   FileName    { get; set; } = "";
            public DateTime FileDate    { get; set; }
            public long     FileSizeBytes { get; set; }
            public string   SizeDisplay  => FileSizeBytes >= 1_048_576
                ? $"{FileSizeBytes / 1_048_576.0:F1} MB"
                : $"{FileSizeBytes / 1024.0:F1} KB";
        }

        // ── Device row for the ComboBox ────────────────────────────────────────
        private class DeviceRow
        {
            public int    DeviceItemID { get; set; }
            public string DeviceName   { get; set; } = "";
            public override string ToString() => DeviceName;
        }

        private readonly AegentBusinessAccess              _biz;
        private readonly ObservableCollection<DeviceRow>   _deviceList  = new ObservableCollection<DeviceRow>();
        private readonly ObservableCollection<DeviceFileRow> _fileList  = new ObservableCollection<DeviceFileRow>();

        // Status properties consumed by XAML bindings
        public string DeviceStatus { get; private set; } = "Unknown";
        public string BatteryLevel { get; private set; } = "--";
        public string StorageInfo  { get; private set; } = "--";
        public string StatusText   { get; private set; } = "Ready.";

        public FITT360View()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            Loaded += FITT360View_Loaded;
        }

        // ── Startup ────────────────────────────────────────────────────────────

        private void FITT360View_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadDeviceList();
            }
            catch (Exception ex)
            {
                _biz.LogError("FITT360View Loaded: " + ex.Message);
                UpdateStatus("Load error: " + ex.Message);
            }
        }

        // ── Device list ────────────────────────────────────────────────────────

        private void LoadDeviceList()
        {
            try
            {
                _deviceList.Clear();

                var devices = _biz.GetLiveDevices(UserSession.CustomerID, UserSession.UserID)
                              ?? new List<DeviceDetails>();

                // Filter to FITT360 device type (DeviceTypeID == 11 = web/body-worn camera)
                //foreach (var dev in devices.Where(d => d.DeviceTypeID == 11)
                //                           .OrderBy(d => d.DeviceName))
                //{
                //    _deviceList.Add(new DeviceRow
                //    {
                //        DeviceItemID = dev.DeviceItemID,
                //        DeviceName   = dev.DeviceName ?? $"Device {dev.DeviceItemID}"
                //    });
                //}

                UpdateStatus($"Loaded {_deviceList.Count} FITT360 device(s).");
            }
            catch (Exception ex)
            {
                _biz.LogError("FITT360 LoadDeviceList: " + ex.Message);
                UpdateStatus("Error loading devices: " + ex.Message);
            }
        }

        //private void LoadDeviceFiles(int deviceItemID)
        //{
        //    try
        //    {
        //        _fileList.Clear();

        //        // Retrieve files for the selected device from BAL
        //        var files = _biz.GetDeviceFiles(deviceItemID) ?? new System.Data.DataTable();

        //        foreach (System.Data.DataRow row in files.Rows)
        //        {
        //            _fileList.Add(new DeviceFileRow
        //            {
        //                FileName      = row["FileName"]?.ToString()    ?? "",
        //                FileDate      = row["FileDate"] is DateTime dt ? dt : DateTime.MinValue,
        //                FileSizeBytes = row["FileSize"] is long sz      ? sz : 0L
        //            });
        //        }

        //        UpdateStatus($"Loaded {_fileList.Count} file(s) for device {deviceItemID}.");
        //    }
        //    catch (Exception ex)
        //    {
        //        _biz.LogError("FITT360 LoadDeviceFiles: " + ex.Message);
        //        UpdateStatus("Error loading device files: " + ex.Message);
        //    }
        //}

        // ── Private helpers ────────────────────────────────────────────────────

        private void UpdateStatus(string msg)
        {
            StatusText = msg;
        }

        private DeviceRow? SelectedDevice()
        {
            // The XAML ComboBox is unbound (ItemsSource set in code-behind)
            // but in code-behind mode we track selection directly
            return null; // extended by the host when needed
        }

        // ── No-op implementations matching XAML x:Name references ─────────────
        // FITT360View.xaml uses {Binding ...} for all commands, so there are no
        // Click= event attributes in XAML.  This code-behind owns the data
        // loading and supports future direct event wiring.

        // Called externally or by sub-views if needed
        public void RefreshDevices()
        {
            try
            {
                LoadDeviceList();
            }
            catch (Exception ex)
            {
                _biz.LogError("FITT360 RefreshDevices: " + ex.Message);
                UpdateStatus("Refresh error: " + ex.Message);
            }
        }

        //public void ImportSelectedFiles(int deviceItemID)
        //{
        //    try
        //    {
        //        var selected = _fileList.Where(f => f.IsSelected).ToList();
        //        if (!selected.Any())
        //        {
        //            ModernAlert.Show("No files selected for import.", "Import",
        //                MessageBoxButton.OK, MessageBoxImage.Warning);
        //            return;
        //        }

        //        // Delegate import to BAL — pass list of file names
        //        foreach (var file in selected)
        //        {
        //            _biz.ImportDeviceFile(deviceItemID, file.FileName);
        //        }

        //        ModernAlert.Show($"{selected.Count} file(s) imported successfully.", "Import",
        //            MessageBoxButton.OK, MessageBoxImage.Information);

        //        UpdateStatus($"Imported {selected.Count} file(s).");
        //    }
        //    catch (Exception ex)
        //    {
        //        _biz.LogError("FITT360 ImportSelectedFiles: " + ex.Message);
        //        ModernAlert.Show("Error importing files: " + ex.Message, "Error",
        //            MessageBoxButton.OK, MessageBoxImage.Error);
        //        UpdateStatus("Import error: " + ex.Message);
        //    }
        //}

        //public void CheckBattery(int deviceItemID)
        //{
        //    try
        //    {
        //        string level = _biz.GetDeviceBatteryLevel(deviceItemID);
        //        BatteryLevel = string.IsNullOrWhiteSpace(level) ? "--" : level;
        //        UpdateStatus($"Battery: {BatteryLevel}");
        //    }
        //    catch (Exception ex)
        //    {
        //        _biz.LogError("FITT360 CheckBattery: " + ex.Message);
        //        UpdateStatus("Battery check error: " + ex.Message);
        //    }
        //}

        public void ConfigureDevice(int deviceItemID)
        {
            try
            {
                UpdateStatus($"Opening configuration for device {deviceItemID}…");
                ModernAlert.Show($"Configuration for device {deviceItemID} — not yet implemented.",
                    "Configure", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _biz.LogError("FITT360 ConfigureDevice: " + ex.Message);
                UpdateStatus("Configure error: " + ex.Message);
            }
        }
    }
}
