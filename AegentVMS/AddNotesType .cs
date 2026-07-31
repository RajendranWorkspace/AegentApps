using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentVMS
{
    public partial class AddNotesType: Form
    {
        public AddNotesType()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddNoteTypePopUp");
            this.AutoScroll = true;
        }

        private void btnPopupSave_Click(object sender, EventArgs e)
        {
            string groupName = txtNoteTypeName.Text;

            if (string.IsNullOrWhiteSpace(groupName))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeValidate", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int NoteType = Convert.ToInt32(ConfigurationManager.AppSettings["NoteType"]);
            int NoteType = Convert.ToInt32(AegentConstants.NoteType);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(NoteType, CustomerID);


            var notesTypeExists = group.Any(d => d.GroupName.Equals(txtNoteTypeName.Text, StringComparison.OrdinalIgnoreCase));

            if (notesTypeExists)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeExist", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool IsSaved = commonService.SaveGroup(groupName, NoteType);
            if (IsSaved)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeSaved", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }

        }

        private void btnPopupCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
