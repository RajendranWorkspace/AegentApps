namespace AegentVMS
{
    partial class SearchDevice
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SearchDevice));
            this.DeviceGridview = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.Receive = new System.Windows.Forms.DataGridViewImageColumn();
            this.btnFirst = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnPrev = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnNext = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnLast = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.kryptonPanel2 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderSearchDevice = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.cbStatus = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.dtpEndDate = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.txtInternalNo = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnIssueDevice = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnSearch = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblIssueTo = new System.Windows.Forms.Label();
            this.dtpStartDate = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.lblIssueFrom = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.lblInternalID = new System.Windows.Forms.Label();
            this.txtDeviceName = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblDeviceName = new System.Windows.Forms.Label();
            this.lblPageInfo = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.panel1 = new System.Windows.Forms.Panel();
            this.lblPageof = new System.Windows.Forms.Label();
            this.lblPageDesc = new System.Windows.Forms.Label();
            this.panel2 = new System.Windows.Forms.Panel();
            this.panel3 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.DeviceGridview)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).BeginInit();
            this.kryptonPanel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbStatus)).BeginInit();
            this.panel1.SuspendLayout();
            this.panel2.SuspendLayout();
            this.panel3.SuspendLayout();
            this.SuspendLayout();
            // 
            // DeviceGridview
            // 
            this.DeviceGridview.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.DeviceGridview.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.DeviceGridview.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Receive});
            this.DeviceGridview.Location = new System.Drawing.Point(3, 4);
            this.DeviceGridview.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.DeviceGridview.Name = "DeviceGridview";
            this.DeviceGridview.RowHeadersVisible = false;
            this.DeviceGridview.RowHeadersWidth = 51;
            this.DeviceGridview.RowTemplate.Height = 24;
            this.DeviceGridview.Size = new System.Drawing.Size(1772, 538);
            this.DeviceGridview.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.DeviceGridview.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.DeviceGridview.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.DeviceGridview.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.DeviceGridview.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.DeviceGridview.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.DeviceGridview.StateNormal.Background.Color1 = System.Drawing.Color.White;
            this.DeviceGridview.StateNormal.Background.Color2 = System.Drawing.Color.White;
            this.DeviceGridview.TabIndex = 9;
            this.DeviceGridview.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DeviceGridview_CellContentClick);
            this.DeviceGridview.DataBindingComplete += new System.Windows.Forms.DataGridViewBindingCompleteEventHandler(this.DeviceGridview_DataBindingComplete);
            // 
            // Receive
            // 
            this.Receive.HeaderText = "Receive Device";
            this.Receive.Image = ((System.Drawing.Image)(resources.GetObject("Receive.Image")));
            this.Receive.MinimumWidth = 6;
            this.Receive.Name = "Receive";
            this.Receive.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.Receive.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.Receive.ToolTipText = "Receive Device";
            this.Receive.Width = 150;
            // 
            // btnFirst
            // 
            this.btnFirst.Location = new System.Drawing.Point(65, 2);
            this.btnFirst.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnFirst.Name = "btnFirst";
            this.btnFirst.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.Size = new System.Drawing.Size(206, 59);
            this.btnFirst.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnFirst.StateCommon.Border.Rounding = 5;
            this.btnFirst.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnFirst.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnFirst.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.TabIndex = 10;
            this.btnFirst.Values.Text = "First Page";
            this.btnFirst.Visible = false;
            this.btnFirst.Click += new System.EventHandler(this.btnFirst_Click);
            // 
            // btnPrev
            // 
            this.btnPrev.Location = new System.Drawing.Point(290, 2);
            this.btnPrev.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPrev.Name = "btnPrev";
            this.btnPrev.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.Size = new System.Drawing.Size(119, 59);
            this.btnPrev.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnPrev.StateCommon.Border.Rounding = 5;
            this.btnPrev.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnPrev.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPrev.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPrev.TabIndex = 11;
            this.btnPrev.Values.Text = "Prev";
            this.btnPrev.Visible = false;
            this.btnPrev.Click += new System.EventHandler(this.btnPrev_Click);
            // 
            // btnNext
            // 
            this.btnNext.Location = new System.Drawing.Point(728, 2);
            this.btnNext.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnNext.Name = "btnNext";
            this.btnNext.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.Size = new System.Drawing.Size(125, 59);
            this.btnNext.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnNext.StateCommon.Border.Rounding = 5;
            this.btnNext.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnNext.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnNext.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnNext.TabIndex = 12;
            this.btnNext.Values.Text = "Next";
            this.btnNext.Visible = false;
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);
            // 
            // btnLast
            // 
            this.btnLast.Location = new System.Drawing.Point(860, 2);
            this.btnLast.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnLast.Name = "btnLast";
            this.btnLast.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.Size = new System.Drawing.Size(201, 59);
            this.btnLast.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnLast.StateCommon.Border.Rounding = 5;
            this.btnLast.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnLast.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnLast.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.TabIndex = 13;
            this.btnLast.Values.Text = "Last Page";
            this.btnLast.Visible = false;
            this.btnLast.Click += new System.EventHandler(this.btnLast_Click);
            // 
            // kryptonPanel2
            // 
            this.kryptonPanel2.Controls.Add(this.kryptonPanel1);
            this.kryptonPanel2.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel2.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel2.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.kryptonPanel2.Name = "kryptonPanel2";
            this.kryptonPanel2.Size = new System.Drawing.Size(2037, 55);
            this.kryptonPanel2.StateCommon.Color1 = System.Drawing.Color.WhiteSmoke;
            this.kryptonPanel2.StateCommon.Color2 = System.Drawing.Color.WhiteSmoke;
            this.kryptonPanel2.TabIndex = 79;
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderSearchDevice);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(2037, 54);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 58;
            // 
            // lblHeaderSearchDevice
            // 
            this.lblHeaderSearchDevice.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderSearchDevice.Location = new System.Drawing.Point(12, 9);
            this.lblHeaderSearchDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderSearchDevice.Name = "lblHeaderSearchDevice";
            this.lblHeaderSearchDevice.Size = new System.Drawing.Size(181, 33);
            this.lblHeaderSearchDevice.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderSearchDevice.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderSearchDevice.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderSearchDevice.TabIndex = 59;
            this.lblHeaderSearchDevice.Values.Text = "Search Device";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // cbStatus
            // 
            this.cbStatus.DropDownWidth = 200;
            this.cbStatus.Location = new System.Drawing.Point(567, 56);
            this.cbStatus.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbStatus.MaxDropDownItems = 10;
            this.cbStatus.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbStatus.Name = "cbStatus";
            this.cbStatus.Size = new System.Drawing.Size(267, 40);
            this.cbStatus.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbStatus.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbStatus.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbStatus.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbStatus.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbStatus.TabIndex = 3;
            // 
            // dtpEndDate
            // 
            this.dtpEndDate.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.dtpEndDate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpEndDate.Location = new System.Drawing.Point(1197, 56);
            this.dtpEndDate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.dtpEndDate.MaximumSize = new System.Drawing.Size(450, 40);
            this.dtpEndDate.MinimumSize = new System.Drawing.Size(267, 30);
            this.dtpEndDate.Name = "dtpEndDate";
            this.dtpEndDate.Size = new System.Drawing.Size(267, 40);
            this.dtpEndDate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.dtpEndDate.StateCommon.Border.Rounding = 0;
            this.dtpEndDate.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.dtpEndDate.TabIndex = 5;
            // 
            // txtInternalNo
            // 
            this.txtInternalNo.Location = new System.Drawing.Point(319, 56);
            this.txtInternalNo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtInternalNo.Name = "txtInternalNo";
            this.txtInternalNo.Size = new System.Drawing.Size(198, 46);
            this.txtInternalNo.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtInternalNo.StateActive.Border.Rounding = 0;
            this.txtInternalNo.StateActive.Border.Width = 1;
            this.txtInternalNo.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtInternalNo.TabIndex = 2;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(1841, 46);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(144, 50);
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
            this.btnCancel.TabIndex = 8;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnIssueDevice
            // 
            this.btnIssueDevice.Location = new System.Drawing.Point(1642, 46);
            this.btnIssueDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnIssueDevice.Name = "btnIssueDevice";
            this.btnIssueDevice.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.Size = new System.Drawing.Size(180, 50);
            this.btnIssueDevice.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnIssueDevice.StateCommon.Border.Rounding = 5;
            this.btnIssueDevice.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnIssueDevice.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnIssueDevice.StateDisabled.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateDisabled.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateTracking.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.StateTracking.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnIssueDevice.TabIndex = 7;
            this.btnIssueDevice.Values.Text = "Issue Device";
            this.btnIssueDevice.Click += new System.EventHandler(this.btnIssueDevice_Click);
            // 
            // btnSearch
            // 
            this.btnSearch.Location = new System.Drawing.Point(1494, 46);
            this.btnSearch.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.Size = new System.Drawing.Size(129, 50);
            this.btnSearch.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSearch.StateCommon.Border.Rounding = 5;
            this.btnSearch.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSearch.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSearch.TabIndex = 6;
            this.btnSearch.Values.Text = "Search";
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);
            // 
            // lblIssueTo
            // 
            this.lblIssueTo.AutoSize = true;
            this.lblIssueTo.BackColor = System.Drawing.Color.Transparent;
            this.lblIssueTo.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblIssueTo.Location = new System.Drawing.Point(1192, 18);
            this.lblIssueTo.Name = "lblIssueTo";
            this.lblIssueTo.Size = new System.Drawing.Size(94, 25);
            this.lblIssueTo.TabIndex = 47;
            this.lblIssueTo.Text = "Issue To";
            // 
            // dtpStartDate
            // 
            this.dtpStartDate.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.dtpStartDate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpStartDate.Location = new System.Drawing.Point(890, 56);
            this.dtpStartDate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.dtpStartDate.MaximumSize = new System.Drawing.Size(450, 40);
            this.dtpStartDate.MinimumSize = new System.Drawing.Size(267, 30);
            this.dtpStartDate.Name = "dtpStartDate";
            this.dtpStartDate.Size = new System.Drawing.Size(267, 40);
            this.dtpStartDate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.dtpStartDate.StateCommon.Border.Rounding = 0;
            this.dtpStartDate.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.dtpStartDate.TabIndex = 4;
            // 
            // lblIssueFrom
            // 
            this.lblIssueFrom.AutoSize = true;
            this.lblIssueFrom.BackColor = System.Drawing.Color.Transparent;
            this.lblIssueFrom.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblIssueFrom.Location = new System.Drawing.Point(885, 18);
            this.lblIssueFrom.Name = "lblIssueFrom";
            this.lblIssueFrom.Size = new System.Drawing.Size(118, 25);
            this.lblIssueFrom.TabIndex = 46;
            this.lblIssueFrom.Text = "Issue From";
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.BackColor = System.Drawing.Color.Transparent;
            this.lblStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatus.Location = new System.Drawing.Point(562, 18);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(73, 25);
            this.lblStatus.TabIndex = 45;
            this.lblStatus.Text = "Status";
            // 
            // lblInternalID
            // 
            this.lblInternalID.AutoSize = true;
            this.lblInternalID.BackColor = System.Drawing.Color.Transparent;
            this.lblInternalID.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblInternalID.Location = new System.Drawing.Point(315, 18);
            this.lblInternalID.Name = "lblInternalID";
            this.lblInternalID.Size = new System.Drawing.Size(109, 25);
            this.lblInternalID.TabIndex = 44;
            this.lblInternalID.Text = "Internal ID";
            // 
            // txtDeviceName
            // 
            this.txtDeviceName.Location = new System.Drawing.Point(23, 56);
            this.txtDeviceName.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtDeviceName.Name = "txtDeviceName";
            this.txtDeviceName.Size = new System.Drawing.Size(222, 46);
            this.txtDeviceName.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtDeviceName.StateActive.Border.Rounding = 0;
            this.txtDeviceName.StateActive.Border.Width = 1;
            this.txtDeviceName.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtDeviceName.TabIndex = 1;
            // 
            // lblDeviceName
            // 
            this.lblDeviceName.AutoSize = true;
            this.lblDeviceName.BackColor = System.Drawing.Color.Transparent;
            this.lblDeviceName.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDeviceName.Location = new System.Drawing.Point(23, 18);
            this.lblDeviceName.Name = "lblDeviceName";
            this.lblDeviceName.Size = new System.Drawing.Size(140, 25);
            this.lblDeviceName.TabIndex = 43;
            this.lblDeviceName.Text = "Device Name";
            // 
            // lblPageInfo
            // 
            this.lblPageInfo.Location = new System.Drawing.Point(478, 21);
            this.lblPageInfo.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.Size = new System.Drawing.Size(120, 29);
            this.lblPageInfo.TabIndex = 80;
            this.lblPageInfo.Values.Text = "page  1 of 10";
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblPageof);
            this.panel1.Controls.Add(this.lblPageDesc);
            this.panel1.Controls.Add(this.btnNext);
            this.panel1.Controls.Add(this.lblPageInfo);
            this.panel1.Controls.Add(this.btnFirst);
            this.panel1.Controls.Add(this.btnPrev);
            this.panel1.Controls.Add(this.btnLast);
            this.panel1.Location = new System.Drawing.Point(343, 684);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1087, 74);
            this.panel1.TabIndex = 81;
            // 
            // lblPageof
            // 
            this.lblPageof.AutoSize = true;
            this.lblPageof.Location = new System.Drawing.Point(38, 41);
            this.lblPageof.Name = "lblPageof";
            this.lblPageof.Size = new System.Drawing.Size(23, 20);
            this.lblPageof.TabIndex = 83;
            this.lblPageof.Text = "of";
            // 
            // lblPageDesc
            // 
            this.lblPageDesc.AutoSize = true;
            this.lblPageDesc.Location = new System.Drawing.Point(14, 21);
            this.lblPageDesc.Name = "lblPageDesc";
            this.lblPageDesc.Size = new System.Drawing.Size(46, 20);
            this.lblPageDesc.TabIndex = 81;
            this.lblPageDesc.Text = "Page";
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.DeviceGridview);
            this.panel2.Location = new System.Drawing.Point(14, 119);
            this.panel2.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1859, 544);
            this.panel2.TabIndex = 82;
            // 
            // panel3
            // 
            this.panel3.Controls.Add(this.lblDeviceName);
            this.panel3.Controls.Add(this.panel1);
            this.panel3.Controls.Add(this.panel2);
            this.panel3.Controls.Add(this.dtpStartDate);
            this.panel3.Controls.Add(this.cbStatus);
            this.panel3.Controls.Add(this.lblIssueFrom);
            this.panel3.Controls.Add(this.lblIssueTo);
            this.panel3.Controls.Add(this.dtpEndDate);
            this.panel3.Controls.Add(this.lblStatus);
            this.panel3.Controls.Add(this.btnSearch);
            this.panel3.Controls.Add(this.txtInternalNo);
            this.panel3.Controls.Add(this.lblInternalID);
            this.panel3.Controls.Add(this.btnIssueDevice);
            this.panel3.Controls.Add(this.btnCancel);
            this.panel3.Controls.Add(this.txtDeviceName);
            this.panel3.Location = new System.Drawing.Point(0, 62);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(2024, 780);
            this.panel3.TabIndex = 83;
            // 
            // SearchDevice
            // 
            this.AcceptButton = this.btnSearch;
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(2037, 862);
            this.Controls.Add(this.panel3);
            this.Controls.Add(this.kryptonPanel2);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SearchDevice";
            this.Text = "Search Device - Aegent  VMS";
            this.Load += new System.EventHandler(this.SearchDevice_Load);
            ((System.ComponentModel.ISupportInitialize)(this.DeviceGridview)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).EndInit();
            this.kryptonPanel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbStatus)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.panel2.ResumeLayout(false);
            this.panel3.ResumeLayout(false);
            this.panel3.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView DeviceGridview;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnFirst;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnPrev;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnNext;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnLast;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel2;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbStatus;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker dtpEndDate;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtInternalNo;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnIssueDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSearch;
        private System.Windows.Forms.Label lblIssueTo;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker dtpStartDate;
        private System.Windows.Forms.Label lblIssueFrom;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Label lblInternalID;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtDeviceName;
        private System.Windows.Forms.Label lblDeviceName;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderSearchDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblPageInfo;
        private System.Windows.Forms.DataGridViewImageColumn Receive;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.Label lblPageof;
        private System.Windows.Forms.Label lblPageDesc;
        private System.Windows.Forms.Panel panel3;
    }
}