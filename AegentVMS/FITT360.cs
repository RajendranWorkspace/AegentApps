using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using System.Windows.Forms;
namespace AegentVMS
{
    public partial class FITT360: Form
    {
        private WebView2 webView;
        public FITT360()
        {
            InitializeComponent();
            webView = new WebView2
            {
                Dock = DockStyle.Fill
            };
            Controls.Add(webView);
        }
        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await webView.EnsureCoreWebView2Async(null);
          
            webView.Source = new Uri("https://aegentapp.moonbeta.com");
        }
    }
}
