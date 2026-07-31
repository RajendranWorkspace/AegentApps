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
    public partial class AddDocumentType : Form
    {
        public AddDocumentType()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddDocTypePopUp");
            this.AutoScroll = true;
        }

        private void btnPopupSave_Click(object sender, EventArgs e)
        {
            string groupName = txtDocumentType.Text;

            if (string.IsNullOrWhiteSpace(groupName))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocTypeNameValidate", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int DocumentType = Convert.ToInt32(ConfigurationManager.AppSettings["DocumentType"]);
            int DocumentType = Convert.ToInt32(AegentConstants.DocumentType);
            int CustomerID = UserSession.CustomerID;

            var group = commonService.GetGroupsByType(DocumentType, CustomerID);
            // Check if txtGroupName.Text exists in the list
            var groupNameExists = group.Any(d => d.GroupName.Equals(txtDocumentType.Text, StringComparison.OrdinalIgnoreCase));

            if (groupNameExists)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocTypeExist", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }


            bool IsSaved = commonService.SaveGroup(groupName, DocumentType);
            if (IsSaved)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocumentTypeSave", UserSession.UserCaptions, ref AlertCaption);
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
