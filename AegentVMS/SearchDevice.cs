using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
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
    public partial class SearchDevice : KryptonForm
    {
        public SearchDevice()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ManageDevice");
            string headervalue = ClsCommon.LoadFormHeaderValue("ManageDevice", 39, "FormManageDevice", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            DeviceGridview.Visible = false;
            cbStatus.DataSource = new List<KeyValuePair<string, bool?>>
            {
                new KeyValuePair<string, bool?>("All", null),
                new KeyValuePair<string, bool?>("Active", true),
                new KeyValuePair<string, bool?>("Inactive", false)
            };
            cbStatus.DisplayMember = "Key";
            cbStatus.ValueMember = "Value";
            cbStatus.SelectedIndex = 0;   // Default → All
            this.AutoScroll = true; 

        }
        private void SearchDevice_Load(object sender, EventArgs e)
        {
            txtDeviceName.TabIndex = 0;
            txtInternalNo.TabIndex = 1;
            cbStatus.TabIndex = 2;
            dtpStartDate.TabIndex = 3;
            dtpEndDate.TabIndex = 4;
            btnSearch.TabIndex = 5;
            btnIssueDevice.TabIndex = 6;
            btnCancel.TabIndex = 7;
            DeviceGridview.AllowUserToAddRows = false;
            // Set Start Date to today with time 00:00:00 AM
            dtpStartDate.Value = DateTime.Today.Date.AddHours(0).AddMinutes(0).AddSeconds(0);
            // Set End Date to today with time 11:59:59 PM
            dtpEndDate.Value = DateTime.Today.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            lblPageof.Visible = false;
            lblPageInfo.Visible = false;
            lblPageDesc.Visible = false;
        }

        private void DeviceGridview_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                var senderGrid = (DataGridView)sender;

                if (senderGrid.Columns[e.ColumnIndex] is DataGridViewImageColumn && e.RowIndex >= 0)
                {
                    var endDateCell = senderGrid.Rows[e.RowIndex].Cells["EndDate"];
                    if (endDateCell.Value != DBNull.Value && endDateCell.Value != null)
                    {

                        AlertMessage = ClsCommon.LoadAlertMessage("ManageDevice", 28, "InfoError", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        return;
                    }
                    if (e.ColumnIndex == 0)
                    {
                        var deviceUserID = Convert.ToInt32(senderGrid.Rows[e.RowIndex].Cells["DeviceUserID"].Value) as int?;
                        var deviceItemID = Convert.ToInt32(senderGrid.Rows[e.RowIndex].Cells["DeviceItemID"].Value);
                        var deviceName = senderGrid.Rows[e.RowIndex].Cells["DeviceName"].Value.ToString();
                        var userID = Convert.ToInt32(senderGrid.Rows[e.RowIndex].Cells["UserID"].Value);
                        var issuedTo = senderGrid.Rows[e.RowIndex].Cells["IssuedTo"].Value.ToString();
                        var internalNo = senderGrid.Rows[e.RowIndex].Cells["InternalNo"].Value.ToString();
                        var startDate = Convert.ToDateTime(senderGrid.Rows[e.RowIndex].Cells["StartDate"].Value);
                        var endDate = senderGrid.Rows[e.RowIndex].Cells["EndDate"].Value as DateTime?;

                        ReceiveDevice objReceiveDevice = new ReceiveDevice
                        {
                            DeviceUserID = deviceUserID,
                            DeviceItemID = deviceItemID,
                            DeviceName = deviceName,
                            UserID = userID,
                            IssuedTo = issuedTo,
                            InternalNo = internalNo,
                            StartDate = startDate,
                            EndDate = endDate
                        };

                        objReceiveDevice.DeviceReceived += (s, args) =>
                        {
                            // Trigger search
                            btnSearch_Click(btnSearch, EventArgs.Empty);
                        };

                        objReceiveDevice.ShowDialog();
                    }
                }
                if (DeviceGridview.Columns[e.ColumnIndex].Name == "Edit" && e.RowIndex >= 0)
                {
                    int deviceID = Convert.ToInt32(DeviceGridview.Rows[e.RowIndex].Cells["DeviceID"].Value);
                    //EditDevice editForm = new EditDevice(deviceID);
                    //editForm.ShowDialog();

                    DeviceRegistration editDeviceForm = new DeviceRegistration("EditDevice", deviceID, "", "");
                    editDeviceForm.ShowDialog();

                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while handling cell content click: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("ManageDevice", 28, "DeviceGridview", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("ManageDevice", 28, "btnCancel", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }

        private void btnIssueDevice_Click(object sender, EventArgs e)
        {
            try
            {
                IssueDevice objIssueDevice = new IssueDevice();
                objIssueDevice.ShowDialog();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while showing the IssueDevice form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageDevice", 28, "btnIssueDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }
        //private int pageSize = Convert.ToInt32(ConfigurationManager.AppSettings["GridPageSize"]);
        private int pageSize = UserSession.GridPageSize;
        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable fullResults;
        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                var request = new DeviceUserSearchRequest
                {
                    DeviceName = string.IsNullOrEmpty(txtDeviceName.Text) ? null : txtDeviceName.Text,
                    InternalNo = string.IsNullOrEmpty(txtInternalNo.Text) ? null : txtInternalNo.Text,
                    DisplayDeviceID = null,
                    //IsActive = (cbStatus.SelectedValue != null) ? (bool?)cbStatus.SelectedValue : null,
                    // ✔ Automatically null for "All"
                    IsActive = cbStatus.SelectedValue as bool?,
                    StartDate = dtpStartDate.Checked ? (DateTime?)dtpStartDate.Value : null,
                    EndDate = dtpEndDate.Checked ? (DateTime?)dtpEndDate.Value : null,
                    CustomerID = UserSession.CustomerID
                };


                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable results = common.SearchDevice(request);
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
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageDevice", 28, "btnSearch", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while searching for device users: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageDevice", 28, "InformationbtnSearch", UserSession.UserCaptions, ref AlertCaption);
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
                ClsCommon.LoadDataGridViewHeaders(DeviceGridview, "ManageDevice", 32, "SearchDevice", UserSession.UserCaptions);

                foreach (DataGridViewRow row in DeviceGridview.Rows)
                {
                    if (row.Cells["EndDate"].Value != DBNull.Value && row.Cells["EndDate"].Value != null)
                    {
                        DateTime? endDate = row.Cells["EndDate"].Value as DateTime?;
                        if (endDate.HasValue)
                        {
                            row.ReadOnly = true; // Make the entire row read-only
                            row.DefaultCellStyle.BackColor = Color.LightGray; // Optional: Gray out the row for better UI feedback
                            row.DefaultCellStyle.ForeColor = Color.Black;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while binding data to DeviceGridview: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageDevice", 28, "DataBindingComplete", UserSession.UserCaptions, ref AlertCaption);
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


    }
}
