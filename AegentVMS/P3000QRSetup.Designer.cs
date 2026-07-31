namespace AegentVMS
{
    partial class FormP3000QRSetup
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormP3000QRSetup));
            this.lblHeder = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderQRCode = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnSave = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.txtFTPPassword = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblFTPPassword = new System.Windows.Forms.Label();
            this.txtFTPID = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblFTPID = new System.Windows.Forms.Label();
            this.txtQRURL = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblURL = new System.Windows.Forms.Label();
            this.txtQRName = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblQRName = new System.Windows.Forms.Label();
            this.btnGenerate = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.CameraListdataGridView = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.kryptonPanel2 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderDeviceList = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel2 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.lblHeder)).BeginInit();
            this.lblHeder.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.CameraListdataGridView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).BeginInit();
            this.kryptonPanel2.SuspendLayout();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblHeder
            // 
            this.lblHeder.Controls.Add(this.lblHeaderQRCode);
            this.lblHeder.Controls.Add(this.kryptonLabel1);
            this.lblHeder.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblHeder.Location = new System.Drawing.Point(0, 0);
            this.lblHeder.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeder.Name = "lblHeder";
            this.lblHeder.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.lblHeder.Size = new System.Drawing.Size(1349, 43);
            this.lblHeder.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.lblHeder.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.lblHeder.TabIndex = 62;
            // 
            // lblHeaderQRCode
            // 
            this.lblHeaderQRCode.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderQRCode.Location = new System.Drawing.Point(11, 7);
            this.lblHeaderQRCode.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderQRCode.Name = "lblHeaderQRCode";
            this.lblHeaderQRCode.Size = new System.Drawing.Size(196, 28);
            this.lblHeaderQRCode.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderQRCode.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderQRCode.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderQRCode.TabIndex = 59;
            this.lblHeaderQRCode.Values.Text = "Generate QR Code";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(48, 24);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(754, 524);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.Size = new System.Drawing.Size(138, 48);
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
            this.btnCancel.TabIndex = 8;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnSave
            // 
            this.btnSave.Location = new System.Drawing.Point(559, 524);
            this.btnSave.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSave.Name = "btnSave";
            this.btnSave.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.Size = new System.Drawing.Size(152, 48);
            this.btnSave.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSave.StateCommon.Border.Rounding = 5;
            this.btnSave.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSave.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSave.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSave.TabIndex = 7;
            this.btnSave.Values.Text = "Save";
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // txtFTPPassword
            // 
            this.txtFTPPassword.Location = new System.Drawing.Point(709, 72);
            this.txtFTPPassword.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtFTPPassword.Name = "txtFTPPassword";
            this.txtFTPPassword.Size = new System.Drawing.Size(320, 42);
            this.txtFTPPassword.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtFTPPassword.StateActive.Border.Rounding = 0;
            this.txtFTPPassword.StateActive.Border.Width = 1;
            this.txtFTPPassword.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtFTPPassword.TabIndex = 4;
            // 
            // lblFTPPassword
            // 
            this.lblFTPPassword.AutoSize = true;
            this.lblFTPPassword.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblFTPPassword.Location = new System.Drawing.Point(555, 90);
            this.lblFTPPassword.Name = "lblFTPPassword";
            this.lblFTPPassword.Size = new System.Drawing.Size(83, 20);
            this.lblFTPPassword.TabIndex = 360;
            this.lblFTPPassword.Text = "Password";
            // 
            // txtFTPID
            // 
            this.txtFTPID.Location = new System.Drawing.Point(218, 78);
            this.txtFTPID.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtFTPID.Name = "txtFTPID";
            this.txtFTPID.Size = new System.Drawing.Size(296, 42);
            this.txtFTPID.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtFTPID.StateActive.Border.Rounding = 0;
            this.txtFTPID.StateActive.Border.Width = 1;
            this.txtFTPID.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtFTPID.TabIndex = 3;
            // 
            // lblFTPID
            // 
            this.lblFTPID.AutoSize = true;
            this.lblFTPID.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblFTPID.Location = new System.Drawing.Point(22, 90);
            this.lblFTPID.Name = "lblFTPID";
            this.lblFTPID.Size = new System.Drawing.Size(67, 20);
            this.lblFTPID.TabIndex = 358;
            this.lblFTPID.Text = "User ID";
            // 
            // txtQRURL
            // 
            this.txtQRURL.Location = new System.Drawing.Point(709, 14);
            this.txtQRURL.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtQRURL.Name = "txtQRURL";
            this.txtQRURL.Size = new System.Drawing.Size(320, 42);
            this.txtQRURL.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtQRURL.StateActive.Border.Rounding = 0;
            this.txtQRURL.StateActive.Border.Width = 1;
            this.txtQRURL.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtQRURL.TabIndex = 2;
            // 
            // lblURL
            // 
            this.lblURL.AutoSize = true;
            this.lblURL.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblURL.Location = new System.Drawing.Point(555, 22);
            this.lblURL.Name = "lblURL";
            this.lblURL.Size = new System.Drawing.Size(79, 20);
            this.lblURL.TabIndex = 356;
            this.lblURL.Text = "FTP URL";
            // 
            // txtQRName
            // 
            this.txtQRName.Location = new System.Drawing.Point(218, 14);
            this.txtQRName.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtQRName.Name = "txtQRName";
            this.txtQRName.Size = new System.Drawing.Size(296, 42);
            this.txtQRName.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtQRName.StateActive.Border.Rounding = 0;
            this.txtQRName.StateActive.Border.Width = 1;
            this.txtQRName.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtQRName.TabIndex = 1;
            // 
            // lblQRName
            // 
            this.lblQRName.AutoSize = true;
            this.lblQRName.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblQRName.Location = new System.Drawing.Point(22, 22);
            this.lblQRName.Name = "lblQRName";
            this.lblQRName.Size = new System.Drawing.Size(110, 20);
            this.lblQRName.TabIndex = 354;
            this.lblQRName.Text = "Device Name";
            // 
            // btnGenerate
            // 
            this.btnGenerate.Location = new System.Drawing.Point(1100, 72);
            this.btnGenerate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnGenerate.Name = "btnGenerate";
            this.btnGenerate.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.Size = new System.Drawing.Size(172, 48);
            this.btnGenerate.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnGenerate.StateCommon.Border.Rounding = 5;
            this.btnGenerate.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnGenerate.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnGenerate.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnGenerate.TabIndex = 5;
            this.btnGenerate.Values.Text = "Generate ";
            this.btnGenerate.Click += new System.EventHandler(this.btnGenerate_Click);
            // 
            // CameraListdataGridView
            // 
            this.CameraListdataGridView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.CameraListdataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.CameraListdataGridView.Location = new System.Drawing.Point(0, 187);
            this.CameraListdataGridView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.CameraListdataGridView.Name = "CameraListdataGridView";
            this.CameraListdataGridView.RowHeadersVisible = false;
            this.CameraListdataGridView.RowHeadersWidth = 51;
            this.CameraListdataGridView.RowTemplate.Height = 24;
            this.CameraListdataGridView.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.CameraListdataGridView.Size = new System.Drawing.Size(1349, 314);
            this.CameraListdataGridView.StateCommon.Background.Color1 = System.Drawing.SystemColors.ControlLight;
            this.CameraListdataGridView.StateCommon.Background.Color2 = System.Drawing.Color.White;
            this.CameraListdataGridView.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.CameraListdataGridView.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.CameraListdataGridView.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.CameraListdataGridView.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.CameraListdataGridView.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.CameraListdataGridView.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.CameraListdataGridView.TabIndex = 6;
            // 
            // kryptonPanel2
            // 
            this.kryptonPanel2.Controls.Add(this.lblHeaderDeviceList);
            this.kryptonPanel2.Controls.Add(this.kryptonLabel2);
            this.kryptonPanel2.Location = new System.Drawing.Point(0, 141);
            this.kryptonPanel2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel2.Name = "kryptonPanel2";
            this.kryptonPanel2.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel2.Size = new System.Drawing.Size(1349, 43);
            this.kryptonPanel2.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.TabIndex = 362;
            // 
            // lblHeaderDeviceList
            // 
            this.lblHeaderDeviceList.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderDeviceList.Location = new System.Drawing.Point(14, 10);
            this.lblHeaderDeviceList.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderDeviceList.Name = "lblHeaderDeviceList";
            this.lblHeaderDeviceList.Size = new System.Drawing.Size(118, 28);
            this.lblHeaderDeviceList.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderDeviceList.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderDeviceList.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderDeviceList.TabIndex = 59;
            this.lblHeaderDeviceList.Values.Text = "Device List";
            // 
            // kryptonLabel2
            // 
            this.kryptonLabel2.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel2.Name = "kryptonLabel2";
            this.kryptonLabel2.Size = new System.Drawing.Size(48, 24);
            this.kryptonLabel2.TabIndex = 0;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblQRName);
            this.panel1.Controls.Add(this.CameraListdataGridView);
            this.panel1.Controls.Add(this.txtQRName);
            this.panel1.Controls.Add(this.kryptonPanel2);
            this.panel1.Controls.Add(this.lblURL);
            this.panel1.Controls.Add(this.btnGenerate);
            this.panel1.Controls.Add(this.txtQRURL);
            this.panel1.Controls.Add(this.txtFTPPassword);
            this.panel1.Controls.Add(this.lblFTPID);
            this.panel1.Controls.Add(this.btnSave);
            this.panel1.Controls.Add(this.lblFTPPassword);
            this.panel1.Controls.Add(this.txtFTPID);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Location = new System.Drawing.Point(0, 47);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1349, 618);
            this.panel1.TabIndex = 363;
            // 
            // FormP3000QRSetup
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1349, 666);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.lblHeder);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormP3000QRSetup";
            this.Text = "Generate QR Code - Aegent VMS";
            this.Load += new System.EventHandler(this.P3000QRSetup_Load);
            ((System.ComponentModel.ISupportInitialize)(this.lblHeder)).EndInit();
            this.lblHeder.ResumeLayout(false);
            this.lblHeder.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.CameraListdataGridView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).EndInit();
            this.kryptonPanel2.ResumeLayout(false);
            this.kryptonPanel2.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private ComponentFactory.Krypton.Toolkit.KryptonPanel lblHeder;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderQRCode;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSave;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtFTPPassword;
        private System.Windows.Forms.Label lblFTPPassword;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtFTPID;
        private System.Windows.Forms.Label lblFTPID;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtQRURL;
        private System.Windows.Forms.Label lblURL;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtQRName;
        private System.Windows.Forms.Label lblQRName;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnGenerate;
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView CameraListdataGridView;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel2;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderDeviceList;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel2;
        private System.Windows.Forms.Panel panel1;
    }
}