using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using NAudio.Wave;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AegentVMS
{
    public partial class FormP3000Setup : Form
    {
        private readonly object _lock = new object();
        DataTable dtCameraList = new DataTable();
        CheckBox headerCheckBox = new CheckBox();
        bool IsLogError = false;
        int timeoutspan = 100;
        public FormP3000Setup()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "P3000Setup");
            string headervalue = ClsCommon.LoadFormHeaderValue("P3000Setup", 39, "FormP3000Setup", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            CameradataGridView.Visible = false;
            IsLogError = Convert.ToBoolean(ConfigurationManager.AppSettings["IsLogError"]);
            this.AutoScroll = true; 
        }
        private void InitializeCameraTable()
        {
            dtCameraList.Columns.Add("Model");
            dtCameraList.Columns.Add("DeviceID");
            dtCameraList.Columns.Add("DeviceName");
            dtCameraList.Columns.Add("UserOnDevice");
            dtCameraList.Columns.Add("IPAddress");
            dtCameraList.Columns.Add("LiveAddress");
            dtCameraList.Columns.Add("Status");
            dtCameraList.Columns.Add("DeviceItemID");
        }

        private void LoadCameras()
        {
            // Show progress bar or loading label
            DeviceprogressBar.Style = ProgressBarStyle.Marquee;
            DeviceprogressBar.Visible = true;
            LoadConnectedCameras();

        }
        private void P3000Setup_Load(object sender, EventArgs e)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                //commonService.LogError("P3000Setup_Load StartLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                btnRefresh.Visible = false;
                // Populate dropdown values
                FiltercomboBox.Items.Clear();
                FiltercomboBox.Items.Add("All");
                FiltercomboBox.Items.Add("Registered");
                FiltercomboBox.Items.Add("Un-Registered");
                // Set default selected item
                FiltercomboBox.SelectedIndex = 0;  // This selects "All"

                //TimeoutComboBox.Width = 100;
                //TimeoutComboBox.Height = 100;
                TimeoutComboBox.Items.Clear();
                TimeoutComboBox.Items.Add("100");
                TimeoutComboBox.Items.Add("200");
                TimeoutComboBox.Items.Add("300");
                TimeoutComboBox.Items.Add("400");
                TimeoutComboBox.Items.Add("500");
                // Set default selected item
                TimeoutComboBox.SelectedIndex = 1;

                InitializeCameraTable();
                LoadCameras();
                CameradataGridView.AllowUserToAddRows = false;
                Point headerCellLocation = this.CameradataGridView.GetCellDisplayRectangle(0, -1, true).Location;
                headerCheckBox.Location = new Point(headerCellLocation.X + 8, headerCellLocation.Y + 2);
                headerCheckBox.BackColor = Color.White;
                headerCheckBox.Size = new Size(18, 18);
                headerCheckBox.Click += new EventHandler(HeaderCheckBox_Clicked); // ✅ enable
                CameradataGridView.Controls.Add(headerCheckBox);
                // Add a CheckBox column
                DataGridViewCheckBoxColumn checkBoxColumn = new DataGridViewCheckBoxColumn();
                checkBoxColumn.HeaderText = "";
                checkBoxColumn.Width = 30;
                checkBoxColumn.Name = "checkBoxColumn";
                CameradataGridView.Columns.Insert(0, checkBoxColumn);
                //commonService.LogError("P3000Setup_Load EndLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
            }
            catch (Exception ex)
            {
                commonService.LogError("P3000Setup_Load Error: " + ex.Message);
            }
        }
        private void HeaderCheckBox_Clicked(object sender, EventArgs e)
        {
            bool isChecked = headerCheckBox.Checked;
            foreach (DataGridViewRow row in CameradataGridView.Rows)
            {
                if (!row.IsNewRow)
                {
                    row.Cells["checkBoxColumn"].Value = isChecked;
                }
            }
            CameradataGridView.RefreshEdit();
        }

        private async void LoadConnectedCameras()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {


                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                //commonService.LogError("LoadConnectedCameras");

                //commonService.LogError("GetDefaultGateways StartLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                List<IPAddress> gatewayList = GetDefaultGateways();
                //commonService.LogError("GetDefaultGateways EndLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                if (IsLogError)
                {
                    foreach (var item in gatewayList)
                    {
                        commonService.LogError("DefaultGateway:" + item.ToString());
                    }
                }

                timeoutspan = Convert.ToInt16(TimeoutComboBox.SelectedItem.ToString());
                // Run the network scan and data filling on background thread
                await Task.Run(async () =>
                {
                    //commonService.LogError("GetActiveIPAddress StartLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    await GetActiveIPAddress(gatewayList, dtCameraList);
                    //commonService.LogError("GetActiveIPAddress EndLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                });
                DeviceprogressBar.Visible = false;
                btnRefresh.Visible = true;
                if (dtCameraList.Rows.Count > 0)
                {
                    string[] deviceidlist = new string[dtCameraList.Rows.Count];
                    int rowcnt = 0;
                    foreach (DataRow dr in dtCameraList.Rows)
                    {
                        deviceidlist[rowcnt] = Convert.ToString(dr["DeviceID"]);
                        rowcnt++;
                    }
                    //AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer); // Ensure it's correctly instantiated
                    if (IsLogError)
                    {
                        commonService.LogError("GetRegisteredDevices Start:" + DateTime.Now.ToString());
                    }
                    DataTable dtregisteredDevices = commonService.GetRegisteredDevices(UserSession.CustomerID, deviceidlist);
                    if (dtregisteredDevices.Rows.Count > 0)
                    {
                        foreach (DataRow dr in dtregisteredDevices.Rows)
                        {
                            foreach (DataRow drcam in dtCameraList.Rows)
                            {
                                if (Convert.ToString(drcam["DeviceID"]).ToLower() == Convert.ToString(dr["DeviceID"]).ToLower())
                                {
                                    drcam["Status"] = "Registered";
                                    drcam["DeviceItemID"] = Convert.ToString(dr["DeviceItemID"]).ToLower();
                                    drcam["DeviceName"] = Convert.ToString(dr["DeviceName"]);


                                    if (!string.IsNullOrWhiteSpace(Convert.ToString(dr["LiveDetails"])))
                                    {
                                        var liveDetailsXml = XElement.Parse(Convert.ToString(dr["LiveDetails"]));
                                        var protocolTypeValue = liveDetailsXml.Element("ProtocolType")?.Value;
                                        string LiveAddress = string.Empty;
                                        if (Convert.ToInt16(protocolTypeValue) == 90)
                                        {
                                            LiveAddress = liveDetailsXml.Element("SignalServer")?.Value ?? string.Empty;
                                        }
                                        else
                                        {
                                            LiveAddress = liveDetailsXml.Element("URL")?.Value ?? string.Empty;
                                        }
                                        drcam["LiveAddress"] = LiveAddress;
                                    }
                                }
                            }
                        }
                    }
                    if (IsLogError)
                    {
                        commonService.LogError("GetRegisteredDevices End:" + DateTime.Now.ToString());
                    }
                    CameradataGridView.DataSource = dtCameraList;
                    CameradataGridView.Visible = true;
                    CameradataGridView.DataBindingComplete -= CameradataGridView_DataBindingComplete;  // Remove previous handler (if any)
                    CameradataGridView.DataBindingComplete += CameradataGridView_DataBindingComplete; // Re-register the event handler
                    CameradataGridView.Refresh();
                    CameradataGridView_DataBindingComplete(this, null);

                    // Set column widths
                    //CameradataGridView.Columns["Model"].Width = 150;
                    //CameradataGridView.Columns["DeviceID"].Width = 150;
                    //CameradataGridView.Columns["DeviceName"].Width = 180;
                    //CameradataGridView.Columns["UserOnDevice"].Width = 180;
                    //CameradataGridView.Columns["IPAddress"].Width = 180;
                    //CameradataGridView.Columns["LiveAddress"].Width = 180;
                    //CameradataGridView.Columns["Status"].Width = 100;
                    //CameradataGridView.Columns["DeviceItemID"].Visible = false;

                    //ConfigureGrid();
                    HideReserveImages();
                    //CameradataGridView.Refresh();
                    CameradataGridView.ReadOnly = false;

                    foreach (DataGridViewColumn col in CameradataGridView.Columns)
                    {
                        col.ReadOnly = true;
                    }

                    CameradataGridView.Columns["checkBoxColumn"].ReadOnly = false;

                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "NoCameraDetect", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    //MessageBox.Show("No Cameras detected in the network.");
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"LoadConnectedCameras: {ex.Message}");
            }
        }
        private void CameradataGridView_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            try
            {
                CameradataGridView.DataBindingComplete -= CameradataGridView_DataBindingComplete;
                ClsCommon.LoadDataGridViewHeaders(CameradataGridView, "P3000Setup", 32, "SearchDevice", UserSession.UserCaptions);

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while binding data to CameradataGridView: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "DataBindingComplete", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private async void CameradataGridView_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                var senderGrid = (DataGridView)sender;

                if (senderGrid.Columns[e.ColumnIndex] is DataGridViewImageColumn && e.RowIndex >= 0)
                {

                    if (CameradataGridView.Columns[e.ColumnIndex].Name == "Register" && e.RowIndex >= 0)
                    {
                        var status = CameradataGridView.Rows[e.RowIndex].Cells["Status"].Value?.ToString();
                        if (status == "Registered")
                        {
                            return;
                        }

                        string deviceID = Convert.ToString(CameradataGridView.Rows[e.RowIndex].Cells["DeviceID"].Value);
                        string deviceName = Convert.ToString(CameradataGridView.Rows[e.RowIndex].Cells["DeviceName"].Value);
                        string Model = Convert.ToString(CameradataGridView.Rows[e.RowIndex].Cells["Model"].Value);
                        string UserOnDevice = Convert.ToString(CameradataGridView.Rows[e.RowIndex].Cells["UserOnDevice"].Value);

                        string userdevicename = deviceName;
                        if (!string.IsNullOrWhiteSpace(UserOnDevice))
                        {
                            userdevicename = UserOnDevice;
                        }

                        if (!string.IsNullOrEmpty(Model) && Model.Contains("E1000"))
                        {
                            using (DeviceRegistration editDeviceForm = new DeviceRegistration("E1000Setup", 0, userdevicename, deviceID))
                            {
                                if (editDeviceForm.ShowDialog() == DialogResult.OK)
                                {
                                    // ✅ Update the row status
                                    CameradataGridView.Rows[e.RowIndex].Cells["Status"].Value = "Registered";
                                    CameradataGridView.Rows[e.RowIndex].Cells["DeviceName"].Value = editDeviceForm.CameraDeviceName;

                                    Bitmap blankImage = new Bitmap(1, 1);
                                    var actionCell = CameradataGridView.Rows[e.RowIndex].Cells["Register"] as DataGridViewImageCell;
                                    if (actionCell != null)
                                    {
                                        actionCell.Value = blankImage;
                                        actionCell.ReadOnly = true;
                                    }
                                }
                            }
                        }
                        else if (!string.IsNullOrEmpty(Model) && Model.Contains("P3000"))
                        {
                            using (DeviceRegistration editDeviceForm = new DeviceRegistration("P3000Setup", 0, userdevicename, deviceID))
                            {
                                if (editDeviceForm.ShowDialog() == DialogResult.OK)
                                {
                                    // ✅ Update the row status
                                    CameradataGridView.Rows[e.RowIndex].Cells["Status"].Value = "Registered";
                                    CameradataGridView.Rows[e.RowIndex].Cells["DeviceName"].Value = editDeviceForm.CameraDeviceName;
                                    Bitmap blankImage = new Bitmap(1, 1);
                                    var actionCell = CameradataGridView.Rows[e.RowIndex].Cells["Register"] as DataGridViewImageCell;
                                    if (actionCell != null)
                                    {
                                        actionCell.Value = blankImage;
                                        actionCell.ReadOnly = true;
                                    }
                                }
                            }

                        }

                    }
                  
                    if (CameradataGridView.Columns[e.ColumnIndex].Name == "Edit" && e.RowIndex >= 0)
                    {
                        int deviceItemID = Convert.ToInt32(CameradataGridView.Rows[e.RowIndex].Cells["deviceItemID"].Value);
                        //EditDevice editDeviceForm = new EditDevice(deviceItemID);
                        //editDeviceForm.ShowDialog();
                        DeviceRegistration editDeviceForm = new DeviceRegistration("EditDevice", deviceItemID, "", "");
                        editDeviceForm.ShowDialog();
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error handling VideoGridView cell content double click: {ex.Message}");
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void HideReserveImages()
        {
            Bitmap blankImage = new Bitmap(1, 1);
            foreach (DataGridViewRow row in CameradataGridView.Rows)
            {
                if (row.IsNewRow) continue;

                var status = row.Cells["Status"]?.Value?.ToString();
                var actionCell = row.Cells["Register"] as DataGridViewImageCell;
                var objEdit = row.Cells["Edit"] as DataGridViewImageCell;

                if (status == "Registered")
                {
                    actionCell.Value = blankImage;   // clear
                    actionCell.ReadOnly = true;
                }
                else
                {
                    objEdit.Value = blankImage;   // clear
                    objEdit.ReadOnly = true;
                }

            }
        }
        private List<IPAddress> GetDefaultGateways()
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
                  .Distinct();

                return gateways.ToList();
            }
            catch (Exception)
            {
                return new List<IPAddress>();
            }
        }

        private async Task GetActiveIPAddress(List<IPAddress> gatewayList, DataTable dtAvailCameraList)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            foreach (IPAddress gatewayIP in gatewayList)
            {

                try
                {
                    //commonService.LogError("ScanNetworkAsync StartLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    List<IPAddress> activeIPs = await ScanNetworkAsync(gatewayIP, 100, 30);
                    //commonService.LogError("ScanNetworkAsync EndLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    if (IsLogError)
                    {
                        commonService.LogError("activeIPs Count:" + activeIPs.Count.ToString());
                    }


                    if (activeIPs.Count > 0)
                    {
                        //commonService.LogError("GetConnectedIPs StartLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                        await GetConnectedIPs(activeIPs, gatewayIP, dtAvailCameraList);
                        //commonService.LogError("GetConnectedIPs EndLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    }
                }
                catch (Exception ex)
                {
                    commonService.LogError("GetActiveIPAddress:" + ex.Message);
                }
            }
        }
        public async Task<List<IPAddress>> ScanNetworkAsync(IPAddress gatewayIP, int timeout = 500, int maxConcurrency = 50)
        {
            var activeIPs = new ConcurrentBag<IPAddress>();
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                // Get network range from gateway (assuming /24 subnet)
                string[] ipParts = gatewayIP.ToString().Split('.');
                string baseIP = string.Join(".", ipParts[0], ipParts[1], ipParts[2]);
                var tasks = new List<Task>();

                // Use SemaphoreSlim to limit concurrent operations
                using (var semaphore = new SemaphoreSlim(maxConcurrency))
                {
                    for (int i = 1; i <= 254; i++)
                    {
                        string targetIP = string.Format("{0}.{1}", baseIP, i);

                        tasks.Add(Task.Run(async () =>
                        {
                            await semaphore.WaitAsync();
                            try
                            {
                                if (await PingHostAsync(targetIP, timeout))
                                {
                                    activeIPs.Add(IPAddress.Parse(targetIP));
                                    //Console.WriteLine("✓ {0} is responsive", targetIP);
                                }
                            }
                            finally
                            {
                                semaphore.Release();
                            }
                        }));
                    }

                    await Task.WhenAll(tasks);
                }
            }
            catch (Exception ex)
            {
                commonService.LogError("GetActiveIPAddress:" + ex.Message);
            }

            return activeIPs.OrderBy(ip =>
            {
                var parts = ip.ToString().Split('.');
                return int.Parse(parts[3]); // Sort by last octet
            }).ToList();
        }

        private async Task<bool> PingHostAsync(string hostIP, int timeout)
        {
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = await ping.SendPingAsync(hostIP, timeout);
                    return reply.Status == IPStatus.Success;
                }
            }
            catch
            {
                return false;
            }
        }

        private async Task GetConnectedIPs(List<IPAddress> connectedGatewayIPs, IPAddress gateway, DataTable dtAvailCameraList)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                foreach (IPAddress ip in connectedGatewayIPs)
                {
                    if (IsLogError)
                    {
                        commonService.LogError("IPs:" + ip.ToString());
                    }
                    //commonService.LogError("GetCameraInfoByIP StartLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    // Check if this IP was also found in ping scan
                    await GetCameraInfoByIP(ip.ToString(), dtAvailCameraList, timeoutspan);
                    //commonService.LogError("GetCameraInfoByIP EndLoadTime: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));

                }
            }
            catch (Exception ex)
            {
                commonService.LogError("GetActiveIPAddress:" + ex.Message);
            }
        }

        private async Task GetCameraInfoByIP(string IPAddress, DataTable dtAvailCameraList, int timeoutMilliseconds = 200)
        {

            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            var result = new CameraDetectionResult
            {
                IPAddress = IPAddress,
                IsCamera = false,
                Model = "",
                User = "",
                ErrorMessage = ""
            };

            try
            {
                if (IsLogError)
                {
                    commonService.LogError("GetCameraInfoByIP Start IP:" + IPAddress);
                }

                // Convert milliseconds to seconds for curl (supports floating-point values)
                double timeoutSeconds = timeoutMilliseconds / 1000.0;

                // Create process start info with curl command
                var processInfo = new ProcessStartInfo
                {
                    FileName = "curl",
                    Arguments = $"-d \"{{\\\"accessToken\\\":\\\"{UserSession.P3000AccessToken}\\\"}}\" -H \"Content-Type: application/json\" -X POST --connect-timeout {timeoutSeconds} http://{IPAddress}:8080/info",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var process = new Process { StartInfo = processInfo })
                {
                    // Start the process
                    process.Start();

                    // Read the output asynchronously
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();

                    if (IsLogError)
                    {
                        commonService.LogError("GetCameraInfoByIP output:" + output);
                    }


                    if (process.ExitCode == 0)
                    {
                        // Parse the JSON response
                        var parseResult = ParseCameraResponse(output);
                        result.IsCamera = parseResult.IsCamera;
                        result.Model = parseResult.Model;
                        result.User = parseResult.User;
                        lock (_lock)
                        {
                            DataRow dr = dtCameraList.NewRow();
                            dr["Model"] = result.Model;
                            string[] strModel = result.Model.Split('-');
                            dr["DeviceID"] = strModel[1].Trim();
                            dr["DeviceName"] = strModel[1].Trim();
                            if (!string.IsNullOrWhiteSpace(result.User))
                            {
                                dr["UserOnDevice"] = result.User.Trim();
                            }
                            else
                            {
                                dr["UserOnDevice"] = "";
                            }

                            dr["IPAddress"] = result.IPAddress;
                            dr["Status"] = "Un-Registered";
                            dtAvailCameraList.Rows.Add(dr);
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                commonService.LogError("Exception in GetCameraInfoByIP:" + ex.Message);
                //Console.WriteLine($"Exception in GetCameraInfoByIP: {ex.Message}");
            }
        }

        // Helper method to parse camera response
        private static CameraParseResult ParseCameraResponse(string jsonResponse)
        {
            var parseResult = new CameraParseResult
            {
                IsCamera = false,
                Model = "",
                AdditionalInfo = new Dictionary<string, object>()
            };

            try
            {
                if (string.IsNullOrWhiteSpace(jsonResponse))
                {
                    return parseResult;
                }

                // Clean up the response (remove escape characters)
                string cleanJson = jsonResponse.Replace("\\\"", "\"").Trim();

                // Remove any leading/trailing quotes if present
                if (cleanJson.StartsWith("\"") && cleanJson.EndsWith("\""))
                {
                    cleanJson = cleanJson.Substring(1, cleanJson.Length - 2);
                }

                // Parse using System.Text.Json (for .NET Core/5+)
                using (JsonDocument document = JsonDocument.Parse(cleanJson))
                {
                    var root = document.RootElement;

                    // Check if it has a "result" property
                    if (root.TryGetProperty("result", out JsonElement resultElement))
                    {
                        parseResult.IsCamera = true;

                        // Extract model information
                        if (resultElement.TryGetProperty("model", out JsonElement modelElement))
                        {
                            parseResult.Model = modelElement.GetString();
                        }
                        if (resultElement.TryGetProperty("user", out JsonElement modeluserElement))
                        {
                            parseResult.User = modeluserElement.GetString();
                        }


                    }

                }
            }
            catch (System.Text.Json.JsonException jsonEx)
            {
                //Console.WriteLine($"JSON parsing error: {jsonEx.Message}");
            }
            catch (Exception ex)
            {
                //Console.WriteLine($"Error parsing camera response: {ex.Message}");
            }

            return parseResult;
        }

        private DataTable GetCheckedDevices()
        {
            DataTable dtcheckedDevices = new DataTable();
            dtcheckedDevices.Columns.Add("Model");
            dtcheckedDevices.Columns.Add("DeviceID");
            dtcheckedDevices.Columns.Add("DeviceName");
            dtcheckedDevices.Columns.Add("IPAddress");
            dtcheckedDevices.Columns.Add("WifiAddress");
            dtcheckedDevices.Columns.Add("LiveAddress");
            dtcheckedDevices.Columns.Add("Status");
            foreach (DataGridViewRow row in CameradataGridView.Rows)
            {
                if (!row.IsNewRow)
                {
                    bool isChecked = Convert.ToBoolean(row.Cells["checkBoxColumn"].Value ?? false);
                    if (isChecked)
                    {
                        DataRow dr = dtcheckedDevices.NewRow();
                        dr["Model"] = row.Cells["Model"].Value?.ToString() ?? "";
                        dr["DeviceID"] = row.Cells["DeviceID"].Value?.ToString() ?? "";
                        dr["DeviceName"] = row.Cells["DeviceName"].Value?.ToString() ?? "";
                        dr["IPAddress"] = row.Cells["IPAddress"].Value?.ToString() ?? "";
                        dr["LiveAddress"] = row.Cells["LiveAddress"].Value?.ToString() ?? "";
                        dr["Status"] = row.Cells["Status"].Value?.ToString() ?? "";
                        dr["WifiAddress"] = "";
                        dtcheckedDevices.Rows.Add(dr);
                    }
                }
            }

            return dtcheckedDevices;
        }
        private void FiltercomboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            string selectedValue = FiltercomboBox.SelectedItem.ToString();
            // Create DataView for filtering
            DataView dataView = new DataView(dtCameraList);
            if (selectedValue == "All")
            {
                // Show all records
                dataView.RowFilter = string.Empty;
            }
            else
            {
                // Filter by selected status
                dataView.RowFilter = $"Status = '{selectedValue}'";
            }
            CameradataGridView.DataSource = dataView;
            HideReserveImages();
        }

        private void btnSetWIFIIP_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            DataTable dtSelectedCamera = GetCheckedDevices();

            if (dtSelectedCamera == null || dtSelectedCamera.Rows.Count == 0)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SelectCamera", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                //MessageBox.Show("Please select at least one camera.",
                //                "No Camera Selected",
                //                MessageBoxButtons.OK,
                //                MessageBoxIcon.Warning);
                return;
            }

            foreach (DataRow row in dtSelectedCamera.Rows)
            {
                string status = row["Status"]?.ToString().Trim().ToLower();

                if (status != "registered")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SettingWiFi", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show("Please register the device before setting Wi-Fi.",
                    //     "Warning",
                    //                 MessageBoxButtons.OK,
                    //                MessageBoxIcon.Error);
                    return;
                }
            }

            P3000SetupIPForm frm = new P3000SetupIPForm();
            frm.dtCameraList = dtSelectedCamera;
            frm.CameraCount = dtSelectedCamera.Rows.Count;
            frm.ShowDialog();
        }

        //private void btnFeatures_Click(object sender, EventArgs e)
        //{
        //    P3000SetupFeaturesForm frm = new P3000SetupFeaturesForm();
        //    //frm.dtCameraList = dtCameraList;
        //    //frm.CameraCount = dtCameraList.Rows.Count;
        //    frm.ShowDialog();
        //}

        private void btnFeature_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            DataTable dtSelectedCamera = GetCheckedDevices();

            if (dtSelectedCamera == null || dtSelectedCamera.Rows.Count == 0)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SelectCamera", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                //MessageBox.Show("Please select at least one camera.",
                //                "No Camera Selected",
                //                MessageBoxButtons.OK,
                //                MessageBoxIcon.Warning);
                return;
            }

            P3000SetupFeatureForm frm = new P3000SetupFeatureForm();
            frm.dtCameraList = dtSelectedCamera;
            //frm.CameraCount = dtSelectedCamera.Rows.Count;
            frm.ShowDialog();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                this.Hide();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while hiding the form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "CancelOperation", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }


        private void ConfigureGrid()
        {
            if (CameradataGridView.Columns.Contains("Action"))
            {
                var actionCol = CameradataGridView.Columns["Action"] as DataGridViewImageColumn;
                if (actionCol != null)
                {
                    actionCol.Image = null;                           // remove any default
                    actionCol.DefaultCellStyle.NullValue = null;      // nothing drawn when Value = null
                    actionCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
                }
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            try
            {
                btnRefresh.Visible = false;
                CameradataGridView.DataSource = null;
                CameradataGridView.Rows.Clear();
                dtCameraList.Rows.Clear();
                LoadCameras();
            }
            catch (Exception)
            {

                throw;
            }
        }

        private void btnSetupQR_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                DataTable dtSelectedCamera = GetCheckedDevices();

                if (dtSelectedCamera == null || dtSelectedCamera.Rows.Count == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SelectCamera", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);


                    //MessageBox.Show("Please select at least one camera.",
                    //                "No Camera Selected",
                    //                MessageBoxButtons.OK,
                    //                MessageBoxIcon.Warning);
                    return;
                }

                FormP3000QRSetup frm = new FormP3000QRSetup();
                frm.dtCameraList = dtSelectedCamera;
                frm.CameraCount = dtSelectedCamera.Rows.Count;
                frm.ShowDialog();
            }
            catch (Exception)
            {

                throw;
            }
        }
    }

    public class CameraParseResult
    {
        public bool IsCamera { get; set; }
        public string Model { get; set; }
        public string User { get; set; }
        public Dictionary<string, object> AdditionalInfo { get; set; } = new Dictionary<string, object>();
    }

    public class CameraDetectionResult
    {
        public string IPAddress { get; set; }
        public bool IsCamera { get; set; }
        public string Model { get; set; }
        public string User { get; set; }
        public string ErrorMessage { get; set; }

        public override string ToString()
        {
            if (IsCamera)
            {
                return $"Camera at {IPAddress} - Model: {Model}";
            }
            return $"No camera detected at {IPAddress}";
        }
    }
}
