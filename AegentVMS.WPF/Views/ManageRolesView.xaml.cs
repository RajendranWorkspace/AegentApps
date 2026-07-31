using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Windows;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AegentDataLibrary.DataModels;

namespace AegentVMS.WPF.Views
{
    // ComboItem, ModuleItem, ModulePermissionRow defined in SharedViewTypes.cs

    public partial class ManageRolesView : UserControl, INotifyPropertyChanged
    {
        private readonly AegentBusinessAccess _biz;

        /// <summary>Smallest comfortable card width (incl. its right margin) in DIPs.</summary>
        private const double MinCardWidth = 400;

        /// <summary>Upper bound on columns so cards don't become uselessly wide/short on ultrawide monitors.</summary>
        private const int MaxColumns = 4;

        /// <summary>Left + right page margin of the content StackPanel (24 + 24).</summary>
        private const double PageMargins = 48;

        /// <summary>Rows currently bound to the card list (live, user-editable copies).</summary>
        private List<ModulePermissionRow> _rows = new List<ModulePermissionRow>();

        /// <summary>Values as last loaded from / saved to the database, keyed by ModuleID.
        /// Compared against <see cref="_rows"/> to decide whether anything is actually dirty,
        /// so toggling a switch back to its original value clears the unsaved state again.</summary>
        private readonly Dictionary<int, PermissionSnapshot> _baseline = new Dictionary<int, PermissionSnapshot>();

        /// <summary>True while the code (not the user) is repopulating the cards.</summary>
        private bool _suppressDirtyTracking;

        /// <summary>Guards the RoleType combo while a switch is being rolled back.</summary>
        private bool _suppressRoleTypeChange;

        /// <summary>RoleType the cards currently belong to — used to restore the combo
        /// when the user cancels a role change that would discard edits.</summary>
        private int _loadedRoleTypeId;

        /// <summary>False when the signed-in user has no Update right on Manage Roles.</summary>
        private bool _canEditPermissions;

        /// <summary>Immutable copy of one module's CRUD flags.</summary>
        private readonly struct PermissionSnapshot
        {
            public PermissionSnapshot(bool create, bool read, bool update, bool delete)
            {
                Create = create; Read = read; Update = update; Delete = delete;
            }

            public bool Create { get; }
            public bool Read   { get; }
            public bool Update { get; }
            public bool Delete { get; }

            public bool Matches(ModulePermissionRow row) =>
                row != null &&
                row.CanCreate == Create && row.CanRead   == Read &&
                row.CanUpdate == Update && row.CanDelete == Delete;
        }
        // ── Switch captions (DB-driven) ──────────────────────────────────────
        // These MUST be properties, not fields: WPF cannot bind to a field.
        // They are filled in LoadCaptions() rather than in a field initializer,
        // because at construction time UserSession.UserCaptions may not be
        // loaded yet. PropertyChanged is raised so any card already rendered
        // picks the new text up.

        private string _createCaption = "Create";
        private string _readCaption   = "Read";
        private string _updateCaption = "Update";
        private string _deleteCaption = "Delete";

        public string CreateCaption
        {
            get => _createCaption;
            private set { _createCaption = value; OnPropertyChanged(nameof(CreateCaption)); }
        }

        public string ReadCaption
        {
            get => _readCaption;
            private set { _readCaption = value; OnPropertyChanged(nameof(ReadCaption)); }
        }

        public string UpdateCaption
        {
            get => _updateCaption;
            private set { _updateCaption = value; OnPropertyChanged(nameof(UpdateCaption)); }
        }

