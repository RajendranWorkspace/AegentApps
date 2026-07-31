using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using static Azure.Core.HttpHeader;

namespace AegentVMS.WPF.Views
{
    // ComboItem, DeviceItem defined in SharedViewTypes.cs

    public partial class MapUserAccessView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private bool _suppressSelectionChanged = false;

        public MapUserAccessView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        private void SetStatus(string message)
        {
            if (txtStatus != null) txtStatus.Text = message;
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadUsers();

                // Role-based: per the role spec, Save Access is enabled with EITHER
                // Create or Update on MapUserAccess, and stays visible (just greyed
                // out) for Read-only users rather than being hidden.
                bool canSaveAccess = ClsRoleAccessControl.CanCreate("MapUserAccess")
                                  || ClsRoleAccessControl.CanUpdate("MapUserAccess");
                if (btnSubmit != null)
                {
                    btnSubmit.IsEnabled  = canSaveAccess;
                    btnSubmit.Visibility = Visibility.Visible;
                }

                //SetStatus("Select a user to manage device access.");
                LoadCaptions();
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccessView Load: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);

                string alertCap = string.Empty;
                string alertMsg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "MapUserAccessForm", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(alertMsg) ? "Error loading form: " : alertMsg + " ") + ex.Message,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "MapUserAccess");

                // CaptionType=39 — page header
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "MapUserAccess", "FormMapUserAccess", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderMapUserAccess != null)
                //    lblHeaderMapUserAccess.Text = header;
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccessView LoadCaptions: " + ex.Message);
            }
        }

        private void LoadUsers()
        {
            try
            {
                var users = _biz.GetUsers(UserSession.CustomerID);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "MapUserAccess", 38, "User", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select User --";

                var list  = (users ?? Enumerable.Empty<UserDto>())
                             .Select(u => new ComboItem { Id = u.UserID, Name = u.FullName ?? "" })
                             .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                if (cbUser != null) { cbUser.ItemsSource = list; cbUser.SelectedIndex = 0; }
            }
            catch (Exception ex) { _biz.LogError("LoadUsers: " + ex.Message); }
        }

        private void cbUser_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressSelectionChanged) return;
            LoadDeviceAccess();
        }

        private void LoadDeviceAccess()
        {
            try
            {
                int userId = (cbUser?.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
                    ? UserSession.UserID
                    : Convert.ToInt32(cbUser.SelectedValue);

                var allDevices = _biz.GetUserDeviceDetails(UserSession.CustomerID, userId)
                                .GroupBy(d => d.DeviceItemID)
                                .Select(g => new DeviceItem { DeviceItemID = g.Key, DeviceName = g.First().DeviceName ?? "" })
                                .ToList();

                int rawSelectedValue = cbUser?.SelectedValue == null ? 0 : Convert.ToInt32(cbUser.SelectedValue);
                var userDeviceAccess = _biz.GetUserDeviceAccess(rawSelectedValue);
                var accessibleDeviceItemIDs = userDeviceAccess.Select(a => a.DeviceItemID).ToList();

                var camerasToMove = allDevices.Where(d => accessibleDeviceItemIDs.Contains(d.DeviceItemID)).ToList();
                var remainingCameras = allDevices.Where(d => !accessibleDeviceItemIDs.Contains(d.DeviceItemID)).ToList();

                if (listBoxCameras != null) listBoxCameras.ItemsSource = remainingCameras;
                if (listBoxAccess != null) listBoxAccess.ItemsSource = camerasToMove;

                //SetStatus($"Loaded access for user. {camerasToMove.Count} device(s) assigned.");
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadDeviceAccess: " + ex.Message);
                //SetStatus("Error loading device access: " + ex.Message);
            }
        }

        private void btnMoveAllToAccessList_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxCameras == null || listBoxAccess == null) return;
                if (cbUser?.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage(
                        "MapUserAccess", 28, "NoUserSelected", UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Please select a user." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                var all = listBoxCameras.ItemsSource as List<DeviceItem> ?? new List<DeviceItem>();
                var acc = listBoxAccess.ItemsSource  as List<DeviceItem> ?? new List<DeviceItem>();
                acc.AddRange(all);
                listBoxCameras.ItemsSource = new List<DeviceItem>();
                listBoxAccess.ItemsSource  = acc.ToList();
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccessView MoveAllToAccessList: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "MoveAllToAccessList", UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnMoveSelectedDevice_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxCameras == null || listBoxAccess == null) return;

                if (cbUser?.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage(
                        "MapUserAccess", 28, "NoUserSelected", UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Please select a user." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (listBoxCameras.SelectedItem == null && listBoxCameras.Items.Count == 1)
                    listBoxCameras.SelectedIndex = 0; // auto-select the only device

                if (listBoxCameras.SelectedItem is not DeviceItem item)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage(
                        "MapUserAccess", 28, "SelectDeviceFromList", UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Please select a device from the list." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var cam = listBoxCameras.ItemsSource as List<DeviceItem> ?? new List<DeviceItem>();
                var acc = listBoxAccess.ItemsSource  as List<DeviceItem> ?? new List<DeviceItem>();
                cam.Remove(item);
                acc.Add(item);
                listBoxCameras.ItemsSource = cam.ToList();
                listBoxAccess.ItemsSource  = acc.ToList();
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccessView MoveSelectedDevice: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "SelectDeviceFromListError", UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnMoveDeviceToCamList_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxCameras == null || listBoxAccess == null) return;

                if (listBoxAccess.SelectedItem is not DeviceItem item)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage(
                        "MapUserAccess", 28, "DeviceFromAccessList", UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Please select a device from the access list." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var cam = listBoxCameras.ItemsSource as List<DeviceItem> ?? new List<DeviceItem>();
                var acc = listBoxAccess.ItemsSource  as List<DeviceItem> ?? new List<DeviceItem>();
                acc.Remove(item);
                cam.Add(item);
                listBoxCameras.ItemsSource = cam.ToList();
                listBoxAccess.ItemsSource  = acc.ToList();
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccessView MoveDeviceToCamList: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "DeviceFromAccessListError", UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnMoveAllToCameraList_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (listBoxCameras == null || listBoxAccess == null) return;
                var all = listBoxAccess.ItemsSource  as List<DeviceItem> ?? new List<DeviceItem>();
                var cam = listBoxCameras.ItemsSource as List<DeviceItem> ?? new List<DeviceItem>();
                cam.AddRange(all);
                listBoxCameras.ItemsSource = cam.ToList();
                listBoxAccess.ItemsSource  = new List<DeviceItem>();
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccessView MoveAllToCameraList: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "ErrorOccured", UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                if (cbUser?.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
                {
                    alertMsg = ClsCommon.LoadAlertMessage(
                        "MapUserAccess", 28, "SelectUser", UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Please select a user." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                int userId = Convert.ToInt32(cbUser.SelectedValue);

                // Delete existing access then re-insert
                _biz.DeleteUserDeviceAccess(new DeviceUserAccessParams { UserID = userId });

                var granted = listBoxAccess?.ItemsSource as List<DeviceItem> ?? new List<DeviceItem>();
                foreach (var d in granted)
                _biz.InsertDeviceUserAccess(new DeviceUserAccessParams
                    { UserID = userId, DeviceItemID = d.DeviceItemID, IsActive = true });

                        //SetStatus($"Access saved for user. {granted.Count} device(s) assigned.");

                alertMsg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "DeviceAccessUpdated", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    string.IsNullOrWhiteSpace(alertMsg) ? "Device access saved successfully." : alertMsg,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccess Save: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "UpdateDeviceAccessError", UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(alertMsg) ? "Error saving access: " : alertMsg + " ") + ex.Message,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnMoveSelectedToAccess_Click(object sender, RoutedEventArgs e)
        {
            var selected = listBoxCameras.SelectedItems.Cast<DeviceItem>().ToList();
            var access   = (listBoxAccess.ItemsSource as List<DeviceItem>) ?? new List<DeviceItem>();
            var cameras  = (listBoxCameras.ItemsSource as List<DeviceItem>) ?? new List<DeviceItem>();
            foreach (var item in selected) if (!access.Any(a => a.DeviceItemID == item.DeviceItemID)) access.Add(item);
            cameras.RemoveAll(c => selected.Any(s => s.DeviceItemID == c.DeviceItemID));
            listBoxCameras.ItemsSource = null; listBoxCameras.ItemsSource = cameras;
            listBoxAccess.ItemsSource  = null; listBoxAccess.ItemsSource  = access;
        }

        private void btnMoveAllToAccess_Click(object sender, RoutedEventArgs e)
        {
            var access  = (listBoxAccess.ItemsSource  as List<DeviceItem>) ?? new List<DeviceItem>();
            var cameras = (listBoxCameras.ItemsSource as List<DeviceItem>) ?? new List<DeviceItem>();
            foreach (var item in cameras) if (!access.Any(a => a.DeviceItemID == item.DeviceItemID)) access.Add(item);
            listBoxCameras.ItemsSource = null; listBoxCameras.ItemsSource = new List<DeviceItem>();
            listBoxAccess.ItemsSource  = null; listBoxAccess.ItemsSource  = access;
        }

        private void btnMoveSelectedToCamera_Click(object sender, RoutedEventArgs e)
        {
            var selected = listBoxAccess.SelectedItems.Cast<DeviceItem>().ToList();
            var access   = (listBoxAccess.ItemsSource  as List<DeviceItem>) ?? new List<DeviceItem>();
            var cameras  = (listBoxCameras.ItemsSource as List<DeviceItem>) ?? new List<DeviceItem>();
            foreach (var item in selected) if (!cameras.Any(c => c.DeviceItemID == item.DeviceItemID)) cameras.Add(item);
            access.RemoveAll(a => selected.Any(s => s.DeviceItemID == a.DeviceItemID));
            listBoxCameras.ItemsSource = null; listBoxCameras.ItemsSource = cameras;
            listBoxAccess.ItemsSource  = null; listBoxAccess.ItemsSource  = access;
        }

        private void btnMoveAllToCamera_Click(object sender, RoutedEventArgs e)
        {
            var cameras = (listBoxCameras.ItemsSource as List<DeviceItem>) ?? new List<DeviceItem>();
            var access  = (listBoxAccess.ItemsSource  as List<DeviceItem>) ?? new List<DeviceItem>();
            foreach (var item in access) if (!cameras.Any(c => c.DeviceItemID == item.DeviceItemID)) cameras.Add(item);
            listBoxAccess.ItemsSource  = null; listBoxAccess.ItemsSource  = new List<DeviceItem>();
            listBoxCameras.ItemsSource = null; listBoxCameras.ItemsSource = cameras;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
            }
            catch (Exception ex)
            {
                _biz.LogError("MapUserAccessView Cancel: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage(
                    "MapUserAccess", 28, "HidingForm", UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
