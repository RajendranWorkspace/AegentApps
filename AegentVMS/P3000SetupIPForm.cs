using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AegentVMS
{
    public partial class P3000SetupIPForm : Form
    {
        public int CameraCount { get; set; }
        public DataTable dtCameraList { get; set; }

        public P3000SetupIPForm()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "P3000SetupIPForm");
            string headervalue = ClsCommon.LoadFormHeaderValue("P3000SetupIPForm", 39, "P3000SetupIPForm", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
        }

        private void P3000SetupIPForm_Load(object sender, EventArgs e)
        {
            try
            {
                LoadGatewayAddress();
                CameraListdataGridView.AllowUserToAddRows = false;
                this.AutoScroll = true;
            }
            catch (Exception)
            {

                throw;
            }
        }
        private void LoadGatewayAddress()
        {
            try
            {
                var gateways = NetworkInterface.GetAllNetworkInterfaces()
                  .Where(n => n.OperationalStatus == OperationalStatus.Up)
                  .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                  .SelectMany(n => n.GetIPProperties().GatewayAddresses)
                  .Select(g => g.Address)
                  .Where(a => !a.ToString().Equals("0.0.0.0") && !a.ToString().Equals("::"))
                  .Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) // IPv4 only
                  .Distinct()
                  .Select(a => new { Display = a.ToString(), Address = a })
                  .ToList();
                GatewaycomboBox.DisplayMember = "Display";
                GatewaycomboBox.ValueMember = "Address";
                GatewaycomboBox.DataSource = gateways;
                GenerateIPAddresses(Convert.ToString(gateways[0].Address), 1, CameraCount);
                List<string> SSIDaddresses = new List<string>();

                var networks = GatewayWiFiScanner.GetAvailableNetworksForGateway(Convert.ToString(gateways[0].Address));
                foreach (var netobj in networks)
                {
                    string SSID = netobj.SSID;
                    SSIDaddresses.Add(SSID);
                }
                SSIDcomboBox.DataSource = SSIDaddresses.ToList();

            }
            catch (Exception)
            {

                throw;
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        private void GatewaycomboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            GenerateIPAddresses(Convert.ToString(GatewaycomboBox.SelectedValue), 1, CameraCount);
            List<string> SSIDaddresses = new List<string>();
            var networks = GatewayWiFiScanner.GetAvailableNetworksForGateway(Convert.ToString(GatewaycomboBox.SelectedValue));
            foreach (var netobj in networks)
            {
                string SSID = netobj.SSID;
                SSIDaddresses.Add(SSID);
            }
            SSIDcomboBox.DataSource = SSIDaddresses.ToList();

        }

        private List<IPAddress> GenerateIPAddresses(string gatewayAddress, int startcnt, int endcount)
        {
            // Parse the gateway address
            IPAddress gatewayIP = IPAddress.Parse(gatewayAddress);
            byte[] gatewayBytes = gatewayIP.GetAddressBytes();
            // Create a list to hold the generated IP addresses
            List<IPAddress> ipAddresses = new List<IPAddress>();
            // Generate IP addresses starting from the gateway address
            for (int i = startcnt; i <= endcount; i++)
            {

                // Increment the last byte for each new IP address
                byte[] newIPBytes = (byte[])gatewayBytes.Clone();
                newIPBytes[3] += (byte)(i - 1); // Increment the last byte
                // Create a new IPAddress object and add it to the list
                IPAddress newIP = new IPAddress(newIPBytes);
                ipAddresses.Add(newIP);
                if (i == startcnt)
                {
                    txtStartIP.Text = newIP.ToString();
                }

                if (i == endcount)
                {
                    txtEndIP.Text = newIP.ToString();
                }
            }
            return ipAddresses;
        }

        public static string GetSSIDFromGateway(string gatewayIP)
        {
            try
            {
                // First, find the network interface that uses this gateway
                var networkInterface = GetNetworkInterfaceByGateway(gatewayIP);
                if (networkInterface == null)
                    return null;

                // Query WMI for WiFi profiles
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_NetworkAdapter WHERE NetConnectionStatus=2"))
                {
                    foreach (ManagementObject adapter in searcher.Get())
                    {
                        var adapterName = adapter["NetConnectionID"]?.ToString();
                        if (adapterName == networkInterface.Name)
                        {
                            return GetCurrentSSID();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //Console.WriteLine($"Error: {ex.Message}");
            }

            return null;
        }

        private static NetworkInterface GetNetworkInterfaceByGateway(string gatewayIP)
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus == OperationalStatus.Up)
                {
                    var ipProps = ni.GetIPProperties();
                    foreach (var gateway in ipProps.GatewayAddresses)
                    {
                        if (gateway.Address.ToString() == gatewayIP)
                        {
                            return ni;
                        }
                    }
                }
            }
            return null;
        }

        private static string GetCurrentSSID()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled=True"))
                {
                    foreach (ManagementObject adapter in searcher.Get())
                    {
                        var defaultGateway = adapter["DefaultIPGateway"] as string[];
                        if (defaultGateway != null && defaultGateway.Length > 0)
                        {
                            // Use netsh command to get current WiFi profile
                            return GetSSIDUsingNetsh();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //Console.WriteLine($"Error getting SSID: {ex.Message}");
            }

            return null;
        }

        public static string GetSSIDUsingNetsh()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = "wlan show profiles",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    // Get current connection
                    psi.Arguments = "wlan show interfaces";
                    using (Process interfaceProcess = Process.Start(psi))
                    {
                        string interfaceOutput = interfaceProcess.StandardOutput.ReadToEnd();
                        interfaceProcess.WaitForExit();

                        // Extract SSID from interface output
                        Match match = Regex.Match(interfaceOutput, @"SSID\s*:\s*(.+)");
                        if (match.Success)
                        {
                            return match.Groups[1].Value.Trim();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //Console.WriteLine($"Error: {ex.Message}");
            }

            return null;
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            bool IsSuccess = false;
            string result = string.Empty;
            try
            {
                if (string.IsNullOrWhiteSpace(txtWifiPassword.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "ValidateWifiPassword", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show("Wi-Fi Password cannot be empty.",
                    //                "Validation Error",
                    //                MessageBoxButtons.OK,
                    //                MessageBoxIcon.Warning);
                    txtWifiPassword.Focus();
                    return;
                }

                foreach (DataGridViewRow row in CameraListdataGridView.Rows)
                {
                    if (row.IsNewRow) continue;
                    string wifiAddress = row.Cells["WifiAddress"].Value?.ToString();
                    if (string.IsNullOrEmpty(wifiAddress))
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "ValidateWifiAddress", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                     //   MessageBox.Show("WifiAddress cannot be empty.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                foreach (DataGridViewRow row in CameraListdataGridView.Rows)
                {
                    if (row.IsNewRow) continue;

                    string model = row.Cells["Model"].Value?.ToString();
                    string deviceId = row.Cells["DeviceID"].Value?.ToString();
                    string deviceName = row.Cells["DeviceName"].Value?.ToString();
                    string ipAddress = row.Cells["IPAddress"].Value?.ToString();
                    string wifiAddress = row.Cells["WifiAddress"].Value?.ToString();
                    string status = row.Cells["Status"].Value?.ToString();



                    ClsCameraSettings objclscamera = new ClsCameraSettings();
                    CameraSettings objsettingsinfo = new CameraSettings();
                    objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                    int statuscode = 0; 
                    //Step 1:Set admin
                    objsettingsinfo.SettingType = "admin-set";
                    objsettingsinfo.Enable = "true";
                    objsettingsinfo.IPAddress = ipAddress;
                    IsSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                    
                    if (IsSuccess)
                    {
                        result = string.Empty;
                        statuscode = 0;
                        //Step 2:Set wifi setstatic
                        objsettingsinfo.SettingType = "wifi-setstatic";
                        objsettingsinfo.ssid = SSIDcomboBox.Text;
                        objsettingsinfo.password = txtWifiPassword.Text;
                        objsettingsinfo.ip = wifiAddress;
                        objsettingsinfo.gateway = GatewaycomboBox.Text;
                        objsettingsinfo.dns = "";
                        objsettingsinfo.Enable = "true";
                        IsSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                        if (IsSuccess)
                        {
                            //Step 3:Set RTSP
                            result = string.Empty;
                            statuscode = 0;
                            objsettingsinfo.SettingType = "RTSP";
                            objsettingsinfo.Enable = "true";
                            IsSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                            if (IsSuccess)
                            {

                                //Step 4:UPDATE Live Details in deviceimports Table

                                string rtspUrl = "rtsp://" + wifiAddress + ":8551/all";

                                string liveDetails = string.Empty;

                                var liveDetailsObj = new XElement("LiveDetails",
                                        new XElement("ProtocolType", 19),
                                        new XElement("URL", rtspUrl),
                                        new XElement("Username", ""),
                                        new XElement("Password", "")
                                    );

                                liveDetails = liveDetailsObj.ToString(SaveOptions.DisableFormatting);
                                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                                commonService.UpdateDeviceLiveDetails(UserSession.CustomerID, deviceId, liveDetails);

                            }
                            else
                            {
                                if (statuscode == 500)
                                {
                                    result = string.Empty;
                                    statuscode = 0;
                                    //Step 3:Set RTSP
                                    objsettingsinfo.SettingType = "RTSP";
                                    objsettingsinfo.Enable = "false";
                                    //objsettingsinfo.IPAddress = wifiAddress;
                                    IsSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                                    result = string.Empty;
                                    statuscode = 0;
                                    objsettingsinfo.SettingType = "RTSP";
                                    objsettingsinfo.Enable = "true";
                                    //objsettingsinfo.IPAddress = wifiAddress;
                                    IsSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                                    if (IsSuccess)
                                    {
                                        string rtspUrl = "rtsp://" + wifiAddress + ":8551/all";

                                        string liveDetails = string.Empty;

                                        var liveDetailsObj = new XElement("LiveDetails",
                                                new XElement("ProtocolType", 19),
                                                new XElement("URL", rtspUrl),
                                                new XElement("Username", ""),
                                                new XElement("Password", "")
                                            );

                                        liveDetails = liveDetailsObj.ToString(SaveOptions.DisableFormatting);
                                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                                        commonService.UpdateDeviceLiveDetails(UserSession.CustomerID, deviceId, liveDetails);
                                    }

                                }
                            }

                        }

                    }


                }

                if (IsSuccess)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "CameralistSuccess", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                 //   MessageBox.Show("Camera list processed successfully!", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "CameralistError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + result, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                  //  MessageBox.Show("Failed to set the WIFI settings for the Camera list. Error:" + result, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "ErrorReadingGrid", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

              //  MessageBox.Show("Error reading grid: " + ex.Message);
            }
        }

        private void btnGenerateIP_Click(object sender, EventArgs e)
        {
            try
            {
                List<IPAddress> ips = new List<IPAddress>();
                int laststartIndex = txtStartIP.Text.LastIndexOf('.');
                int startip = laststartIndex >= 0 ? Convert.ToInt16(txtStartIP.Text.Substring(laststartIndex + 1)) : Convert.ToInt16(txtStartIP.Text);
                int lastendIndex = txtEndIP.Text.LastIndexOf('.');
                int endip = lastendIndex >= 0 ? Convert.ToInt16(txtEndIP.Text.Substring(lastendIndex + 1)) : Convert.ToInt16(txtEndIP.Text);


                ips = GenerateIPAddresses(GatewaycomboBox.SelectedValue.ToString(), startip, endip);
                int rowcnt = 0;
                foreach (IPAddress ip in ips)
                {
                    if (rowcnt >= dtCameraList.Rows.Count)
                        break;

                    DataRow drCamera = dtCameraList.Rows[rowcnt];
                    drCamera["WifiAddress"] = ip.ToString().Trim();
                    rowcnt += 1;
                }
                CameraListdataGridView.DataSource = dtCameraList;

                CameraListdataGridView.DataBindingComplete -= CameraListdataGridView_DataBindingComplete;  // Remove previous handler (if any)
                CameraListdataGridView.DataBindingComplete += CameraListdataGridView_DataBindingComplete; // Re-register the event handler
                CameraListdataGridView.Refresh();
                CameraListdataGridView_DataBindingComplete(this, null);

                // Set column widths
                //CameraListdataGridView.Columns["Model"].Width = 100;
                //CameraListdataGridView.Columns["DeviceID"].Width = 100;
                //CameraListdataGridView.Columns["DeviceName"].Width = 150;
                //CameraListdataGridView.Columns["IPAddress"].Width = 150;
                //CameraListdataGridView.Columns["WifiAddress"].Width = 150;
                //CameraListdataGridView.Columns["Status"].Width = 150;

                CameraListdataGridView.ReadOnly = false;

                foreach (DataGridViewColumn col in CameraListdataGridView.Columns)
                {
                    col.ReadOnly = true;
                    col.DefaultCellStyle.BackColor = Color.LightGray;
                }

                CameraListdataGridView.Columns["WifiAddress"].ReadOnly = false;
                CameraListdataGridView.Columns["WifiAddress"].DefaultCellStyle.BackColor = Color.White;
            }
            catch (Exception)
            {
                throw;
            }
        }
        private void CameraListdataGridView_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            try
            {
                CameraListdataGridView.DataBindingComplete -= CameraListdataGridView_DataBindingComplete;
                ClsCommon.LoadDataGridViewHeaders(CameraListdataGridView, "P3000SetupIPForm", 32, "SearchDevice", UserSession.UserCaptions);

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while binding data to CameradataGridView: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "DataBindingComplete", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

