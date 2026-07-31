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
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentVMS
{
    public partial class FormP3000QRSetup : Form
    {

        public DataTable dtCameraList { get; set; }


        public int CameraCount { get; set; }

        public FormP3000QRSetup()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "P3000QRSetup");
            string headervalue = ClsCommon.LoadFormHeaderValue("P3000QRSetup", 39, "FormP3000QRSetup", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Hide();
        }

        private bool SetQRCodeSettings()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            bool isUpdated = false;
            int statuscode = 0;
            string strResult = string.Empty;
            try
            {
                foreach (DataGridViewRow row in CameraListdataGridView.Rows)
                {
                    if (row.IsNewRow) continue;
                    string result = string.Empty;
                    string model = row.Cells["Model"].Value?.ToString();
                    string deviceId = row.Cells["DeviceID"].Value?.ToString();
                    string deviceName = row.Cells["DeviceName"].Value?.ToString();
                    string ipAddress = row.Cells["IPAddress"].Value?.ToString();
                    string Name = row.Cells["Name"].Value?.ToString();
                    string FTPUrl = row.Cells["FTPUrl"].Value?.ToString();
                    string FTPUserID = row.Cells["FTPUserID"].Value?.ToString();
                    string FTPPassword = row.Cells["FTPPassword"].Value?.ToString();

                    ClsCameraSettings objclscamera = new ClsCameraSettings();
                    CameraSettings objsettingsinfo = new CameraSettings();
                    objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                    objsettingsinfo.SettingType = "admin-set";
                    objsettingsinfo.Enable = "true";
                    objsettingsinfo.IPAddress = ipAddress;
                    isUpdated = objclscamera.Configuresettings(objsettingsinfo,ref strResult, ref statuscode);

                    if (isUpdated)
                    {
                        objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                        objsettingsinfo.IPAddress = ipAddress;
                        objsettingsinfo.SettingType = "qrcode-set";
                        objsettingsinfo.Enable = "true";
                        objsettingsinfo.name = Name;
                        objsettingsinfo.url = FTPUrl;
                        objsettingsinfo.id = FTPUserID;
                        objsettingsinfo.password = FTPPassword;
                        isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref strResult, ref statuscode);
                    }


                }
                return isUpdated;
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                bool isBlank = false;
                if (ValidateDeviceNames(ref isBlank))
                {
                    if (isBlank)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankDeviceName", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    else
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "ValidDuplicateName", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                }


                if (SetQRCodeSettings())
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "SaveSettingsSuccess", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "SaveSettingsFail", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "SaveSettingsException", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnGenerate_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                DataTable dtDeviceList = dtCameraList.Copy();
                if (string.IsNullOrEmpty(txtQRName.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankDeviceName", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(txtQRURL.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankFTPURL", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(txtFTPID.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankUserID", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(txtFTPPassword.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankPassword", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                dtDeviceList.Columns.Add("Name");
                dtDeviceList.Columns.Add("FTPUrl");
                dtDeviceList.Columns.Add("FTPUserID");
                dtDeviceList.Columns.Add("FTPPassword");

                foreach (DataRow row in dtDeviceList.Rows)
                {
                    row["Name"] = txtQRName.Text;
                    row["FTPUrl"] = txtQRURL.Text;
                    row["FTPUserID"] = txtFTPID.Text;
                    row["FTPPassword"] = txtFTPPassword.Text;
                }
                CameraListdataGridView.DataSource = dtDeviceList;

                CameraListdataGridView.DataBindingComplete -= CameraListdataGridView_DataBindingComplete;  // Remove previous handler (if any)
                CameraListdataGridView.DataBindingComplete += CameraListdataGridView_DataBindingComplete; // Re-register the event handler
                CameraListdataGridView.Refresh();
                CameraListdataGridView_DataBindingComplete(this, null);

                // Set column widths
                //CameraListdataGridView.Columns["DeviceID"].Width = 100;
                //CameraListdataGridView.Columns["DeviceName"].Width = 150;
                //CameraListdataGridView.Columns["IPAddress"].Width = 150;
                //CameraListdataGridView.Columns["Name"].Width = 150;
                //CameraListdataGridView.Columns["FTPUrl"].Width = 150;
                //CameraListdataGridView.Columns["FTPUserID"].Width = 150;
                //CameraListdataGridView.Columns["FTPPassword"].Width = 150;

                CameraListdataGridView.ReadOnly = false;

                foreach (DataGridViewColumn col in CameraListdataGridView.Columns)
                {
                    col.ReadOnly = true;
                    col.DefaultCellStyle.BackColor = Color.LightGray;
                }

                //CameraListdataGridView.Columns["Name"].ReadOnly = false;
                CameraListdataGridView.Columns["Name"].DefaultCellStyle.BackColor = Color.White;
                //CameraListdataGridView.Columns["WifiAddress"].Visible = false;
                //CameraListdataGridView.Columns["Status"].Visible = false;
                //CameraListdataGridView.Columns["Model"].Visible = false;

            }
            catch (Exception)
            {

                throw;
            }
        }
        private void CameraListdataGridView_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            try
            {
                CameraListdataGridView.DataBindingComplete -= CameraListdataGridView_DataBindingComplete;
                ClsCommon.LoadDataGridViewHeaders(CameraListdataGridView, "P3000QRSetup", 32, "SearchDevice", UserSession.UserCaptions);

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while binding data to CameradataGridView: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "DataBindingComplete", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private bool ValidateDeviceNames(ref bool isBlank)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataGridViewRow row in CameraListdataGridView.Rows)
            {
                if (row.IsNewRow) continue; // Skip the new row placeholder
                var cellValue = row.Cells["Name"].Value?.ToString().Trim();
                if (string.IsNullOrEmpty(cellValue))
                {
                    isBlank = true;
                    return true; // Optionally handle empty names separately
                }
                if (!names.Add(cellValue))
                {
                    // Duplicate found
                    return true;
                }
            }
            return false;
        }

        private void P3000QRSetup_Load(object sender, EventArgs e)
        {

        }
    }
}
