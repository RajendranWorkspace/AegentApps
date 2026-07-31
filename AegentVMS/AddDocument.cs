using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentVMS
{
    public partial class AddDocument : Form
    {
        public int GroupID { get; set; }
        //private ObservableCollection<NotesMaster> NotesList;
        public AddDocument(int _GroupID)
        {
            GroupID = _GroupID;
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddDocument");
            string headervalue = ClsCommon.LoadFormHeaderValue("AddDocument", 39, "FormAddDocument", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);

            DocGridView.AllowUserToAddRows = false;
            DocGridView.Visible = false;
            LoadDocumentGrid(GroupID);
            if (UserSession.UserType == 5)
            {
                btnDocType.Visible = false;
            }
            this.AutoScroll=true;
        }

        private void btnlocalfolder_Click(object sender, EventArgs e)
        {
            // Open file dialog to select a document
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Select a Document";
            openFileDialog.Filter = "PDF Files|*.pdf|Word Documents|*.docx|Text Files|*.txt|Image Files|*.jpg;*.jpeg;*.png;";
            openFileDialog.Multiselect = false;
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                txtFolderPath.Text = openFileDialog.FileName;
            }
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }
        private async void LoadDocumentGrid(int ReserveGroupID)
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var objDoc = await commonService.Get_ReserveDocsByGroupID(ReserveGroupID);

                if (objDoc != null && objDoc.Any())
                {
                    DocGridView.Visible = true;
                    var filteredDoc = objDoc
                        .Select(doc => new
                        {
                            //DocID = doc.DocID,
                            DocName = doc.DocName,
                            DocPath = doc.DocPath,
                            DocDescription = doc.DocDescription,
                            CreateDate = doc.CreateDate,
                            DocType = doc.DocType

                        })
                        .ToList();

                    DocGridView.DataSource = filteredDoc;
                    ClsCommon.LoadDataGridViewHeaders(DocGridView, "ReserveDocuments", 32, "ReserveDocuments", UserSession.UserCaptions);
                }

                else
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "NoDocument", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "FetchingError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DocGridView_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                var senderGrid = (DataGridView)sender;

                if (DocGridView.Columns[e.ColumnIndex].Name == "View" && e.RowIndex >= 0)
                {

                    string DocPath = Convert.ToString(DocGridView.Rows[e.RowIndex].Cells["DocPath"].Value);
                    string DocName = Convert.ToString(DocGridView.Rows[e.RowIndex].Cells["DocName"].Value);
                    var fullPath = DocPath + '\\' + DocName;
                    if (System.IO.File.Exists(fullPath))
                    {
                        System.Diagnostics.Process.Start(fullPath);
                    }
                    else
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "ServerError", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while handling double-click in VideoGridView: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "DocGridCellContentDouble", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnAddDoc_Click(object sender, EventArgs e)
        {
            string selectedFilePath = txtFolderPath.Text;
            string fileName = Path.GetFileName(selectedFilePath);

            int docTypeVal = (int)cbDocType.SelectedValue;
            if (docTypeVal == 0)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "ValidDocumentType", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtFolderPath.Text))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "ValidFile", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txt_Description.Text))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "ValidDescription", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string description = txt_Description.Text;
            ReserveGroupDoc objDoc = null;

            if (UserSession.isLocalServer)
            {
                //string saveFolderPath = ConfigurationManager.AppSettings["ReserveDocs"];
                string saveFolderPath =UserSession.DocPath;
                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                string dateWiseFolderPath = Path.Combine(saveFolderPath, currentDate);
                // Create the destination path for the file
                string destinationFilePath = Path.Combine(dateWiseFolderPath, fileName);

                //string saveFolderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"\ReserveDocuments");
                if (!Directory.Exists(dateWiseFolderPath))
                {
                    Directory.CreateDirectory(dateWiseFolderPath);
                }

                if (string.IsNullOrWhiteSpace(saveFolderPath) || !Directory.Exists(saveFolderPath))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "InvalidDocs", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string newFileName = $"{Guid.NewGuid()}_{fileName}";
                string newFilePath = Path.Combine(dateWiseFolderPath, newFileName);

                try
                {
                    File.Copy(selectedFilePath, newFilePath, true);

                    string strFilePath = dateWiseFolderPath.Replace(saveFolderPath + "\\", "");

                    objDoc = new ReserveGroupDoc
                    {
                        DocName = newFileName,
                        DocPath = strFilePath, //saveFolderPath,
                        DocDescription = description,
                        ReserveGroupID = (int)GroupID,
                        DocTypeID = (int)docTypeVal
                    };
                }
                catch (Exception ex)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "SaveDocLocal", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            else if (UserSession.isRemoteServer || UserSession.isHybridServer)
            {
                objDoc = new ReserveGroupDoc
                {
                    DocName = fileName,
                    DocPath = selectedFilePath,
                    DocDescription = description,
                    ReserveGroupID = (int)GroupID,
                    DocTypeID = (int)docTypeVal,
                    AddedByID= (int)UserSession.UserID
                };
            }

            if (objDoc != null) // Ensure objDoc is assigned before saving
            {
                AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                bool isUpdated = common.SaveReserveDocument(objDoc);

                if (isUpdated)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "DocumentSuccess", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Close();
                }
                else
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "DocumentFailed", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void DocGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                var senderGrid = (DataGridView)sender;

                if (DocGridView.Columns[e.ColumnIndex].Name == "View" && e.RowIndex >= 0)
                {
                    //string DocFolderPath = ConfigurationManager.AppSettings["ReserveDocs"];
                    string DocFolderPath = UserSession.DocPath; // command by alagar
                    string DocPath = Convert.ToString(DocGridView.Rows[e.RowIndex].Cells["DocPath"].Value);
                    string DocName = Convert.ToString(DocGridView.Rows[e.RowIndex].Cells["DocName"].Value);
                    //string fullPath = DocPath + '\\' + DocName;
                    string fullPath = Path.Combine(DocFolderPath, DocPath, DocName);
                    if (IsImageOrPdf(DocName, out string fileType))
                    {
                        if (UserSession.isRemoteServer || UserSession.isHybridServer)
                        {
                            if (fileType == "Image")
                            {
                                PictureView objDoc = new PictureView(fullPath, DocName);
                                objDoc.ShowDialog();
                            }
                            else
                            {
                                DownloadDocument(fullPath, DocName);
                            }
                        }
                        else if (UserSession.isLocalServer)
                        {
                            if (File.Exists(fullPath))
                            {
                                PictureView objDoc = new PictureView(fullPath, DocName);
                                objDoc.ShowDialog();
                            }
                            else
                            {
                                string AlertCaption = string.Empty;
                                string AlertMessage = string.Empty;
                                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "FileNotFound", UserSession.UserCaptions, ref AlertCaption);
                                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while handling double-click in DocGridView: " + ex.Message);

            }
        }
        private async Task DownloadDocument(string fullPath, string docName)
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                string BaseApiUrl = UserSession.ApiUrl;
                string videoDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads";

                if (!Directory.Exists(videoDirectory))
                {
                    Directory.CreateDirectory(videoDirectory);
                }

                string tempFilePath = System.IO.Path.Combine(videoDirectory, docName);


                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(BaseApiUrl);

                    var response = await client.GetAsync($"File/DownloadReserveDocument?filePath={Uri.EscapeDataString(fullPath)}");


                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Unable to update device information: {response.ReasonPhrase}");
                    }
                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);

                    }
                }


                Process.Start(new ProcessStartInfo
                {
                    FileName = tempFilePath,
                    UseShellExecute = true
                });

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "FileOpenError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public static bool IsImageOrPdf(string fileName, out string fileType)
        {
            string[] imageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tiff", ".webp" };
            string pdfExtension = ".pdf";
            string docExtension = ".docx";
            string txtExtension = ".txt";

            string extension = Path.GetExtension(fileName)?.ToLower();

            if (imageExtensions.Contains(extension))
            {
                fileType = "Image";
                return true;
            }
            else if (extension == pdfExtension)
            {
                fileType = "PDF";
                return true;
            }
            else if (extension == docExtension)
            {
                fileType = "Document";
                return true;
            }
            else if (extension == txtExtension)
            {
                fileType = "Text";
                return true;
            }
            fileType = "Unknown";
            return false;
        }

        private void AddDocument_Load(object sender, EventArgs e)
        {
            FillDocTypeComboBox();
        }
        private void FillDocTypeComboBox()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                //int DocumentType = Convert.ToInt32(ConfigurationManager.AppSettings["DocumentType"]);
                int DocumentType = Convert.ToInt32(AegentConstants.DocumentType);
                int CustomerID = UserSession.CustomerID;
                var group = commonService.GetGroupsByType(DocumentType, CustomerID);
                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("AddDocument", 38, "Document Type", UserSession.UserCaptions);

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
                        GroupName = dropdowndefault //"-- Select Document Type --"
                    });

                    // Bind the list to the Device dropdown
                    cbDocType.DisplayMember = "GroupName"; // Make sure this matches your property name
                    cbDocType.ValueMember = "GroupID"; // Make sure this matches your property name
                    cbDocType.DataSource = groupList;

                    // Set default selection to the placeholder
                    cbDocType.SelectedIndex = 0;
                    cbDocType.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                    cbDocType.AutoCompleteSource = AutoCompleteSource.ListItems;
                }
                else
                {
                    cbDocType.DataSource = null; // Clear the Device dropdown if no data
                }


            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocument", 28, "LoadingTags", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDocType_Click(object sender, EventArgs e)
        {

            string DocumentType = AegentConstants.DocumentType;
            using (var form = new AddTypePopup(DocumentType))
            {
                form.ShowDialog(this);
            }
            FillDocTypeComboBox();
        }
    }
}
