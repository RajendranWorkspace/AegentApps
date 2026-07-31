using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace AegentVMS.WPF.Windows
{
    public partial class NotesWindow : Window
    {
        private readonly int _fileId;
        private readonly AegentBusinessAccess _biz;
        private List<Groups> _allGroups;
        private TextBox _filterBox;

        public NotesWindow(int fileId)
        {
            InitializeComponent();
            _fileId = fileId;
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
                FillNotesTypeComboBox();

                // Role-based: Add Note Type — stays visible, just greyed out without
                // Create (per the role spec's Enabled/Disabled pair for this control).
                ClsRoleAccessControl.ApplyActionVisibility(btnAddType, "SearchVideo", RoleAction.Create, collapseWhenDenied: false);
                // Add Notes itself was previously ungated (visibility was only driven by
                // the IsReserve DataTrigger on the parent grid's colNotes column) — gate
                // it directly here too.
              //  ClsRoleAccessControl.ApplyActionVisibility(btnAddNotes, "SearchVideo", RoleAction.Create, collapseWhenDenied: false);
                //if (UserSession.UserType == 5)
                //{
                //    btnAddType.Visibility = Visibility.Collapsed;
                  
                //}
                await LoadNotesGrid();
            }
            catch (Exception ex)
            {
                _biz.LogError("NotesWindow Load: " + ex.Message);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "DeviceNotes");

                // Load grid column headers — mirrors WinForms:
                // ClsCommon.LoadDataGridViewHeaders(NotesGridView, "DeviceNotes", 32, "DeviceNotes", ...)
                ClsCommon.LoadDataGridViewHeadersWPF(
                    notesGrid, "DeviceNotes", 32, "DeviceNotes", UserSession.UserCaptions);

                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "DeviceNotes", "FormDeviceNotes", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
                string tip = ClsCommon.LoadDropDownDefaultValue("DeviceNotes", 38, "btnAddType", UserSession.UserCaptions);
                btnAddType.ToolTip = tip;

            }
            catch { /* non-fatal */ }
        }

        // ── Fill Notes Type ComboBox ──────────────────────────────────────────

        private void FillNotesTypeComboBox()
        {
            try
            {
                int noteType   = Convert.ToInt32(AegentConstants.NoteType);
                var groups     = _biz.GetGroupsByType(noteType, UserSession.CustomerID);

                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "DeviceNotes", 38, "Notes Type", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Note Type --";

                var groupList = (groups ?? Enumerable.Empty<Groups>())
                    .Select(g => new Groups { GroupID = g.GroupID, GroupName = g.GroupName })
                    .ToList();

                groupList.Insert(0, new Groups { GroupID = 0, GroupName = placeholder });

                _allGroups = groupList;
                cbNotesType.ItemsSource       = _allGroups;
                cbNotesType.SelectedValuePath = "GroupID";
                cbNotesType.SelectedIndex     = 0;

                // Wire up filter box in template
                cbNotesType.DropDownOpened -= OnNotesTypeDropDownOpened;
                cbNotesType.DropDownOpened += OnNotesTypeDropDownOpened;
                cbNotesType.DropDownClosed -= OnNotesTypeDropDownClosed;
                cbNotesType.DropDownClosed += OnNotesTypeDropDownClosed;
            }
            catch (Exception ex)
            {
                _biz.LogError("NotesWindow FillNotesTypeComboBox: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("DeviceNotes", 28, "LoadNoteType",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error loading note types: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Load existing notes grid ──────────────────────────────────────────

        private async System.Threading.Tasks.Task LoadNotesGrid()
        {
            try
            {
                var notes = await _biz.GetNotesByFileID(_fileId);

                if (notes != null && notes.Any())
                {
                    notesGrid.ItemsSource = notes
                        .Select(n => new
                        {
                            n.NotesDate,
                            n.Notes,
                            n.NoteType
                        })
                        .ToList();
                }
                else
                {
                    notesGrid.ItemsSource = null;
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("NotesWindow LoadNotesGrid: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("DeviceNotes", 28, "FetchingNotesError",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error fetching notes: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Add Notes ─────────────────────────────────────────────────────────

        private async void btnAddNotes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Role gate re-checked here too, not just the button's visibility.
                //if (!ClsRoleAccessControl.CanCreate("SearchVideo")) return;

                // Validate note type
                int noteTypeVal = cbNotesType.SelectedValue != null
                    ? Convert.ToInt32(cbNotesType.SelectedValue) : 0;

                if (noteTypeVal == 0)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("DeviceNotes", 28, "NoteTypeSelect",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Please select a Note Type.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Validation";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate notes text
                if (string.IsNullOrWhiteSpace(txtNotes.Text))
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("DeviceNotes", 28, "FillNotes",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Please enter notes.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Validation";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var notesDetails = new NotesMaster
                {
                    UserID     = UserSession.UserID,
                    FileID     = _fileId,
                    Notes      = txtNotes.Text.Trim(),
                    NoteTypeID = noteTypeVal,
                    NotesDate  = DateTime.Now
                };

                bool ok = _biz.InsertNotes(notesDetails);

                if (ok)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("DeviceNotes", 28, "NotesAdded",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Note added successfully.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Success";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear input and refresh grid
                    txtNotes.Text = string.Empty;
                    cbNotesType.SelectedIndex = 0;
                    await LoadNotesGrid();
                }
                else
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("DeviceNotes", 28, "AddingNotesFailed",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Failed to add note.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Error";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("NotesWindow AddNotes: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // ── Add Note Type ─────────────────────────────────────────────────────

        private void btnAddType_Click(object sender, RoutedEventArgs e)
        {
            string noteType = AegentConstants.NoteType;
            var popup = new AddTypePopupWindow(noteType) { Owner = this };
            popup.ShowDialog();

            // Refresh combo after adding a new type
            _filterBox = null; // reset so it re-binds after template re-applies
            FillNotesTypeComboBox();
        }

        // ── Notes Type ComboBox filter ────────────────────────────────────────

        private void OnNotesTypeDropDownOpened(object sender, EventArgs e)
        {
            // Defer so the Popup's visual tree is fully rendered before we search it
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_filterBox == null)
                {
                    _filterBox = cbNotesType.Template.FindName("PART_FilterBox", cbNotesType) as TextBox;
                    if (_filterBox != null)
                        _filterBox.TextChanged += OnNotesTypeFilterChanged;
                }
                if (_filterBox != null)
                {
                    _filterBox.Text = "";
                    _filterBox.Focus();
                }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void OnNotesTypeDropDownClosed(object sender, EventArgs e)
        {
            // Remove filter so all items are visible the next time the dropdown opens
            var view = CollectionViewSource.GetDefaultView(cbNotesType.ItemsSource);
            if (view != null) view.Filter = null;
            if (_filterBox != null) _filterBox.Text = "";
        }

        private void OnNotesTypeFilterChanged(object sender, TextChangedEventArgs e)
        {
            string text = ((TextBox)sender).Text.Trim();
            var view = CollectionViewSource.GetDefaultView(cbNotesType.ItemsSource);
            if (view == null) return;

            if (string.IsNullOrEmpty(text))
            {
                view.Filter = null;
            }
            else
            {
                view.Filter = o => o is Groups g &&
                    g.GroupName.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }
    }
}
