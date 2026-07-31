using AegentCommonLibrary;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
//using WpfSession = AegentVMS.WPF.Common.UserSession;
using Microsoft.Win32;
using System;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace AegentVMS.WPF.Views
{
    public partial class GenerateDeviceListView : UserControl
    {
        // ── ComboItem helper — no DisplayMemberPath needed ──────────────────────
        private class ComboItem
        {
            public int    Id   { get; set; }
            public string Name { get; set; } = "";
            public override string ToString() => Name;
        }

        private readonly AegentBusinessAccess _biz;

        public GenerateDeviceListView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
        }

        // ── Startup ────────────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                FillVehicleComboBox();
                LoadLocalIPAddress();

                // Role-based action visibility (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnGenerate, "GenerateDeviceList", RoleAction.Create);
                ClsRoleAccessControl.ApplyActionVisibility(btnGenerateConnString, "GenerateDeviceList", RoleAction.Create);

                //SetStatus("Ready.");
                LoadCaptions();
            }
            catch (Exception ex)
            {
                _biz.LogError("GenerateDeviceListView Loaded: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }

        // ── Caption loading ────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "GenerateScripts");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "GenerateScripts", "FormGenerateDeviceList", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderGenerateDeviceList != null)
                //    lblHeaderGenerateDeviceList.Text = header;
            }
            catch (Exception ex)
            {
                _biz.LogError("GenerateDeviceListView.LoadCaptions: " + ex.Message);
            }
        }

        // ── Data loading ──────────────────────────────────────────────────────

        private void FillVehicleComboBox()
        {
            try
            {
                if (cbVehicle == null) return;

                int vehicleType = Convert.ToInt32(AegentConstants.VehicleType);
                var groups      = _biz.GetGroupsByType(vehicleType, UserSession.CustomerID);

                var list = (groups ?? Enumerable.Empty<Groups>())
                    .Select(g => new ComboItem { Id = g.GroupID, Name = g.GroupName ?? "" })
                    .ToList();

                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "GenerateScripts", 38, "Vehicle", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Vehicle --";
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });

                cbVehicle.ItemsSource   = list;
                cbVehicle.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                _biz.LogError("FillVehicleComboBox: " + ex.Message);
                //SetStatus("Error loading vehicles: " + ex.Message);
            }
        }

        private void LoadLocalIPAddress()
        {
            try
            {
                if (txtIPAddress == null) return;

                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        txtIPAddress.Text = ip.ToString();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadLocalIPAddress: " + ex.Message);
            }
        }

        // ── Generate XML ──────────────────────────────────────────────────────

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            string alertCaption = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                if (cbVehicle == null) return;

                var selected = cbVehicle.SelectedItem as ComboItem;
                if (selected == null || selected.Id == 0)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "ValidVehicle",
                                         UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please select a vehicle.";
                    ModernAlert.Show(alertMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                //SetStatus("Generating XML...");

                string xmlString = _biz.Get_DeviceListByVehicleType(UserSession.CustomerID, selected.Id);

                if (string.IsNullOrWhiteSpace(xmlString))
                {
                    alertMsg = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "DeviceListEmpty",
                                         UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "No devices found for the selected vehicle.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "No Data";
                    ModernAlert.Show(alertMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    //SetStatus("No data returned.");
                    return;
                }

                if (txt_xmldata != null)
                    txt_xmldata.Text = xmlString;

                // Offer save-file dialog
                var saveDialog = new SaveFileDialog
                {
                    Filter   = "XML Files (*.xml)|*.xml|All Files (*.*)|*.*",
                    Title    = "Save Device List XML",
                    FileName = "DeviceList.xml"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    File.WriteAllText(saveDialog.FileName, xmlString, Encoding.UTF8);

                    alertMsg = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "DeviceListXMLSave",
                                         UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "XML file saved successfully.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Success";
                    ModernAlert.Show(alertMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    //SetStatus($"Saved: {saveDialog.FileName}");
                }
                else
                {
                    //SetStatus("XML generated (save cancelled).");
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("btnGenerate_Click: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "DeviceListXMLError",
                                     UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error generating device list:";
                if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Error";
                ModernAlert.Show(alertMsg + " " + ex.Message, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                //SetStatus("Error: " + ex.Message);
            }
        }


        // ── Generate Connection String ─────────────────────────────────────────

        private void btnGenerateConnString_Click(object sender, RoutedEventArgs e)
        {
            // Mirrors WinForms btnGenerateConnString_Click exactly: blank IP and
            // invalid IP format each show their own caption-driven alert; the
            // catch block only logs (no alert), same as the legacy form.
            string alertCaption = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                if (txtIPAddress == null || txtResult == null) return;

                if (!string.IsNullOrEmpty(txtIPAddress.Text))
                {
                    if (IsValidIP(txtIPAddress.Text))
                    {
                        string strcnn = ConfigurationManager.ConnectionStrings["vmsdbconn"].ConnectionString.ToString();
                        string _ConnectionString = ClsAegentCommon.GenerateLogo(strcnn, 2);
                        _ConnectionString = _ConnectionString.Replace("Host=localhost", $"Host={txtIPAddress.Text.Trim()}");
                        txtResult.Text = ClsAegentCommon.GenerateLogo(_ConnectionString, 1);
                    }
                    else
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "ValidIPAddress",
                                             UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Please enter a valid IP Address.";
                        if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Validation";
                        ModernAlert.Show(alertMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    alertMsg = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "BlankIPAddress",
                                         UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "IP Address cannot be blank.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Validation";
                    ModernAlert.Show(alertMsg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("GenerateConnString: " + ex.Message);
            }
        }

        private bool IsValidIP(string ipString)
        {
            if (string.IsNullOrWhiteSpace(ipString))
                return false;
            string pattern = @"^((25[0-5]|2[0-4]\d|1\d{2}|[1-9]?\d)\.){3}" +
                             @"(25[0-5]|2[0-4]\d|1\d{2}|[1-9]?\d)$";
            return Regex.IsMatch(ipString, pattern);
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }
        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }
    }
}
