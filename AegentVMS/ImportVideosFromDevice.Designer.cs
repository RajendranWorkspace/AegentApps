namespace AegentVMS
{
    partial class ImportVideosFromDevice
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ImportVideosFromDevice));
            this.lblCamera = new System.Windows.Forms.Label();
            this.lblAutoDetect = new System.Windows.Forms.Label();
            this.lblDeleteAfterImport = new System.Windows.Forms.Label();
            this.lblChooseFolder = new System.Windows.Forms.Label();
            this.txtSourceFolderPath = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.chkDeleteAfterCopy = new ComponentFactory.Krypton.Toolkit.KryptonCheckBox();
            this.chkAutoDetect = new ComponentFactory.Krypton.Toolkit.KryptonCheckBox();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderImportVideos = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.btnBrowse = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnCopyFiles = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.cbDevice = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbDevice)).BeginInit();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblCamera
            // 
            this.lblCamera.AutoSize = true;
            this.lblCamera.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCamera.Location = new System.Drawing.Point(12, 65);
            this.lblCamera.Name = "lblCamera";
            this.lblCamera.Size = new System.Drawing.Size(87, 25);
            this.lblCamera.TabIndex = 29;
            this.lblCamera.Text = "Camera";
            // 
            // lblAutoDetect
            // 
            this.lblAutoDetect.AutoSize = true;
            this.lblAutoDetect.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblAutoDetect.Location = new System.Drawing.Point(866, 65);
            this.lblAutoDetect.Name = "lblAutoDetect";
            this.lblAutoDetect.Size = new System.Drawing.Size(124, 25);
            this.lblAutoDetect.TabIndex = 35;
            this.lblAutoDetect.Text = "Auto Detect";
            // 
            // lblDeleteAfterImport
            // 
            this.lblDeleteAfterImport.AutoSize = true;
            this.lblDeleteAfterImport.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDeleteAfterImport.Location = new System.Drawing.Point(637, 65);
            this.lblDeleteAfterImport.Name = "lblDeleteAfterImport";
            this.lblDeleteAfterImport.Size = new System.Drawing.Size(188, 25);
            this.lblDeleteAfterImport.TabIndex = 36;
            this.lblDeleteAfterImport.Text = "Delete after import";
            // 
            // lblChooseFolder
            // 
            this.lblChooseFolder.AutoSize = true;
            this.lblChooseFolder.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblChooseFolder.Location = new System.Drawing.Point(1054, 65);
            this.lblChooseFolder.Name = "lblChooseFolder";
            this.lblChooseFolder.Size = new System.Drawing.Size(227, 25);
            this.lblChooseFolder.TabIndex = 37;
            this.lblChooseFolder.Text = "Choose Source Folder";
            // 
            // txtSourceFolderPath
            // 
            this.txtSourceFolderPath.Location = new System.Drawing.Point(1058, 117);
            this.txtSourceFolderPath.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtSourceFolderPath.Name = "txtSourceFolderPath";
            this.txtSourceFolderPath.Size = new System.Drawing.Size(499, 46);
            this.txtSourceFolderPath.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtSourceFolderPath.StateActive.Border.Rounding = 0;
            this.txtSourceFolderPath.StateActive.Border.Width = 1;
            this.txtSourceFolderPath.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtSourceFolderPath.TabIndex = 4;
            // 
            // chkDeleteAfterCopy
            // 
            this.chkDeleteAfterCopy.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.chkDeleteAfterCopy.Location = new System.Drawing.Point(714, 131);
            this.chkDeleteAfterCopy.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.chkDeleteAfterCopy.Name = "chkDeleteAfterCopy";
            this.chkDeleteAfterCopy.PaletteMode = ComponentFactory.Krypton.Toolkit.PaletteMode.ProfessionalSystem;
            this.chkDeleteAfterCopy.Size = new System.Drawing.Size(40, 20);
            this.chkDeleteAfterCopy.StateCommon.Padding = new System.Windows.Forms.Padding(10);
            this.chkDeleteAfterCopy.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.chkDeleteAfterCopy.TabIndex = 2;
            this.chkDeleteAfterCopy.Values.Text = "";
            // 
            // chkAutoDetect
            // 
            this.chkAutoDetect.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.chkAutoDetect.Location = new System.Drawing.Point(916, 131);
            this.chkAutoDetect.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.chkAutoDetect.Name = "chkAutoDetect";
            this.chkAutoDetect.PaletteMode = ComponentFactory.Krypton.Toolkit.PaletteMode.ProfessionalSystem;
            this.chkAutoDetect.Size = new System.Drawing.Size(40, 20);
            this.chkAutoDetect.StateCommon.Padding = new System.Windows.Forms.Padding(10);
            this.chkAutoDetect.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.chkAutoDetect.TabIndex = 3;
            this.chkAutoDetect.Values.Text = "";
            this.chkAutoDetect.CheckedChanged += new System.EventHandler(this.OnCheckboxCheckedChanged);
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderImportVideos);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(1756, 54);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 41;
            // 
            // lblHeaderImportVideos
            // 
            this.lblHeaderImportVideos.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderImportVideos.Location = new System.Drawing.Point(12, 9);
            this.lblHeaderImportVideos.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderImportVideos.Name = "lblHeaderImportVideos";
            this.lblHeaderImportVideos.Size = new System.Drawing.Size(324, 33);
            this.lblHeaderImportVideos.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderImportVideos.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderImportVideos.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderImportVideos.TabIndex = 59;
            this.lblHeaderImportVideos.Values.Text = "Import Videos From Device";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // btnBrowse
            // 
            this.btnBrowse.Location = new System.Drawing.Point(1581, 111);
            this.btnBrowse.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.Size = new System.Drawing.Size(132, 52);
            this.btnBrowse.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnBrowse.StateCommon.Border.Rounding = 5;
            this.btnBrowse.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnBrowse.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnBrowse.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnBrowse.TabIndex = 5;
            this.btnBrowse.Values.Text = "Browse";
            this.btnBrowse.Click += new System.EventHandler(this.BtnBrowse_Click);
            // 
            // btnCopyFiles
            // 
            this.btnCopyFiles.Location = new System.Drawing.Point(660, 255);
            this.btnCopyFiles.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCopyFiles.Name = "btnCopyFiles";
            this.btnCopyFiles.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.Size = new System.Drawing.Size(252, 60);
            this.btnCopyFiles.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnCopyFiles.StateCommon.Border.Rounding = 5;
            this.btnCopyFiles.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnCopyFiles.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCopyFiles.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnCopyFiles.TabIndex = 6;
            this.btnCopyFiles.Values.Text = "Import Videos";
            this.btnCopyFiles.Click += new System.EventHandler(this.BtnCopyFiles_Click);
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(935, 255);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.Size = new System.Drawing.Size(144, 60);
            this.btnCancel.StateCommon.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnCancel.StateCommon.Border.Rounding = 5;
            this.btnCancel.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnCancel.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCancel.StateNormal.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateNormal.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StatePressed.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StatePressed.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.TabIndex = 7;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.BtnCancel_Click);
            // 
            // cbDevice
            // 
            this.cbDevice.DropDownWidth = 300;
            this.cbDevice.Location = new System.Drawing.Point(16, 117);
            this.cbDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbDevice.MaximumSize = new System.Drawing.Size(654, 42);
            this.cbDevice.MinimumSize = new System.Drawing.Size(225, 42);
            this.cbDevice.Name = "cbDevice";
            this.cbDevice.Size = new System.Drawing.Size(521, 42);
            this.cbDevice.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbDevice.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbDevice.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbDevice.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbDevice.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbDevice.TabIndex = 1;
            this.cbDevice.SelectedIndexChanged += new System.EventHandler(this.cbDevice_SelectedIndexChanged);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblCamera);
            this.panel1.Controls.Add(this.cbDevice);
            this.panel1.Controls.Add(this.lblAutoDetect);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.lblDeleteAfterImport);
            this.panel1.Controls.Add(this.btnCopyFiles);
            this.panel1.Controls.Add(this.lblChooseFolder);
            this.panel1.Controls.Add(this.btnBrowse);
            this.panel1.Controls.Add(this.txtSourceFolderPath);
            this.panel1.Controls.Add(this.chkDeleteAfterCopy);
            this.panel1.Controls.Add(this.chkAutoDetect);
            this.panel1.Location = new System.Drawing.Point(0, 59);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1734, 826);
            this.panel1.TabIndex = 42;
            // 
            // ImportVideosFromDevice
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1756, 891);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.kryptonPanel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ImportVideosFromDevice";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Import Videos From Device - Aegent VMS";
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbDevice)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.Label lblCamera;
        private System.Windows.Forms.Label lblAutoDetect;
        private System.Windows.Forms.Label lblDeleteAfterImport;
        private System.Windows.Forms.Label lblChooseFolder;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtSourceFolderPath;
        private ComponentFactory.Krypton.Toolkit.KryptonCheckBox chkDeleteAfterCopy;
        private ComponentFactory.Krypton.Toolkit.KryptonCheckBox chkAutoDetect;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderImportVideos;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnBrowse;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCopyFiles;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbDevice;
        private System.Windows.Forms.Panel panel1;
    }
}