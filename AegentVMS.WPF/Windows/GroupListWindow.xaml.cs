using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// Shows the list of evidence/reserve groups linked to a file.
    /// Equivalent to WinForms GroupList — S.No + Evidence Title DataGrid.
    /// </summary>
    public partial class GroupListWindow : Window
    {
        private readonly int _fileId;
        private readonly AegentBusinessAccess _biz;

        public GroupListWindow(int fileId)
        {
            InitializeComponent();
            _fileId = fileId;
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();
                LoadGroupList();
            }
            catch (Exception ex)
            {
                _biz.LogError("GroupListWindow Load: " + ex.Message);
                ModernAlert.Show("Error loading group list: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Captions ─────────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType 27 — all named label elements
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "GroupList");

                // CaptionType 39 — window / form header
                // Mirrors WinForms: ClsCommon.LoadFormHeaderValue("GroupList", 39, "FormGroupList", ...)
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "GroupList", "FormGroupList", UserSession.UserCaptions);

                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }

                // CaptionType 32 — grid column headers
                // Mirrors WinForms: ClsCommon.LoadDataGridViewHeaders(GroupGridView, "GroupList", 32, "GroupList", ...)
                ClsCommon.LoadDataGridViewHeadersWPF(
                    groupGrid, "GroupList", 32, "GroupList", UserSession.UserCaptions);
            }
            catch { /* non-fatal */ }
        }

        // ── Load data ─────────────────────────────────────────────────────────

        private void LoadGroupList()
        {
            DataTable results = _biz.SearchGroupListByFileID(_fileId, UserSession.CustomerID);

            if (results == null || results.Rows.Count == 0)
            {
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("GroupList", 28, "GroupListLoad",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "No evidence groups found for this file.";
                if (string.IsNullOrWhiteSpace(cap)) cap = "Info";
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                Close();
                return;
            }

            // Detect which column holds the group name
            // (SP may return ReserveGroupName or EvidenceTitle — handle both)
            string titleColumn = results.Columns.Contains("ReserveGroupName")
                ? "ReserveGroupName"
                : results.Columns.Contains("EvidenceTitle")
                    ? "EvidenceTitle"
                    : results.Columns.Count > 0
                        ? results.Columns[0].ColumnName
                        : string.Empty;

            var items = new List<GroupListRow>();
            for (int i = 0; i < results.Rows.Count; i++)
            {
                items.Add(new GroupListRow
                {
                    SNo           = (i + 1).ToString(),
                    EvidenceTitle = titleColumn.Length > 0
                        ? Convert.ToString(results.Rows[i][titleColumn] ?? "") : ""
                });
            }

            groupGrid.ItemsSource = items;
        }

        // ── Close ─────────────────────────────────────────────────────────────

        private void btnClose_Click(object sender, RoutedEventArgs e) => Close();
    }

    // ── Row model ─────────────────────────────────────────────────────────────

    internal class GroupListRow
    {
        public string SNo           { get; set; } = string.Empty;
        public string EvidenceTitle { get; set; } = string.Empty;
    }
}
