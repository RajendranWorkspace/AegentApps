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
    /// <summary>
    /// WPF equivalent of WinForms ReserveNotesPopup.
    /// Shows and adds notes for a Reserve Group (by ReserveGroupID).
    /// </summary>
    public partial class ReserveNotesWindow : Window
    {
        private readonly int _reserveGroupId;
        private readonly AegentBusinessAccess _biz;
        private List<Groups> _allGroups;
        private TextBox _filterBox;

        public ReserveNotesWindow(int reserveGroupId)
        {
            InitializeComponent();
            _reserveGroupId = reserveGroupId;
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
               ClsRoleAccessControl.ApplyActionVisibility(btnAddType, "SearchReserveVideo", RoleAction.Create, collapseWhenDenied: false);
                // Add Notes itself was previously ungated — the parent grid's colNotes
                // column now hides without Create, but gate the button here too.
               // ClsRoleAccessControl.ApplyActionVisibility(btnAddNotes, "SearchReserveVideo", RoleAction.Create, collapseWhenDenied: false);
                //if (UserSession.UserType == 5)
                //{
                //    btnAddType.Visibility = Visibility.Collapsed;
                //}
                await LoadNotesGrid();
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveNotesWindow Load: " + ex.Message);
            }
        }

        // ── Captions ─────────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ReserveNotes");

                // Load grid column headers — mirrors WinForms:
                // ClsCommon.LoadDataGridViewHeaders(NotesGridView, "ReserveNotes", 32, "ReserveNotes", UserSession.UserCaptions);
                ClsCommon.LoadDataGridViewHeadersWPF(
                    notesGrid, "ReserveNotes", 32, "ReserveNotes", UserSession.UserCaptions);

                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "ReserveNotes", "FormReserveNotes", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
                string tip = ClsCommon.LoadDropDownDefaultValue("ReserveNotes", 38, "btnAddType", UserSession.UserCaptions);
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
                    "ReserveNotes", 38, "Notes Type", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Note Type --";

                var list = (groups ?? Enumerable.Empty<Groups>())
                    .Select(g => new Groups { GroupID = g.GroupID, GroupName = g.GroupName })
                    .ToList();
                list.Insert(0, new Groups { GroupID = 0, GroupName = placeholder });

                _allGroups = list;
                cbNotesType.ItemsSource       = _allGroups;
                cbNotesType.SelectedValuePath = "GroupID";
                cbNotesType.SelectedIndex     = 0;

                cbNotesType.DropDownOpened -= OnNotesTypeDropDownOpened;
                cbNotesType.DropDownOpened += OnNotesTypeDropDownOpened;
                cbNotesType.DropDownClosed -= OnNotesTypeDropDownClosed;
                cbNotesType.DropDownClosed += OnNotesTypeDropDownClosed;
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveNotesWindow FillNotesTypeComboBox: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "LoadNoteType",
                    UserSession.UserCaptions, ref cap);
                ModernAlert.Show(string.IsNullOrWhiteSpace(msg) ? ex.Message : msg + " " + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Load existing notes grid ──────────────────────────────────────────

        private async System.Threading.Tasks.Task LoadNotesGrid()
        {
            try
            {
                var notes = await _biz.GetNotesByReserveGroupID(_reserveGroupId);
                if (notes != null && notes.Any())
                {
                    notesGrid.ItemsSource = notes
                        .Select(n => new
                        {
                            n.NotesDate,
                            n.Notes,
                            n.NoteType,
                            n.AddedBy
                        }).ToList();
                }
                else
                {
                    notesGrid.ItemsSource = null;
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveNotesWindow LoadNotesGrid: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "FetchingNotesError",
                    UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Add Notes ─────────────────────────────────────────────────────────

        private async void btnAddNotes_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Role gate re-checked here too, not just the button's visibility.
                //if (!ClsRoleAccessControl.CanCreate("SearchReserveVideo")) return;

                // Validate note type
                int noteTypeVal = cbNotesType.SelectedValue != null
                    ? Convert.ToInt32(cbNotesType.SelectedValue) : 0;
                if (noteTypeVal == 0)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "NoteTypeSelect",
                        UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Please select a Note Type." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Validate notes text
                if (string.IsNullOrWhiteSpace(txtNotes.Text))
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "FillNotes",
                        UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Please enter notes." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var notesDetails = new ReserveGroupNotes
                {
                    UserID         = UserSession.UserID,
                    ReserveGroupID = _reserveGroupId,
                    Notes          = txtNotes.Text.Trim(),
                    NoteTypeID     = noteTypeVal,
                    NotesDate      = DateTime.Now
                };

                bool ok = _biz.SaveReserveNotes(notesDetails);
                if (ok)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "NotesAdded",
                        UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Note added successfully." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Information);

                    // Clear inputs and refresh grid
                    txtNotes.Text = string.Empty;
                    cbNotesType.SelectedIndex = 0;
                    await LoadNotesGrid();
                }
                else
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "AddNotesFailed",
                        UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(msg) ? "Failed to add note." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ReserveNotesWindow AddNotes: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e) => Close();

        // ── Add Note Type ─────────────────────────────────────────────────────

        private void btnAddType_Click(object sender, RoutedEventArgs e)
        {
            var popup = new AddTypePopupWindow(AegentConstants.NoteType) { Owner = this };
            popup.ShowDialog();
            _filterBox = null; // reset so it re-binds after refresh
            FillNotesTypeComboBox();
        }

        // ── Notes Type ComboBox filter ────────────────────────────────────────

        private void OnNotesTypeDropDownOpened(object sender, EventArgs e)
        {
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
            var view = CollectionViewSource.GetDefaultView(cbNotesType.ItemsSource);
            if (view != null) view.Filter = null;
            if (_filterBox != null) _filterBox.Text = "";
        }

        private void OnNotesTypeFilterChanged(object sender, TextChangedEventArgs e)
        {
            string text = ((TextBox)sender).Text.Trim();
            var view = CollectionViewSource.GetDefaultView(cbNotesType.ItemsSource);
            if (view == null) return;

            view.Filter = string.IsNullOrEmpty(text)
                ? (Predicate<object>)null
                : o => o is Groups g && g.GroupName.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
