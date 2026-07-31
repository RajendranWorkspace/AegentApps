using AegentCamApp;
using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.Properties;
using ComponentFactory.Krypton.Toolkit;
using NAudio.Utils;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static Azure.Core.HttpHeader;
using static OpenCvSharp.ML.DTrees;
using System.IO.Compression;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using static System.Net.WebRequestMethods;
using File = System.IO.File;

namespace AegentVMS
{
    public partial class SearchReserveVideo : KryptonForm
    {
        private Dictionary<int, DataGridView> subgrids = new Dictionary<int, DataGridView>(); // Store subgrids
        Form progressDialog;
        System.Windows.Forms.ProgressBar progressBar;
        public bool IsAWSSetup { get; set; }
        public int selectedReserveGroupID { get; set; }
        public SearchReserveVideo()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ManageReserve");
            string headervalue = ClsCommon.LoadFormHeaderValue("ManageReserve", 39, "FormManageReserve", UserSession.UserCaptions);
            this.Text = headervalue;
            ReserveGridView.Visible = false;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;

        }
        private void SearchReserveVideo_Load(object sender, EventArgs e)
        {
            try
            {

                LoadSearchReserveVideoData();

                // Set Start Date to today with time 00:00:00 AM
                dtpFromResDate.Value = DateTime.Today.Date.AddHours(0).AddMinutes(0).AddSeconds(0);
                // Set End Date to today with time 11:59:59 PM
                dtpToResDate.Value = DateTime.Today.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                ReserveGridView.AllowUserToAddRows = false;

                if (UserSession.UserType == 5)
                {
                    btnAddReserve.Visible = false;
                }
                lblPageof.Visible = false;
                lblPageInfo.Visible = false;
                lblPageDesc.Visible = false;


                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable dtAccessSettings = new DataTable();
                dtAccessSettings = commonService.GetUserSettingsByID(UserSession.CustomerID, UserSession.UserID);
                if (dtAccessSettings != null)
                {
                    if (dtAccessSettings.Rows.Count > 0)
                    {
                        if (string.IsNullOrEmpty(Convert.ToString(dtAccessSettings.Rows[0]["Data1"])))
                        {
                            IsAWSSetup = false;
                        }
                        else
                        {
                            IsAWSSetup = true;
                        }
                    }
                    else { IsAWSSetup = false; }
                }
                else { IsAWSSetup = false; }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading SearchReserveVideo: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "SearchReserveVideo", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadSearchReserveVideoData()
        {
            try
            {
                lblCustomField1.Visible = false;
                lblCustomField2.Visible = false;
                lblCustomField3.Visible = false;
                txtCustomField1.Visible = false;
                txtCustomField2.Visible = false;
                txtCustomField3.Visible = false;

                //    string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");

                //  if (File.Exists(settingsFilePath))
                string settingsFileData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                {
                    //   string encryptedContent = File.ReadAllText(settingsFilePath);
                    //string decryptedContent = Decrypt(settingsFileData);
                    string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                    XDocument xmlDoc = XDocument.Parse(decryptedContent);

                    // Try to fetch from ServerSettings first
                    var serverSettings = xmlDoc.Root.Element("ServerDetails")?.Element("CustomFields");
                    //   var localSettings = xmlDoc.Root.Element("LocalSettings")?.Element("CustomFields");

                    // Load from ServerSettings if available
                    if (serverSettings != null)
                    {
                        LoadCustomField(serverSettings, "ReserveCustomField1", lblCustomField1, txtCustomField1);
                        LoadCustomField(serverSettings, "ReserveCustomField2", lblCustomField2, txtCustomField2);
                        LoadCustomField(serverSettings, "ReserveCustomField3", lblCustomField3, txtCustomField3);
                    }

                    // If ServerSettings does not contain the values, load from LocalSettings
                    //if (localSettings != null)
                    //{
                    //    LoadCustomField(localSettings, "ReserveCustomField1", lblCustomField1, txtCustomField1);
                    //    LoadCustomField(localSettings, "ReserveCustomField2", lblCustomField2, txtCustomField2);
                    //    LoadCustomField(localSettings, "ReserveCustomField3", lblCustomField3, txtCustomField3);
                    //}
                }

                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var userDeviceDetails = common.GetDevices(UserSession.CustomerID, UserSession.UserID);
                ReserveGridView.AllowUserToAddRows = false;

                cbDevice.DisplayMember = "DeviceName";
                cbDevice.ValueMember = "DeviceItemID";

                // Create the device list with distinct values
                var deviceList = userDeviceDetails
                    .Select(ud => new { ud.DeviceItemID, ud.DeviceName })
                    .Distinct()
                    .ToList();

                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("ManageReserve", 38, "Device", UserSession.UserCaptions);

                // Insert "Select Device" as the first item
                deviceList.Insert(0, new { DeviceItemID = 0, DeviceName = dropdowndefault });

                cbDevice.DataSource = deviceList;
                cbDevice.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbDevice.AutoCompleteSource = AutoCompleteSource.ListItems;

                // Select the "Select Device" option by default
                cbDevice.SelectedIndex = 0;
                FillCategoryComboBox();

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading search reserve video data: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "LoadingDataError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadCustomField(XElement customFields, string fieldName, Label label, KryptonTextBox textBox)
        {
            var fieldElement = customFields.Element(fieldName);
            if (fieldElement != null)
            {
                string includeInSearchTag = fieldName + "IncludeInSearch";
                string captionTag = fieldName + "Caption";

                bool includeInSearch = bool.TryParse(fieldElement.Element(includeInSearchTag)?.Value, out bool include) && include;

                if (includeInSearch)
                {
                    label.Visible = true;
                    textBox.Visible = true;
                    label.Text = fieldElement.Element(captionTag)?.Value ?? fieldName;
                }
            }
        }

        public void FillCategoryComboBox()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int Category = Convert.ToInt32(ConfigurationManager.AppSettings["Category"]);
            int Category = Convert.ToInt32(AegentConstants.Category);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(Category, CustomerID);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("ManageReserve", 38, "Category", UserSession.UserCaptions);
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
                    GroupName = dropdowndefault //"-- Select Category --"
                });

                // Bind the list to the Device dropdown
                cbCategory.DisplayMember = "GroupName"; // Make sure this matches your property name
                cbCategory.ValueMember = "GroupID"; // Make sure this matches your property name
                cbCategory.DataSource = groupList;

                // Set default selection to the placeholder
                cbCategory.SelectedIndex = 0;
                cbCategory.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbCategory.AutoCompleteSource = AutoCompleteSource.ListItems;
            }
            else
            {
                cbCategory.DataSource = null; // Clear the Device dropdown if no data
            }


        }
        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                foreach (var subGrid in subgrids.Values)
                {
                    ReserveGridView.Controls.Remove(subGrid);
                    subGrid.Dispose(); // Free memory
                }
                subgrids.Clear();

