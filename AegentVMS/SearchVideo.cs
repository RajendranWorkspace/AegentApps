using AegentCamApp;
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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Xml.Linq;
using AegentCommonLibrary;
using static System.Net.WebRequestMethods;
using File = System.IO.File;

namespace AegentVMS
{
    public partial class SearchVideo : KryptonForm
    {
        public bool IsAWSSetup { get; set; }
        public SearchVideo()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchVideos");
            string headervalue = ClsCommon.LoadFormHeaderValue("SearchVideos", 39, "FormSearchVideos", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            VideoGridView.Visible = false;
            bool AIEnabled = Convert.ToBoolean(Convert.ToString(ConfigurationManager.AppSettings["AIEnabled"]));
            if (!AIEnabled)
            {
                btnAdvanceSearch.Visible = false;
            }
        }
        private void SearchVideo_Load(object sender, EventArgs e)
        {

            this.Width = Screen.PrimaryScreen.Bounds.Width - 20;
            this.Height = Screen.PrimaryScreen.Bounds.Height - 20;
            this.Size = new Size(this.Width - 320, this.Height - 150);
            LoadSearchVideoData();
            VideoGridView.Columns["Redact"].Visible = false; // UserSession.FaceRedact;
            VideoGridView.AllowUserToAddRows = false;


            // Set Start Date to today with time 00:00:00 AM
            dtpDateFrom.Value = DateTime.Today.Date.AddHours(0).AddMinutes(0).AddSeconds(0);
            // Set End Date to today with time 11:59:59 PM
            dtpDateTo.Value = DateTime.Today.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            lblPageof.Visible = false;
            lblPageInfo.Visible = false;
            lblPageDesc.Visible = false;

            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            DataTable dtAccessSettings = new DataTable();
            var data1 = dtAccessSettings?.Rows.Count > 0 ? Convert.ToString(dtAccessSettings.Rows[0]["Data1"]) : null;
            IsAWSSetup = !string.IsNullOrEmpty(data1);
        }

