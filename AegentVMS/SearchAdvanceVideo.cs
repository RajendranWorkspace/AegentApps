using AegentCamApp;
using AegentCommonLibrary;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.DAL;
using ComponentFactory.Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Net.WebRequestMethods;
using File = System.IO.File;

namespace AegentVMS
{
    public partial class FormSearchAdvanceVideo : KryptonForm
    {
        public bool IsAWSSetup { get; set; }
        private bool _isAIGridMode = false;
        public double? SeekToSeconds { get; set; }
        private static readonly Dictionary<string, string[]> ObjectAliasMap =
                       new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                       {
                                        { "Gun", new[] { "Gun", "handgun", "longgun" } },
                                        { "Automobile", new[] { "automobile", "car", "truck", "bus", "motorbike" } },
                                        { "Knife", new[] { "Knife" } },
                                        { "Fire", new[] { "Fire" } }
                       };
        public FormSearchAdvanceVideo()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchAdvanceVideo");
            string headervalue = ClsCommon.LoadFormHeaderValue("SearchAdvanceVideo", 39, "FormSearchAdvanceVideo", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            VideoGridView.Visible = false;

        }
        private void SearchVideo_Load(object sender, EventArgs e)
        {

            this.Width = Screen.PrimaryScreen.Bounds.Width - 20;
            this.Height = Screen.PrimaryScreen.Bounds.Height - 20;
            this.Size = new Size(this.Width - 320, this.Height - 150);
            LoadSearchVideoData();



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
            //CheckAllItems();
            LoadAIObjectTypes();
            //LoadAISearchFilterFromXml();

        }

