using AegentCamApp;
using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Web;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using System.Xml;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;


namespace AegentVMS
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static Mutex mutex = new Mutex(true, "{D5C5B1B1-5557-4C6D-82D8-BF4C5B5EB71D}");
        static bool IsUploadRunning = false;
        [STAThread]
        static void Main()
        {
            try
            {
                if (mutex.WaitOne(TimeSpan.Zero, true))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    Application.Run(new Login());

                    mutex.ReleaseMutex();
                }
                else
                {
                     //MessageBox.Show(ClsCommon.LoadAlertMessage("Program", 28, "ApplicationRunning", UserSession.UserCaptions), "Alert", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    MessageBox.Show("An instance of the application is already running.");
                    Application.Exit();
                }
            }
            catch (Exception ex)
            {
               MessageBox.Show(ex.Message);
               ClsCommon.LogError(ex.Message);
            }

        }
        
    }
}
