namespace AegentVMS
{
    partial class FormP3000Setup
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormP3000Setup));
            this.panel1 = new System.Windows.Forms.Panel();
            this.DeviceprogressBar = new System.Windows.Forms.ProgressBar();
            this.CameradataGridView = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.Register = new System.Windows.Forms.DataGridViewImageColumn();
            this.Edit = new System.Windows.Forms.DataGridViewImageColumn();
            this.FiltercomboBox = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.kryptonPanel2 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderP3000Setup = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.lblDeviceFilter = new System.Windows.Forms.Label();
            this.lblConnectedDevice = new System.Windows.Forms.Label();
            this.btnSetWIFIIP = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.TimeoutComboBox = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.lblTimeout = new System.Windows.Forms.Label();
            this.btnRefresh = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnFeature = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.dataGridViewImageColumn1 = new System.Windows.Forms.DataGridViewImageColumn();
            this.dataGridViewImageColumn2 = new System.Windows.Forms.DataGridViewImageColumn();
            this.dataGridViewImageColumn4 = new System.Windows.Forms.DataGridViewImageColumn();
            this.dataGridViewImageColumn3 = new System.Windows.Forms.DataGridViewImageColumn();
            this.btnSetupQR = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.panel2 = new System.Windows.Forms.Panel();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.CameradataGridView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.FiltercomboBox)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).BeginInit();
            this.kryptonPanel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.TimeoutComboBox)).BeginInit();
            this.panel2.SuspendLayout();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.DeviceprogressBar);
            this.panel1.Controls.Add(this.CameradataGridView);
            this.panel1.Location = new System.Drawing.Point(7, 95);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1712, 484);
            this.panel1.TabIndex = 80;
            // 
            // DeviceprogressBar
            // 
            this.DeviceprogressBar.Location = new System.Drawing.Point(602, 261);
            this.DeviceprogressBar.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.DeviceprogressBar.Name = "DeviceprogressBar";
            this.DeviceprogressBar.Size = new System.Drawing.Size(403, 50);
            this.DeviceprogressBar.Style = System.Windows.Forms.ProgressBarStyle.Marquee;
            this.DeviceprogressBar.TabIndex = 60;
            // 
            // CameradataGridView
            // 
            this.CameradataGridView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.CameradataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.CameradataGridView.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Register,
            this.Edit});
            this.CameradataGridView.Location = new System.Drawing.Point(0, 0);
            this.CameradataGridView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.CameradataGridView.Name = "CameradataGridView";
            this.CameradataGridView.RowHeadersVisible = false;
            this.CameradataGridView.RowHeadersWidth = 51;
            this.CameradataGridView.RowTemplate.Height = 24;
            this.CameradataGridView.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.CameradataGridView.Size = new System.Drawing.Size(1700, 474);
            this.CameradataGridView.StateCommon.Background.Color1 = System.Drawing.Color.White;
            this.CameradataGridView.StateCommon.Background.Color2 = System.Drawing.Color.White;
            this.CameradataGridView.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.CameradataGridView.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.CameradataGridView.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.CameradataGridView.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.CameradataGridView.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.CameradataGridView.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.CameradataGridView.TabIndex = 59;
            this.CameradataGridView.CellContentDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.CameradataGridView_CellContentDoubleClick);
            // 
            // Register
            // 
            this.Register.HeaderText = "Register";
            this.Register.Image = global::AegentVMS.Properties.Resources.device;
            this.Register.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.Register.MinimumWidth = 6;
            this.Register.Name = "Register";
            this.Register.Width = 80;
            // 
            // Edit
            // 
            this.Edit.HeaderText = "Edit";
            this.Edit.Image = global::AegentVMS.Properties.Resources.icons8_edit_30;
            this.Edit.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.Edit.MinimumWidth = 6;
            this.Edit.Name = "Edit";
            this.Edit.Width = 50;
            // 
            // FiltercomboBox
            // 
            this.FiltercomboBox.DropDownWidth = 200;
            this.FiltercomboBox.Location = new System.Drawing.Point(1248, 22);
            this.FiltercomboBox.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.FiltercomboBox.MaximumSize = new System.Drawing.Size(400, 42);
            this.FiltercomboBox.MinimumSize = new System.Drawing.Size(100, 42);
            this.FiltercomboBox.Name = "FiltercomboBox";
            this.FiltercomboBox.Size = new System.Drawing.Size(237, 42);
            this.FiltercomboBox.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.FiltercomboBox.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.FiltercomboBox.StateCommon.ComboBox.Border.Rounding = 0;
            this.FiltercomboBox.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.FiltercomboBox.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.FiltercomboBox.TabIndex = 3;
            this.FiltercomboBox.SelectedIndexChanged += new System.EventHandler(this.FiltercomboBox_SelectedIndexChanged);
            // 
            // kryptonPanel2
            // 
            this.kryptonPanel2.Controls.Add(this.lblHeaderP3000Setup);
            this.kryptonPanel2.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel2.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel2.Name = "kryptonPanel2";
            this.kryptonPanel2.Size = new System.Drawing.Size(1710, 50);
            this.kryptonPanel2.StateNormal.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.StateNormal.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.TabIndex = 60;
            // 
            // lblHeaderP3000Setup
            // 
            this.lblHeaderP3000Setup.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderP3000Setup.Location = new System.Drawing.Point(14, 5);
            this.lblHeaderP3000Setup.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderP3000Setup.Name = "lblHeaderP3000Setup";
            this.lblHeaderP3000Setup.Size = new System.Drawing.Size(233, 28);
            this.lblHeaderP3000Setup.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderP3000Setup.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderP3000Setup.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderP3000Setup.TabIndex = 59;
            this.lblHeaderP3000Setup.Values.Text = "P3000 / BOLD Settings";
            // 
            // lblDeviceFilter
            // 
            this.lblDeviceFilter.AutoSize = true;
            this.lblDeviceFilter.BackColor = System.Drawing.Color.Transparent;
            this.lblDeviceFilter.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDeviceFilter.Location = new System.Drawing.Point(1109, 35);
            this.lblDeviceFilter.Name = "lblDeviceFilter";
            this.lblDeviceFilter.Size = new System.Drawing.Size(114, 20);
            this.lblDeviceFilter.TabIndex = 69;
            this.lblDeviceFilter.Text = "Device Filter :";
            // 
            // lblConnectedDevice
            // 
            this.lblConnectedDevice.AutoSize = true;
            this.lblConnectedDevice.BackColor = System.Drawing.Color.Transparent;
            this.lblConnectedDevice.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblConnectedDevice.Location = new System.Drawing.Point(3, 37);
            this.lblConnectedDevice.Name = "lblConnectedDevice";
            this.lblConnectedDevice.Size = new System.Drawing.Size(217, 20);
            this.lblConnectedDevice.TabIndex = 43;
            this.lblConnectedDevice.Text = "List of Connected Devices :";
            // 
            // btnSetWIFIIP
            // 
            this.btnSetWIFIIP.Location = new System.Drawing.Point(575, 598);
            this.btnSetWIFIIP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSetWIFIIP.Name = "btnSetWIFIIP";
            this.btnSetWIFIIP.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.Size = new System.Drawing.Size(276, 47);
            this.btnSetWIFIIP.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSetWIFIIP.StateCommon.Border.Rounding = 5;
            this.btnSetWIFIIP.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSetWIFIIP.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSetWIFIIP.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetWIFIIP.TabIndex = 5;
            this.btnSetWIFIIP.Values.Text = "Setup WIFI  && IP Address";
            this.btnSetWIFIIP.Click += new System.EventHandler(this.btnSetWIFIIP_Click);
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(1297, 598);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(168, 47);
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
            this.btnCancel.TabIndex = 7;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.kryptonPanel2);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(1710, 50);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.WhiteSmoke;
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 78;
            // 
            // TimeoutComboBox
            // 
            this.TimeoutComboBox.DropDownHeight = 100;
            this.TimeoutComboBox.DropDownWidth = 50;
            this.TimeoutComboBox.Items.AddRange(new object[] {
            "100",
            "200",
            "300",
            "400",
            "500"});
            this.TimeoutComboBox.Location = new System.Drawing.Point(612, 30);
            this.TimeoutComboBox.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.TimeoutComboBox.MinimumSize = new System.Drawing.Size(0, 40);
            this.TimeoutComboBox.Name = "TimeoutComboBox";
            this.TimeoutComboBox.Size = new System.Drawing.Size(84, 40);
            this.TimeoutComboBox.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.TimeoutComboBox.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.TimeoutComboBox.StateCommon.ComboBox.Border.Rounding = 0;
            this.TimeoutComboBox.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.TimeoutComboBox.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.TimeoutComboBox.TabIndex = 1;
            // 
            // lblTimeout
            // 
            this.lblTimeout.AutoSize = true;
            this.lblTimeout.BackColor = System.Drawing.Color.Transparent;
            this.lblTimeout.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimeout.Location = new System.Drawing.Point(351, 36);
            this.lblTimeout.Name = "lblTimeout";
            this.lblTimeout.Size = new System.Drawing.Size(209, 20);
            this.lblTimeout.TabIndex = 84;
            this.lblTimeout.Text = "Timeout (in MilliSeconds) :";
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(781, 23);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.Size = new System.Drawing.Size(279, 41);
            this.btnRefresh.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnRefresh.StateCommon.Border.Rounding = 5;
            this.btnRefresh.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnRefresh.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnRefresh.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnRefresh.TabIndex = 2;
            this.btnRefresh.Values.Text = "Refresh Devices";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // btnFeature
            // 
            this.btnFeature.Location = new System.Drawing.Point(934, 598);
            this.btnFeature.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnFeature.Name = "btnFeature";
            this.btnFeature.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.Size = new System.Drawing.Size(279, 47);
            this.btnFeature.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnFeature.StateCommon.Border.Rounding = 5;
            this.btnFeature.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnFeature.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnFeature.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFeature.TabIndex = 6;
            this.btnFeature.Values.Text = "Setup Feature";
            this.btnFeature.Click += new System.EventHandler(this.btnFeature_Click);
            // 
            // dataGridViewImageColumn1
            // 
            this.dataGridViewImageColumn1.HeaderText = "Play";
            this.dataGridViewImageColumn1.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn1.Image")));
            this.dataGridViewImageColumn1.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn1.MinimumWidth = 6;
            this.dataGridViewImageColumn1.Name = "dataGridViewImageColumn1";
            this.dataGridViewImageColumn1.Width = 50;
            // 
            // dataGridViewImageColumn2
            // 
            this.dataGridViewImageColumn2.HeaderText = "Edit";
            this.dataGridViewImageColumn2.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn2.Image")));
            this.dataGridViewImageColumn2.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn2.MinimumWidth = 6;
            this.dataGridViewImageColumn2.Name = "dataGridViewImageColumn2";
            this.dataGridViewImageColumn2.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.dataGridViewImageColumn2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.dataGridViewImageColumn2.Width = 50;
            // 
            // dataGridViewImageColumn4
            // 
            this.dataGridViewImageColumn4.HeaderText = "ReserveVideo";
            this.dataGridViewImageColumn4.Image = global::AegentVMS.Properties.Resources.icons8_edit_30;
            this.dataGridViewImageColumn4.MinimumWidth = 6;
            this.dataGridViewImageColumn4.Name = "dataGridViewImageColumn4";
            this.dataGridViewImageColumn4.Width = 125;
            // 
            // dataGridViewImageColumn3
            // 
            this.dataGridViewImageColumn3.HeaderText = "Notes";
            this.dataGridViewImageColumn3.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn3.Image")));
            this.dataGridViewImageColumn3.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn3.MinimumWidth = 6;
            this.dataGridViewImageColumn3.Name = "dataGridViewImageColumn3";
            this.dataGridViewImageColumn3.Width = 50;
            // 
            // btnSetupQR
            // 
            this.btnSetupQR.Location = new System.Drawing.Point(212, 598);
            this.btnSetupQR.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSetupQR.Name = "btnSetupQR";
            this.btnSetupQR.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.Size = new System.Drawing.Size(279, 47);
            this.btnSetupQR.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSetupQR.StateCommon.Border.Rounding = 5;
            this.btnSetupQR.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSetupQR.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSetupQR.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSetupQR.TabIndex = 4;
            this.btnSetupQR.Values.Text = "QR Setup";
            this.btnSetupQR.Click += new System.EventHandler(this.btnSetupQR_Click);
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.lblConnectedDevice);
            this.panel2.Controls.Add(this.TimeoutComboBox);
            this.panel2.Controls.Add(this.btnCancel);
            this.panel2.Controls.Add(this.btnSetupQR);
            this.panel2.Controls.Add(this.lblDeviceFilter);
            this.panel2.Controls.Add(this.lblTimeout);
            this.panel2.Controls.Add(this.btnSetWIFIIP);
            this.panel2.Controls.Add(this.btnFeature);
            this.panel2.Controls.Add(this.FiltercomboBox);
            this.panel2.Controls.Add(this.btnRefresh);
            this.panel2.Controls.Add(this.panel1);
            this.panel2.Location = new System.Drawing.Point(0, 55);
            this.panel2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1734, 662);
            this.panel2.TabIndex = 85;
            // 
            // FormP3000Setup
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1710, 746);
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.kryptonPanel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormP3000Setup";
            this.Text = "P3000Setup - Aegent VMS";
            this.Load += new System.EventHandler(this.P3000Setup_Load);
            this.panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.CameradataGridView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.FiltercomboBox)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).EndInit();
            this.kryptonPanel2.ResumeLayout(false);
            this.kryptonPanel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.TimeoutComboBox)).EndInit();
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.Panel panel1;
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView CameradataGridView;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox FiltercomboBox;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel2;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderP3000Setup;
        private System.Windows.Forms.Label lblDeviceFilter;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn4;
        private System.Windows.Forms.Label lblConnectedDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSetWIFIIP;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn2;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn1;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn3;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnFeature;
        private System.Windows.Forms.ProgressBar DeviceprogressBar;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSetupQR;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnRefresh;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox TimeoutComboBox;
        private System.Windows.Forms.Label lblTimeout;
        private System.Windows.Forms.DataGridViewImageColumn Register;
        private System.Windows.Forms.DataGridViewImageColumn Edit;
        private System.Windows.Forms.Panel panel2;
    }
}