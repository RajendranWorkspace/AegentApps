using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AegentVMS
{
    public partial class AddTypePopup : Form
    {
        private string _type;
        private string DeviceGroup = AegentConstants.DeviceGroup;
        private string TagType = AegentConstants.TagType;
        private string Category = AegentConstants.Category;
        private string NoteType = AegentConstants.NoteType;
        private string DocumentType = AegentConstants.DocumentType;
        private string VehicleType = AegentConstants.VehicleType;
        public AddTypePopup(string type)
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddTypePopup");
            string headervalue = ClsCommon.LoadFormHeaderValue("AddTypePopup", 39, "FormAddTypePopup", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);

            _type = type;

            if (_type == DeviceGroup)//DeviceGroup
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddGroupPopUp");
            }
            else if (_type == TagType)//Tag
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddTagPopUp");
            }
            else if (_type == Category)//Category
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddCategoryPopUp");
            }
            else if (_type == NoteType)//NoteType
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddNoteTypePopUp");
            }
            else if (_type == DocumentType)//DocumentType
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddDocTypePopUp");
            }
            else if (_type == VehicleType)//VehicleType
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AddVehicleTypePopUp");
            }

            this.AutoScroll = true;
        }

        private void btnPopupSave_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (_type == DeviceGroup)//DeviceGroup
            {
                string groupName = txtTypeName.Text;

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
                var groupNameExists = group.Any(d => d.GroupName.Equals(txtTypeName.Text, StringComparison.OrdinalIgnoreCase));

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
            else if (_type == TagType)//Tag
            {
                string tagName = txtTypeName.Text;

                if (string.IsNullOrWhiteSpace(tagName))
                {
                 
                    AlertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagnameEmpty", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                int CustomerID = UserSession.CustomerID;
                List<Tag> tags = commonService.GetFileTags(CustomerID);

                var tagNameExists = tags.Any(d => d.TagDesc.Equals(txtTypeName.Text, StringComparison.OrdinalIgnoreCase));

                if (tagNameExists)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagNameExist", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                bool isSaved = commonService.InsertTag(tagName);
                if (isSaved)
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("AddTagPopUp", 28, "TagnameCreated", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
            }
            else if (_type == Category)//Category
            {
                string groupName = txtTypeName.Text;

                if (string.IsNullOrWhiteSpace(groupName))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategoryNameEmpty", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                //int Category = Convert.ToInt32(ConfigurationManager.AppSettings["Category"]);
                int Category = Convert.ToInt32(AegentConstants.Category);
                int CustomerID = UserSession.CustomerID;
                var group = commonService.GetGroupsByType(Category, CustomerID);
                var categoryExists = group.Any(d => d.GroupName.Equals(txtTypeName.Text, StringComparison.OrdinalIgnoreCase));

                if (categoryExists)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategoryExists", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                bool IsSaved = commonService.SaveGroup(groupName, Category);
                if (IsSaved)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddCategoryPopUp", 28, "CategorySaved", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
            }
            else if (_type == NoteType)//NoteType
            {
                string groupName = txtTypeName.Text;

                if (string.IsNullOrWhiteSpace(groupName))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeValidate", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                //int NoteType = Convert.ToInt32(ConfigurationManager.AppSettings["NoteType"]);
                int NoteType = Convert.ToInt32(AegentConstants.NoteType);
                int CustomerID = UserSession.CustomerID;
                var group = commonService.GetGroupsByType(NoteType, CustomerID);


                var notesTypeExists = group.Any(d => d.GroupName.Equals(txtTypeName.Text, StringComparison.OrdinalIgnoreCase));

                if (notesTypeExists)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeExist", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                bool IsSaved = commonService.SaveGroup(groupName, NoteType);
                if (IsSaved)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddNoteTypePopUp", 28, "NoteTypeSaved", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
            }
            else if (_type == DocumentType)//DocumentType
            {
                string groupName = txtTypeName.Text;

                if (string.IsNullOrWhiteSpace(groupName))
                {
                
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
                var groupNameExists = group.Any(d => d.GroupName.Equals(txtTypeName.Text, StringComparison.OrdinalIgnoreCase));

                if (groupNameExists)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocTypeExist", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }


                bool IsSaved = commonService.SaveGroup(groupName, DocumentType);
                if (IsSaved)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddDocTypePopUp", 28, "DocumentTypeSave", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
            }
            else if (_type == VehicleType)//VehicleType
            {
                string groupName = txtTypeName.Text;

                if (string.IsNullOrWhiteSpace(groupName))
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("AddVehicleTypePopUp", 28, "VehicleTypeValidate", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                //int DocumentType = Convert.ToInt32(ConfigurationManager.AppSettings["DocumentType"]);
                int VehicleType = Convert.ToInt32(AegentConstants.VehicleType);
                int CustomerID = UserSession.CustomerID;

                var group = commonService.GetGroupsByType(VehicleType, CustomerID);
                // Check if txtGroupName.Text exists in the list
                var groupNameExists = group.Any(d => d.GroupName.Equals(txtTypeName.Text, StringComparison.OrdinalIgnoreCase));

                if (groupNameExists)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddVehicleTypePopUp", 28, "VehicleTypeExist", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }


                bool IsSaved = commonService.SaveGroup(groupName, VehicleType);
                if (IsSaved)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AddVehicleTypePopUp", 28, "VehicleTypeSave", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
            }
        }

        private void btnPopupCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
