using AegentVMS.DAL;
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
using System.IO;

namespace AegentVMS
{
    public partial class ReceiveDevice : KryptonForm
    {
        public int? DeviceUserID { get; set; }
        public int DeviceItemID { get; set; }
        public string DeviceName { get; set; }
        public int UserID { get; set; }
        public string IssuedTo { get; set; }
        public string InternalNo { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public event EventHandler DeviceReceived;
        public ReceiveDevice()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ReceiveDevice");
            string headervalue = ClsCommon.LoadFormHeaderValue("ReceiveDevice", 39, "FormReceiveDevice", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }

        private void ReceiveDevice_Load(object sender, EventArgs e)
        {
            try
            {
                DTPstartdate.Enabled = false;
                txtDeviceName.Enabled = false;
                txtDeviceName.StateDisabled.ComboBox.Content.Color1 = Color.Black;
                DTPstartdate.Enabled = false;
                DTPstartdate.StateDisabled.Content.Color1 = Color.Black;

                DTPenddate.Enabled = false;
                DTPenddate.StateDisabled.Content.Color1 = Color.Black;
               
                txtDeviceName.TabIndex = 0;
                cbUser.TabIndex = 1;
                DTPstartdate.TabIndex = 2;
                DTPenddate.TabIndex = 3;
                btnSubmit.TabIndex = 4;
                btnCancel.TabIndex = 5;

                //txtHiddenDeviceItemID.Text = DeviceItemID.ToString();
                txtDeviceName.Text = DeviceName;
                //txtHiddenUserID.Text = UserID.ToString();
                DTPstartdate.Value = StartDate;

                var userDetails = new List<UserDetail>
                {
                    new UserDetail { UserID = UserID, FullName = IssuedTo }
                };

                cbUser.DisplayMember = "FullName";
                cbUser.ValueMember = "UserID";
                cbUser.DataSource = userDetails;
                cbUser.SelectedValue = UserID;
                cbUser.Enabled = false;
                cbUser.StateDisabled.ComboBox.Content.Color1 = Color.Black;

                if (EndDate.HasValue)
                {
                    DTPenddate.Value = EndDate.Value;
                }
                DTPenddate.Enabled = false;


            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading receive device form: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "ReceiveDeviceForm", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }

        }


        private void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                this.Hide();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while hiding the form: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "HidingForm", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                var request = new DeviceUserRequest
                {
                    DeviceItemID = DeviceItemID,
                    DeviceUserID = DeviceUserID,
                    StartDate = (DateTime)(DTPstartdate.Checked ? (DateTime?)DTPstartdate.Value : null),
                    EndDate = DTPenddate.Value,
                    IsActive = false,
                    UserID = UserID
                };

                AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                string errorMessage;
                int isSuccess = common.InsertUpdateDeviceUser(request, out errorMessage);
                if (isSuccess == 1)
                {
                    
                   
                    AlertMessage = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "DeviceReceived", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                    DeviceReceived?.Invoke(this, EventArgs.Empty);
                    
                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "Error", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
 
                }

                this.Close();

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while submitting device details: " + ex.Message);

                AlertMessage = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "SubmitDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);


              }

        }

    }
}
