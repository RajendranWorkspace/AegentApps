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
    public partial class AddCategory: Form
    {
        public AddCategory()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddCategoryPopUp");
            this.AutoScroll = true;
        }

        private void btnPopupSave_Click(object sender, EventArgs e)
        {
            string groupName = txtCategoryName.Text;

            if (string.IsNullOrWhiteSpace(groupName))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategoryNameEmpty", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int Category = Convert.ToInt32(ConfigurationManager.AppSettings["Category"]);
            int Category = Convert.ToInt32(AegentConstants.Category);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(Category, CustomerID);
            var categoryExists = group.Any(d => d.GroupName.Equals(txtCategoryName.Text, StringComparison.OrdinalIgnoreCase));

            if (categoryExists)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategoryExists", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool IsSaved = commonService.SaveGroup(groupName, Category);
            if (IsSaved)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategorySaved", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
        }

        private void btnPopupCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void lblHeader_Paint(object sender, PaintEventArgs e)
        {

        }

        private void kryptonLabel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void addgroupPanel_Paint(object sender, PaintEventArgs e)
        {

        }

        private void txtCategoryName_TextChanged(object sender, EventArgs e)
        {

        }

        private void lblCategoryName_Click(object sender, EventArgs e)
        {

        }
    }
}
