using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using NAudio.Utils;
using Renci.SshNet.Messages;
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
    public partial class SearchUser : KryptonForm
    {
        public SearchUser()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchUser");
            string headervalue = ClsCommon.LoadFormHeaderValue("SearchUser", 39, "FormSearchUser", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            Customergridview.CellFormatting += Customergridview_CellFormatting; // Subscribe to the event
            Customergridview.Visible = false;
            this.AutoScroll = true;
        }

        private void btnCreateUser_Click(object sender, EventArgs e)
        {
            try
            {
                UserRegistration objUserCreation = new UserRegistration();
                objUserCreation.ShowDialog();
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while creating a user: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchUser", 28, "CreatingUserError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private int currentPage = 1;
        //private int pageSize = Convert.ToInt32(ConfigurationManager.AppSettings["GridPageSize"]);
        private int pageSize = UserSession.GridPageSize;
        private int totalRecords = 0;
        private int totalPages = 0;
        private List<CustomerDto> allCustomers = new List<CustomerDto>(); // Store all retrieved customers
        private async void btnSearch_Click(object sender, EventArgs e)
        {
            string customerName = txtContactName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string phone = txtPhone.Text.Trim();

            var searchParams = new CustomerSearchParameters
            {
                CustomerID = UserSession.CustomerID,
                CustomerName = customerName,
                Email = email,
                Phone = phone
            };

            try
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                allCustomers = await commonService.SearchUser(searchParams); // Fetch all customers


                if (allCustomers != null && allCustomers.Count > 0)
                {
                    // Store full results for pagination
                    totalRecords = allCustomers.Count;
                    totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
                    currentPage = 1; // Reset to first page on new search
                    LoadPagedData(); // Load first page

                    // Show pagination controls
                    btnPrev.Visible = true;
                    btnNext.Visible = true;
                    lblPageInfo.Visible = true;
                    btnFirst.Visible = true;
                    btnLast.Visible = true;
                    Customergridview.Visible = true;
                }
                else
                {
                    // Hide pagination controls
                    btnPrev.Visible = false;
                    btnNext.Visible = false;
                    lblPageInfo.Visible = false;
                    btnFirst.Visible = false;
                    btnLast.Visible = false;
                    Customergridview.DataSource = null;
                    Customergridview.Visible = false;
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("SearchUser", 28, "SearchUserFiles", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchUser", 28, "FetchingCustomerDetails", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadPagedData()
        {
            if (allCustomers == null || !allCustomers.Any())
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchUser", 28, "CustomerNotFound", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var pagedCustomers = allCustomers
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            Customergridview.DataSource = pagedCustomers;
            Customergridview.Dock = DockStyle.Fill;
            Customergridview.ScrollBars = ScrollBars.Vertical;
            FormatGridColumns();
            lblPageInfo.Text = lblPageDesc.Text + " " + currentPage + " " + lblPageof.Text + " " + totalPages;

            // Enable/Disable buttons based on page number
            btnPrev.Enabled = currentPage > 1;
            btnNext.Enabled = currentPage < totalPages;
            btnFirst.Enabled = currentPage > 1;
            btnLast.Enabled = currentPage < totalPages;
        }

        private void Customergridview_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            // Check if the current column is the phone column
            if (e.ColumnIndex == Customergridview.Columns["phone"].Index && e.RowIndex >= 0)
            {
                if (e.Value != null)
                {
                    string phoneNumber = e.Value.ToString();
                    // Remove any non-numeric characters
                    phoneNumber = new string(phoneNumber.Where(char.IsDigit).ToArray());

                    e.Value = phoneNumber;
                    e.FormattingApplied = false;

                    //// Check if the phone number has the correct length
                    //if (phoneNumber.Length == 10)
                    //{
                    //    // Format the phone number
                    //    e.Value = string.Format("({0}) {1}-{2}",
                    //        phoneNumber.Substring(0, 3),
                    //        phoneNumber.Substring(3, 3),
                    //        phoneNumber.Substring(6, 4));
                    //    e.FormattingApplied = true; // Indicate that formatting has been applied
                    //}
                }
            }
        }

        private void FormatGridColumns()
        {
            ClsCommon.LoadDataGridViewHeaders(Customergridview, "SearchUser", 32, "SearchUser", UserSession.UserCaptions);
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
                AlertMessage = ClsCommon.LoadAlertMessage("SearchUser", 28, "CancelOperation", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void SearchUser_Load(object sender, EventArgs e)
        {
            Customergridview.AllowUserToAddRows = false;
            lblPageof.Visible = false;
            lblPageInfo.Visible = false;
            lblPageDesc.Visible = false;
        }

        private void btnPrev_Click(object sender, EventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                LoadPagedData();
            }
        }
        private void btnNext_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                LoadPagedData();
            }
        }
        private void btnFirst_Click(object sender, EventArgs e)
        {
            if (currentPage != 1)
            {
                currentPage = 1;
                LoadPagedData();
                lblPageInfo.Text = lblPageDesc.Text + " " + 1 + " " + lblPageof.Text + " " + totalPages;
            }
        }

        private void btnLast_Click(object sender, EventArgs e)
        {
            if (currentPage != totalPages)
            {
                currentPage = totalPages;
                LoadPagedData();
                lblPageInfo.Text = lblPageDesc.Text + " " + totalPages + " " + lblPageof.Text + " " + totalPages;
            }
        }

        private void Customergridview_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (Customergridview.Columns[e.ColumnIndex].Name == "Edit" && e.RowIndex >= 0)
            {
                int UserID = Convert.ToInt32(Customergridview.Rows[e.RowIndex].Cells["UserID"].Value);
                EditUser editForm = new EditUser();
                editForm.UserID = UserID;
                editForm.ShowDialog();
            }
        }
    }
}
