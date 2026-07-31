namespace AegentVMS
{
    partial class SearchReserveVideo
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SearchReserveVideo));
            this.ReserveGridView = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.Action = new System.Windows.Forms.DataGridViewImageColumn();
            this.Edit = new System.Windows.Forms.DataGridViewImageColumn();
            this.Document = new System.Windows.Forms.DataGridViewImageColumn();
            this.Note = new System.Windows.Forms.DataGridViewImageColumn();
            this.Download = new System.Windows.Forms.DataGridViewImageColumn();
            this.kryptonPanel2 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderSearchReserveVideo = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.btnAddReserve = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.txtReserveGroup = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.cbCategory = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.txtCustomField3 = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblCustomField3 = new System.Windows.Forms.Label();
            this.txtCustomField2 = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblCustomField2 = new System.Windows.Forms.Label();
            this.txtCustomField1 = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblCustomField1 = new System.Windows.Forms.Label();
            this.txtLocation = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblLocation = new System.Windows.Forms.Label();
            this.lblCategory = new System.Windows.Forms.Label();
            this.lblGroupName = new System.Windows.Forms.Label();
            this.dtpToResDate = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.lblCreateTo = new System.Windows.Forms.Label();
            this.txtReferenceNo = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblRef = new System.Windows.Forms.Label();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnSearch = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.cbDevice = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.txtReason = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.dtpFromResDate = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.lblCreateFrom = new System.Windows.Forms.Label();
            this.lblReason = new System.Windows.Forms.Label();
            this.lblDevice = new System.Windows.Forms.Label();
            this.dataGridViewImageColumn1 = new System.Windows.Forms.DataGridViewImageColumn();
            this.dataGridViewImageColumn2 = new System.Windows.Forms.DataGridViewImageColumn();
            this.dataGridViewImageColumn3 = new System.Windows.Forms.DataGridViewImageColumn();
            this.dataGridViewImageColumn4 = new System.Windows.Forms.DataGridViewImageColumn();
            this.panel2 = new System.Windows.Forms.Panel();
            this.btnNext = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnLast = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnFirst = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblPageInfo = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.btnPrev = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.panel1 = new System.Windows.Forms.Panel();
            this.lblPageDesc = new System.Windows.Forms.Label();
            this.lblPageof = new System.Windows.Forms.Label();
            this.panel3 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.ReserveGridView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).BeginInit();
            this.kryptonPanel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbCategory)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.cbDevice)).BeginInit();
            this.panel2.SuspendLayout();
            this.panel1.SuspendLayout();
            this.panel3.SuspendLayout();
            this.SuspendLayout();
            // 
            // ReserveGridView
            // 
            this.ReserveGridView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.ReserveGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.ReserveGridView.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Action,
            this.Edit,
            this.Document,
            this.Note,
            this.Download});
            this.ReserveGridView.Location = new System.Drawing.Point(12, 18);
            this.ReserveGridView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.ReserveGridView.Name = "ReserveGridView";
            this.ReserveGridView.RowHeadersVisible = false;
            this.ReserveGridView.RowHeadersWidth = 51;
            this.ReserveGridView.RowTemplate.Height = 24;
            this.ReserveGridView.Size = new System.Drawing.Size(2022, 469);
            this.ReserveGridView.StateCommon.Background.Color1 = System.Drawing.Color.White;
            this.ReserveGridView.StateCommon.Background.Color2 = System.Drawing.Color.White;
            this.ReserveGridView.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.ReserveGridView.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.ReserveGridView.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.ReserveGridView.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.ReserveGridView.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.ReserveGridView.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.ReserveGridView.TabIndex = 15;
            this.ReserveGridView.CellContentDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.VideoGridView_CellContentDoubleClick);
            // 
            // Action
            // 
            this.Action.HeaderText = "Action";
            this.Action.Image = ((System.Drawing.Image)(resources.GetObject("Action.Image")));
            this.Action.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.Action.MinimumWidth = 6;
            this.Action.Name = "Action";
            this.Action.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.Action.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.Action.Width = 125;
            // 
            // Edit
            // 
            this.Edit.HeaderText = "Edit";
            this.Edit.Image = ((System.Drawing.Image)(resources.GetObject("Edit.Image")));
            this.Edit.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.Edit.MinimumWidth = 6;
            this.Edit.Name = "Edit";
            this.Edit.Width = 125;
            // 
            // Document
            // 
            this.Document.HeaderText = "Document";
            this.Document.Image = ((System.Drawing.Image)(resources.GetObject("Document.Image")));
            this.Document.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.Document.MinimumWidth = 6;
            this.Document.Name = "Document";
            this.Document.Width = 125;
            // 
            // Note
            // 
            this.Note.HeaderText = "Notes";
            this.Note.Image = ((System.Drawing.Image)(resources.GetObject("Note.Image")));
            this.Note.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.Note.MinimumWidth = 6;
            this.Note.Name = "Note";
            this.Note.Width = 70;
            // 
            // Download
            // 
            this.Download.HeaderText = "Download";
            this.Download.Image = ((System.Drawing.Image)(resources.GetObject("Download.Image")));
            this.Download.MinimumWidth = 6;
            this.Download.Name = "Download";
            this.Download.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.Download.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.Download.Width = 80;
            // 
            // kryptonPanel2
            // 
            this.kryptonPanel2.Controls.Add(this.kryptonPanel1);
            this.kryptonPanel2.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel2.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel2.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.kryptonPanel2.Name = "kryptonPanel2";
            this.kryptonPanel2.Size = new System.Drawing.Size(2113, 54);
            this.kryptonPanel2.StateCommon.Color1 = System.Drawing.Color.WhiteSmoke;
            this.kryptonPanel2.StateCommon.Color2 = System.Drawing.Color.WhiteSmoke;
            this.kryptonPanel2.TabIndex = 73;
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderSearchReserveVideo);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.Size = new System.Drawing.Size(2113, 51);
            this.kryptonPanel1.StateNormal.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateNormal.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 83;
            // 
            // lblHeaderSearchReserveVideo
            // 
            this.lblHeaderSearchReserveVideo.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderSearchReserveVideo.Location = new System.Drawing.Point(16, 6);
            this.lblHeaderSearchReserveVideo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderSearchReserveVideo.Name = "lblHeaderSearchReserveVideo";
            this.lblHeaderSearchReserveVideo.Size = new System.Drawing.Size(270, 33);
            this.lblHeaderSearchReserveVideo.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderSearchReserveVideo.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderSearchReserveVideo.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderSearchReserveVideo.TabIndex = 59;
            this.lblHeaderSearchReserveVideo.Values.Text = "Search Reserve Video";
            // 
            // btnAddReserve
            // 
            this.btnAddReserve.Location = new System.Drawing.Point(1871, 157);
            this.btnAddReserve.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnAddReserve.Name = "btnAddReserve";
            this.btnAddReserve.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.Size = new System.Drawing.Size(180, 56);
            this.btnAddReserve.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnAddReserve.StateCommon.Border.Rounding = 5;
            this.btnAddReserve.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnAddReserve.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddReserve.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddReserve.TabIndex = 14;
            this.btnAddReserve.Values.Text = "Add Reserve";
            this.btnAddReserve.Click += new System.EventHandler(this.btnAddReserve_Click);
            // 
            // txtReserveGroup
            // 
            this.txtReserveGroup.Location = new System.Drawing.Point(388, 56);
            this.txtReserveGroup.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtReserveGroup.Name = "txtReserveGroup";
            this.txtReserveGroup.Size = new System.Drawing.Size(273, 46);
            this.txtReserveGroup.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtReserveGroup.StateActive.Border.Rounding = 0;
            this.txtReserveGroup.StateActive.Border.Width = 1;
            this.txtReserveGroup.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtReserveGroup.TabIndex = 2;
            // 
            // cbCategory
            // 
            this.cbCategory.DropDownWidth = 250;
            this.cbCategory.Location = new System.Drawing.Point(17, 175);
            this.cbCategory.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbCategory.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbCategory.Name = "cbCategory";
            this.cbCategory.Size = new System.Drawing.Size(338, 40);
            this.cbCategory.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbCategory.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbCategory.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbCategory.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbCategory.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbCategory.TabIndex = 7;
            // 
            // txtCustomField3
            // 
            this.txtCustomField3.Location = new System.Drawing.Point(1301, 167);
            this.txtCustomField3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtCustomField3.Name = "txtCustomField3";
            this.txtCustomField3.Size = new System.Drawing.Size(265, 46);
            this.txtCustomField3.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtCustomField3.StateActive.Border.Rounding = 0;
            this.txtCustomField3.StateActive.Border.Width = 1;
            this.txtCustomField3.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtCustomField3.TabIndex = 11;
            // 
            // lblCustomField3
            // 
            this.lblCustomField3.AutoSize = true;
            this.lblCustomField3.BackColor = System.Drawing.Color.Transparent;
            this.lblCustomField3.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCustomField3.Location = new System.Drawing.Point(1296, 133);
            this.lblCustomField3.Name = "lblCustomField3";
            this.lblCustomField3.Size = new System.Drawing.Size(144, 25);
            this.lblCustomField3.TabIndex = 267;
            this.lblCustomField3.Text = "CustomField3";
            // 
            // txtCustomField2
            // 
            this.txtCustomField2.Location = new System.Drawing.Point(1005, 167);
            this.txtCustomField2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtCustomField2.Name = "txtCustomField2";
            this.txtCustomField2.Size = new System.Drawing.Size(281, 46);
            this.txtCustomField2.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtCustomField2.StateActive.Border.Rounding = 0;
            this.txtCustomField2.StateActive.Border.Width = 1;
            this.txtCustomField2.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtCustomField2.TabIndex = 10;
            // 
            // lblCustomField2
            // 
            this.lblCustomField2.AutoSize = true;
            this.lblCustomField2.BackColor = System.Drawing.Color.Transparent;
            this.lblCustomField2.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCustomField2.Location = new System.Drawing.Point(1000, 133);
            this.lblCustomField2.Name = "lblCustomField2";
            this.lblCustomField2.Size = new System.Drawing.Size(144, 25);
            this.lblCustomField2.TabIndex = 265;
            this.lblCustomField2.Text = "CustomField2";
            // 
            // txtCustomField1
            // 
            this.txtCustomField1.Location = new System.Drawing.Point(697, 175);
            this.txtCustomField1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtCustomField1.Name = "txtCustomField1";
            this.txtCustomField1.Size = new System.Drawing.Size(281, 46);
            this.txtCustomField1.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtCustomField1.StateActive.Border.Rounding = 0;
            this.txtCustomField1.StateActive.Border.Width = 1;
            this.txtCustomField1.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtCustomField1.TabIndex = 9;
            // 
            // lblCustomField1
            // 
            this.lblCustomField1.AutoSize = true;
            this.lblCustomField1.BackColor = System.Drawing.Color.Transparent;
            this.lblCustomField1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCustomField1.Location = new System.Drawing.Point(692, 133);
            this.lblCustomField1.Name = "lblCustomField1";
            this.lblCustomField1.Size = new System.Drawing.Size(144, 25);
            this.lblCustomField1.TabIndex = 263;
            this.lblCustomField1.Text = "CustomField1";
            // 
            // txtLocation
            // 
            this.txtLocation.Location = new System.Drawing.Point(393, 175);
            this.txtLocation.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtLocation.Name = "txtLocation";
            this.txtLocation.Size = new System.Drawing.Size(268, 46);
            this.txtLocation.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtLocation.StateActive.Border.Rounding = 0;
            this.txtLocation.StateActive.Border.Width = 1;
            this.txtLocation.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtLocation.TabIndex = 8;
            // 
            // lblLocation
            // 
            this.lblLocation.AutoSize = true;
            this.lblLocation.BackColor = System.Drawing.Color.Transparent;
            this.lblLocation.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblLocation.Location = new System.Drawing.Point(388, 133);
            this.lblLocation.Name = "lblLocation";
            this.lblLocation.Size = new System.Drawing.Size(94, 25);
            this.lblLocation.TabIndex = 261;
            this.lblLocation.Text = "Location";
            // 
            // lblCategory
            // 
            this.lblCategory.AutoSize = true;
            this.lblCategory.BackColor = System.Drawing.Color.Transparent;
            this.lblCategory.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCategory.Location = new System.Drawing.Point(12, 133);
            this.lblCategory.Name = "lblCategory";
            this.lblCategory.Size = new System.Drawing.Size(99, 25);
            this.lblCategory.TabIndex = 259;
            this.lblCategory.Text = "Category";
            // 
            // lblGroupName
            // 
            this.lblGroupName.AutoSize = true;
            this.lblGroupName.BackColor = System.Drawing.Color.Transparent;
            this.lblGroupName.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblGroupName.Location = new System.Drawing.Point(383, 17);
            this.lblGroupName.Name = "lblGroupName";
            this.lblGroupName.Size = new System.Drawing.Size(133, 25);
            this.lblGroupName.TabIndex = 257;
            this.lblGroupName.Text = "Group Name";
            // 
            // dtpToResDate
            // 
            this.dtpToResDate.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.dtpToResDate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpToResDate.Location = new System.Drawing.Point(1005, 56);
            this.dtpToResDate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.dtpToResDate.MaximumSize = new System.Drawing.Size(450, 42);
            this.dtpToResDate.MinimumSize = new System.Drawing.Size(225, 42);
            this.dtpToResDate.Name = "dtpToResDate";
            this.dtpToResDate.Size = new System.Drawing.Size(281, 42);
            this.dtpToResDate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.dtpToResDate.StateCommon.Border.Rounding = 0;
            this.dtpToResDate.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.dtpToResDate.TabIndex = 4;
            // 
            // lblCreateTo
            // 
            this.lblCreateTo.AutoSize = true;
            this.lblCreateTo.BackColor = System.Drawing.Color.Transparent;
            this.lblCreateTo.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCreateTo.Location = new System.Drawing.Point(1000, 17);
            this.lblCreateTo.Name = "lblCreateTo";
            this.lblCreateTo.Size = new System.Drawing.Size(107, 25);
            this.lblCreateTo.TabIndex = 89;
            this.lblCreateTo.Text = "Create To";
            // 
            // txtReferenceNo
            // 
            this.txtReferenceNo.Location = new System.Drawing.Point(1584, 52);
            this.txtReferenceNo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtReferenceNo.Name = "txtReferenceNo";
            this.txtReferenceNo.Size = new System.Drawing.Size(282, 46);
            this.txtReferenceNo.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtReferenceNo.StateActive.Border.Rounding = 0;
            this.txtReferenceNo.StateActive.Border.Width = 1;
            this.txtReferenceNo.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtReferenceNo.TabIndex = 6;
            // 
            // lblRef
            // 
            this.lblRef.AutoSize = true;
            this.lblRef.BackColor = System.Drawing.Color.Transparent;
            this.lblRef.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblRef.Location = new System.Drawing.Point(1579, 17);
            this.lblRef.Name = "lblRef";
            this.lblRef.Size = new System.Drawing.Size(57, 25);
            this.lblRef.TabIndex = 87;
            this.lblRef.Text = "Ref#";
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(1740, 157);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.Size = new System.Drawing.Size(114, 56);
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
            this.btnCancel.StateTracking.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateTracking.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.TabIndex = 13;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnSearch
            // 
            this.btnSearch.Location = new System.Drawing.Point(1593, 157);
            this.btnSearch.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.Size = new System.Drawing.Size(132, 56);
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
            this.btnSearch.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.TabIndex = 12;
            this.btnSearch.Values.Text = "Search";
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);
            // 
            // cbDevice
            // 
            this.cbDevice.DropDownWidth = 250;
            this.cbDevice.Location = new System.Drawing.Point(17, 60);
            this.cbDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbDevice.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbDevice.Name = "cbDevice";
            this.cbDevice.Size = new System.Drawing.Size(338, 40);
            this.cbDevice.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbDevice.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbDevice.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbDevice.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbDevice.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbDevice.TabIndex = 1;
            // 
            // txtReason
            // 
            this.txtReason.Location = new System.Drawing.Point(1301, 52);
            this.txtReason.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtReason.Name = "txtReason";
            this.txtReason.Size = new System.Drawing.Size(265, 46);
            this.txtReason.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtReason.StateActive.Border.Rounding = 0;
            this.txtReason.StateActive.Border.Width = 1;
            this.txtReason.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtReason.TabIndex = 5;
            // 
            // dtpFromResDate
            // 
            this.dtpFromResDate.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.dtpFromResDate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpFromResDate.Location = new System.Drawing.Point(697, 56);
            this.dtpFromResDate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.dtpFromResDate.MaximumSize = new System.Drawing.Size(450, 42);
            this.dtpFromResDate.MinimumSize = new System.Drawing.Size(267, 42);
            this.dtpFromResDate.Name = "dtpFromResDate";
            this.dtpFromResDate.Size = new System.Drawing.Size(281, 42);
            this.dtpFromResDate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.dtpFromResDate.StateCommon.Border.Rounding = 0;
            this.dtpFromResDate.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.dtpFromResDate.TabIndex = 3;
            // 
            // lblCreateFrom
            // 
            this.lblCreateFrom.AutoSize = true;
            this.lblCreateFrom.BackColor = System.Drawing.Color.Transparent;
            this.lblCreateFrom.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCreateFrom.Location = new System.Drawing.Point(692, 17);
            this.lblCreateFrom.Name = "lblCreateFrom";
            this.lblCreateFrom.Size = new System.Drawing.Size(131, 25);
            this.lblCreateFrom.TabIndex = 81;
            this.lblCreateFrom.Text = "Create From";
            // 
            // lblReason
            // 
            this.lblReason.AutoSize = true;
            this.lblReason.BackColor = System.Drawing.Color.Transparent;
            this.lblReason.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblReason.Location = new System.Drawing.Point(1296, 17);
            this.lblReason.Name = "lblReason";
            this.lblReason.Size = new System.Drawing.Size(86, 25);
            this.lblReason.TabIndex = 80;
            this.lblReason.Text = "Reason";
            // 
            // lblDevice
            // 
            this.lblDevice.AutoSize = true;
            this.lblDevice.BackColor = System.Drawing.Color.Transparent;
            this.lblDevice.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDevice.Location = new System.Drawing.Point(12, 17);
            this.lblDevice.Name = "lblDevice";
            this.lblDevice.Size = new System.Drawing.Size(78, 25);
            this.lblDevice.TabIndex = 78;
            this.lblDevice.Text = "Device";
            // 
            // dataGridViewImageColumn1
            // 
            this.dataGridViewImageColumn1.HeaderText = "Action";
            this.dataGridViewImageColumn1.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn1.Image")));
            this.dataGridViewImageColumn1.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn1.MinimumWidth = 6;
            this.dataGridViewImageColumn1.Name = "dataGridViewImageColumn1";
            this.dataGridViewImageColumn1.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.dataGridViewImageColumn1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            this.dataGridViewImageColumn1.Width = 125;
            // 
            // dataGridViewImageColumn2
            // 
            this.dataGridViewImageColumn2.HeaderText = "Edit";
            this.dataGridViewImageColumn2.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn2.Image")));
            this.dataGridViewImageColumn2.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn2.MinimumWidth = 6;
            this.dataGridViewImageColumn2.Name = "dataGridViewImageColumn2";
            this.dataGridViewImageColumn2.Width = 125;
            // 
            // dataGridViewImageColumn3
            // 
            this.dataGridViewImageColumn3.HeaderText = "Document";
            this.dataGridViewImageColumn3.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn3.Image")));
            this.dataGridViewImageColumn3.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn3.MinimumWidth = 6;
            this.dataGridViewImageColumn3.Name = "dataGridViewImageColumn3";
            this.dataGridViewImageColumn3.Width = 125;
            // 
            // dataGridViewImageColumn4
            // 
            this.dataGridViewImageColumn4.HeaderText = "Notes";
            this.dataGridViewImageColumn4.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn4.Image")));
            this.dataGridViewImageColumn4.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn4.MinimumWidth = 6;
            this.dataGridViewImageColumn4.Name = "dataGridViewImageColumn4";
            this.dataGridViewImageColumn4.Width = 125;
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.ReserveGridView);
            this.panel2.Location = new System.Drawing.Point(17, 274);
            this.panel2.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(2074, 510);
            this.panel2.TabIndex = 86;
            // 
            // btnNext
            // 
            this.btnNext.Location = new System.Drawing.Point(575, 6);
            this.btnNext.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnNext.Name = "btnNext";
            this.btnNext.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnNext.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnNext.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnNext.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnNext.Size = new System.Drawing.Size(152, 59);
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
            this.btnNext.TabIndex = 18;
            this.btnNext.Values.Text = "Next";
            this.btnNext.Visible = false;
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);
            // 
            // btnLast
            // 
            this.btnLast.Location = new System.Drawing.Point(748, 6);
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
            this.btnLast.TabIndex = 19;
            this.btnLast.Values.Text = "Last Page";
            this.btnLast.Visible = false;
            this.btnLast.Click += new System.EventHandler(this.btnLast_Click);
            // 
            // btnFirst
            // 
            this.btnFirst.Location = new System.Drawing.Point(24, 6);
            this.btnFirst.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnFirst.Name = "btnFirst";
            this.btnFirst.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.Size = new System.Drawing.Size(213, 59);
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
            this.btnFirst.TabIndex = 16;
            this.btnFirst.Values.Text = "First Page";
            this.btnFirst.Visible = false;
            this.btnFirst.Click += new System.EventHandler(this.btnFirst_Click);
            // 
            // lblPageInfo
            // 
            this.lblPageInfo.Location = new System.Drawing.Point(416, 21);
            this.lblPageInfo.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.Size = new System.Drawing.Size(135, 29);
            this.lblPageInfo.TabIndex = 84;
            this.lblPageInfo.Values.Text = "Page 1 of 1000";
            // 
            // btnPrev
            // 
            this.btnPrev.Location = new System.Drawing.Point(256, 6);
            this.btnPrev.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPrev.Name = "btnPrev";
            this.btnPrev.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.Size = new System.Drawing.Size(137, 59);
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
            this.btnPrev.TabIndex = 17;
            this.btnPrev.Values.Text = "Prev";
            this.btnPrev.Visible = false;
            this.btnPrev.Click += new System.EventHandler(this.btnPrev_Click);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.btnPrev);
            this.panel1.Controls.Add(this.lblPageInfo);
            this.panel1.Controls.Add(this.btnFirst);
            this.panel1.Controls.Add(this.btnLast);
            this.panel1.Controls.Add(this.btnNext);
            this.panel1.Location = new System.Drawing.Point(529, 792);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1037, 74);
            this.panel1.TabIndex = 85;
            // 
            // lblPageDesc
            // 
            this.lblPageDesc.AutoSize = true;
            this.lblPageDesc.Location = new System.Drawing.Point(182, 846);
            this.lblPageDesc.Name = "lblPageDesc";
            this.lblPageDesc.Size = new System.Drawing.Size(51, 20);
            this.lblPageDesc.TabIndex = 73;
            this.lblPageDesc.Text = "label1";
            // 
            // lblPageof
            // 
            this.lblPageof.AutoSize = true;
            this.lblPageof.Location = new System.Drawing.Point(259, 846);
            this.lblPageof.Name = "lblPageof";
            this.lblPageof.Size = new System.Drawing.Size(51, 20);
            this.lblPageof.TabIndex = 87;
            this.lblPageof.Text = "label2";
            // 
            // panel3
            // 
            this.panel3.Controls.Add(this.btnAddReserve);
            this.panel3.Controls.Add(this.lblPageof);
            this.panel3.Controls.Add(this.lblDevice);
            this.panel3.Controls.Add(this.lblPageDesc);
            this.panel3.Controls.Add(this.txtReserveGroup);
            this.panel3.Controls.Add(this.panel1);
            this.panel3.Controls.Add(this.panel2);
            this.panel3.Controls.Add(this.lblReason);
            this.panel3.Controls.Add(this.cbCategory);
            this.panel3.Controls.Add(this.lblCreateFrom);
            this.panel3.Controls.Add(this.txtCustomField3);
            this.panel3.Controls.Add(this.dtpFromResDate);
            this.panel3.Controls.Add(this.lblCustomField3);
            this.panel3.Controls.Add(this.txtReason);
            this.panel3.Controls.Add(this.txtCustomField2);
            this.panel3.Controls.Add(this.cbDevice);
            this.panel3.Controls.Add(this.lblCustomField2);
            this.panel3.Controls.Add(this.btnSearch);
            this.panel3.Controls.Add(this.txtCustomField1);
            this.panel3.Controls.Add(this.btnCancel);
            this.panel3.Controls.Add(this.lblCustomField1);
            this.panel3.Controls.Add(this.lblRef);
            this.panel3.Controls.Add(this.txtLocation);
            this.panel3.Controls.Add(this.txtReferenceNo);
            this.panel3.Controls.Add(this.lblLocation);
            this.panel3.Controls.Add(this.lblCreateTo);
            this.panel3.Controls.Add(this.lblCategory);
            this.panel3.Controls.Add(this.dtpToResDate);
            this.panel3.Controls.Add(this.lblGroupName);
            this.panel3.Location = new System.Drawing.Point(12, 58);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(2108, 877);
            this.panel3.TabIndex = 88;
            // 
            // SearchReserveVideo
            // 
            this.AcceptButton = this.btnSearch;
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(2113, 946);
            this.Controls.Add(this.panel3);
            this.Controls.Add(this.kryptonPanel2);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.Name = "SearchReserveVideo";
            this.Text = "Search Reserve Video";
            this.Load += new System.EventHandler(this.SearchReserveVideo_Load);
            ((System.ComponentModel.ISupportInitialize)(this.ReserveGridView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).EndInit();
            this.kryptonPanel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbCategory)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.cbDevice)).EndInit();
            this.panel2.ResumeLayout(false);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.panel3.ResumeLayout(false);
            this.panel3.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView ReserveGridView;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel2;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtReason;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker dtpFromResDate;
        private System.Windows.Forms.Label lblCreateFrom;
        private System.Windows.Forms.Label lblReason;
        private System.Windows.Forms.Label lblDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderSearchReserveVideo;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker dtpToResDate;
        private System.Windows.Forms.Label lblCreateTo;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtReferenceNo;
        private System.Windows.Forms.Label lblRef;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSearch;
        private System.Windows.Forms.Label lblGroupName;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbCategory;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtCustomField3;
        private System.Windows.Forms.Label lblCustomField3;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtCustomField2;
        private System.Windows.Forms.Label lblCustomField2;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtCustomField1;
        private System.Windows.Forms.Label lblCustomField1;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtLocation;
        private System.Windows.Forms.Label lblLocation;
        private System.Windows.Forms.Label lblCategory;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtReserveGroup;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnAddReserve;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn1;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn2;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn3;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn4;
        private System.Windows.Forms.DataGridViewImageColumn Action;
        private System.Windows.Forms.DataGridViewImageColumn Edit;
        private System.Windows.Forms.DataGridViewImageColumn Document;
        private System.Windows.Forms.DataGridViewImageColumn Note;
        private System.Windows.Forms.DataGridViewImageColumn Download;
        private System.Windows.Forms.Panel panel2;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnNext;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnLast;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnFirst;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblPageInfo;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnPrev;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Label lblPageDesc;
        private System.Windows.Forms.Label lblPageof;
        private System.Windows.Forms.Panel panel3;
    }
}