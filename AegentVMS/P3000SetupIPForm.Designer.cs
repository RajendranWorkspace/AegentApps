namespace AegentVMS
{
    partial class P3000SetupIPForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(P3000SetupIPForm));
            this.txtStartIP = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblStartRange = new System.Windows.Forms.Label();
            this.GatewaycomboBox = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.lblGateway = new System.Windows.Forms.Label();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderSetupIP = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.txtWifiPassword = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.SSIDcomboBox = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnSubmit = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblWiFiPwd = new System.Windows.Forms.Label();
            this.txtEndIP = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblEndRange = new System.Windows.Forms.Label();
            this.lblAvilSSID = new System.Windows.Forms.Label();
            this.btnGenerateIP = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.panel1 = new System.Windows.Forms.Panel();
            this.CameraListdataGridView = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.kryptonPanel2 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderGenIPResult = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel2 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            ((System.ComponentModel.ISupportInitialize)(this.GatewaycomboBox)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.SSIDcomboBox)).BeginInit();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.CameraListdataGridView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).BeginInit();
            this.kryptonPanel2.SuspendLayout();
            this.SuspendLayout();
            // 
            // txtStartIP
            // 
            this.txtStartIP.Location = new System.Drawing.Point(29, 121);
            this.txtStartIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtStartIP.Name = "txtStartIP";
            this.txtStartIP.Size = new System.Drawing.Size(311, 42);
            this.txtStartIP.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtStartIP.StateActive.Border.Rounding = 0;
            this.txtStartIP.StateActive.Border.Width = 1;
            this.txtStartIP.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtStartIP.TabIndex = 2;
            // 
            // lblStartRange
            // 
            this.lblStartRange.AutoSize = true;
            this.lblStartRange.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStartRange.Location = new System.Drawing.Point(30, 94);
            this.lblStartRange.Name = "lblStartRange";
            this.lblStartRange.Size = new System.Drawing.Size(128, 20);
            this.lblStartRange.TabIndex = 287;
            this.lblStartRange.Text = "IP Start Range :";
            // 
            // GatewaycomboBox
            // 
            this.GatewaycomboBox.DropDownWidth = 250;
            this.GatewaycomboBox.Location = new System.Drawing.Point(32, 33);
            this.GatewaycomboBox.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.GatewaycomboBox.MinimumSize = new System.Drawing.Size(0, 40);
            this.GatewaycomboBox.Name = "GatewaycomboBox";
            this.GatewaycomboBox.Size = new System.Drawing.Size(308, 40);
            this.GatewaycomboBox.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.GatewaycomboBox.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0);
            this.GatewaycomboBox.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.GatewaycomboBox.TabIndex = 1;
            // 
            // lblGateway
            // 
            this.lblGateway.AutoSize = true;
            this.lblGateway.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblGateway.Location = new System.Drawing.Point(30, 11);
            this.lblGateway.Name = "lblGateway";
            this.lblGateway.Size = new System.Drawing.Size(143, 20);
            this.lblGateway.TabIndex = 285;
            this.lblGateway.Text = "Default Gateway :";
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderSetupIP);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(1180, 43);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 278;
            // 
            // lblHeaderSetupIP
            // 
            this.lblHeaderSetupIP.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderSetupIP.Location = new System.Drawing.Point(11, 7);
            this.lblHeaderSetupIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderSetupIP.Name = "lblHeaderSetupIP";
            this.lblHeaderSetupIP.Size = new System.Drawing.Size(95, 28);
            this.lblHeaderSetupIP.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderSetupIP.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderSetupIP.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderSetupIP.TabIndex = 59;
            this.lblHeaderSetupIP.Values.Text = "Setup IP";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(48, 24);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // txtWifiPassword
            // 
            this.txtWifiPassword.Location = new System.Drawing.Point(392, 207);
            this.txtWifiPassword.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtWifiPassword.Name = "txtWifiPassword";
            this.txtWifiPassword.Size = new System.Drawing.Size(323, 42);
            this.txtWifiPassword.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtWifiPassword.StateActive.Border.Rounding = 0;
            this.txtWifiPassword.StateActive.Border.Width = 1;
            this.txtWifiPassword.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtWifiPassword.TabIndex = 5;
            // 
            // SSIDcomboBox
            // 
            this.SSIDcomboBox.DropButtonStyle = ComponentFactory.Krypton.Toolkit.ButtonStyle.Custom1;
            this.SSIDcomboBox.DropDownWidth = 250;
            this.SSIDcomboBox.InputControlStyle = ComponentFactory.Krypton.Toolkit.InputControlStyle.Custom1;
            this.SSIDcomboBox.Location = new System.Drawing.Point(29, 207);
            this.SSIDcomboBox.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.SSIDcomboBox.MaxDropDownItems = 10;
            this.SSIDcomboBox.MinimumSize = new System.Drawing.Size(0, 40);
            this.SSIDcomboBox.Name = "SSIDcomboBox";
            this.SSIDcomboBox.Size = new System.Drawing.Size(311, 40);
            this.SSIDcomboBox.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.SSIDcomboBox.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.SSIDcomboBox.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.SSIDcomboBox.StateNormal.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.SSIDcomboBox.StateNormal.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.SSIDcomboBox.TabIndex = 4;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(1000, 196);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.Size = new System.Drawing.Size(125, 48);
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
            // btnSubmit
            // 
            this.btnSubmit.Location = new System.Drawing.Point(442, 551);
            this.btnSubmit.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSubmit.Name = "btnSubmit";
            this.btnSubmit.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.Size = new System.Drawing.Size(230, 48);
            this.btnSubmit.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSubmit.StateCommon.Border.Rounding = 5;
            this.btnSubmit.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSubmit.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSubmit.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.TabIndex = 7;
            this.btnSubmit.Values.Text = "Save Wifi Address";
            this.btnSubmit.Click += new System.EventHandler(this.btnSubmit_Click);
            // 
            // lblWiFiPwd
            // 
            this.lblWiFiPwd.AutoSize = true;
            this.lblWiFiPwd.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblWiFiPwd.Location = new System.Drawing.Point(388, 180);
            this.lblWiFiPwd.Name = "lblWiFiPwd";
            this.lblWiFiPwd.Size = new System.Drawing.Size(132, 20);
            this.lblWiFiPwd.TabIndex = 271;
            this.lblWiFiPwd.Text = "WIFI Password :";
            // 
            // txtEndIP
            // 
            this.txtEndIP.Location = new System.Drawing.Point(392, 122);
            this.txtEndIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtEndIP.Name = "txtEndIP";
            this.txtEndIP.Size = new System.Drawing.Size(323, 42);
            this.txtEndIP.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtEndIP.StateActive.Border.Rounding = 0;
            this.txtEndIP.StateActive.Border.Width = 1;
            this.txtEndIP.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtEndIP.TabIndex = 3;
            // 
            // lblEndRange
            // 
            this.lblEndRange.AutoSize = true;
            this.lblEndRange.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblEndRange.Location = new System.Drawing.Point(388, 94);
            this.lblEndRange.Name = "lblEndRange";
            this.lblEndRange.Size = new System.Drawing.Size(121, 20);
            this.lblEndRange.TabIndex = 270;
            this.lblEndRange.Text = "IP End Range :";
            // 
            // lblAvilSSID
            // 
            this.lblAvilSSID.AutoSize = true;
            this.lblAvilSSID.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblAvilSSID.Location = new System.Drawing.Point(29, 180);
            this.lblAvilSSID.Name = "lblAvilSSID";
            this.lblAvilSSID.Size = new System.Drawing.Size(130, 20);
            this.lblAvilSSID.TabIndex = 268;
            this.lblAvilSSID.Text = "Available SSID :";
            // 
            // btnGenerateIP
            // 
            this.btnGenerateIP.Location = new System.Drawing.Point(787, 196);
            this.btnGenerateIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnGenerateIP.Name = "btnGenerateIP";
            this.btnGenerateIP.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.Size = new System.Drawing.Size(153, 48);
            this.btnGenerateIP.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnGenerateIP.StateCommon.Border.Rounding = 5;
            this.btnGenerateIP.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnGenerateIP.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnGenerateIP.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateIP.TabIndex = 6;
            this.btnGenerateIP.Values.Text = "Generate IP";
            this.btnGenerateIP.Click += new System.EventHandler(this.btnGenerateIP_Click);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.CameraListdataGridView);
            this.panel1.Controls.Add(this.kryptonPanel2);
            this.panel1.Controls.Add(this.lblGateway);
            this.panel1.Controls.Add(this.lblAvilSSID);
            this.panel1.Controls.Add(this.btnGenerateIP);
            this.panel1.Controls.Add(this.lblEndRange);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.txtEndIP);
            this.panel1.Controls.Add(this.btnSubmit);
            this.panel1.Controls.Add(this.txtStartIP);
            this.panel1.Controls.Add(this.lblWiFiPwd);
            this.panel1.Controls.Add(this.lblStartRange);
            this.panel1.Controls.Add(this.SSIDcomboBox);
            this.panel1.Controls.Add(this.GatewaycomboBox);
            this.panel1.Controls.Add(this.txtWifiPassword);
            this.panel1.Location = new System.Drawing.Point(0, 47);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1180, 607);
            this.panel1.TabIndex = 292;
            // 
            // CameraListdataGridView
            // 
            this.CameraListdataGridView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.CameraListdataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.CameraListdataGridView.Location = new System.Drawing.Point(3, 308);
            this.CameraListdataGridView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.CameraListdataGridView.Name = "CameraListdataGridView";
            this.CameraListdataGridView.RowHeadersVisible = false;
            this.CameraListdataGridView.RowHeadersWidth = 51;
            this.CameraListdataGridView.RowTemplate.Height = 24;
            this.CameraListdataGridView.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.CameraListdataGridView.Size = new System.Drawing.Size(1174, 231);
            this.CameraListdataGridView.StateCommon.Background.Color1 = System.Drawing.SystemColors.ControlLight;
            this.CameraListdataGridView.StateCommon.Background.Color2 = System.Drawing.Color.White;
            this.CameraListdataGridView.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.CameraListdataGridView.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.CameraListdataGridView.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.CameraListdataGridView.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.CameraListdataGridView.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.CameraListdataGridView.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.CameraListdataGridView.TabIndex = 293;
            // 
            // kryptonPanel2
            // 
            this.kryptonPanel2.Controls.Add(this.lblHeaderGenIPResult);
            this.kryptonPanel2.Controls.Add(this.kryptonLabel2);
            this.kryptonPanel2.Location = new System.Drawing.Point(0, 262);
            this.kryptonPanel2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel2.Name = "kryptonPanel2";
            this.kryptonPanel2.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel2.Size = new System.Drawing.Size(1180, 43);
            this.kryptonPanel2.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.TabIndex = 292;
            // 
            // lblHeaderGenIPResult
            // 
            this.lblHeaderGenIPResult.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderGenIPResult.Location = new System.Drawing.Point(11, 7);
            this.lblHeaderGenIPResult.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderGenIPResult.Name = "lblHeaderGenIPResult";
            this.lblHeaderGenIPResult.Size = new System.Drawing.Size(206, 28);
            this.lblHeaderGenIPResult.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderGenIPResult.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderGenIPResult.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderGenIPResult.TabIndex = 59;
            this.lblHeaderGenIPResult.Values.Text = "Generated IP Result";
            // 
            // kryptonLabel2
            // 
            this.kryptonLabel2.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel2.Name = "kryptonLabel2";
            this.kryptonLabel2.Size = new System.Drawing.Size(48, 24);
            this.kryptonLabel2.TabIndex = 0;
            // 
            // P3000SetupIPForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1180, 657);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.kryptonPanel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "P3000SetupIPForm";
            this.Text = "P3000 SetupIP - Aegent VMS";
            this.Load += new System.EventHandler(this.P3000SetupIPForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.GatewaycomboBox)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.SSIDcomboBox)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.CameraListdataGridView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).EndInit();
            this.kryptonPanel2.ResumeLayout(false);
            this.kryptonPanel2.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtStartIP;
        private System.Windows.Forms.Label lblStartRange;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox GatewaycomboBox;
        private System.Windows.Forms.Label lblGateway;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderSetupIP;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtWifiPassword;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox SSIDcomboBox;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSubmit;
        private System.Windows.Forms.Label lblWiFiPwd;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtEndIP;
        private System.Windows.Forms.Label lblEndRange;
        private System.Windows.Forms.Label lblAvilSSID;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnGenerateIP;
        private System.Windows.Forms.Panel panel1;
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView CameraListdataGridView;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel2;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderGenIPResult;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel2;
    }
}