using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace AegentVMS
{
    public partial class ReserveNotesPopup : Form
    {
        public int ReserveGroupID { get; set; }
        public ReserveNotesPopup(int _reserveGroupID)
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ReserveNotes");
            string headervalue = ClsCommon.LoadFormHeaderValue("ReserveNotes", 39, "FormReserveNotes", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            ReserveGroupID = _reserveGroupID;
            LoadNotesGrid(ReserveGroupID);
            if (UserSession.UserType == 5)
            {
                btnAddType.Visible = false;
            }
            this.AutoScroll = true; 
        }

        private void btnAddNotes_Click(object sender, EventArgs e)
        {
            int notesTypeVal = (int)cbNotesType.SelectedValue;
            if (notesTypeVal == 0)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "NoteTypeSelect", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txt_Notes.Text))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "FillNotes", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ReserveGroupNotes notesDetails = new ReserveGroupNotes
            {
                UserID = UserSession.UserID,
                ReserveGroupID = this.ReserveGroupID,
                Notes = txt_Notes.Text,
                NoteTypeID = notesTypeVal,
                NotesDate = DateTime.Now
            };

            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            bool isUpdated = commonService.SaveReserveNotes(notesDetails);

            if (isUpdated)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "NotesAdded", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "AddNotesFailed", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }
        private async void LoadNotesGrid(int ReserveGroupID)
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var notesMaster = await commonService.GetNotesByReserveGroupID(ReserveGroupID);

                if (notesMaster != null && notesMaster.Any())
                {
                    var filteredNotes = notesMaster
                        .Select(note => new
                        {
                            NotesDate = note.NotesDate,
                            Notes = note.Notes,
                            NoteType = note.NoteType
                        })
                        .ToList();

                    NotesGridView.DataSource = filteredNotes;

                    ClsCommon.LoadDataGridViewHeaders(NotesGridView, "ReserveNotes", 32, "ReserveNotes", UserSession.UserCaptions);
                }

                else
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "NotesNotFound", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "FetchingNotesError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void FillNotesTypeComboBox()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                //int NoteType = Convert.ToInt32(ConfigurationManager.AppSettings["NoteType"]);
                int NoteType = Convert.ToInt32(AegentConstants.NoteType);
                int CustomerID = UserSession.CustomerID;
                var group = commonService.GetGroupsByType(NoteType, CustomerID);
                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("ReserveNotes", 38, "Notes Type", UserSession.UserCaptions);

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
                        GroupName = dropdowndefault //"-- Select NoteType --"
                    });

                    // Bind the list to the Device dropdown
                    cbNotesType.DisplayMember = "GroupName"; // Make sure this matches your property name
                    cbNotesType.ValueMember = "GroupID"; // Make sure this matches your property name
                    cbNotesType.DataSource = groupList;

                    // Set default selection to the placeholder
                    cbNotesType.SelectedIndex = 0;
                    cbNotesType.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                    cbNotesType.AutoCompleteSource = AutoCompleteSource.ListItems;
                }
                else
                {
                    cbNotesType.DataSource = null; // Clear the Device dropdown if no data
                }


            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveNotes", 28, "LoadNoteType", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " "+ ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReserveNotesPopup_Load(object sender, EventArgs e)
        {
            FillNotesTypeComboBox();
        }

        private void btnAddType_Click(object sender, EventArgs e)
        {
            string NoteType = AegentConstants.NoteType;
            using (var form = new AddTypePopup(NoteType))
            {
                form.ShowDialog(this);
            }
            FillNotesTypeComboBox();
        }
    }
}