        private void LoadSearchVideoData()
        {
            try
            {
                lblCustomField1.Visible = false;
                lblCustomField2.Visible = false;
                lblCustomField3.Visible = false;
                txtCustomField1.Visible = false;
                txtCustomField2.Visible = false;
                txtCustomField3.Visible = false;

                //  string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");

                //  if (File.Exists(settingsFilePath))
                string settingsFileData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                {
                    //  string encryptedContent = File.ReadAllText(settingsFilePath);
                    string decryptedContent = GenerateContent(settingsFileData);
                    XDocument xmlDoc = XDocument.Parse(decryptedContent);

                    // Try to fetch from ServerSettings first
                    var serverSettings = xmlDoc.Root.Element("ServerDetails")?.Element("CustomFields");
                    //  var localSettings = xmlDoc.Root.Element("LocalSettings")?.Element("CustomFields");

                    // Load from ServerSettings if available
                    if (serverSettings != null)
                    {
                        LoadCustomField(serverSettings, "DeviceCustomField1", lblCustomField1, txtCustomField1);
                        LoadCustomField(serverSettings, "DeviceCustomField2", lblCustomField2, txtCustomField2);
                        LoadCustomField(serverSettings, "DeviceCustomField3", lblCustomField3, txtCustomField3);
                    }

                    //// If ServerSettings does not contain the values, load from LocalSettings
                    //if (localSettings != null)
                    //{
                    //    LoadCustomField(localSettings, "DeviceCustomField1", lblCustomField1, txtCustomField1);
                    //    LoadCustomField(localSettings, "DeviceCustomField2", lblCustomField2, txtCustomField2);
                    //    LoadCustomField(localSettings, "DeviceCustomField3", lblCustomField3, txtCustomField3);
                    //}
                }
                AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var userDeviceDetails = common.GetDevices(UserSession.CustomerID, UserSession.UserID);

                cbDevice.DisplayMember = "DeviceName";
                cbDevice.ValueMember = "DeviceItemID";

                // Create the device list with distinct values
                var deviceList = userDeviceDetails
                    .Select(ud => new { ud.DeviceItemID, ud.DeviceName })
                    .Distinct()
                    .ToList();

                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchAdvanceVideo", 38, "Device", UserSession.UserCaptions);

                // Insert "Select Device" as the first item
                deviceList.Insert(0, new { DeviceItemID = 0, DeviceName = dropdowndefault });

                cbDevice.DataSource = deviceList;
                cbDevice.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbDevice.AutoCompleteSource = AutoCompleteSource.ListItems;

                // Select the "Select Device" option by default
                cbDevice.SelectedIndex = 0;


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading search video data: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "LoadingVideoData", UserSession.UserCaptions, ref AlertCaption);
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
        // private int pageSize = 10;  // Number of rows per page
        //private int pageSize = Convert.ToInt32(ConfigurationManager.AppSettings["GridPageSize"]);
        private int pageSize = UserSession.GridPageSize;

        private int currentPage = 1;
        private int totalPages = 1;
        private DataTable fullResults;
        private DataTable pageTable;
        private void LoadPage(int pageNumber)
        {
            if (fullResults == null || fullResults.Rows.Count == 0) return;

            int startIndex = (pageNumber - 1) * pageSize;
            int endIndex = Math.Min(startIndex + pageSize, fullResults.Rows.Count);

            pageTable = fullResults.Clone(); // Copy structure
            for (int i = startIndex; i < endIndex; i++)
            {
                pageTable.ImportRow(fullResults.Rows[i]);
            }

            VideoGridView.DataSource = pageTable;
            VideoGridView.Dock = DockStyle.Fill;
            VideoGridView.ScrollBars = ScrollBars.Vertical;
            FormatGridColumns();

            // Update pagination controls
            lblPageInfo.Text = lblPageDesc.Text + " " + currentPage + " " + lblPageof.Text + " " + totalPages;
            btnPrev.Enabled = (currentPage > 1);
            btnNext.Enabled = (currentPage < totalPages);
            btnFirst.Enabled = (pageNumber > 1);  // Enable only if not on the first page
            btnLast.Enabled = (pageNumber < totalPages);
        }
        private void btnSearch_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                DateTime? dateFrom = dtpDateFrom.Checked ? (DateTime?)dtpDateFrom.Value : null;
                DateTime? dateTo = dtpDateTo.Checked ? (DateTime?)dtpDateTo.Value : null;

                if (!dateFrom.HasValue || !dateTo.HasValue)
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "SearchRequestError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    return;
                }

                // Create the search request
                var searchRequest = new SearchVideoRequest
                {
                    DateFrom = dateFrom,
                    DateTo = dateTo,
                    //DeviceItemID = cbDevice.SelectedValue as int?,
                    DeviceItemID = cbDevice.SelectedValue is int id && id > 0 ? id : (int?)null,
                    UserID = UserSession.UserID,
                    FileName = txtFilename.Text,
                    //Tag = txtTag.Text,
                    Tag = Normalize(txtTag.Text),
                    //Notes = txtNotes.Text,
                    CustomField1 = txtCustomField1.Text,
                    CustomField2 = txtCustomField2.Text,
                    CustomField3 = txtCustomField3.Text,
                    SearchLiveRecord = chkSearchLiveRecord.Checked
                };

                AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable results = common.SearchUserDeviceFileDetails(searchRequest);
                if (results.Columns.Contains("IsReserve"))
                {
                    var newCol = results.Columns.Add("IsReserve_Bool", typeof(bool));
                    foreach (DataRow row in results.Rows)
                        row[newCol] = Convert.ToBoolean(row["IsReserve"] ?? false);
                    results.Columns.Remove("IsReserve");
                    newCol.ColumnName = "IsReserve";
                }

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
                    VideoGridView.Visible = true;