                var parameters = new SearchReserveGroupParameters
                {
                    FromReserveDate = dtpFromResDate.Checked ? (DateTime?)dtpFromResDate.Value : null,
                    ToReserveDate = dtpToResDate.Checked ? (DateTime?)dtpToResDate.Value : null,
                    DeviceItemID = cbDevice.SelectedValue as int?,
                    //ReserveGroupID = (int)cbGroup.SelectedValue,
                    ReserveGroupName = txtReserveGroup.Text,
                    UserID = UserSession.UserID as int?,
                    Reason = txtReason.Text,
                    ReferenceNo = txtReferenceNo.Text,
                    Category = (int)cbCategory.SelectedValue,
                    Location = txtLocation.Text,
                    CustomField1 = txtCustomField1.Text,
                    CustomField2 = txtCustomField2.Text,
                    CustomField3 = txtCustomField3.Text
                };


                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                DataTable results = common.SearchReserveGroup(parameters);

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
                    ReserveGridView.Visible = true;
                }
                else
                {
                    // Hide pagination controls
                    btnPrev.Visible = false;
                    btnNext.Visible = false;
                    lblPageInfo.Visible = false;
                    btnFirst.Visible = false;
                    btnLast.Visible = false;

                    ReserveGridView.DataSource = null;
                    ReserveGridView.Visible = false;

                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "btnSearchError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while searching for file reserves: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "SearchReserveGroup", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                this.Close();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while canceling: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "CancelReserveGroup", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private PlayVideo openPlayWindow = null;
        private async void SubGrid_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                var senderGrid = (DataGridView)sender;

                if (senderGrid.Columns[e.ColumnIndex] is DataGridViewImageColumn && e.RowIndex >= 0)
                {
                    //if (e.ColumnIndex == 0)
                    if (senderGrid.Columns[e.ColumnIndex].Name == "Play" && e.RowIndex >= 0)
                    {
                        int RowIndex = e.RowIndex;
                        string videoFilePath = string.Empty;


                        string RestoreDate = Convert.ToString(senderGrid.Rows[e.RowIndex].Cells["RestoreDate"].Value);
                        int fileID = Convert.ToInt32(senderGrid.Rows[e.RowIndex].Cells["FileID"].Value);
                        //long fileLength = Convert.ToInt64(VideoGridView.Rows[e.RowIndex].Cells["FileLength"].Value);
                        //string videosharefilepath = Convert.ToString(ConfigurationManager.AppSettings["VideoFilePath"]);
                        string videosharefilepath = UserSession.LocalPath;

                        if (!string.IsNullOrEmpty(RestoreDate))
                        {
                            //string videofilepath = Convert.ToString(ConfigurationManager.AppSettings["VideoFilePath"]);
                            string videofilepath = UserSession.RootFolderPath;

                            if (UserSession.isLocalServer)
                            {
                                videoFilePath = Path.Combine(videofilepath,
                                      senderGrid.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                       senderGrid.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                                   );
                            }
                            else
                            {
                                videoFilePath = Path.Combine(
                                          senderGrid.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                           senderGrid.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                                       );
                            }

                        }
                        else
                        {
                            string localvideofilepath = UserSession.LocalPath;
                            if (UserSession.isLocalServer)
                            {
                                localvideofilepath = UserSession.RootFolderPath;
                            }

                            videoFilePath = Path.Combine(localvideofilepath,
                                       senderGrid.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                        senderGrid.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                                    );
                        }




                        if (videoFilePath != "")
                        {
                            int deviceTypeID = Convert.ToInt32(senderGrid.Rows[e.RowIndex].Cells["DeviceTypeID"].Value);
                            string deviceType = deviceTypeID == 11 ? "FITT360PB" : "Other";

                            string fileExtension = Path.GetExtension(videoFilePath).ToLower();

                            if (openPlayWindow != null && !openPlayWindow.IsDisposed)
                            {
                                // Window is already open, bring it to front
                                openPlayWindow.BringToFront();
                                openPlayWindow.Focus();

                                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "PlayVideoFormOpen", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                                return;
                            }

                            // Create new instance and assign to the variable
                            openPlayWindow = new PlayVideo(videoFilePath, fileID, deviceTypeID, RestoreDate, subgridpageTable, RowIndex);

                            // When it closes, reset the reference
                            openPlayWindow.FormClosed += (s, args) =>
                            {
                                openPlayWindow = null;
                            };

                            openPlayWindow.ShowDialog();
                            //var deviceLog = new DeviceLog
                            //{
                            //    UserID = UserSession.UserID,
                            //    LogType = 4, // LogType 4 for playing video
                            //    LogDate = DateTime.Now,
                            //    LogNotes = "Video played",
                            //    LogAction = "",
                            //    FilePath = "",
                            //    FileID = fileID
                            //};

                            //AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                            //commonService.InsertDeviceLog(deviceLog);
                        }
                        else
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "VideoGridViewNotFound", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }

                    }
                    if (senderGrid.Columns[e.ColumnIndex].Name == "Delete" && e.RowIndex >= 0)
                    {
                        string deleteVideoFilePath;
                        string restoreDate = Convert.ToString(senderGrid.Rows[e.RowIndex].Cells["RestoreDate"].Value);
                        string fileDate = Convert.ToString(senderGrid.Rows[e.RowIndex].Cells["FileDate"].Value);
                        string filePath = senderGrid.Rows[e.RowIndex].Cells["FilePath"].Value.ToString();
                        string fileName = senderGrid.Rows[e.RowIndex].Cells["FileName"].Value.ToString();
                        int fileID = Convert.ToInt32(senderGrid.Rows[e.RowIndex].Cells["FileID"].Value);
                        string fileLength = Convert.ToString(senderGrid.Rows[e.RowIndex].Cells["FileLength"].Value);

                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        var notesMaster = await commonService.GetNotesByFileID(fileID);

                        int FileinReserveExist = commonService.ValidateFileinReserveGroup(selectedReserveGroupID, fileID);

                        string message;

                        if ((notesMaster != null && notesMaster.Count() > 0) && (FileinReserveExist != 0))
                        {
                            message = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecordGroupWithNotes", UserSession.UserCaptions, ref AlertCaption);
                            //message = "This record has notes. Do you want to delete it?";
                        }
                        else if (notesMaster != null && notesMaster.Count() > 0)
                        {
                            message = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecordWithNotes", UserSession.UserCaptions, ref AlertCaption);
                        }
                        else if (FileinReserveExist != 0)
                        {
                            message = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecordWithGroups", UserSession.UserCaptions, ref AlertCaption);
                        }
                        else
                        {
                            message = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteRecord", UserSession.UserCaptions, ref AlertCaption);
                            //message = "Are you sure you want to delete this record?";
                        }
                      
                        string ConfirmDelete = ClsCommon.LoadAlertMessage("ManageReserve", 38, "ConfirmDelete", UserSession.UserCaptions, ref AlertCaption);
                        DialogResult confirmResult = MessageBox.Show(
                            message,
                           ConfirmDelete,
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning
                        );


                        if (confirmResult == DialogResult.Yes)
                        {
                            string videosharefilepath = UserSession.RootFolderPath;
                            if (string.IsNullOrWhiteSpace(restoreDate))
                            {
                                videosharefilepath = UserSession.LocalPath;
                                if (UserSession.isLocalServer)
                                {
                                    videosharefilepath = UserSession.RootFolderPath;
                                }
                            }
                            if (UserSession.isLocalServer)
                            {
                                deleteVideoFilePath = Path.Combine(videosharefilepath, filePath, fileName);
                            }
                            else
                            {
                                if (!IsAWSSetup)
                                {
                                    deleteVideoFilePath = Path.Combine(videosharefilepath, filePath, fileName);
                                }
                                else
                                {
                                    deleteVideoFilePath = Path.Combine(filePath, fileName);
                                }

                            }

                            var deviceLog = new DeviceLog
                            {
                                UserID = UserSession.UserID,
                                FilePath = deleteVideoFilePath,
                                FileID = fileID
                            };

                            //bool result = commonService.DeleteReserveFileDetails(deviceLog);
                            bool result = commonService.DeleteReserveFileByID(deviceLog);
                            if (UserSession.isLocalServer)
                            {

                                if (result)
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteSuccess", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                                    // Remove the row from DataGridView after deletion
                                    senderGrid.Rows.RemoveAt(e.RowIndex);

                                    DataRow[] rowsToDelete = subgridResults.Select($"FileID = {fileID}");
                                    foreach (DataRow row in rowsToDelete)
                                    {
                                        row.Delete();
                                    }
                                    subgridResults.AcceptChanges();
                                }
                                else
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteError", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                }

                               
                            }
                            else
                            {
                                if (result)
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteSuccess", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                                    // Remove the row from DataGridView after deletion
                                    senderGrid.Rows.RemoveAt(e.RowIndex);

                                    DataRow[] rowsToDelete = subgridResults.Select($"FileID = {fileID}");
                                    foreach (DataRow row in rowsToDelete)
                                    {
                                        row.Delete();
                                    }
                                    subgridResults.AcceptChanges();
                                }
                                else
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DeleteError", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                }

                            

                            }
                        }
                    }
                }


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while handling double-click in VideoGridView: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "SubGridPalyVideo", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int subGridPageSize = UserSession.SubGridPageSize;
        private int subGridCurrentPage = 1;
        private int subGridTotalPages = 1;
        private DataTable subgridResults = null;
        private DataTable subgridpageTable;
        //private Dictionary<int, DataGridView> _subgrids = new Dictionary<int, DataGridView>();
        private DataTable GetSubGridPage(DataTable fullTable, int pageNumber, int pageSize)
        {
            subgridpageTable = fullTable.Clone();
            int startIndex = (pageNumber - 1) * pageSize;
            int endIndex = Math.Min(startIndex + pageSize, fullTable.Rows.Count);

            for (int i = startIndex; i < endIndex; i++)
            {
                subgridpageTable.ImportRow(fullTable.Rows[i]);
            }

            return subgridpageTable;
        }

        private void RemovePagingButtons()
        {
            var buttonsToRemove = new List<Control>();
            foreach (Control ctrl in ReserveGridView.Controls)
            {
                if (ctrl is System.Windows.Forms.Button btn && (btn.Text == "< Prev" || btn.Text == "Next >"))
                {
                    buttonsToRemove.Add(ctrl);
                }
            }

            foreach (var ctrl in buttonsToRemove)
            {
                ReserveGridView.Controls.Remove(ctrl);
                ctrl.Dispose();
            }
        }

        private void AddPagingButtons(DataGridView subGrid)
        {
            System.Windows.Forms.Button btnPrevious = new System.Windows.Forms.Button
            {
                Text = "< Prev",
                Location = new Point(subGrid.Location.X, subGrid.Location.Y + subGrid.Height + 5),
            };
            btnPrevious.Click += (s, args) =>
            {
                if (subGridCurrentPage > 1)
                {
                    subGridCurrentPage--;
                    subGrid.DataSource = GetSubGridPage(subgridResults, subGridCurrentPage, subGridPageSize);
                }
            };

            System.Windows.Forms.Button btnNext = new System.Windows.Forms.Button
            {
                Text = "Next >",
                Location = new Point(btnPrevious.Location.X + btnPrevious.Width + 10, btnPrevious.Location.Y),
            };
            btnNext.Click += (s, args) =>
            {
                if (subGridCurrentPage < subGridTotalPages)
                {
                    subGridCurrentPage++;
                    subGrid.DataSource = GetSubGridPage(subgridResults, subGridCurrentPage, subGridPageSize);
                }
            };

            ReserveGridView.Controls.Add(btnPrevious);
            ReserveGridView.Controls.Add(btnNext);
        }

        private async void VideoGridView_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var senderGrid = (DataGridView)sender;
                int GroupID = Convert.ToInt32(ReserveGridView.Rows[e.RowIndex].Cells["ReserveGroupID"].Value);
                string ReserveGroupName = Convert.ToString(ReserveGridView.Rows[e.RowIndex].Cells["ReserveGroupName"].Value);
                string ReferenceNo = Convert.ToString(ReserveGridView.Rows[e.RowIndex].Cells["ReferenceNo"].Value);
                selectedReserveGroupID = GroupID;
                if (ReserveGridView.Columns[e.ColumnIndex].Name == "Edit" && e.RowIndex >= 0)
                {
                    int reserveGroupIDfileID = Convert.ToInt32(ReserveGridView.Rows[e.RowIndex].Cells["ReserveGroupID"].Value);

                    var reserveDetails = new ReserveGroupRequest
                    {
                        ReserveGroupID = reserveGroupIDfileID
                    };
                    ReserveVideoEdit objReserve = new ReserveVideoEdit(reserveDetails);
                    objReserve.ShowDialog();
                }

                ///////////// DOWNLOAD PROCESS  /////////////
                if (ReserveGridView.Columns[e.ColumnIndex].Name == "Download" && e.RowIndex >= 0)
                {
                    string selectedPath = "";

                    using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
                    {
                        folderDialog.Description = "Select download location";
                        if (folderDialog.ShowDialog() == DialogResult.OK)
                        {
                            selectedPath = folderDialog.SelectedPath;
                        }
                        else
                        {
                            // User cancelled or closed the dialog — stop the process
                            return;  // Exits the current method cleanly
                        }
                    }

                    InitializeProgressDialog();
                    progressDialog.Show();
                    // Run download logic asynchronously
                    await Task.Run(async () =>
                    {
                        int progress = 0;
                        ReportProgress(progress); // Initial update
                                                  // Destination base path (GroupName folder)


                        string downloadFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadReserve", ReserveGroupName + " " + ReferenceNo);
                        string reportPath = Path.Combine(downloadFolder, "Report.txt");

                        ///////////// CREATE NOTES /////////////
                        string notescontent = "Notes : " + Environment.NewLine;

                        // Define fixed widths for columns
                        int snoWidth = 6;
                        int dateWidth = 30;
                        int addedByWidth = 40;
                        int notesWidth = 150;

                        notescontent +=
                            "S.No".PadRight(snoWidth) +
                            "Date".PadRight(dateWidth) +
                            "AddedBy".PadRight(addedByWidth) +
                            "Notes".PadRight(notesWidth) + Environment.NewLine + Environment.NewLine;

                        int noteSNo = 1;
                        var notesMaster = await common.GetNotesByReserveGroupID(GroupID);

                        if (notesMaster != null && notesMaster.Any())
                        {
                            foreach (var note in notesMaster)
                            {
                                if (!string.IsNullOrEmpty(note.Notes))
                                {
                                    try
                                    {
                                        string date = note.NotesDate.ToString(); // Format date
                                                                                 //string addedBy = note.AddedBy ?? "Unknown"; 
                                        string addedBy = note.AddedBy;
                                        string notesText = note.Notes;

                                        notescontent +=
                                            noteSNo.ToString().PadRight(snoWidth) +
                                            date.PadRight(dateWidth) +
                                            addedBy.PadRight(addedByWidth) +
                                            notesText.PadRight(notesWidth) +
                                            Environment.NewLine;

                                        noteSNo++;
                                    }
                                    catch (Exception ex)
                                    {

                                        AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "WrittingNotesError", UserSession.UserCaptions, ref AlertCaption);
                                        MessageBox.Show(AlertMessage + " " + note.Notes + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                                        //MessageBox.Show($"Error writing notes: {note.Notes}\n{ex.Message}", "Download Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    }
                                }
                            }
                        }
                        ReportProgress(25); // Update after notes
                        /////////////DOWNLOAD DOCUMENT PROCESS /////////////
                        notescontent += Environment.NewLine;
                        string documentcontent = "Document : " + Environment.NewLine;
                        documentcontent +=
                            "S.No".PadRight(snoWidth) +
                            "Date".PadRight(dateWidth) +
                            "AddedBy".PadRight(addedByWidth) +
                            "DocumentName".PadRight(notesWidth) + Environment.NewLine + Environment.NewLine;
                        int docSNo = 1;

                        var objDocDt = await common.Get_ReserveDocsByGroupID(GroupID);

                        if (objDocDt != null && objDocDt.Any())
                        {
                            if (!Directory.Exists(downloadFolder))
                                Directory.CreateDirectory(downloadFolder);

                            foreach (var doc in objDocDt)
                            {
                                if (!string.IsNullOrEmpty(doc.DocPath))
                                {
                                    try
                                    {
                                        //  string DocFolderPath = ConfigurationManager.AppSettings["ReserveDocs"];
                                        string DocFolderPath = string.Empty;
                                        string DocPath = Convert.ToString(doc.DocPath);
                                        string DocName = Convert.ToString(doc.DocName);
                                        string fullSourcePath = string.Empty;
                                        string DownloadPath = string.Empty;
                                        if (UserSession.isRemoteServer || UserSession.isHybridServer)
                                        {
                                            fullSourcePath = Path.Combine(DocPath, DocName);
                                            fullSourcePath = await DownloadDocument(fullSourcePath, DocName);
                                        }
                                        else if (UserSession.isLocalServer)
                                        {
                                            DocFolderPath = UserSession.DocPath;
                                            fullSourcePath = Path.Combine(DocFolderPath, DocPath, DocName);
                                        }



                                        string date = doc.CreateDate.ToString();
                                        string addedBy = doc.AddedBy;
                                        documentcontent +=
                                         docSNo.ToString().PadRight(snoWidth) +
                                        date.PadRight(dateWidth) +
                                         addedBy.PadRight(addedByWidth) +
                                         doc.DocName.PadRight(notesWidth) +
                                         Environment.NewLine;

                                        docSNo++;

                                        // Create subfolder for each document inside the downloadFolder
                                        string subFolderPath = Path.Combine(downloadFolder, Path.GetFileNameWithoutExtension("Documents"));

                                        if (!Directory.Exists(subFolderPath))
                                            Directory.CreateDirectory(subFolderPath);

                                        // Final path to copy the file to
                                        string localFilePath = Path.Combine(subFolderPath, DocName);

                                        // Copy the file
                                        File.Copy(fullSourcePath, localFilePath, overwrite: true);
                                    }
                                    catch (Exception ex)
                                    {
                                        AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DownloadError", UserSession.UserCaptions, ref AlertCaption);
                                        MessageBox.Show(AlertMessage + doc.DocPath + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                                        //   MessageBox.Show($"Error copying file: {doc.DocPath}\n{ex.Message}", "", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    }
                                }
                            }
                        }
                        ReportProgress(50); // update after document
                        ///////////// DOWNLOAD VIDEO /////////////
                        int selectedDeviceId = 0;

                        if (cbDevice.InvokeRequired)
                        {
                            cbDevice.Invoke(new Action(() =>
                            {
                                if (cbDevice.SelectedValue != null && int.TryParse(cbDevice.SelectedValue.ToString(), out int val))
                                    selectedDeviceId = val;
                            }));
                        }
                        else
                        {
                            if (cbDevice.SelectedValue != null && int.TryParse(cbDevice.SelectedValue.ToString(), out int val))
                                selectedDeviceId = val;
                        }

                        DataTable results = common.Get_DeviceReserveDetails(GroupID, selectedDeviceId, UserSession.UserID);
                        documentcontent += Environment.NewLine;
                        string videocontent = "Video : " + Environment.NewLine;
                        videocontent +=
                          "S.No".PadRight(snoWidth) +
                          "FileDate".PadRight(dateWidth) +
                          "FileName".PadRight(notesWidth) + Environment.NewLine + Environment.NewLine;
                        int vidSNo = 1;

                        foreach (DataRow row in results.Rows)
                        {
                            string filePath = row["FilePath"].ToString(); // Replace "FilePath" with the actual column name
                            string fileName = row["FileName"].ToString();
                            string fileDate = row["FileDate"].ToString();

                            string restoredate = Convert.ToString(row["RestoreDate"]);

                            //string videofilepath = Convert.ToString(ConfigurationManager.AppSettings["VideoFilePath"]);

                            string videofilepath = UserSession.RootFolderPath;

                            if (UserSession.isLocalServer)
                            {
                                videofilepath = UserSession.RootFolderPath;
                            }

                            string fullSourcePath = string.Empty; // Path.Combine(destinationPath, filePath, fileName);



                            //string inputFilePath = "";
                            if (UserSession.isLocalServer)
                            {
                                fullSourcePath = Path.Combine(videofilepath, filePath, fileName);
                            }
                            else if (UserSession.isHybridServer || UserSession.isRemoteServer)
                            {
                                if (string.IsNullOrWhiteSpace(restoredate))
                                {
                                    fullSourcePath = Path.Combine(videofilepath, filePath, fileName);
                                    //inputFilePath = videofilepath;
                                }
                                else
                                {
                                    if (IsAWSSetup)
                                    {
                                        fullSourcePath = Path.Combine(filePath, fileName);
                                        fullSourcePath = await DownloadVideoFromServer(fullSourcePath);
                                    }
                                    else
                                    {
                                        fullSourcePath = Path.Combine(videofilepath, filePath, fileName);
                                        fullSourcePath = await DownloadVideoFromServer(fullSourcePath);

                                    }

                                }
                            }

                            //if (!string.IsNullOrWhiteSpace(restoredate))
                            //{
                            //    fullSourcePath = Path.Combine(videofilepath, filePath, fileName);
                            //}
                            //else
                            //{

                            //    fullSourcePath = Path.Combine(videofilepath, filePath, fileName);
                            //}


                            videocontent +=
                             vidSNo.ToString().PadRight(snoWidth) +
                            fileDate.PadRight(dateWidth) +
                             fileName.PadRight(notesWidth) +
                             Environment.NewLine;

                            vidSNo++;

                            // Example action: download or process the video
                            if (!string.IsNullOrEmpty(fullSourcePath))
                            {
                                string objPath = Path.Combine(downloadFolder, Path.GetFileNameWithoutExtension("Video"));
                                string savePath = Path.Combine(objPath, fileName); // Change destination path as needed
                                if (File.Exists(objPath))
                                {
                                    // Conflict: it's a file, can't create a folder here
                                    File.Delete(objPath);
                                }

                                Directory.CreateDirectory(Path.GetDirectoryName(savePath)); // Ensure the target folder exists
                                File.Copy(fullSourcePath, savePath, overwrite: true);
                            }
                        }

                        ReportProgress(75); // update after video nove
                        ///////////// WRITE REPORT FILE  /////////////
                        File.WriteAllText(reportPath, notescontent + documentcontent + videocontent);
                        ReportProgress(80); // update after file write
                        ///////////// CREATE ZIP FILE  /////////////
                        ZipFolderToDownloads(downloadFolder, ReserveGroupName + " " + ReferenceNo, selectedPath);

                        var deviceLog = new DeviceLog
                        {
                            UserID = UserSession.UserID,
                            LogType = 33, // "Download Report"
                            LogDate = DateTime.Now,
                            LogNotes = "Download Report",
                            LogAction = "",
                            FilePath = "",
                            FileID = 0
                        };

                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.InsertDeviceLog(deviceLog);

                    });
                }

                if (ReserveGridView.Columns[e.ColumnIndex].Name == "Note" && e.RowIndex >= 0)
                {

                    ReserveNotesPopup notesPopup = new ReserveNotesPopup(GroupID);
                    notesPopup.ShowDialog();
                }
                if (ReserveGridView.Columns[e.ColumnIndex].Name == "Document" && e.RowIndex >= 0)
                {
                    AddDocument objDoc = new AddDocument(GroupID);
                    objDoc.ShowDialog();
                }
                if (ReserveGridView.Columns[e.ColumnIndex].Name == "Action" && e.RowIndex >= 0)
                {
                    DataTable results = common.Get_DeviceReserveDetails(GroupID, (int)cbDevice.SelectedValue, UserSession.UserID);
                    subgridResults = results;
                    subGridCurrentPage = 1;
                    subGridTotalPages = (int)Math.Ceiling(subgridResults.Rows.Count / (double)subGridPageSize);

                    // Remove existing subgrid and buttons
                    ReserveGridView.Controls.Clear();
                    RemovePagingButtons();

                    if (!subgrids.ContainsKey(GroupID))
                    {
                        // Create subgrid
                        DataGridView subGrid = new DataGridView
                        {
                            DataSource = GetSubGridPage(subgridResults, subGridCurrentPage, subGridPageSize),
                            Size = new System.Drawing.Size(ReserveGridView.Width - 40, 150),
                            Location = new System.Drawing.Point(40, ReserveGridView.GetRowDisplayRectangle(e.RowIndex, true).Bottom),
                            BackgroundColor = Color.WhiteSmoke,
                            AllowUserToAddRows = false,
                        };

                        subGrid.EnableHeadersVisualStyles = false;
                        subGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(7, 59, 106);
                        subGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                        subGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Arial", 10, FontStyle.Bold);

                        subGrid.DataBindingComplete += (s, args) =>
                        {
                            ClsCommon.LoadDataGridViewHeaders(subGrid, "ManageReserve", 32, "SearchReserveSubGrid", UserSession.UserCaptions);
                        };

                        // Add image column
                        DataGridViewImageColumn iconColumn = new DataGridViewImageColumn
                        {
                            Name = "Play",
                            HeaderText = "Play",
                            Image = AegentVMS.Properties.Resources.playbutton,
                            Width = 50,
                            ImageLayout = DataGridViewImageCellLayout.Zoom
                        };
                        subGrid.Columns.Add(iconColumn);

                        // Add image column
                        DataGridViewImageColumn iconDelete = new DataGridViewImageColumn
                        {
                            Name = "Delete",
                            HeaderText = "Delete",
                            Image = AegentVMS.Properties.Resources.delete,
                            Width = 50,
                            ImageLayout = DataGridViewImageCellLayout.Zoom
                        };
                        subGrid.Columns.Add(iconDelete);

                        if (UserSession.UserType == 4)
                        {
                            subGrid.Columns["Delete"].Visible = true;
                        }
                        else
                        {
                            subGrid.Columns["Delete"].Visible = false;
                        }

                        subGrid.CellContentClick += SubGrid_CellContentClick;

                        // Add subgrid and buttons
                        ReserveGridView.Controls.Add(subGrid);
                        AddPagingButtons(subGrid);

                        subgrids[GroupID] = subGrid;
                    }
                    else
                    {
                        // If already exists, remove it
                        ReserveGridView.Controls.Remove(subgrids[GroupID]);
                        subgrids[GroupID].Dispose();
                        subgrids.Remove(GroupID);
                    }
                }


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while handling double-click in VideoGridView: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "VideoGridViewPlay", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public async void ZipFolderToDownloads(string folderPath, string zipFileName, string selectedPath)
        {
            try
            {
                string downloadsPath = selectedPath;
                if (!Directory.Exists(downloadsPath))
                {
                    Directory.CreateDirectory(downloadsPath);
                }

                string zipDestinationPath = Path.Combine(downloadsPath, zipFileName + ".zip");

                if (File.Exists(zipDestinationPath))
                    File.Delete(zipDestinationPath); // Overwrite if exists

                // Run the zipping and cleanup in a background task
                await Task.Run(() =>
                {
                    // Step 1: Create the zip
                    ZipFile.CreateFromDirectory(folderPath, zipDestinationPath, CompressionLevel.Fastest, includeBaseDirectory: true);

                    // Step 2: Delete all files and subfolders in folderPath
                    string downloadFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadReserve");
                    foreach (string file in Directory.GetFiles(downloadFolder))
                    {
                        File.SetAttributes(file, FileAttributes.Normal); // Just in case files are read-only
                        File.Delete(file);
                    }

                    foreach (string dir in Directory.GetDirectories(downloadFolder))
                    {
                        Directory.Delete(dir, true); // recursive
                    }
                });

                // Show success message on the UI thread
                this.Invoke(new Action(() =>
                {
                    progressDialog.Close();

                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DownloadComplete", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + zipDestinationPath, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }));
            }
            catch (Exception ex)
            {
                // Show error message on the UI thread
                this.Invoke(new Action(() =>
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "ZipError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }));
            }
        }


        private async Task<string> DownloadVideoFromServer(string VideoFilePath)
        {
            try
            {
                int customerId = UserSession.CustomerID;
                int userId = UserSession.UserID;
                string baseApiUrl = UserSession.ApiUrl;


                string serverVideoUrl = string.Empty;
                if (IsAWSSetup)
                {
                    serverVideoUrl = $"{baseApiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(VideoFilePath)}&customerId={customerId}&userId={userId}";
                }
                else
                {
                    serverVideoUrl = $"{baseApiUrl}/File/DownloadNetworkVideo?filePath={Uri.EscapeDataString(VideoFilePath)}";
                }

                string fileName = System.IO.Path.GetFileName(VideoFilePath);
                string videoDirectory = UserSession.LocalPath;

                if (!Directory.Exists(videoDirectory))
                {
                    Directory.CreateDirectory(videoDirectory);
                }
                string tempFilePath = System.IO.Path.Combine(videoDirectory, fileName);

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(30);
                    HttpResponseMessage response = await client.GetAsync(serverVideoUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception("Failed to download video from server.");
                    }

                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }

                return tempFilePath; // Return the path to the downloaded file
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
                return null;
            }
        }
        private void FormatGridColumns()
        {
            ClsCommon.LoadDataGridViewHeaders(ReserveGridView, "ManageReserve", 32, "SearchReserveMainGrid", UserSession.UserCaptions);
        }

        //private int pageSize = Convert.ToInt32(ConfigurationManager.AppSettings["SubGridPageSize"]);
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

            ReserveGridView.DataSource = pageTable;
            ReserveGridView.Dock = DockStyle.Fill;
            ReserveGridView.ScrollBars = ScrollBars.Vertical;
            FormatGridColumns();

            // Update pagination controls
            lblPageInfo.Text = lblPageDesc.Text + " " + currentPage + " " + lblPageof.Text + " " + totalPages;
            btnPrev.Enabled = (currentPage > 1);
            btnNext.Enabled = (currentPage < totalPages);
            btnFirst.Enabled = (pageNumber > 1);  // Enable only if not on the first page
            btnLast.Enabled = (pageNumber < totalPages);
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

        private string Decrypt(string value)
        {
            try
            {
                //var objDecrypt = new TnetEncrypt.ClsEncrypt();
                //return objDecrypt.Decrypt(value);

                return ClsCommon.GenerateContent(value);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to decrypt value: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return string.Empty;
            }
        }

        private void btnAddReserve_Click(object sender, EventArgs e)
        {

            PnlReserveGroupAdd objReserveGroup = new PnlReserveGroupAdd();
            objReserveGroup.ShowDialog();
        }
        private void InitializeProgressDialog()
        {
            try
            {
                string ProgressDialogtxt = ClsCommon.LoadDropDownDefaultValue("ManageReserve", 38, "ProgressDialog", UserSession.UserCaptions);
                progressDialog = new Form()
                {
                    Width = 500,
                    Height = 100,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    Text = ProgressDialogtxt,
                    StartPosition = FormStartPosition.CenterScreen
                };

                progressBar = new System.Windows.Forms.ProgressBar()
                {
                    Width = 400,
                    Height = 10,
                    Visible = true,
                    Style = ProgressBarStyle.Continuous
                };

                progressDialog.Controls.Add(progressBar);

                // Center the ProgressBar both horizontally and vertically
                progressBar.Left = (progressDialog.Width - progressBar.Width) / 2;
                progressBar.Top = (progressDialog.Height - progressBar.Height) / 2 - 20; // Adjusted for top margin
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while initializing the progress dialog: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageReserve", 28, "ProgressDialogError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ReportProgress(int progress)
        {
            if (progressDialog.InvokeRequired)
            {
                progressDialog.Invoke(new Action(() =>
                {
                    SetProgress(progress);
                }));
            }
            else
            {
                SetProgress(progress);
            }
        }
        public void SetProgress(int value)
        {
            progressBar.Value = value;
        }

        private async Task<string> DownloadDocument(string fullPath, string docName)
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                string BaseApiUrl = UserSession.ApiUrl;
                string videoDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

                if (!Directory.Exists(videoDirectory))
                {
                    Directory.CreateDirectory(videoDirectory);
                }

                string tempFilePath = Path.Combine(videoDirectory, docName);

                using (var httpClient = new HttpClient { BaseAddress = new Uri(BaseApiUrl) })
                {
                    var response = await httpClient.GetAsync($"File/DownloadReserveDocument?filePath={Uri.EscapeDataString(fullPath)}");

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Unable to download document: {response.ReasonPhrase}");
                    }

                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }

                return tempFilePath;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "FileOpenError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                return null;  // Return null on error
            }
        }

    }
}
