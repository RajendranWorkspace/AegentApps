using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace AegentVMS
{
    public partial class FormLoading: Form
    {
        public FormLoading()
        {
            InitializeComponent();
            //this.ControlBox = false;  // Disable close
            //this.StartPosition = FormStartPosition.CenterParent;
            this.ControlBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.TopMost = true;
            this.ShowInTaskbar = false;
        }
        public void SetMessage(string message)
        {
            label1.Text = message;
        }
        private void FormLoading_Load(object sender, EventArgs e)
        {
            //label1.Text = "Processing video, please wait...";
            progressBar1.Style = ProgressBarStyle.Marquee;
        }
    }
}
