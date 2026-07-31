// Shared types used across multiple Views in AegentVMS.WPF.Views namespace.
// Defining them here once avoids CS0101 duplicate-class errors.

using System.ComponentModel;
using System.Data;

namespace AegentVMS.WPF.Views
{
    /// <summary>
    /// Generic combo-box item.
    /// ToString() is used by the custom ComboBox template instead of DisplayMemberPath.
    /// </summary>
    public class ComboItem
    {
        public int    Id   { get; set; }
        public string Name { get; set; } = string.Empty;
        public override string ToString() => Name;
    }

    /// <summary>Device item for dual-listbox in MapUserAccessView.</summary>
    internal class DeviceItem
    {
        public int    DeviceItemID { get; set; }
        public string DeviceName   { get; set; } = string.Empty;
        public override string ToString() => DeviceName;
    }

    /// <summary>A module/screen row from the "module" table (see ManageRolesView).</summary>
    public class ModuleItem
    {
        public int    ModuleID   { get; set; }
        public string ModuleKey  { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public int    SortOrder  { get; set; }
        public bool   IsActive   { get; set; } = true;
        public override string ToString() => ModuleName;
    }

    /// <summary>One module's Create/Read/Update/Delete toggles for a given RoleType, bound in ManageRolesView.</summary>
    public class ModulePermissionRow : INotifyPropertyChanged
    {
        public int    ModuleID   { get; set; }
        public string ModuleKey  { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;

        private bool _canCreate;
        public bool CanCreate { get => _canCreate; set { _canCreate = value; OnPropertyChanged(nameof(CanCreate)); } }

        private bool _canRead;
        public bool CanRead { get => _canRead; set { _canRead = value; OnPropertyChanged(nameof(CanRead)); } }

        private bool _canUpdate;
        public bool CanUpdate { get => _canUpdate; set { _canUpdate = value; OnPropertyChanged(nameof(CanUpdate)); } }

        private bool _canDelete;
        public bool CanDelete { get => _canDelete; set { _canDelete = value; OnPropertyChanged(nameof(CanDelete)); } }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>Row DTO bound to the ReserveGridView DataGrid.</summary>
    public class ReserveGroupRow : INotifyPropertyChanged
    {
        public int    ReserveGroupID   { get; set; }
        public string ReserveGroupName { get; set; } = string.Empty;
        public int    UserID           { get; set; }
        public string Reason           { get; set; } = string.Empty;
        public string ReferenceNo      { get; set; } = string.Empty;
        public string Category         { get; set; } = string.Empty;
        public string CategoryName     { get; set; } = string.Empty;
        public string Location         { get; set; } = string.Empty;
        public string CustomField1     { get; set; } = string.Empty;
        public string CustomField2     { get; set; } = string.Empty;
        public string CustomField3     { get; set; } = string.Empty;
        public int    FileID           { get; set; }

        private DataView _subFiles;
        private string   _subTitle = string.Empty;
        private bool     _isExpanded;

        public DataView SubFiles
        {
            get => _subFiles;
            set { _subFiles = value; OnPropertyChanged(nameof(SubFiles)); }
        }

        public string SubTitle
        {
            get => _subTitle;
            set { _subTitle = value; OnPropertyChanged(nameof(SubTitle)); }
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set { _isExpanded = value; OnPropertyChanged(nameof(IsExpanded)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
