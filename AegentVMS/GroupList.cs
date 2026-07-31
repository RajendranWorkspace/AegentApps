using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentVMS
{
    public partial class GroupList: Form
    {
        public int FileID { get; set; }
        public GroupList()
        {
            InitializeComponent();
            string headervalue = ClsCommon.LoadFormHeaderValue("GroupList", 39, "FormGroupList", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.StartPosition = FormStartPosition.CenterScreen; // Center on screen
            //this.Size = new Size(300, 420); // Set size
            this.AutoScroll = true;
        }

        private void GroupList_Load(object sender, EventArgs e)

        {
            //this.Text = "Evidence List";
            AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            DataTable results = common.SearchGroupListByFileID(FileID, UserSession.CustomerID);
            if (results != null && results.Rows.Count > 0)
            {
                GroupGridView.DataSource = results;
                FormatGridColumns();
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("GroupList", 28, "GroupListLoad", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
            }
            
        }
        private void FormatGridColumns()
        {
            // Add Serial Number column at the first position
            //if (!GroupGridView.Columns.Contains("SerialNumber"))
            //{
            //    DataGridViewTextBoxColumn serialColumn = new DataGridViewTextBoxColumn
            //    {
            //        Name = "SerialNumber",
            //        HeaderText = "S.No",
            //        Width = 50,
            //        ReadOnly = true
            //    };
            //    GroupGridView.Columns.Insert(0, serialColumn);
            //}

            ClsCommon.LoadDataGridViewHeaders(GroupGridView, "GroupList", 32, "GroupList", UserSession.UserCaptions);
            // Update serial numbers
            UpdateSerialNumbers();

        }
        private void UpdateSerialNumbers()
        {
            for (int i = 0; i < GroupGridView.Rows.Count; i++)
            {
                GroupGridView.Rows[i].Cells["SerialNumber"].Value = (i + 1).ToString();
            }
        }
    }
}
