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
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;

namespace AegentVMS
{
    public partial class AlertDialog : Form
    {
        public AlertDialog(string message, string caption)
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AlertDialog");
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            Text = caption;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            AlertDialogMessage.ReadOnly = true;
            AlertDialogMessage.ScrollBars = RichTextBoxScrollBars.Vertical;
            AlertDialogMessage.Text = message ?? string.Empty;
        }

        private void btnAlertDialogCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
