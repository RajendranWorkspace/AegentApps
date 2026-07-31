using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentVMS
{
    public partial class SearchDeviceList : Form
    {
        public SearchDeviceList()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchDeviceList");
            string headervalue = ClsCommon.LoadFormHeaderValue("SearchDeviceList", 39, "FormSearchDeviceList", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            DeviceGridview.Visible = false;
            this.AutoScroll = true;
        }

        private void SearchDeviceList_Load(object sender, EventArgs e)
        {
            cbGroup.TabIndex = 0;
            cbDeviceType.TabIndex = 1;
            txtDeviceName.TabIndex = 2;
            txtInternalID.TabIndex = 3;
            dtpStartDate.TabIndex = 4;
            dtpEndDate.TabIndex = 5;
            btnSearch.TabIndex = 6;
            btnCancel.TabIndex = 7;
            DeviceGridview.AllowUserToAddRows = false;
            // Set Start Date to today with time 00:00:00 AM
            dtpStartDate.Value = DateTime.Today.Date.AddYears(-1).AddHours(0).AddMinutes(0).AddSeconds(0);
            // Set End Date to today with time 11:59:59 PM
            dtpEndDate.Value = DateTime.Today.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            lblPageof.Visible = false;
            lblPageInfo.Visible = false;
            lblPageDesc.Visible = false;


            cbDeviceType.Items.Clear();
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer); // Ensure it's correctly instantiated
            //var dictionaryEntries = commonService.GetAllCameraType();
            string DeviceType = AegentConstants.DeviceType;
            var dictionaryEntries = commonService.GetDictionaryEntryByCategory(DeviceType);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchDeviceList", 38, "DeviceType", UserSession.UserCaptions);

            if (dictionaryEntries != null)
            {
                var userDeviceDetailsList = dictionaryEntries.Select(entry => new DictionaryEntry
                {
                    DictionaryEntryID = entry.DictionaryEntryID, // Directly access properties
                    DictionaryEntryName = entry.DictionaryEntryName
                }).ToList();

                // Insert a "Select Device" placeholder
                userDeviceDetailsList.Insert(0, new DictionaryEntry
                {
                    DictionaryEntryID = 0, // Use 0 or -1 for a placeholder item
                    DictionaryEntryName = dropdowndefault //"-- Select Device --"
                });

                // Bind the list to the Device dropdown
                cbDeviceType.DisplayMember = "DictionaryEntryName"; // Make sure this matches your property name
                cbDeviceType.ValueMember = "DictionaryEntryID"; // Make sure this matches your property name
                cbDeviceType.DataSource = userDeviceDetailsList;
                cbDeviceType.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbDeviceType.AutoCompleteSource = AutoCompleteSource.ListItems;
                // Set default selection to the placeholder
                cbDeviceType.SelectedIndex = 0;

            }
            else
            {
                cbDeviceType.DataSource = null; // Clear the Device dropdown if no data
            }
            FillGroupComboBox();

        }

        public void FillGroupComboBox()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int DeviceGroup = Convert.ToInt32(ConfigurationManager.AppSettings["DeviceGroup"]);
            int DeviceGroup = Convert.ToInt32(AegentConstants.DeviceGroup);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(DeviceGroup, CustomerID);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchDeviceList", 38, "DeviceGroup", UserSession.UserCaptions);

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
                    GroupName = dropdowndefault //"-- Select Group --"
                });

                // Bind the list to the Device dropdown
                cbGroup.DisplayMember = "GroupName"; // Make sure this matches your property name
                cbGroup.ValueMember = "GroupID"; // Make sure this matches your property name
                cbGroup.DataSource = groupList;

                // Set default selection to the placeholder
                cbGroup.SelectedIndex = 0;
                cbGroup.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbGroup.AutoCompleteSource = AutoCompleteSource.ListItems;
            }
            else
            {
                cbGroup.DataSource = null; // Clear the Device dropdown if no data
            }


        }
        private int pageSize = UserSession.GridPageSize;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable fullResults;
        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                var request = new DeviceListSearchRequest
                {
                    DeviceGroupID = Convert.ToInt32(cbGroup.SelectedValue),
                    DeviceTypeID = Convert.ToInt32(cbDeviceType.SelectedValue),
                    DeviceName = string.IsNullOrEmpty(txtDeviceName.Text) ? null : txtDeviceName.Text,
                    InternalID = string.IsNullOrEmpty(txtInternalID.Text) ? null : txtInternalID.Text,
                    StartDate = dtpStartDate.Checked ? (DateTime?)dtpStartDate.Value : null,
                    EndDate = dtpEndDate.Checked ? (DateTime?)dtpEndDate.Value : null,
                    CustomerID = UserSession.CustomerID
                };


                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable results = common.SearchDeviceList(request);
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
                    AlertMessage = ClsCommon.LoadAlertMessage("SearchDeviceList", 28, "btnSearch", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while searching for device users: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchDeviceList", 28, "InformationbtnSearch", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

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
            DeviceGridview.DataBindingComplete -= DeviceGridview_DataBindingComplete;  // Remove previous handler (if any)
            DeviceGridview.DataBindingComplete += DeviceGridview_DataBindingComplete; // Re-register the event handler
            DeviceGridview.Refresh();

            DeviceGridview_DataBindingComplete(this, null);
            //lblPageNo.Text = Convert.ToString(currentPage);
            //lblPageCount.Text = Convert.ToString(totalPages);

            lblPageInfo.Text = lblPageDesc.Text + " " + currentPage + " " + lblPageof.Text + " " + totalPages;

            btnPrev.Enabled = (currentPage > 1);
            btnNext.Enabled = (currentPage < totalPages);
            btnFirst.Enabled = (pageNumber > 1);  // Enable only if not on the first page
            btnLast.Enabled = (pageNumber < totalPages);
        }
        private void DeviceGridview_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            try
            {
                DeviceGridview.DataBindingComplete -= DeviceGridview_DataBindingComplete;
                ClsCommon.LoadDataGridViewHeaders(DeviceGridview, "SearchDeviceList", 32, "SearchDevice", UserSession.UserCaptions);

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while binding data to DeviceGridview: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchDeviceList", 28, "DataBindingComplete", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
        private void VideoGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                if (DeviceGridview.Columns[e.ColumnIndex].Name == "Edit" && e.RowIndex >= 0)
                {
                    int deviceItemID = Convert.ToInt32(DeviceGridview.Rows[e.RowIndex].Cells["deviceItemID"].Value);
                    //EditDevice editDeviceForm = new EditDevice(deviceItemID);
                    //editDeviceForm.ShowDialog();
                    DeviceRegistration editDeviceForm = new DeviceRegistration("EditDevice", deviceItemID,"", "");
                    editDeviceForm.ShowDialog();
                }
               
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error handling VideoGridView cell content click: {ex.Message}");
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchDeviceList", 28, "CellContentClick", UserSession.UserCaptions, ref AlertCaption);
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
                commonService.LogError("Error occurred while hiding the form: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchDeviceList", 28, "btnCancel", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }
         
    }
}
