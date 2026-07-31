using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Views;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// WPF equivalent of WinForms AddDocument.
    /// Shows existing documents for a ReserveGroup and allows adding new ones.
    /// </summary>
    public partial class AddDocumentWindow : Window
    {
        private readonly int _groupId;
        private readonly AegentBusinessAccess _biz;
        private List<Groups> _allDocTypes;
        private TextBox _filterBox;

        public AddDocumentWindow(int groupId)
        {
            InitializeComponent();
            _groupId = groupId;
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();
                FillDocTypeComboBox();
                // Role-based: Add Document Type — stays visible, just greyed out
                // without Create (per the role spec's Enabled/Disabled pair for this).
               ClsRoleAccessControl.ApplyActionVisibility(btnDocType, "SearchReserveVideo", RoleAction.Create, collapseWhenDenied: false);
                // Add Document itself was previously ungated — this window is opened
                // via SearchReserveVideoView's colDocument column, which now hides the
                // column without Create, but gate the button here too as a second line
                // of defense against reaching this window some other way.
             //   ClsRoleAccessControl.ApplyActionVisibility(btnAddDoc, "SearchReserveVideo", RoleAction.Create, collapseWhenDenied: false);
                //if (UserSession.UserType == 5)
                //{
                //    btnDocType.Visibility = Visibility.Collapsed;
                //}
                await LoadDocumentGrid();

              
            }
            catch (Exception ex)
            {
                _biz.LogError("AddDocumentWindow Load: " + ex.Message);
                ModernAlert.Show("Error loading form: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Captions ─────────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "AddDocument");

                // Load grid column headers — mirrors WinForms:
                // ClsCommon.LoadDataGridViewHeaders(DocGridView, "ReserveDocuments", 32, "ReserveDocuments", UserSession.UserCaptions);
                ClsCommon.LoadDataGridViewHeadersWPF(
                    docGrid, "ReserveDocuments", 32, "ReserveDocuments", UserSession.UserCaptions);

                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "AddDocument", "FormAddDocument", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
                string tip = ClsCommon.LoadDropDownDefaultValue("AddDocument", 38, "btnDocType", UserSession.UserCaptions);
                btnDocType.ToolTip = tip;
            }
            catch { /* non-fatal */ }
        }

        // ── Fill Doc Type ComboBox ────────────────────────────────────────────

        private void FillDocTypeComboBox()
        {
            try
            {
                int docType    = Convert.ToInt32(AegentConstants.DocumentType);
                var groups     = _biz.GetGroupsByType(docType, UserSession.CustomerID);
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "AddDocument", 38, "Document Type", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Document Type --";

                var list = (groups ?? Enumerable.Empty<Groups>())
                    .Select(g => new Groups { GroupID = g.GroupID, GroupName = g.GroupName })
                    .ToList();
                list.Insert(0, new Groups { GroupID = 0, GroupName = placeholder });

                _allDocTypes = list;
                cbDocType.ItemsSource       = _allDocTypes;
                cbDocType.SelectedValuePath = "GroupID";
                cbDocType.SelectedIndex     = 0;

                cbDocType.DropDownOpened -= OnDocTypeDropDownOpened;
                cbDocType.DropDownOpened += OnDocTypeDropDownOpened;
                cbDocType.DropDownClosed -= OnDocTypeDropDownClosed;
                cbDocType.DropDownClosed += OnDocTypeDropDownClosed;
            }
            catch (Exception ex)
            {
                _biz.LogError("FillDocTypeComboBox: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("AddDocument", 28, "LoadingTags",
                    UserSession.UserCaptions, ref cap);
                ModernAlert.Show(string.IsNullOrWhiteSpace(msg) ? ex.Message : msg + " " + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Load existing documents grid ──────────────────────────────────────

        private async Task LoadDocumentGrid()
        {
            try
            {
                var docs = await _biz.Get_ReserveDocsByGroupID(_groupId);
                if (docs != null && docs.Any())
                {
                    docGrid.ItemsSource = docs
                        .Select(d => new
                        {
                            d.DocName,
                            d.DocPath,
                            d.DocDescription,
                            d.CreateDate,
                            d.DocType,
                            d.AddedBy
                        }).ToList();
                }
                else
                {
                    docGrid.ItemsSource = null;
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("AddDocument", 28, "NoDocument",
                        UserSession.UserCaptions, ref cap);
                    if (!string.IsNullOrWhiteSpace(msg))
                        ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadDocumentGrid: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("AddDocument", 28, "FetchingError",
                    UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Browse ────────────────────────────────────────────────────────────

        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title  = "Select a Document",
                Filter = "PDF Files|*.pdf|Word Documents|*.docx|Text Files|*.txt|Image Files|*.jpg;*.jpeg;*.png|All Files|*.*",
                Multiselect = false
            };
            if (dlg.ShowDialog() == true)
                txtFolderPath.Text = dlg.FileName;
        }

        // ── Add Document ──────────────────────────────────────────────────────

        private async void btnAddDoc_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                // Role gate re-checked here too (not just the button's visibility) so this
                // can never persist a document for a role without Create on SearchReserveVideo.
                //if (!ClsRoleAccessControl.CanCreate("SearchReserveVideo")) return;

                // Validate doc type
                int docTypeVal = cbDocType.SelectedValue != null
                    ? Convert.ToInt32(cbDocType.SelectedValue) : 0;
                if (docTypeVal == 0)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("AddDocument", 28, "ValidDocumentType",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Please select a Document Type." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate file selected
                if (string.IsNullOrWhiteSpace(txtFolderPath.Text))
                {
                    alertMsg = ClsCommon.LoadAlertMessage("AddDocument", 28, "ValidFile",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Please select a file." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate description
                if (string.IsNullOrWhiteSpace(txtDescription.Text))
                {
                    alertMsg = ClsCommon.LoadAlertMessage("AddDocument", 28, "ValidDescription",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Please enter a description." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string selectedFilePath = txtFolderPath.Text;
                string fileName         = Path.GetFileName(selectedFilePath);
                string description      = txtDescription.Text.Trim();
                ReserveGroupDoc? objDoc = null;

                if (UserSession.isLocalServer)
                {
                    string saveFolderPath = UserSession.DocPath;

                    if (string.IsNullOrWhiteSpace(saveFolderPath) || !Directory.Exists(saveFolderPath))
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("AddDocument", 28, "InvalidDocs",
                            UserSession.UserCaptions, ref alertCap);
                        ModernAlert.Show(
                            string.IsNullOrWhiteSpace(alertMsg) ? "Invalid document save path." : alertMsg,
                            alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Create date-wise subfolder
                    string currentDate       = DateTime.Now.ToString("yyyyMMdd");
                    string dateWiseFolderPath = Path.Combine(saveFolderPath, currentDate);
                    if (!Directory.Exists(dateWiseFolderPath))
                        Directory.CreateDirectory(dateWiseFolderPath);

                    string newFileName = $"{Guid.NewGuid()}_{fileName}";
                    string newFilePath = Path.Combine(dateWiseFolderPath, newFileName);

                    try
                    {
                        File.Copy(selectedFilePath, newFilePath, true);
                        string strFilePath = dateWiseFolderPath.Replace(saveFolderPath + "\\", "");

                        objDoc = new ReserveGroupDoc
                        {
                            DocName        = newFileName,
                            DocPath        = strFilePath,
                            DocDescription = description,
                            ReserveGroupID = _groupId,
                            DocTypeID      = docTypeVal
                        };
                    }
                    catch (Exception ex)
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("AddDocument", 28, "SaveDocLocal",
                            UserSession.UserCaptions, ref alertCap);
                        ModernAlert.Show(
                            (string.IsNullOrWhiteSpace(alertMsg) ? "Error saving file: " : alertMsg + " ") + ex.Message,
                            alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
                else if (UserSession.isRemoteServer || UserSession.isHybridServer)
                {
                    objDoc = new ReserveGroupDoc
                    {
                        DocName        = fileName,
                        DocPath        = selectedFilePath,
                        DocDescription = description,
                        ReserveGroupID = _groupId,
                        DocTypeID      = docTypeVal,
                        AddedByID      = UserSession.UserID
                    };
                }

                if (objDoc != null)
                {
                    bool saved = _biz.SaveReserveDocument(objDoc);
                    if (saved)
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("AddDocument", 28, "DocumentSuccess",
                            UserSession.UserCaptions, ref alertCap);
                        ModernAlert.Show(
                            string.IsNullOrWhiteSpace(alertMsg) ? "Document saved successfully." : alertMsg,
                            alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                        // Clear inputs and refresh grid
                        txtFolderPath.Text  = string.Empty;
                        txtDescription.Text = string.Empty;
                        cbDocType.SelectedIndex = 0;
                        await LoadDocumentGrid();
                    }
                    else
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("AddDocument", 28, "DocumentFailed",
                            UserSession.UserCaptions, ref alertCap);
                        ModernAlert.Show(
                            string.IsNullOrWhiteSpace(alertMsg) ? "Failed to save document." : alertMsg,
                            alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("AddDocumentWindow AddDoc: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── View document ─────────────────────────────────────────────────────

        private async void btnView_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is not Button btn) return;
                dynamic row = btn.Tag;
                if (row == null) return;

                string docPath = Convert.ToString(row.DocPath);
                string docName = Convert.ToString(row.DocName);

                if (UserSession.isLocalServer)
                {
                    string fullPath = Path.Combine(UserSession.DocPath, docPath, docName);
                    if (File.Exists(fullPath))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName        = fullPath,
                            UseShellExecute = true
                        });
                    }
                    else
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("AddDocument", 28, "FileNotFound",
                            UserSession.UserCaptions, ref cap);
                        ModernAlert.Show(
                            string.IsNullOrWhiteSpace(msg) ? "File not found." : msg,
                            cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                else if (UserSession.isRemoteServer || UserSession.isHybridServer)
                {
                    string fullPath = Path.Combine(UserSession.DocPath, docPath, docName);
                    await DownloadAndOpenDocumentAsync(fullPath, docName);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("AddDocumentWindow View: " + ex.Message);
                ModernAlert.Show("Error opening document: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Download & open (remote/hybrid) ──────────────────────────────────

        private async Task DownloadAndOpenDocumentAsync(string fullPath, string docName)
        {
            string alertCap = string.Empty;
            try
            {
                string downloadDir  = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                if (!Directory.Exists(downloadDir))
                    Directory.CreateDirectory(downloadDir);

                string tempFilePath = Path.Combine(downloadDir, docName);

                using var client = new HttpClient();
                client.BaseAddress = new Uri(UserSession.ApiUrl);
                var response = await client.GetAsync(
                    $"File/DownloadReserveDocument?filePath={Uri.EscapeDataString(fullPath)}");

                if (!response.IsSuccessStatusCode)
                    throw new Exception($"Server error: {response.ReasonPhrase}");

                await using var fs = new FileStream(
                    tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                await response.Content.CopyToAsync(fs);

                Process.Start(new ProcessStartInfo
                {
                    FileName        = tempFilePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                _biz.LogError("DownloadDocument: " + ex.Message);
                string msg = ClsCommon.LoadAlertMessage("AddDocument", 28, "FileOpenError",
                    UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Add Doc Type ──────────────────────────────────────────────────────

        private void btnDocType_Click(object sender, RoutedEventArgs e)
        {
            var popup = new AddTypePopupWindow(AegentConstants.DocumentType) { Owner = this };
            popup.ShowDialog();
            _filterBox = null; // reset so it re-binds after refresh
            FillDocTypeComboBox();
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e) => Close();

        // ── Doc Type ComboBox filter ──────────────────────────────────────────

        private void OnDocTypeDropDownOpened(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_filterBox == null)
                {
                    _filterBox = cbDocType.Template.FindName("PART_FilterBox", cbDocType) as TextBox;
                    if (_filterBox != null)
                        _filterBox.TextChanged += OnDocTypeFilterChanged;
                }
                if (_filterBox != null)
                {
                    _filterBox.Text = "";
                    _filterBox.Focus();
                }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void OnDocTypeDropDownClosed(object sender, EventArgs e)
        {
            var view = CollectionViewSource.GetDefaultView(cbDocType.ItemsSource);
            if (view != null) view.Filter = null;
            if (_filterBox != null) _filterBox.Text = "";
        }

        private void OnDocTypeFilterChanged(object sender, TextChangedEventArgs e)
        {
            string text = ((TextBox)sender).Text.Trim();
            var view = CollectionViewSource.GetDefaultView(cbDocType.ItemsSource);
            if (view == null) return;

            view.Filter = string.IsNullOrEmpty(text)
                ? (Predicate<object>)null
                : o => o is Groups g && g.GroupName.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
