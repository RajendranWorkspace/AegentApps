using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using NAudio.Utils;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace AegentVMS
{
    public partial class SearchLog : KryptonForm
    {

        public SearchLog()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchLog");
            string headervalue = ClsCommon.LoadFormHeaderValue("SearchLog", 39, "FormSearchLog", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }

        private void SearchDevice_Load(object sender, EventArgs e)
        {
            try
            {

                // Set Start Date to today with time 00:00:00 AM
                FromDTP.Value = DateTime.Today.Date.AddHours(0).AddMinutes(0).AddSeconds(0);
                // Set End Date to today with time 11:59:59 PM
                ToDTP.Value = DateTime.Today.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

                DeviceGridview.AllowUserToAddRows = false;
                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var userDeviceDetails = common.GetUserDeviceDetails(UserSession.CustomerID, UserSession.UserID);

                cbUser.DisplayMember = "FullName";
                cbUser.ValueMember = "UserID";
                cbUser.DataSource = userDeviceDetails.Select(ud => new { ud.UserID, ud.FullName }).Distinct().ToList();

                // Fetch device details for the selected user
                var userDeviceDetailsTable = common.GetDevicesByID(UserSession.CustomerID, UserSession.UserID);

                if (userDeviceDetailsTable != null && userDeviceDetailsTable.Rows.Count > 0)
                {
                    var userDeviceDetailsList = userDeviceDetailsTable.AsEnumerable()
                        .Select(row => new UserDeviceDto
                        {
                            DeviceItemID = row.IsNull("deviceitemid") ? 0 : Convert.ToInt32(row["deviceitemid"]),
                            DeviceName = row.IsNull("devicename") ? "" : Convert.ToString(row["devicename"])
                        }).ToList();
                    string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchLog", 38, "Device", UserSession.UserCaptions);

                    // Insert default row at the top
                    userDeviceDetailsList.Insert(0, new UserDeviceDto
                    {
                        DeviceItemID = 0,
                        DeviceName = dropdowndefault
                    });

                    // Bind the list to the Device dropdown
                    cbDevice.DisplayMember = "DeviceName";
                    cbDevice.ValueMember = "DeviceItemID";
                    cbDevice.DataSource = userDeviceDetailsList;

                    if (userDeviceDetailsList.Count > 0)
                    {
                        cbDevice.SelectedIndex = 0; // Select the first item
                        var selectedDevice = userDeviceDetailsList[0];
                        UserSession.DeviceItemID = selectedDevice.DeviceItemID;
                    }
                }
                else
                {
                    cbDevice.DataSource = null; // Clear the Device dropdown if no data
                }

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer); // Ensure it's correctly instantiated

                string LogType = AegentConstants.LogType;
                var dictionaryEntries = commonService.GetDictionaryEntryByCategory(LogType);
                //var dictionaryEntries = commonService.GetLogType();

              //  string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "DeviceType", UserSession.UserCaptions);

                if (dictionaryEntries != null)
                {
                    var userDeviceDetailsList = dictionaryEntries.Select(entry => new DictionaryEntry
                    {
                        DictionaryEntryID = entry.DictionaryEntryID, // Directly access properties
                        DictionaryEntryName = entry.DictionaryEntryName
                    }).ToList();
                    string ddLogType = ClsCommon.LoadDropDownDefaultValue("SearchLog", 38, "LogType", UserSession.UserCaptions);

                    // Insert a "Select Device" placeholder
                    userDeviceDetailsList.Insert(0, new DictionaryEntry
                    {
                        DictionaryEntryID = 0, // Use 0 or -1 for a placeholder item
                        DictionaryEntryName = ddLogType //"-- Select Device --"
                    });

                    // Bind the list to the Device dropdown
                    cbLogType.DisplayMember = "DictionaryEntryName"; // Make sure this matches your property name
                    cbLogType.ValueMember = "DictionaryEntryID"; // Make sure this matches your property name
                    cbLogType.DataSource = userDeviceDetailsList;
                    cbLogType.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                    cbLogType.AutoCompleteSource = AutoCompleteSource.ListItems;
                    // Set default selection to the placeholder
                    cbLogType.SelectedIndex = 0;

                }
                else
                {
                    cbLogType.DataSource = null; // Clear the Device dropdown if no data
                }


                //cbLogType.DataSource = new List<KeyValuePair<string, string>>
                //{
                //    new KeyValuePair<string, string>("All", "0"),
                //    new KeyValuePair<string, string>("Video Played", "4"),
                //      new KeyValuePair<string, string>("Video Split", "5"),
                //       new KeyValuePair<string, string>("Video Download", "6"),
                //        new KeyValuePair<string, string>("Video Reserved", "7")
                //};
                //cbLogType.DisplayMember = "Key";
                //cbLogType.ValueMember = "Value";


                lblPageof.Visible = false;
                lblPageInfo.Visible = false;
                lblPageDesc.Visible = false;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading device data: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchLog", 28, "SearchDeviceLoad", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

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
                commonService.LogError("Error occurred while canceling the operation: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchLog", 28, "btnCancel", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            int logType = Convert.ToInt32(cbLogType.SelectedValue);
            var parameters = new DeviceLogSearchRequest
            {
                FromDate = FromDTP.Value,
                ToDate = ToDTP.Value,
                LogType = logType,
                DeviceItemID = Convert.ToInt32(cbDevice.SelectedValue),
                UserID = Convert.ToInt32(cbUser.SelectedValue)
            };

            var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            DataTable results = common.SearchLog(parameters);

            if (results != null && results.Rows.Count > 0)
            {
                // Store full results for pagination
                fullResults = results;
                totalPages = (int)Math.Ceiling(fullResults.Rows.Count / (double)pageSize);
                currentPage = 1;
                LoadPage(currentPage);  // Load first page

                // Show pagination controls
                btnPrev.Visible = true;
                btnNext.Visible = true;
                lblPageInfo.Visible = true;
                btnFirst.Visible = true;
                btnLast.Visible = true;
                DeviceGridview.Visible = true;
            }
            else
            {
                // Hide pagination controls
                btnPrev.Visible = false;
                btnNext.Visible = false;
                lblPageInfo.Visible = false;
                btnFirst.Visible = false;
                btnLast.Visible = false;

                DeviceGridview.DataSource = null;
                DeviceGridview.Visible = false;

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchLog", 28, "btnSearch", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

        }
        //private int pageSize = Convert.ToInt32(ConfigurationManager.AppSettings["GridPageSize"]);
        private int pageSize = UserSession.GridPageSize;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable fullResults;
        private void LoadPage(int pageNumber)
        {
            if (fullResults == null || fullResults.Rows.Count == 0) return;

            int startIndex = (pageNumber - 1) * pageSize;
            int endIndex = Math.Min(startIndex + pageSize, fullResults.Rows.Count);

            DataTable pageTable = fullResults.Clone(); // Copy structure
            for (int i = startIndex; i < endIndex; i++)
            {
                pageTable.ImportRow(fullResults.Rows[i]);
            }

            DeviceGridview.DataSource = pageTable;
            DeviceGridview.Dock = DockStyle.Fill;
            DeviceGridview.ScrollBars = ScrollBars.Vertical;
            // Set column formatting
            FormatGridColumns();

            // Update pagination controls
            lblPageInfo.Text = lblPageDesc.Text + " " + currentPage + " " + lblPageof.Text + " " + totalPages;
            btnPrev.Enabled = (currentPage > 1);
            btnNext.Enabled = (currentPage < totalPages);
            btnFirst.Enabled = (pageNumber > 1);  // Enable only if not on the first page
            btnLast.Enabled = (pageNumber < totalPages);
        }
        private void FormatGridColumns()
        {
            DeviceGridview.ReadOnly = true;
            ClsCommon.LoadDataGridViewHeaders(DeviceGridview, "SearchLog", 32, "SearchLog", UserSession.UserCaptions);
        }
        private void btnPrev_Click(object sender, EventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                LoadPage(currentPage);
            }
        }

        private void btnNext_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                LoadPage(currentPage);
            }
        }
        private void btnFirst_Click(object sender, EventArgs e)
        {
            LoadPage(1); // Load first page
            lblPageInfo.Text = lblPageDesc.Text + " " + 1 + " " + lblPageof.Text + " " + totalPages;
        }

        private void btnLast_Click(object sender, EventArgs e)
        {
            LoadPage(totalPages); // Load last page
            lblPageInfo.Text = lblPageDesc.Text + " " + totalPages + " " + lblPageof.Text + " " + totalPages;
        }
    }
}
