using AegentCommonLibrary;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace AegentVMS
{
    public partial class FormGenerateDeviceList : Form
    {
        public FormGenerateDeviceList()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "GenerateScripts");
            string headervalue = ClsCommon.LoadFormHeaderValue("GenerateScripts", 39, "FormGenerateDeviceList", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }
        public void FillVehicleComboBox()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            int VehicleType = Convert.ToInt32(AegentConstants.VehicleType);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(VehicleType, CustomerID);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("GenerateScripts", 38, "Vehicle", UserSession.UserCaptions);

            if (group != null)
            {

                var groupList = group.Select(groups => new Groups
                {
                    GroupID = groups.GroupID, // Directly access properties
                    GroupName = groups.GroupName
                }).ToList();

                // Insert a "Select Device" placeholder
                groupList.Insert(0, new Groups
                {
                    GroupID = 0, // Use 0 or -1 for a placeholder item
                                 //GroupName = "-- Select Vehicle --"// dropdowndefault //"-- Select Group --"
                    GroupName =  dropdowndefault  
                });

                // Bind the list to the Device dropdown
                cbVehicle.DisplayMember = "GroupName"; // Make sure this matches your property name
                cbVehicle.ValueMember = "GroupID"; // Make sure this matches your property name
                cbVehicle.DataSource = groupList;

                // Set default selection to the placeholder
                cbVehicle.SelectedIndex = 0;
                cbVehicle.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbVehicle.AutoCompleteSource = AutoCompleteSource.ListItems;
            }
            else
            {
                cbVehicle.DataSource = null; // Clear the Device dropdown if no data
            }


        }

        private void GenerateDeviceList_Load(object sender, EventArgs e)
        {
            cbVehicle.DropDownWidth = 300;
            FillVehicleComboBox();
            LoadIPAddress();
            txtResult.Multiline = true;
            txtResult.ScrollBars = ScrollBars.Vertical;
            txtResult.WordWrap = true;
        }

        private async void btnGenerate_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                int vehicleVal = (int)cbVehicle.SelectedValue;

                if (vehicleVal == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "ValidVehicle", UserSession.UserCaptions, ref AlertCaption);
                    //MessageBox.Show("Please select a vehicle.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                AegentBusinessAccess commonService = new AegentBusinessAccess(
                    UserSession.isLocalServer,
                    UserSession.isRemoteServer,
                    UserSession.isHybridServer);

                // Await async call
                var xmlString = commonService.Get_DeviceListByVehicleType( UserSession.CustomerID, vehicleVal);

                if (string.IsNullOrWhiteSpace(xmlString))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "DeviceListEmpty", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                  //  MessageBox.Show("No Device found for the selected vehicle.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Show in a multiline TextBox
                txt_xmldata.Multiline = true;
                txt_xmldata.ScrollBars = ScrollBars.Vertical;
                txt_xmldata.Text = xmlString;

                using (SaveFileDialog saveDialog = new SaveFileDialog())
                {
                    saveDialog.Filter = "XML Files (*.xml)|*.xml|All Files (*.*)|*.*";
                    saveDialog.Title = "Save XML File";
                    saveDialog.FileName = "DeviceList.xml";

                    if (saveDialog.ShowDialog() == DialogResult.OK)
                    {
                        // Save the XML string to the selected file
                        File.WriteAllText(saveDialog.FileName, xmlString, Encoding.UTF8);
                        
                        AlertMessage = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "DeviceListXMLSave", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        //MessageBox.Show("XML file saved successfully.", "Success",
                        //                MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "DeviceListXMLError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void tabConnString_Click(object sender, EventArgs e)
        {

        }

        private void btnGenerateConnString_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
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
                      
                        AlertMessage = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "ValidIPAddress", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);


                        //MessageBox.Show("Please enter a valid IP Address.");
                    }
                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("GenerateScripts", 28, "BlankIPAddress", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                    //MessageBox.Show("IP Address cannot be blank");
                }
                

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
            }

        }

        private bool IsValidIP(string ipString)
        {
                if (string.IsNullOrWhiteSpace(ipString))
                    return false;
                // Regular expression for strict IPv4 validation
                string pattern = @"^((25[0-5]|2[0-4]\d|1\d{2}|[1-9]?\d)\.){3}" +
                                 @"(25[0-5]|2[0-4]\d|1\d{2}|[1-9]?\d)$";
                return Regex.IsMatch(ipString, pattern);
        }

        private void LoadIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                // Check for IPv4 address
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    txtIPAddress.Text = ip.ToString();
                }
            }
        }
    }
}
