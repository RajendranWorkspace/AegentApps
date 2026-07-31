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
    public partial class AddTag: Form
    {
        public AddTag()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddTagPopUp");
            this.AutoScroll = true;
        }

        private void btnPopupSave_Click(object sender, EventArgs e)
        {
            string tagName = txtTagName.Text;

            if (string.IsNullOrWhiteSpace(tagName))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagnameEmpty", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            int CustomerID = UserSession.CustomerID;
            List<Tag> tags = commonService.GetFileTags(CustomerID);

            var tagNameExists = tags.Any(d => d.TagDesc.Equals(txtTagName.Text, StringComparison.OrdinalIgnoreCase));

            if (tagNameExists)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagNameExist", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool isSaved = commonService.InsertTag(tagName);
            if (isSaved)
            {

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagnameCreated", UserSession.UserCaptions, ref AlertCaption);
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