        public string DeleteCaption
        {
            get => _deleteCaption;
            private set { _deleteCaption = value; OnPropertyChanged(nameof(DeleteCaption)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public ManageRolesView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        /// <summary>True when at least one module's permissions differ from the loaded values.</summary>
        public bool HasUnsavedChanges =>
            _rows.Any(r => !_baseline.TryGetValue(r.ModuleID, out var snap) || !snap.Matches(r));

        // ── Responsive card grid ─────────────────────────────────────────────

        /// <summary>
        /// Number of columns the module-permission cards are laid out in.
        /// Bound by the ItemsPanel's UniformGrid and recomputed on resize.
        /// </summary>
        public int PermissionColumns
        {
            get => (int)GetValue(PermissionColumnsProperty);
            set => SetValue(PermissionColumnsProperty, value);
        }

        public static readonly DependencyProperty PermissionColumnsProperty =
            DependencyProperty.Register(nameof(PermissionColumns), typeof(int), typeof(ManageRolesView),
                new PropertyMetadata(2));

        private void svContent_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!e.WidthChanged) return;
            UpdatePermissionColumns(e.NewSize.Width);
        }

        private void UpdatePermissionColumns(double hostWidth)
        {
            double available = hostWidth - PageMargins;
            if (available <= 0) return;

            int columns = (int)Math.Floor(available / MinCardWidth);
            if (columns < 1) columns = 1;
            if (columns > MaxColumns) columns = MaxColumns;

            if (columns != PermissionColumns) PermissionColumns = columns;
        }

        private void SetStatus(string message)
        {
            if (txtStatus != null) txtStatus.Text = message;
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (svContent != null && svContent.ActualWidth > 0)
                    UpdatePermissionColumns(svContent.ActualWidth);

                // Permission editing follows the same Update right as the other
                // maintenance actions on this screen.
                _canEditPermissions = ClsRoleAccessControl.CanUpdate("ManageRoles");
                ApplyEditModeVisuals();

                // Captions first: LoadRoleTypes() ends up building the permission
                // cards, and their switch labels read these properties.
                LoadCaptions();

                LoadRoleTypes();

                // Role-based action visibility (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnAddRoleType, "ManageRoles", RoleAction.Create);
                ClsRoleAccessControl.ApplyActionVisibility(btnEditRoleType, "ManageRoles", RoleAction.Update);
                // Add / Edit Module button is hidden for all users (see XAML: Visibility="Collapsed").
                ClsRoleAccessControl.ApplyActionVisibility(btnSavePermissions, "ManageRoles", RoleAction.Update);
                ClsRoleAccessControl.ApplyActionVisibility(btnDiscardChanges, "ManageRoles", RoleAction.Update);
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;

                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "LoadingManageRole", UserSession.UserCaptions, ref AlertCaption);
                _biz.LogError("ManageRolesView Load: " + ex.Message);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ManageRoles");

                // CRUD switch labels — bound in the card template via RelativeSource.
                CreateCaption = Fallback(
                    ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "Create", UserSession.UserCaptions), "Create");
                ReadCaption = Fallback(
                    ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "Read", UserSession.UserCaptions), "Read");
                UpdateCaption = Fallback(
                    ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "Update", UserSession.UserCaptions), "Update");
                DeleteCaption = Fallback(
                    ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "Delete", UserSession.UserCaptions), "Delete");
            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRoles LoadCaptions: " + ex.Message);
            }
        }

        /// <summary>
        /// Renames each permission row to the caption the Home screen uses for that
        /// module (UserCaptions, ModuleType 'Home', CaptionType 27 — see
        /// ClsCommon.GetModuleDisplayName). Modules with no Home tile, or with no
        /// caption row configured, keep the ModuleName stored in the module table.
        /// Called before the rows are bound, so the cards render the right name first
        /// time, and the same name flows into the validation / save messages below.
        /// </summary>
        private void ApplyModuleCaptions(List<ModulePermissionRow> rows)
        {
            if (rows == null || rows.Count == 0) return;

            try
            {
                foreach (var row in rows)
                {
                    if (row == null) continue;
                    row.ModuleName = ClsCommon.GetModuleDisplayName(
                        row.ModuleKey, row.ModuleName, UserSession.UserCaptions);
                }
            }
            catch (Exception ex)
            {
                // Cosmetic only — leave the database names in place on failure.
                _biz.LogError("ManageRolesView ApplyModuleCaptions: " + ex.Message);
            }
        }

        /// <summary>Keeps the English default when a caption row is missing or blank.</summary>
        private static string Fallback(string caption, string defaultText) =>
            string.IsNullOrWhiteSpace(caption) ? defaultText : caption;
        // ── Role Type dropdown ───────────────────────────────────────────────

        private void LoadRoleTypes(int? selectRoleTypeId = null)
        {
            try
            {
                // Only administrators may see — and therefore manage — the "Admin" role.
                // For everyone else it is filtered out of the dropdown entirely, so its
                // permissions can never be loaded or edited from this screen.
                var roleTypes = ClsRoleAccessControl.FilterRoleTypesForCurrentUser(
                    _biz.GetRoleTypes(UserSession.CustomerID));

                if (cbRoleType != null)
                {
                    cbRoleType.ItemsSource = roleTypes;
                    if (roleTypes.Count > 0)
                    {
                        var target = selectRoleTypeId.HasValue
                            ? roleTypes.FirstOrDefault(r => r.Id == selectRoleTypeId.Value)
                            : roleTypes.First();
                        cbRoleType.SelectedValue = (target ?? roleTypes.First()).Id;
                    }
                    else
                    {
                        cbRoleType.SelectedIndex = -1;
                        LoadPermissions();
                    }
                }
            }
            catch (Exception ex) { _biz.LogError("ManageRolesView LoadRoleTypes: " + ex.Message); }
        }

        private void cbRoleType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (_suppressRoleTypeChange) return;

            // Switching role types would throw away pending edits — ask first.
            if (HasUnsavedChanges && CurrentRoleTypeId != _loadedRoleTypeId)
            {
                string UnsavedChanges = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "UnsavedChanges", UserSession.UserCaptions);
                string UnsavedChanges1 = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "UnsavedChanges1", UserSession.UserCaptions);
                string UnsavedChanges2 = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "UnsavedChanges2", UserSession.UserCaptions);


                var answer = ModernAlert.Confirm(
                    UnsavedChanges+"\n\n" +
                   UnsavedChanges1,
                    UnsavedChanges2);

                if (answer != MessageBoxResult.Yes)
                {
                    // Put the combo back on the role whose cards are on screen.
                    _suppressRoleTypeChange = true;
                    try { cbRoleType.SelectedValue = _loadedRoleTypeId; }
                    finally { _suppressRoleTypeChange = false; }
                    return;
                }
            }

            LoadPermissions();
        }

        // ── Module permission cards (read-only) ──────────────────────────────

        private int CurrentRoleTypeId =>
            cbRoleType?.SelectedValue == null ? 0 : Convert.ToInt32(cbRoleType.SelectedValue);

        private string CurrentRoleTypeName =>
            (cbRoleType?.SelectedItem as ComboItem)?.Name ?? string.Empty;

        /// <summary>False only when the selection is the "Admin" role and the signed-in user is
        /// not an administrator. The filtered dropdown should make that impossible; this is the
        /// second gate, checked again before any role's permissions are read or written.</summary>
        private bool IsCurrentRoleTypeAllowed =>
            ClsRoleAccessControl.CanAccessRoleType(CurrentRoleTypeName);

        private void LoadPermissions()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                _suppressDirtyTracking = true;

                DetachRowHandlers();
                _rows = new List<ModulePermissionRow>();
                _baseline.Clear();

                int roleTypeId = CurrentRoleTypeId;
                _loadedRoleTypeId = roleTypeId;

                if (roleTypeId <= 0)
                {
                    if (icModulePermissions != null) icModulePermissions.ItemsSource = null;
                    if (lblNoRoleType != null) lblNoRoleType.Visibility = Visibility.Visible;
                    SetStatus(string.Empty);
                    return;
                }

                if (!IsCurrentRoleTypeAllowed)
                {
                    // Non-admin somehow pointed at the Admin role — show nothing rather
                    // than its permission set.
                    if (icModulePermissions != null) icModulePermissions.ItemsSource = null;
                    if (lblNoRoleType != null) lblNoRoleType.Visibility = Visibility.Collapsed;
                    string NotPermission = ClsCommon.LoadAlertMessage("ManageRoles", 38, "NotPermission", UserSession.UserCaptions, ref AlertCaption);

                    SetStatus(NotPermission);
                    return;
                }

                if (lblNoRoleType != null) lblNoRoleType.Visibility = Visibility.Collapsed;

                _rows = _biz.GetRoleTypePermissions(roleTypeId) ?? new List<ModulePermissionRow>();

                // Show the module names the user already knows from Home, in the
                // language they picked — Home and Manage Roles read the same captions.
                ApplyModuleCaptions(_rows);

                TakeBaselineSnapshot();
                AttachRowHandlers();

                if (icModulePermissions != null) icModulePermissions.ItemsSource = _rows;
                string Togglepermissions = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "Togglepermissions", UserSession.UserCaptions);
                string ShownRoles = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "ShownRoles", UserSession.UserCaptions);

                SetStatus(_canEditPermissions
                    ? $"{_rows.Count} {Togglepermissions}"
                    : $"{_rows.Count} {ShownRoles}");
            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRolesView LoadPermissions: " + ex.Message);
            }
            finally
            {
                _suppressDirtyTracking = false;
                RefreshUnsavedState();
            }
        }

        // ── Dirty tracking ───────────────────────────────────────────────────

        private void TakeBaselineSnapshot()
        {
            _baseline.Clear();
            foreach (var row in _rows)
                _baseline[row.ModuleID] = new PermissionSnapshot(
                    row.CanCreate, row.CanRead, row.CanUpdate, row.CanDelete);
        }

        private void AttachRowHandlers()
        {
            foreach (var row in _rows)
                row.PropertyChanged += Row_PropertyChanged;
        }

        private void DetachRowHandlers()
        {
            foreach (var row in _rows)
                row.PropertyChanged -= Row_PropertyChanged;
        }

        private void Row_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_suppressDirtyTracking) return;
            RefreshUnsavedState();
        }

        /// <summary>
        /// Enables/disables Save + Discard and shows the "Unsaved changes" badge.
        /// Save is only ever enabled when something genuinely differs from the
        /// values that were loaded.
        /// </summary>
        private void RefreshUnsavedState()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            bool dirty = _canEditPermissions && HasUnsavedChanges;

            if (btnSavePermissions != null) btnSavePermissions.IsEnabled = dirty;
            if (btnDiscardChanges  != null) btnDiscardChanges.IsEnabled  = dirty;
            if (brdUnsavedBadge    != null)
                brdUnsavedBadge.Visibility = dirty ? Visibility.Visible : Visibility.Collapsed;

            if (dirty)
            {
                int changed = _rows.Count(r =>
                    !_baseline.TryGetValue(r.ModuleID, out var snap) || !snap.Matches(r));
                string ChangestoApply = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "ChangestoApply", UserSession.UserCaptions);

                SetStatus($"{changed} {ChangestoApply}");
            }
        }

        /// <summary>Applies the view-only / editable presentation for the current user.</summary>
        private void ApplyEditModeVisuals()
        {
            if (icModulePermissions != null)
                icModulePermissions.IsEnabled = _canEditPermissions;

            if (brdReadOnlyBadge != null)
                brdReadOnlyBadge.Visibility = _canEditPermissions ? Visibility.Collapsed : Visibility.Visible;

            cbRoleType.IsEnabled = _canEditPermissions;
        }

        // ── Save / Discard ───────────────────────────────────────────────────

        /// <summary>
        /// Sanity-checks the pending permission set. A module that grants
        /// Create/Update/Delete without Read would let a role act on a screen it
        /// cannot open, so that combination is rejected before anything is written.
        /// </summary>
        private bool ValidatePendingPermissions(List<ModulePermissionRow> changedRows)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            var missingRead = changedRows
                .Where(r => !r.CanRead && (r.CanCreate || r.CanUpdate || r.CanDelete))
                .Select(r => r.ModuleName)
                .ToList();

            if (missingRead.Count > 0)
            {
                string ReadPermission = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "ReadPermission", UserSession.UserCaptions);
                string EnableRead = ClsCommon.LoadAlertMessage("ManageRoles", 28, "EnableRead", UserSession.UserCaptions, ref AlertCaption);

                var sb = new StringBuilder();
                sb.AppendLine(ReadPermission);
                sb.AppendLine();
                sb.AppendLine(EnableRead);
                foreach (var name in missingRead) sb.AppendLine("  • " + name);

                ModernAlert.Show(sb.ToString(), AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void btnSavePermissions_Click(object sender, RoutedEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (!_canEditPermissions)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "RolePermission", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int roleTypeId = CurrentRoleTypeId;
                if (roleTypeId <= 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "SelectRole", UserSession.UserCaptions, ref AlertCaption);

                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!IsCurrentRoleTypeAllowed)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "Administrator", UserSession.UserCaptions, ref AlertCaption);

                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var changedRows = _rows
                    .Where(r => !_baseline.TryGetValue(r.ModuleID, out var snap) || !snap.Matches(r))
                    .ToList();

                if (changedRows.Count == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "NoChangesToSave", UserSession.UserCaptions, ref AlertCaption);

                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    RefreshUnsavedState();
                    return;
                }

                if (!ValidatePendingPermissions(changedRows)) return;

                // Warn before the current user removes their own way back in.
                if (!ConfirmSelfLockout(roleTypeId, changedRows)) return;

                Mouse.OverrideCursor = Cursors.Wait;
                var failed = new List<string>();
                try
                {
                    foreach (var row in changedRows)
                    {
                        bool ok = _biz.SaveRoleTypePermission(
                            roleTypeId, row.ModuleID,
                            row.CanCreate, row.CanRead, row.CanUpdate, row.CanDelete);

                        if (!ok) failed.Add(row.ModuleName);
                    }
                }
                finally
                {
                    Mouse.OverrideCursor = null;
                }

                if (failed.Count > 0)
                {
                    // Re-read from the database so the cards match what was actually stored.
                    LoadPermissions();
                    string NotBeSaved = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "NotBeSaved", UserSession.UserCaptions);
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "RefreshedValue", UserSession.UserCaptions, ref AlertCaption);

                    var sb = new StringBuilder();
                    sb.AppendLine(NotBeSaved);
                    foreach (var name in failed) sb.AppendLine("  • " + name);
                    sb.AppendLine();
                    sb.Append(AlertMessage);

                    ModernAlert.Show(sb.ToString(), AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Everything went in — the saved values become the new baseline.
                TakeBaselineSnapshot();
                RefreshUnsavedState();

                // Permissions of the signed-in user may have just changed.
                ClsRoleAccessControl.Refresh();
                string LastSavedJust = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "LastSavedJust", UserSession.UserCaptions);

                SetStatus($"{_rows.Count} {LastSavedJust}");
             
                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "UpdatedSuccessfully", UserSession.UserCaptions, ref AlertCaption);
                AlertMessage = AlertMessage.Replace("{changedRows.Count}", changedRows.Count.ToString());
                ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRolesView SavePermissions: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "ErrorSaving", UserSession.UserCaptions, ref AlertCaption);

                ModernAlert.Show(AlertMessage + ex.Message,
                  AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// If the role being edited is one of the signed-in user's own roles and the
        /// change removes Update on Manage Roles, they may not be able to undo it.
        /// Ask for confirmation rather than silently locking them out.
        /// </summary>
        private bool ConfirmSelfLockout(int roleTypeId, List<ModulePermissionRow> changedRows)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                var manageRolesRow = changedRows.FirstOrDefault(
                    r => string.Equals(r.ModuleKey, "ManageRoles", StringComparison.OrdinalIgnoreCase));

                if (manageRolesRow == null || manageRolesRow.CanUpdate) return true;

                var myRoleIds = _biz.GetUserRoles(UserSession.UserID) ?? new List<int>();
                if (!myRoleIds.Contains(roleTypeId)) return true;
                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "SelfLockoutWarning", UserSession.UserCaptions, ref AlertCaption);
                string Confirm = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "Confirm", UserSession.UserCaptions);

                var answer = ModernAlert.Confirm(AlertMessage,Confirm);

                return answer == MessageBoxResult.Yes;
            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRolesView ConfirmSelfLockout: " + ex.Message);
                return true;
            }
        }

        private void btnDiscardChanges_Click(object sender, RoutedEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (!HasUnsavedChanges)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "NoChangesToDiscard", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                string Confirm = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "Confirm", UserSession.UserCaptions);

                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "ConfirmDiscard", UserSession.UserCaptions, ref AlertCaption);
                var answer = ModernAlert.Confirm(AlertMessage, Confirm);

                if (answer != MessageBoxResult.Yes) return;

                LoadPermissions();
            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRolesView DiscardChanges: " + ex.Message);
            }
        }

        // ── Add / Edit RoleType ──────────────────────────────────────────────

        private void btnAddRoleType_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var win = new AddEditRoleTypeWindow(null, string.Empty, true, UserSession.CustomerID)
                {
                    Owner = Window.GetWindow(this)
                };
                if (win.ShowDialog() == true && win.SavedRoleTypeId.HasValue)
                {
                    LoadRoleTypes(win.SavedRoleTypeId);
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                _biz.LogError("ManageRolesView AddRoleType: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "Error", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnEditRoleType_Click(object sender, RoutedEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (cbRoleType?.SelectedItem is not ComboItem selected || selected.Id <= 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "SelectRoleToEdit", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!ClsRoleAccessControl.CanAccessRoleType(selected.Name))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "AdminEditRestricted", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var win = new AddEditRoleTypeWindow(selected.Id, selected.Name, true, UserSession.CustomerID)
                {
                    Owner = Window.GetWindow(this)
                };
                if (win.ShowDialog() == true && win.SavedRoleTypeId.HasValue)
                {
                    LoadRoleTypes(win.SavedRoleTypeId);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRolesView EditRoleType: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "Error", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Add / Edit Module ────────────────────────────────────────────────

        private void btnAddEditModule_Click(object sender, RoutedEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (HasUnsavedChanges)
                {
                    string UnsavedChanges = ClsCommon.LoadDropDownDefaultValue("ManageRoles", 38, "UnsavedChanges", UserSession.UserCaptions);
                    AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "ConfirmModuleReload", UserSession.UserCaptions, ref AlertCaption);
                    var proceed = ModernAlert.Confirm(AlertMessage,UnsavedChanges);

                    if (proceed != MessageBoxResult.Yes) return;
                }

                var win = new AddEditModuleWindow
                {
                    Owner = Window.GetWindow(this)
                };
                if (win.ShowDialog() == true)
                {
                    // Module list may have changed — refresh the current role's cards.
                    LoadPermissions();
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ManageRolesView AddEditModule: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("ManageRoles", 28, "Error", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