        private void LoadSearchVideoData()
        {
            try
            {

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


                // Create the device list with distinct values
                var deviceList = userDeviceDetails
                    .Select(ud => new { ud.DeviceItemID, ud.DeviceName })
                    .Distinct()
                    .ToList();

                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchVideos", 38, "Device", UserSession.UserCaptions);

                // Insert "Select Device" as the first item
                deviceList.Insert(0, new { DeviceItemID = 0, DeviceName = dropdowndefault });

                cbDevice.DisplayMember = "DeviceName";
                cbDevice.ValueMember = "DeviceItemID";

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
                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "LoadingVideoData", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            if (fullResults == null || fullResults.Rows.Count == 0)
                return;

            int startIndex = (pageNumber - 1) * pageSize;
            int endIndex = Math.Min(startIndex + pageSize, fullResults.Rows.Count);
            pageTable = fullResults.Clone();

            foreach (DataColumn col in pageTable.Columns)
            {
                col.ReadOnly = false;
            }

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

        private void LoadAIObjectTypes()
        {
            chklistAIObjects.Items.Clear();

            if (string.IsNullOrWhiteSpace(UserSession.CustomerKeyData))
                return;

            string decrypted = GenerateContent(UserSession.CustomerKeyData);
            var xml = XDocument.Parse(decrypted);

            var aiNode = xml.Root?.Element("AISettings");
            if (aiNode == null)
                return;

            bool enableAI =
                bool.TryParse(aiNode.Element("Enable")?.Value, out bool e) && e;

            chklistAIObjects.Enabled = enableAI;

            if (!enableAI)
                return;

            var allowedObjects =
                aiNode.Element("SearchObjects")?
                      .Elements("SearchObject")
                      .Select(x => x.Value)
                      .Distinct()
                      .ToList();

            if (allowedObjects == null || allowedObjects.Count == 0)
                return;

            foreach (var obj in allowedObjects)
                chklistAIObjects.Items.Add(obj);

            for (int i = 0; i < chklistAIObjects.Items.Count; i++)
                chklistAIObjects.SetItemChecked(i, false);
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
                    AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "SearchRequestError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    return;
                }

                List<string> selectedObjects =
                    chklistAIObjects.CheckedItems
                        .Cast<object>()
                        .Select(x => x.ToString())
                        .ToList();

                if (!selectedObjects.Any())
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "SelectAIobject", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                 //   MessageBox.Show("Please select at least one AI object to search videos.", "Search", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                //var searchRequest = new SearchVideoRequest
                //{
                //    DeviceItemID = cbDevice.SelectedValue is int id && id > 0 ? id : (int?)null,
                //    DateFrom = dateFrom,
                //    DateTo = dateTo,
                //    UserID = UserSession.UserID,
                //    ObjectClasses = selectedObjects, 
              
                List<string> expandedObjects = new List<string>();

                foreach (var obj in selectedObjects)
                {
                    if (ObjectAliasMap.TryGetValue(obj, out var aliases))
                        expandedObjects.AddRange(aliases);
                    else
                        expandedObjects.Add(obj);
                }

                // remove duplicates
                expandedObjects = expandedObjects
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var searchRequest = new SearchVideoRequest
                {
                    DeviceItemID = cbDevice.SelectedValue is int id && id > 0 ? id : (int?)null,
                    DateFrom = dateFrom,
                    DateTo = dateTo,
                    UserID = UserSession.UserID,
                    ObjectClasses = expandedObjects,  
                };



                AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable results = common.SearchUserDeviceFileDetailsByObjects(searchRequest);

                if (results == null || results.Rows.Count == 0)
                {
                    VideoGridView.DataSource = null;
                    VideoGridView.Visible = false;

                    btnPrev.Visible =
                    btnNext.Visible =
                    btnFirst.Visible =
                    btnLast.Visible =
                    lblPageInfo.Visible = false;

                    AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "NoDataAvailable", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                fullResults = results;
                totalPages = (int)Math.Ceiling(fullResults.Rows.Count / (double)pageSize);
                currentPage = 1;

                LoadPage(currentPage);

                btnPrev.Visible =
                btnNext.Visible =
                btnFirst.Visible =
                btnLast.Visible =
                lblPageInfo.Visible = true;

                VideoGridView.Visible = true;
                HideReserveImages();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while searching for device files: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "SearchRequestError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatGridColumns()
        {
            VideoGridView.AutoGenerateColumns = false;
            VideoGridView.AllowUserToAddRows = false;

            ClsCommon.LoadDataGridViewHeaders(VideoGridView, "SearchAdvanceVideo", 32, "SearchVideos", UserSession.UserCaptions);
            HideReserveImages();
        }
        private void HideReserveImages()
        {
            if (!VideoGridView.Columns.Contains("IsReserve"))
                return;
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

                    //if (VideoGridView.Columns["FileName"] != null)
                    //{
                    //    var fileNameCell = row.Cells["FileName"];
                    //    string fileName = fileNameCell.Value?.ToString() ?? string.Empty;
                    //    if (!string.IsNullOrEmpty(fileName) && fileName.StartsWith("E")) // Case-sensitive; use .ToUpper() for insensitive
                    //    {
                    //        row.DefaultCellStyle.BackColor = Color.Red;  
                    //        row.DefaultCellStyle.ForeColor = Color.White;  
                    //    }
                    //    else
                    //    {
                    //        row.DefaultCellStyle.BackColor = Color.Empty;  
                    //        row.DefaultCellStyle.ForeColor = Color.Empty;  
                    //    }
                    //}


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
                //VideoGridView.CurrentCell = null;
                return;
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
                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "CellContentClick", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }

        }
        private FormPlayAIVideo openPlayWindow = null;
        private async void VideoGridView_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                var senderGrid = (DataGridView)sender;
                if (_isAIGridMode && e.RowIndex >= 0)
                {
                    int fileId = Convert.ToInt32(
                        VideoGridView.Rows[e.RowIndex].Cells["FileID"].Value);

                    double seconds = Convert.ToDouble(
                        VideoGridView.Rows[e.RowIndex].Cells["TimeSec"].Value);

                    string videoFilePath;
                    string restoreDate = "";
                    string videoRoot = UserSession.RootFolderPath;

                    DataRow row = VideoGridView.Rows[e.RowIndex].DataBoundItem as DataRowView != null
                        ? ((DataRowView)VideoGridView.Rows[e.RowIndex].DataBoundItem).Row
                        : null;

                    if (row == null) return;

                    string filePath = row["FilePath"].ToString();
                    string fileName = row["FileName"].ToString();

                    videoFilePath = Path.Combine(videoRoot, filePath, fileName);

                    // Open player
                    var play = new FormPlayAIVideo(videoFilePath, fileId, 0, restoreDate, fullResults, e.RowIndex);

                    play.SeekToSeconds = seconds;
                    play.IsAdvancedSearch = true;

                    play.ShowDialog();
                    return;
                }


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
                            //videosharefilepath = UserSession.LocalPath;
                            videosharefilepath = UserSession.RootFolderPath;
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

                                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "PlayVideoFormOpen", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                                return;
                            }    
                            openPlayWindow = new FormPlayAIVideo(videoFilePath, fileID, deviceTypeID, ReserveDate, pageTable, RowIndex);
                            openPlayWindow.IsAdvancedSearch = true;
                            var selectedObjects = chklistAIObjects.CheckedItems
                                .Cast<object>()
                                .Select(x => x.ToString().ToLower())
                                .ToList();
                            openPlayWindow.SelectedSearchObjects = selectedObjects;
                            openPlayWindow.StartDetectionOnLoad = true;
                            //PASS FIRST OBJECT FOR AUTO-DETECTION
                            if (selectedObjects.Any())
                            {
                                openPlayWindow.AutoDetectObject = selectedObjects.First();
                            }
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
                            AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "VideoGridViewNotFound", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                    if (VideoGridView.Columns[e.ColumnIndex].Name == "Notes" && e.RowIndex >= 0)
                    {
                        bool isChecked = Convert.ToBoolean(VideoGridView.Rows[e.RowIndex].Cells["IsReserve"].Value ?? false);

                        if (isChecked)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "CheckDeviceReserve", UserSession.UserCaptions, ref AlertCaption);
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
                    if (VideoGridView.Columns[e.ColumnIndex].Name == "Delete" && e.RowIndex >= 0)
                    {
                        bool isChecked = Convert.ToBoolean(VideoGridView.Rows[e.RowIndex].Cells["IsReserve"].Value ?? false);

                        if (isChecked)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "CheckDeviceReserveDelete", UserSession.UserCaptions, ref AlertCaption);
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
                            message = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "DeleteRecordWithNotes", UserSession.UserCaptions, ref AlertCaption);
                            //message = "This record has notes. Do you want to delete it?";
                        }

                        else
                        {
                            message = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "DeleteRecord", UserSession.UserCaptions, ref AlertCaption);
                            //message = "Are you sure you want to delete this record?";
                        }
                        string ConfirmDelete = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 38, "ConfirmDelete", UserSession.UserCaptions, ref AlertCaption);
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
                                        AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "DeleteSuccess", UserSession.UserCaptions, ref AlertCaption);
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
                                        AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "DeleteError", UserSession.UserCaptions, ref AlertCaption);
                                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                                        //MessageBox.Show("File not found. It may have already been deleted.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    }


                                }

                            }
                            else
                            {
                                if (result)
                                {
                                    AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "DeleteSuccess", UserSession.UserCaptions, ref AlertCaption);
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
                                    AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "DeleteError", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "LoadVideoOnTime", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error handling VideoGridView cell content double click: {ex.Message}");
                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "CellcontentDoubleClick", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "CancelOperation", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("SearchAdvanceVideo", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return string.Empty;
            }
        }





    }
}