                    HideReserveImages();
                }
                else
                {
                    // Hide pagination controls
                    btnPrev.Visible = false;
                    btnNext.Visible = false;
                    lblPageInfo.Visible = false;
                    btnFirst.Visible = false;
                    btnLast.Visible = false;

                    VideoGridView.DataSource = null;
                    VideoGridView.Visible = false;
                    AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "NoDataAvailable", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while searching for device files: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "SearchRequestError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            return value.Trim();
        }


        private void FormatGridColumns()
        {
            VideoGridView.AutoGenerateColumns = false;

            ClsCommon.LoadDataGridViewHeaders(VideoGridView, "SearchVideos", 32, "SearchVideos", UserSession.UserCaptions);
            HideReserveImages();
        }
        private void HideReserveImages()
        {
            Bitmap blankImage = new Bitmap(1, 1);

            foreach (DataGridViewRow row in VideoGridView.Rows)
            {

                if (row.Cells["IsReserve"] is DataGridViewCheckBoxCell)
                {
                    bool isChecked = Convert.ToBoolean(row.Cells["IsReserve"].Value ?? false);
                    DataGridViewImageCell notesCell = row.Cells["Notes"] as DataGridViewImageCell;
                    DataGridViewImageCell infoCell = row.Cells["Info"] as DataGridViewImageCell;
                    DataGridViewImageCell deleteCell = row.Cells["Delete"] as DataGridViewImageCell;

                    if (isChecked)
                    {
                        notesCell.Value = blankImage; // Clear image
                        notesCell.ReadOnly = true; // Disable image editing
                        deleteCell.Value = blankImage; // Clear image
                        deleteCell.ReadOnly = true; // Disable image editing
                    }
                    else
                    {
                        infoCell.Value = blankImage; // Clear image
                        infoCell.ReadOnly = true; // Disable image editing
                    }

                    // NEW: Check filename and set background color
                    if (VideoGridView.Columns["FileName"] != null)
                    {
                        var fileNameCell = row.Cells["FileName"];
                        string fileName = fileNameCell.Value?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(fileName) && fileName.StartsWith("E")) // Case-sensitive; use .ToUpper() for insensitive
                        {
                            row.DefaultCellStyle.BackColor = Color.Red;
                            row.DefaultCellStyle.ForeColor = Color.White;
                        }
                        else
                        {
                            row.DefaultCellStyle.BackColor = Color.Empty;
                            row.DefaultCellStyle.ForeColor = Color.Empty;
                        }
                    }


                }
            }
            if (UserSession.UserType == 4)
            {
                VideoGridView.Columns["Delete"].Visible = true;
            }
            else
            {
                VideoGridView.Columns["Delete"].Visible = false;
            }
        }
        //private void HideReserveImages()
        //{
        //    // Create a blank image to clear image cells
        //    Bitmap blankImage = new Bitmap(1, 1);

        //    // Loop through each row in the DataGridView
        //    foreach (DataGridViewRow row in VideoGridView.Rows)
        //    {
        //        // Check if the IsReserve column is of type DataGridViewCheckBoxCell
        //        if (row.Cells["IsReserve"] is DataGridViewCheckBoxCell checkBoxCell)
        //        {
        //            // Convert the checkbox value to boolean, default to false if null
        //            bool isChecked = Convert.ToBoolean(checkBoxCell.Value ?? false);

        //            // Access the image cells in the Notes and Info columns
        //            DataGridViewImageCell notesCell = row.Cells["Notes"] as DataGridViewImageCell;
        //            DataGridViewImageCell infoCell = row.Cells["Info"] as DataGridViewImageCell;

        //            if (notesCell != null && infoCell != null)
        //            {
        //                // Clear the appropriate image based on whether the checkbox is checked
        //                if (isChecked)
        //                {
        //                    notesCell.Value = blankImage; // Clear image in Notes column
        //                    notesCell.ReadOnly = true;    // Disable image editing in Notes column
        //                }
        //                else
        //                {
        //                    infoCell.Value = blankImage;  // Clear image in Info column
        //                    infoCell.ReadOnly = true;     // Disable image editing in Info column
        //                }
        //            }
        //        }
        //    }
        //}

        private void btnPrevPage_Click(object sender, EventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                LoadPage(currentPage);
            }
        }
        private void btnNextPage_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                LoadPage(currentPage);
            }
        }
        private void btnFirst_Click(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadPage(1); // Load first page
            lblPageInfo.Text = lblPageDesc.Text + " " + 1 + " " + lblPageof.Text + " " + totalPages;
        }
        private void btnLast_Click(object sender, EventArgs e)
        {
            currentPage = totalPages;
            LoadPage(totalPages); // Load last page
            lblPageInfo.Text = lblPageDesc.Text + " " + totalPages + " " + lblPageof.Text + " " + totalPages;
        }
        private void VideoGridView_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // Check if the click is on the header row
            if (e.RowIndex < 0)
                return;

            // Prevent click action for the "EditReserve" column
            if (VideoGridView.Columns[e.ColumnIndex].Name == "IsReserve")
            {
                // Cancel any action (disable click)
                VideoGridView.CurrentCell = null;
            }
        }
        private void VideoGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                if (VideoGridView.Columns[e.ColumnIndex].Name == "IsReserve")
                {
                    return;
                }
                if (VideoGridView.Columns[e.ColumnIndex].Name == "Reserve" && e.RowIndex >= 0)
                {


                    int fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);

                    string refvideoFilePath = Path.Combine(
                           VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                               VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                           );

                    var reserveDetails = new ReserveGroupRequest
                    {
                        FileID = fileID,
                        FilePath = refvideoFilePath
                    };

                    frmReserveVideo reserveVideoForm = new frmReserveVideo(reserveDetails);

                    // Show as a modal dialog and check the checkbox after closing
                    if (reserveVideoForm.ShowDialog() == DialogResult.OK) // Ensure popup returns OK on successful reserve
                    {
                        // Check the checkbox in the same row
                        DataGridViewRow selectedRow = VideoGridView.Rows[e.RowIndex];
                        DataGridViewCheckBoxCell checkBoxCell = selectedRow.Cells["IsReserve"] as DataGridViewCheckBoxCell;
                        DataGridViewImageCell infoCell = selectedRow.Cells["Info"] as DataGridViewImageCell;

                        if (checkBoxCell != null)
                        {
                            checkBoxCell.Value = true; // Mark as checked
                        }

                        if (infoCell != null)
                        {
                            infoCell.Value = AegentVMS.Properties.Resources.icons8_information_30; // Or any image you use
                        }
                    }
                }
                if (VideoGridView.Columns[e.ColumnIndex].Name == "Edit" && e.RowIndex >= 0)
                {
                    int fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);
                    EditVideoForm editForm = new EditVideoForm();
                    editForm.FileID = fileID;
                    editForm.ShowDialog();
                }
                if (VideoGridView.Columns[e.ColumnIndex].Name == "Info" && e.RowIndex >= 0)
                {
                    int fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);
                    GroupList groupFrom = new GroupList();
                    groupFrom.FileID = fileID;
                    groupFrom.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error handling VideoGridView cell content click: {ex.Message}");
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "CellContentClick", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }

        }
        private PlayVideo openPlayWindow = null;
        private async void VideoGridView_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                var senderGrid = (DataGridView)sender;

                if (senderGrid.Columns[e.ColumnIndex] is DataGridViewImageColumn && e.RowIndex >= 0)
                {

                    int RowIndex = e.RowIndex;
                    //if (currentPage > 1)
                    //{
                    //    RowIndex = ((currentPage - 1) * pageSize) + (e.RowIndex + 1);
                    //}
                    //else {
                    //    RowIndex = ((currentPage - 1) * pageSize) + (e.RowIndex + 1);
                    //}

                    if (e.ColumnIndex == 0)
                    {
                        string videoFilePath;
                        string RestoreDate = Convert.ToString(VideoGridView.Rows[e.RowIndex].Cells["RestoreDate"].Value);
                        //string videosharefilepath = Convert.ToString(ConfigurationManager.AppSettings["VideoFilePath"]);
                        string videosharefilepath = UserSession.RootFolderPath;
                        if (string.IsNullOrWhiteSpace(RestoreDate))
                        {
                            videosharefilepath = UserSession.LocalPath;
                            if (UserSession.isLocalServer)
                            {
                                videosharefilepath = UserSession.RootFolderPath;
                            }
                        }
                        if (UserSession.isLocalServer)
                        {
                            videoFilePath = Path.Combine(videosharefilepath,
                            VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                            );
                        }
                        else
                        {
                            if (!IsAWSSetup)
                            {
                                videoFilePath = Path.Combine(videosharefilepath,
                                  VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                   VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                               );
                            }
                            else
                            {
                                videoFilePath = Path.Combine(
                                      VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString(),
                                       VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString()
                                   );
                            }

                        }
                        string ReserveDate = Convert.ToString(VideoGridView.Rows[e.RowIndex].Cells["RestoreDate"].Value);
                        int fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);
                        //long fileLength = Convert.ToInt64(VideoGridView.Rows[e.RowIndex].Cells["FileLength"].Value);

                        if (videoFilePath != "")
                        {
                            int deviceTypeID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["DeviceTypeID"].Value);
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
                            openPlayWindow = new PlayVideo(videoFilePath, fileID, deviceTypeID, ReserveDate, pageTable, RowIndex);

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
                    if (VideoGridView.Columns[e.ColumnIndex].Name == "Notes" && e.RowIndex >= 0)
                    {
                        bool isChecked = Convert.ToBoolean(VideoGridView.Rows[e.RowIndex].Cells["IsReserve"].Value ?? false);

                        if (isChecked)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "CheckDeviceReserve", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                            return;
                        }

                        int fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);
                        NotesPopup notesPopup = new NotesPopup(fileID);
                        notesPopup.ShowDialog();
                    }
                    if (VideoGridView.Columns[e.ColumnIndex].Name == "Edit" && e.RowIndex >= 0)
                    {
                        int fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);
                        EditVideoForm editForm = new EditVideoForm();
                        editForm.FileID = fileID;
                        editForm.ShowDialog();
                    }
                    if (VideoGridView.Columns[e.ColumnIndex].Name == "Redact" && e.RowIndex >= 0)
                    {
                        string videoFilePath = BuildVideoFilePath(e.RowIndex);
                        LaunchFaceRedactor(videoFilePath);
                    }
                    if (VideoGridView.Columns[e.ColumnIndex].Name == "Delete" && e.RowIndex >= 0)
                    {
                        bool isChecked = Convert.ToBoolean(VideoGridView.Rows[e.RowIndex].Cells["IsReserve"].Value ?? false);

                        if (isChecked)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "CheckDeviceReserveDelete", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                            return;
                        }

                        string deleteVideoFilePath;
                        string restoreDate = Convert.ToString(VideoGridView.Rows[e.RowIndex].Cells["RestoreDate"].Value);
                        string fileDate = Convert.ToString(VideoGridView.Rows[e.RowIndex].Cells["FileDate"].Value);
                        string filePath = VideoGridView.Rows[e.RowIndex].Cells["FilePath"].Value.ToString();
                        string fileName = VideoGridView.Rows[e.RowIndex].Cells["FileName"].Value.ToString();
                        int fileID = Convert.ToInt32(VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);
                        string fileLength = Convert.ToString(VideoGridView.Rows[e.RowIndex].Cells["FileLength"].Value);
                        string videosharefilepath = UserSession.RootFolderPath;
                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        var notesMaster = await commonService.GetNotesByFileID(fileID);

                        string message;

                        if (notesMaster != null && notesMaster.Count() > 0)
                        {
                            message = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteRecordWithNotes", UserSession.UserCaptions, ref AlertCaption);
                            //message = "This record has notes. Do you want to delete it?";
                        }

                        else
                        {
                            message = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteRecord", UserSession.UserCaptions, ref AlertCaption);
                            //message = "Are you sure you want to delete this record?";
                        }
                        string ConfirmDelete = ClsCommon.LoadAlertMessage("SearchVideos", 38, "ConfirmDelete", UserSession.UserCaptions, ref AlertCaption);
                        DialogResult confirmResult = MessageBox.Show(
                            message,
                           ConfirmDelete,
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning
                        );


                        if (confirmResult == DialogResult.Yes)
                        {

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

                            bool result = commonService.DeleteDeviceFileDetails(deviceLog);

                            if (UserSession.isLocalServer)
                            {
                                if (result)
                                {
                                    if (File.Exists(deleteVideoFilePath))
                                    {
                                        File.Delete(deleteVideoFilePath);
                                        AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteSuccess", UserSession.UserCaptions, ref AlertCaption);
                                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                                        // Remove the row from DataGridView after deletion
                                        VideoGridView.Rows.RemoveAt(e.RowIndex);

                                        DataRow[] rowsToDelete = fullResults.Select($"FileID = {fileID}");
                                        foreach (DataRow row in rowsToDelete)
                                        {
                                            row.Delete();
                                        }
                                        fullResults.AcceptChanges();
                                    }
                                    else
                                    {
                                        AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteError", UserSession.UserCaptions, ref AlertCaption);
                                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                                        //MessageBox.Show("File not found. It may have already been deleted.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    }


                                }

                            }
                            else
                            {
                                if (result)
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteSuccess", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    // Remove the row from DataGridView after deletion
                                    VideoGridView.Rows.RemoveAt(e.RowIndex);

                                    DataRow[] rowsToDelete = fullResults.Select($"FileID = {fileID}");
                                    foreach (DataRow row in rowsToDelete)
                                    {
                                        row.Delete();
                                    }
                                    fullResults.AcceptChanges();
                                }
                                else
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DeleteError", UserSession.UserCaptions, ref AlertCaption);
                                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                                }


                            }

                        }
                    }
                }
            }
            catch (TaskCanceledException ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Video loading was canceled due to a timeout: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "LoadVideoOnTime", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error handling VideoGridView cell content double click: {ex.Message}");
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "CellcontentDoubleClick", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "CancelOperation", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }
        private string GenerateContent(string value)
        {
            try
            {
                return ClsAegentCommon.GenerateLogo(value, 2);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to decrypt value: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideos", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return string.Empty;
            }
        }

        private void btnAdvanceSearch_Click(object sender, EventArgs e)
        {
            // Find the parent panel
            Panel parentPanel = FindParentPanel();

            if (parentPanel != null)
            {
                // Create new form
                FormSearchAdvanceVideo objadv = new FormSearchAdvanceVideo();
                objadv.TopLevel = false;
                objadv.FormBorderStyle = FormBorderStyle.None;
                objadv.Dock = DockStyle.Fill;

                // Clear parent panel and add new form
                parentPanel.Controls.Clear();
                parentPanel.Controls.Add(objadv);
                objadv.Show();

                // Dispose current form
                this.Dispose();
            }
            else
            {
                // Fallback
                FormSearchAdvanceVideo objadv = new FormSearchAdvanceVideo();
                objadv.ShowDialog();
                this.Close();
            }

        }

        private Panel FindParentPanel()
        {
            Control parent = this.Parent;
            while (parent != null)
            {
                if (parent is Panel panel)
                {
                    return panel;
                }
                parent = parent.Parent;
            }
            return null;
        }
        // ── Face Redactor integration ──────────────────────────────────────────
        /// <summary>Tracks the single running instance of FaceRedactorWPF so we never open multiple.</summary>
        private Process _faceRedactorProcess = null;

        /// <summary>
        /// Builds the video file path for the given row using the same logic as the
        /// play-video double-click handler (local / remote / AWS).
        /// </summary>
        private string BuildVideoFilePath(int rowIndex)
        {
            string restoreDate = Convert.ToString(VideoGridView.Rows[rowIndex].Cells["RestoreDate"].Value);
            string videosharefilepath = UserSession.RootFolderPath;

            if (string.IsNullOrWhiteSpace(restoreDate))
            {
                videosharefilepath = UserSession.LocalPath;
                if (UserSession.isLocalServer)
                    videosharefilepath = UserSession.RootFolderPath;
            }

            string filePath = VideoGridView.Rows[rowIndex].Cells["FilePath"].Value.ToString();
            string fileName = VideoGridView.Rows[rowIndex].Cells["FileName"].Value.ToString();

            if (UserSession.isLocalServer)
                return Path.Combine(videosharefilepath, filePath, fileName);

            if (!IsAWSSetup)
                return Path.Combine(videosharefilepath, filePath, fileName);

            // AWS / remote — pass the raw path; FaceRedactor will show it as a hint
            return Path.Combine(filePath, fileName);
        }

        /// <summary>
        /// Launches FaceRedactorWPF.exe, passing <paramref name="videoFilePath"/> as the
        /// first command-line argument so the Welcome screen pre-fills it.
        /// The exe path is read from AppSettings["FaceRedactorExePath"]; if not configured
        /// it defaults to FaceRedactorWPF.exe next to the current application.
        /// </summary>
        private void LaunchFaceRedactor(string videoFilePath)
        {
            try
            {
                // If a previous instance is still running, bring it to the foreground
                // instead of opening a second window.
                if (_faceRedactorProcess != null && !_faceRedactorProcess.HasExited)
                {
                    MessageBox.Show(
                        "Face Redactor is already open. Please finish or close the current session before opening another.",
                        "Face Redactor Already Open",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    IntPtr hwnd = _faceRedactorProcess.MainWindowHandle;
                    if (hwnd != IntPtr.Zero)
                    {
                        NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
                        NativeMethods.SetForegroundWindow(hwnd);
                    }
                    return;
                }

                string exePath = ConfigurationManager.AppSettings["FaceRedactorExePath"];
                if (string.IsNullOrWhiteSpace(exePath))
                    exePath = Path.Combine(Application.StartupPath, "FaceRedactorWPF.exe");

                if (!System.IO.File.Exists(exePath))
                {
                    MessageBox.Show(
                        $"Face Redactor application not found at:\n{exePath}\n\nPlease set FaceRedactorExePath in App.config.",
                        "Face Redactor Not Found",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                string redactedOutputPath = ConfigurationManager.AppSettings["RedactedOutputPath"] ?? "";

                // Daily rotating token — must match ExpectedToken() in FaceRedactorWPF App.xaml.cs
                string token = Convert.ToBase64String(
                    System.Security.Cryptography.SHA256.Create()
                        .ComputeHash(System.Text.Encoding.UTF8.GetBytes(
                            "AegentVMS_FR_" + DateTime.Today.ToString("yyyyMMdd"))));

                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = "\"" + videoFilePath + "\" \"" + redactedOutputPath + "\" \"" + token + "\"",
                    UseShellExecute = true
                };

                _faceRedactorProcess = Process.Start(psi);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(
                    UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error launching Face Redactor: " + ex.Message);
                MessageBox.Show("Could not open Face Redactor: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// P/Invoke helpers to bring an already-running Face Redactor window to the foreground.
        /// </summary>
        private static class NativeMethods
        {
            internal const int SW_RESTORE = 9;

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            internal static extern bool SetForegroundWindow(IntPtr hWnd);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            internal static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        }

    }
}