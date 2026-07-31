using AegentCamApp;
using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentVMS
{
    public partial class PictureView: Form
    {
        private string _fullPath;
        private string _docName;
        public PictureView( string fullPath,string docName)
        {
            _fullPath = fullPath;
            _docName = docName;
            InitializeComponent();
            //ClsCommon.LoadCaption(this, UserSession.UserCaptions, "PictureView");
            string headervalue = ClsCommon.LoadFormHeaderValue("PictureView", 39, "FormPictureView", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            if (UserSession.isRemoteServer || UserSession.isHybridServer)
            {
                DownloadDocument();
            }
            else
            {
                DisplayDocument();
            }
        }
        
        private void DisplayDocument()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            if (File.Exists(_fullPath))
            {
                string extension = Path.GetExtension(_docName).ToLower();

                if (extension == ".pdf" || extension == ".docx" || extension == ".txt")
                {
                    OpenExternally();
                }
                else if (extension == ".jpg" || extension == ".jpeg" || extension == ".png")
                {
                    ShowImage();
                }
                else
                {
                  
                    AlertMessage = ClsCommon.LoadAlertMessage("PictureView", 28, "FileFormatnotSupported", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else
            {
                AlertMessage = ClsCommon.LoadAlertMessage("PictureView", 28, "FileNotFound", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowImage()
        {
            try
            {
                pictureBox1.Image = Image.FromFile(_fullPath);
                pictureBox1.Dock = DockStyle.Fill;
                pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PictureView", 28, "DiaplayImageError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                 
            }
        }

        private void OpenExternally()
        {
            try
            {
                Process.Start(new ProcessStartInfo(_fullPath) { UseShellExecute = true });
                this.Close(); // Close the form since DOCX, TXT, and PDFs open externally
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PictureView", 28, "OpeningFileError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }
        private void PictureView_Load(object sender, EventArgs e)
        {
           

        }
        private async Task DownloadDocument()
        {
            try
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                string BaseApiUrl = UserSession.ApiUrl;

                string videoDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

                if (!Directory.Exists(videoDirectory))
                {
                    Directory.CreateDirectory(videoDirectory);
                }

                string tempFilePath = Path.Combine(videoDirectory, _docName);

                // Ensure the file is deleted if it exists
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }

                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(BaseApiUrl);

                    var response = await client.GetAsync($"File/DownloadReserveDocument?filePath={Uri.EscapeDataString(_fullPath)}");

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Unable to update device information: {response.ReasonPhrase}");
                    }

                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }

                using (var stream = new FileStream(tempFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    pictureBox1.Image = System.Drawing.Image.FromStream(stream);
                    pictureBox1.Dock = DockStyle.Fill;
                    pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("PictureView", 28, "LoadingFileError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

    }
}
