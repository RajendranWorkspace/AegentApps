using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.Views;

namespace AegentVMS.WPF.Windows
{
    public partial class AddEditModuleWindow : Window
    {
       
        private readonly AegentBusinessAccess _biz;
        private ObservableCollection<ModuleItem> _modules = new();

        /// <summary>
        /// The row whose Module Name box should grab the caret as soon as its
        /// TextBox is loaded (set when + Add Module creates the row).
        /// </summary>
        private ModuleItem _pendingFocusItem;

        public AddEditModuleWindow()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();
                FormatGridColumns();
                var modules = _biz.GetModules() ?? new List<ModuleItem>();
                _modules = new ObservableCollection<ModuleItem>(modules.OrderBy(m => m.SortOrder));
                if (moduleGrid != null) moduleGrid.ItemsSource = _modules;


              
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;

                AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "ErrorLoadingModules", UserSession.UserCaptions, ref AlertCaption);
                _biz.LogError("AddEditModuleWindow Load: " + ex.Message);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "Add/EditModule");

            }
            catch (Exception ex)
            {
                _biz.LogError("AddEditModuleWindow LoadCaptions: " + ex.Message);
            }
        }

        /// <summary>
        /// Applies the DB-driven grid header captions (header text, width,
        /// visibility, read-only, display order) to moduleGrid.
        /// Columns are matched on SortMemberPath, so every column in the XAML
        /// carries SortMemberPath = the ModuleItem property name, and the
        /// &lt;ColumnName&gt; values in the caption XML must use those same names
        /// (ModuleName, ModuleKey, SortOrder, IsActive).
        /// </summary>
        private void FormatGridColumns()
        {
            try
            {
                if (UserSession.UserCaptions == null || moduleGrid == null) return;

                ClsCommon.LoadDataGridViewHeadersWPF(
                    moduleGrid,
                    "Add/EditModule",   // ModuleType
                    32,                 // CaptionType — grid headers
                    "SearchModule",    // CaptionName — must match the caption row
                    UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("AddEditModuleWindow FormatGridColumns: " + ex.Message);
            }
        }

        // ── Add a new blank row ──────────────────────────────────────────────

        private void btnAddModule_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (moduleGrid == null) return;

                // Commit whatever the user was typing before adding another row.
                CommitGridEdits();

                int nextSortOrder = _modules.Count > 0 ? _modules.Max(m => m.SortOrder) + 1 : 1;
                var newModule = new ModuleItem
                {
                    ModuleID   = 0,
                    ModuleName = string.Empty,
                    ModuleKey  = string.Empty,
                    SortOrder  = nextSortOrder,
                    IsActive   = true
                };

                // A new row (ModuleID = 0) renders its editors permanently, so the
                // only thing left to do is scroll to it and hand it the caret.
                _pendingFocusItem = newModule;
                _modules.Add(newModule);

                moduleGrid.Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        moduleGrid.ScrollIntoView(newModule);
                        moduleGrid.UpdateLayout();
                        moduleGrid.SelectedItem = newModule;
                        // Fallback in case the TextBox's Loaded event already fired
                        // (row container recycled rather than newly created).
                        FocusEditor(newModule, 0);
                    }
                    catch (Exception ex)
                    {
                        _biz.LogError("AddEditModuleWindow AddModule (focus): " + ex.Message);
                    }
                }), DispatcherPriority.Loaded);
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                _biz.LogError("AddEditModuleWindow AddModule: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "ErrorAddingModule", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Fires for every in-cell editor as its row is realised. Only the row
        /// just created by + Add Module claims the caret.
        /// </summary>
        private void NewRowEditor_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is not TextBox tb) return;
            if (_pendingFocusItem == null || !ReferenceEquals(tb.DataContext, _pendingFocusItem)) return;

            _pendingFocusItem = null;
            tb.Dispatcher.BeginInvoke(new Action(() =>
            {
                tb.Focus();
                Keyboard.Focus(tb);
                tb.SelectAll();
            }), DispatcherPriority.Input);
        }

        /// <summary>
        /// Focuses the editor in a given row/column. Uses the always-present
        /// TextBox for new rows; falls back to the grid's edit mode for saved
        /// rows, where the editor only exists while editing.
        /// </summary>
        private void FocusEditor(ModuleItem item, int columnIndex)
        {
            if (moduleGrid == null || item == null) return;
            if (columnIndex < 0 || columnIndex >= moduleGrid.Columns.Count) return;

            moduleGrid.ScrollIntoView(item, moduleGrid.Columns[columnIndex]);
            moduleGrid.UpdateLayout();
            moduleGrid.SelectedItem = item;

            var row = moduleGrid.ItemContainerGenerator.ContainerFromItem(item) as DataGridRow;
            var cell = row == null ? null : GetCell(row, columnIndex);
            var editor = cell == null ? null : FindVisualChild<TextBox>(cell);

            if (editor != null && editor.IsVisible)
            {
                editor.Focus();
                Keyboard.Focus(editor);
                editor.SelectAll();
                return;
            }

            // Saved row: open the cell editor the normal way.
            moduleGrid.CurrentCell = new DataGridCellInfo(item, moduleGrid.Columns[columnIndex]);
            moduleGrid.Focus();
            moduleGrid.BeginEdit();
        }

        private static DataGridCell GetCell(DataGridRow row, int columnIndex)
        {
            var presenter = FindVisualChild<DataGridCellsPresenter>(row);
            if (presenter == null) return null;

            var cell = presenter.ItemContainerGenerator.ContainerFromIndex(columnIndex) as DataGridCell;
            if (cell == null)
            {
                // Column may be virtualised out of view.
                row.ApplyTemplate();
                cell = presenter.ItemContainerGenerator.ContainerFromIndex(columnIndex) as DataGridCell;
            }
            return cell;
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;

            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typed) return typed;

                var nested = FindVisualChild<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        /// <summary>Puts the caret in the editing TextBox of a saved row and selects its text.</summary>
        private void moduleGrid_PreparingCellForEdit(object sender, DataGridPreparingCellForEditEventArgs e)
        {
            var tb = e.EditingElement as TextBox ?? FindVisualChild<TextBox>(e.EditingElement);
            if (tb != null)
            {
                tb.Focus();
                Keyboard.Focus(tb);
                tb.SelectAll();
            }
        }

        // ── Save ─────────────────────────────────────────────────────────────

        private bool CommitGridEdits()
        {
            if (moduleGrid == null) return true;
            bool cellOk = moduleGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            bool rowOk  = moduleGrid.CommitEdit(DataGridEditingUnit.Row, true);
            return cellOk && rowOk;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                // Role gate re-checked here too — this window's opener (btnAddEditModule
                // on ManageRolesView) is already gated on Update, but check again so a
                // future caller can't reach this without permission.
                if (!ClsRoleAccessControl.CanUpdate("ManageRoles")) return;

                // Move focus off the active editor so its binding writes through.
                btnSave.Focus();

                // A cell that failed to convert (e.g. text typed into Sort Order)
                // refuses to commit — stop here rather than saving a stale value.
                if (!CommitGridEdits())
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "CorrectHighlightedCell", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage,AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Drop untouched blank rows the user added and then abandoned.
                foreach (var blank in _modules
                             .Where(m => m.ModuleID == 0
                                      && string.IsNullOrWhiteSpace(m.ModuleName)
                                      && string.IsNullOrWhiteSpace(m.ModuleKey))
                             .ToList())
                {
                    _modules.Remove(blank);
                }

                if (!ValidateModules()) return;

                int newCount = 0, updatedCount = 0;
                var failed = new List<string>();

                foreach (var m in _modules.ToList())
                {
                    bool isNew = m.ModuleID == 0;

                    int? id = _biz.SaveModule(
                        isNew ? (int?)null : m.ModuleID,
                        m.ModuleName.Trim(),
                        m.ModuleKey.Trim(),
                        m.SortOrder,
                        m.IsActive);

                    if (id.HasValue)
                    {
                        // Keep the row in sync so a re-save updates instead of inserting again.
                        if (isNew) { m.ModuleID = id.Value; newCount++; }
                        else updatedCount++;
                    }
                    else
                    {
                        failed.Add(m.ModuleName);
                    }
                }

                if (failed.Count > 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "ModulesNotSaved", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage + string.Join(", ", failed), AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "SavedModule", UserSession.UserCaptions, ref AlertCaption);
                AlertMessage = AlertMessage.Replace("{newCount}", newCount.ToString()).Replace("{updatedCount}", updatedCount.ToString());
                ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                _biz.LogError("AddEditModuleWindow Save: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "ErrorSavingModules", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Module Name and Module Key must be filled in, and Module Key must be
        /// unique across every row. The first offending cell is given focus.
        /// </summary>
        private bool ValidateModules()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            foreach (var m in _modules)
            {
                if (string.IsNullOrWhiteSpace(m.ModuleName))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "ModuleNameEmpty", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertCaption, AlertCaption,MessageBoxButton.OK, MessageBoxImage.Warning);
                    FocusEditor(m, 0);
                    return false;
                }

                if (string.IsNullOrWhiteSpace(m.ModuleKey))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "ModuleKeyEmpty", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show($"{AlertMessage} \"{m.ModuleName.Trim()}\".", AlertCaption,
                                     MessageBoxButton.OK, MessageBoxImage.Warning);
                    FocusEditor(m, 1);
                    return false;
                }
            }

            var duplicate = _modules
                .GroupBy(m => m.ModuleKey.Trim(), StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(g => g.Count() > 1);

            if (duplicate != null)
            {
                // Point at the second occurrence – the one the user most likely just typed.
                var offender = duplicate.Skip(1).First();
                AlertMessage = ClsCommon.LoadAlertMessage("Add/EditModule", 28, "ModuleKeyDuplicateSuffix", UserSession.UserCaptions, ref AlertCaption);
                AlertMessage = AlertMessage.Replace("{duplicate.Key}", duplicate.Key);

                ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
           
                FocusEditor(offender, 1);
                return false;
            }

            return true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
