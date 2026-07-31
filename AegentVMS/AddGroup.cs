using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentVMSCamApp
{
    public partial class AddGroup : KryptonForm
    {
        public AddGroup()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddGroupPopUp");
            this.AutoScroll = true;
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            string groupName = txtGroupName.Text;

            if (string.IsNullOrWhiteSpace(groupName))
            {
                AlertMessage = ClsCommon.LoadAlertMessage("AddGroupPopUp", 28, "ValidGroupName", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int DeviceGroup = Convert.ToInt32(ConfigurationManager.AppSettings["DeviceGroup"]);
            int DeviceGroup = Convert.ToInt32(AegentConstants.DeviceGroup);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(DeviceGroup, CustomerID);
            // Check if txtGroupName.Text exists in the list
            var groupNameExists = group.Any(d => d.GroupName.Equals(txtGroupName.Text, StringComparison.OrdinalIgnoreCase));

            if (groupNameExists)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("AddGroupPopUp", 28, "GroupNameExist", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool IsSaved = commonService.SaveGroup(groupName, DeviceGroup);
            if (IsSaved)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("AddGroupPopUp", 28, "GroupNameAdded", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

  
    }
}
