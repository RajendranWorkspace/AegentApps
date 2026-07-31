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

namespace AegentVMS.WPF.Windows
{
    public class DeviceItem
    {
        public int    DeviceItemID { get; set; }
        public string DeviceName   { get; set; } = "";
        public override string ToString() => DeviceName;
    }

    public partial class SelectDevicePopup : System.Windows.Window
    {
        private readonly AegentBusinessAccess _biz;
        private List<DeviceItem> _allDevices  = new();
        private List<DeviceItem> _available   = new();
        private List<DeviceItem> _selected    = new();

        /// <summary>Result: names of selected devices after OK.</summary>
        public List<string> SelectedDeviceNames { get; private set; } = new();

        public SelectDevicePopup()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Load captions
                if (UserSession.UserCaptions != null)
                {
                    ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "SelectDevice");

                    string title = ClsCommon.LoadFormHeaderValueWPF("SelectDevice", "FormSelectDevice", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(title)) this.Title = title;

                    // Named label overrides via dropdown values
                    string availLbl = ClsCommon.LoadDropDownDefaultValue("SelectDevice", 38, "AvailableDevices", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(availLbl) && lblFilterDevice != null)
                        lblFilterDevice.Text = availLbl;

                    string selLbl = ClsCommon.LoadDropDownDefaultValue("SelectDevice", 38, "SelectedDevices", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(selLbl) && lblSelectDevice != null)
                        lblSelectDevice.Text = selLbl;

                    string maxLbl = ClsCommon.LoadDropDownDefaultValue("SelectDevice", 38, "MaxDevicesAllowed", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(maxLbl) && lblMaxDevices != null)
                        lblMaxDevices.Text = maxLbl;

                    string addBtn = ClsCommon.LoadDropDownDefaultValue("SelectDevice", 38, "AddToReview", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(addBtn) && btnSubmit != null)
                        btnSubmit.Content = addBtn;

                    string cancelBtn = ClsCommon.LoadDropDownDefaultValue("SelectDevice", 38, "Cancel", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(cancelBtn) && btnCancel != null)
                        btnCancel.Content = cancelBtn;
                }

                var dt = _biz.GetDevicesByID(UserSession.CustomerID, UserSession.UserID);
                if (dt != null)
                {
                    _allDevices = dt.AsEnumerable()
                        .Select(r => new DeviceItem
                        {
                            DeviceItemID = r.IsNull("deviceitemid") ? 0 : Convert.ToInt32(r["deviceitemid"]),
                            DeviceName   = r.IsNull("devicename")   ? "" : Convert.ToString(r["devicename"]) ?? ""
                        })
                        .GroupBy(d => d.DeviceItemID)
                        .Select(g => g.First())
                        .OrderBy(d => d.DeviceName)
                        .ToList();
                }

                _available = new List<DeviceItem>(_allDevices);
                RefreshLists();
            }
            catch (Exception ex)
            {
                _biz.LogError("SelectDevicePopup Load: " + ex.Message);
            }
        }

        // ── Search ────────────────────────────────────────────────────────────

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string q = txtSearch?.Text?.Trim().ToLower() ?? "";

            // Filter from allDevices minus already selected
            var inSelected = _selected.Select(s => s.DeviceItemID).ToHashSet();
            _available = string.IsNullOrEmpty(q)
                ? _allDevices.Where(d => !inSelected.Contains(d.DeviceItemID)).ToList()
                : _allDevices.Where(d => !inSelected.Contains(d.DeviceItemID)
                                      && d.DeviceName.ToLower().Contains(q)).ToList();

            listAvailable.ItemsSource = null;
            listAvailable.ItemsSource = _available;
            listAvailable.DisplayMemberPath = "DeviceName";
        }

        // ── Move right (available → selected) ────────────────────────────────

        private void btnMoveRight_Click(object sender, RoutedEventArgs e)
            => MoveToSelected(listAvailable.SelectedItem as DeviceItem);

        private void listAvailable_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
            => MoveToSelected(listAvailable.SelectedItem as DeviceItem);

        private void MoveToSelected(DeviceItem? device)
        {
            if (device == null)
            {
                string alertCap = "", alertMsg = ClsCommon.LoadAlertMessage("SelectDevice", 28, "SelectDeviceFromList", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please select a device from the list.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_selected.Count >= 4)
            {
                string alertCap = "", alertMsg = ClsCommon.LoadAlertMessage("SelectDevice", 28, "MaxDeviceLimitReached", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Maximum 4 devices allowed.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_selected.Any(d => d.DeviceItemID == device.DeviceItemID))
            {
                string alertCap = "", alertMsg = ClsCommon.LoadAlertMessage("SelectDevice", 28, "ExistingList", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = $"{device.DeviceName} is already in the selected list.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _selected.Add(device);
            _available.Remove(device);
            RefreshLists();
        }

        // ── Move left (selected → available) ─────────────────────────────────

        private void btnMoveLeft_Click(object sender, RoutedEventArgs e)
            => MoveToAvailable(listSelected.SelectedItem as DeviceItem);

        private void listSelected_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
            => MoveToAvailable(listSelected.SelectedItem as DeviceItem);

        private void MoveToAvailable(DeviceItem? device)
        {
            if (device == null)
            {
                string alertCap = "", alertMsg = ClsCommon.LoadAlertMessage("SelectDevice", 28, "DeviceFromAccessList", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please select a device from the selected list.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _selected.Remove(device);
            _available.Add(device);
            _available = _available.OrderBy(d => d.DeviceName).ToList();
            RefreshLists();
        }

        // ── Refresh ListBoxes ─────────────────────────────────────────────────

        private void RefreshLists()
        {
            listAvailable.ItemsSource    = null;
            listAvailable.ItemsSource    = _available;
            listAvailable.DisplayMemberPath = "DeviceName";

            listSelected.ItemsSource     = null;
            listSelected.ItemsSource     = _selected;
            listSelected.DisplayMemberPath = "DeviceName";

            if (lblCount != null)
                lblCount.Text = $" ({_selected.Count} / 4)";
        }

        // ── Submit ────────────────────────────────────────────────────────────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            if (_selected.Count == 0)
            {
                string alertCap = "", alertMsg = ClsCommon.LoadAlertMessage("SelectDevice", 28, "SelectDevice", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please add at least one device to the selected list.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_selected.Count > 4)
            {
                string alertCap = "", alertMsg = ClsCommon.LoadAlertMessage("SelectDevice", 28, "MaximumDevice", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Maximum 4 devices allowed.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SelectedDeviceNames = _selected.Select(d => d.DeviceName).ToList();
            DialogResult = true;
            Close();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
