namespace AegentVMS
{
    partial class SearchLog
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SearchLog));
            this.DeviceGridview = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.kryptonPanel2 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderSearchLog = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.cbLogType = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.cbUser = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.cbDevice = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.ToDTP = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnSearch = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblLogTo = new System.Windows.Forms.Label();
            this.FromDTP = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.lblLogFrom = new System.Windows.Forms.Label();
            this.lblLogType = new System.Windows.Forms.Label();
            this.lblUser = new System.Windows.Forms.Label();
            this.lblDeviceName = new System.Windows.Forms.Label();
            this.btnFirst = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnPrev = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnNext = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnLast = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblPageInfo = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.panel1 = new System.Windows.Forms.Panel();
            this.panel2 = new System.Windows.Forms.Panel();
            this.lblPageof = new System.Windows.Forms.Label();
            this.lblPageDesc = new System.Windows.Forms.Label();
            this.panel3 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.DeviceGridview)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).BeginInit();
            this.kryptonPanel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbLogType)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.cbUser)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.cbDevice)).BeginInit();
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
            this.DeviceGridview.GridStyles.Style = ComponentFactory.Krypton.Toolkit.DataGridViewStyle.Sheet;
            this.DeviceGridview.GridStyles.StyleBackground = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundSheet;
            this.DeviceGridview.GridStyles.StyleColumn = ComponentFactory.Krypton.Toolkit.GridStyle.Sheet;
            this.DeviceGridview.GridStyles.StyleDataCells = ComponentFactory.Krypton.Toolkit.GridStyle.Sheet;
            this.DeviceGridview.GridStyles.StyleRow = ComponentFactory.Krypton.Toolkit.GridStyle.Sheet;
            this.DeviceGridview.Location = new System.Drawing.Point(0, 2);
            this.DeviceGridview.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.DeviceGridview.Name = "DeviceGridview";
            this.DeviceGridview.RowHeadersVisible = false;
            this.DeviceGridview.RowHeadersWidth = 51;
            this.DeviceGridview.RowTemplate.Height = 24;
            this.DeviceGridview.Size = new System.Drawing.Size(2092, 605);
            this.DeviceGridview.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundSheet;
            this.DeviceGridview.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.DeviceGridview.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.DeviceGridview.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.DeviceGridview.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.DeviceGridview.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.DeviceGridview.StateNormal.Background.Color1 = System.Drawing.Color.White;
            this.DeviceGridview.StateNormal.Background.Color2 = System.Drawing.Color.White;
            this.DeviceGridview.TabIndex = 58;
            // 
            // kryptonPanel2
            // 
            this.kryptonPanel2.Controls.Add(this.kryptonPanel1);
            this.kryptonPanel2.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel2.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel2.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.kryptonPanel2.Name = "kryptonPanel2";
            this.kryptonPanel2.Size = new System.Drawing.Size(2221, 46);
            this.kryptonPanel2.StateCommon.Color1 = System.Drawing.Color.WhiteSmoke;
            this.kryptonPanel2.StateCommon.Color2 = System.Drawing.Color.WhiteSmoke;
            this.kryptonPanel2.TabIndex = 59;
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderSearchLog);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.Size = new System.Drawing.Size(2221, 45);
            this.kryptonPanel1.StateNormal.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateNormal.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 63;
            // 
            // lblHeaderSearchLog
            // 
            this.lblHeaderSearchLog.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderSearchLog.Location = new System.Drawing.Point(16, 6);
            this.lblHeaderSearchLog.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderSearchLog.Name = "lblHeaderSearchLog";
            this.lblHeaderSearchLog.Size = new System.Drawing.Size(145, 33);
            this.lblHeaderSearchLog.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderSearchLog.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderSearchLog.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderSearchLog.TabIndex = 59;
            this.lblHeaderSearchLog.Values.Text = "Search Log";
            // 
            // cbLogType
            // 
            this.cbLogType.DropDownWidth = 200;
            this.cbLogType.Location = new System.Drawing.Point(685, 48);
            this.cbLogType.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbLogType.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbLogType.Name = "cbLogType";
            this.cbLogType.Size = new System.Drawing.Size(267, 40);
            this.cbLogType.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbLogType.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbLogType.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbLogType.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbLogType.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbLogType.TabIndex = 3;
            // 
            // cbUser
            // 
            this.cbUser.DropDownWidth = 200;
            this.cbUser.Location = new System.Drawing.Point(350, 48);
            this.cbUser.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbUser.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbUser.Name = "cbUser";
            this.cbUser.Size = new System.Drawing.Size(267, 40);
            this.cbUser.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbUser.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbUser.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbUser.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbUser.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbUser.TabIndex = 2;
            // 
            // cbDevice
            // 
            this.cbDevice.DropDownWidth = 200;
            this.cbDevice.Location = new System.Drawing.Point(17, 48);
            this.cbDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbDevice.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbDevice.Name = "cbDevice";
            this.cbDevice.Size = new System.Drawing.Size(267, 40);
            this.cbDevice.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbDevice.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbDevice.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbDevice.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbDevice.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbDevice.TabIndex = 1;
            // 
            // ToDTP
            // 
            this.ToDTP.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.ToDTP.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.ToDTP.Location = new System.Drawing.Point(1334, 48);
            this.ToDTP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.ToDTP.MaximumSize = new System.Drawing.Size(450, 42);
            this.ToDTP.MinimumSize = new System.Drawing.Size(267, 42);
            this.ToDTP.Name = "ToDTP";
            this.ToDTP.Size = new System.Drawing.Size(267, 42);
            this.ToDTP.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.ToDTP.StateCommon.Border.Rounding = 0;
            this.ToDTP.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.ToDTP.TabIndex = 5;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(1801, 38);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(152, 52);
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
            // btnSearch
            // 
            this.btnSearch.Location = new System.Drawing.Point(1623, 38);
            this.btnSearch.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnSearch.Size = new System.Drawing.Size(155, 52);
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
            // lblLogTo
            // 
            this.lblLogTo.AutoSize = true;
            this.lblLogTo.BackColor = System.Drawing.Color.WhiteSmoke;
            this.lblLogTo.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblLogTo.Location = new System.Drawing.Point(1329, 10);
            this.lblLogTo.Name = "lblLogTo";
            this.lblLogTo.Size = new System.Drawing.Size(79, 25);
            this.lblLogTo.TabIndex = 62;
            this.lblLogTo.Text = "Log To";
            // 
            // FromDTP
            // 
            this.FromDTP.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.FromDTP.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.FromDTP.Location = new System.Drawing.Point(1004, 48);
            this.FromDTP.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.FromDTP.MaximumSize = new System.Drawing.Size(450, 42);
            this.FromDTP.MinimumSize = new System.Drawing.Size(267, 42);
            this.FromDTP.Name = "FromDTP";
            this.FromDTP.Size = new System.Drawing.Size(267, 42);
            this.FromDTP.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.FromDTP.StateCommon.Border.Rounding = 0;
            this.FromDTP.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.FromDTP.TabIndex = 4;
            // 
            // lblLogFrom
            // 
            this.lblLogFrom.AutoSize = true;
            this.lblLogFrom.BackColor = System.Drawing.Color.WhiteSmoke;
            this.lblLogFrom.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblLogFrom.Location = new System.Drawing.Point(1000, 10);
            this.lblLogFrom.Name = "lblLogFrom";
            this.lblLogFrom.Size = new System.Drawing.Size(103, 25);
            this.lblLogFrom.TabIndex = 61;
            this.lblLogFrom.Text = "Log From";
            // 
            // lblLogType
            // 
            this.lblLogType.AutoSize = true;
            this.lblLogType.BackColor = System.Drawing.Color.WhiteSmoke;
            this.lblLogType.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblLogType.Location = new System.Drawing.Point(680, 10);
            this.lblLogType.Name = "lblLogType";
            this.lblLogType.Size = new System.Drawing.Size(102, 25);
            this.lblLogType.TabIndex = 60;
            this.lblLogType.Text = "Log Type";
            // 
            // lblUser
            // 
            this.lblUser.AutoSize = true;
            this.lblUser.BackColor = System.Drawing.Color.WhiteSmoke;
            this.lblUser.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblUser.Location = new System.Drawing.Point(355, 10);
            this.lblUser.Name = "lblUser";
            this.lblUser.Size = new System.Drawing.Size(57, 25);
            this.lblUser.TabIndex = 59;
            this.lblUser.Text = "User";
            // 
            // lblDeviceName
            // 
            this.lblDeviceName.AutoSize = true;
            this.lblDeviceName.BackColor = System.Drawing.Color.WhiteSmoke;
            this.lblDeviceName.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDeviceName.Location = new System.Drawing.Point(12, 10);
            this.lblDeviceName.Name = "lblDeviceName";
            this.lblDeviceName.Size = new System.Drawing.Size(140, 25);
            this.lblDeviceName.TabIndex = 58;
            this.lblDeviceName.Text = "Device Name";
            // 
            // btnFirst
            // 
            this.btnFirst.Location = new System.Drawing.Point(18, 2);
            this.btnFirst.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnFirst.Name = "btnFirst";
            this.btnFirst.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnFirst.Size = new System.Drawing.Size(192, 59);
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
            this.btnFirst.TabIndex = 8;
            this.btnFirst.Values.Text = "First Page";
            this.btnFirst.Visible = false;
            this.btnFirst.Click += new System.EventHandler(this.btnFirst_Click);
            // 
            // btnPrev
            // 
            this.btnPrev.Location = new System.Drawing.Point(214, 2);
            this.btnPrev.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPrev.Name = "btnPrev";
            this.btnPrev.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnPrev.Size = new System.Drawing.Size(111, 59);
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
            this.btnPrev.TabIndex = 9;
            this.btnPrev.Values.Text = "Prev";
            this.btnPrev.Visible = false;
            this.btnPrev.Click += new System.EventHandler(this.btnPrev_Click);
            // 
            // btnNext
            // 
            this.btnNext.Location = new System.Drawing.Point(560, 2);
            this.btnNext.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnNext.Name = "btnNext";
            this.btnNext.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnNext.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnNext.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnNext.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnNext.Size = new System.Drawing.Size(135, 59);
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
            this.btnNext.TabIndex = 10;
            this.btnNext.Values.Text = "Next";
            this.btnNext.Visible = false;
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);
            // 
            // btnLast
            // 
            this.btnLast.Location = new System.Drawing.Point(702, 2);
            this.btnLast.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnLast.Name = "btnLast";
            this.btnLast.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnLast.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnLast.Size = new System.Drawing.Size(194, 59);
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
            this.btnLast.TabIndex = 11;
            this.btnLast.Values.Text = "Last Page";
            this.btnLast.Visible = false;
            this.btnLast.Click += new System.EventHandler(this.btnLast_Click);
            // 
            // lblPageInfo
            // 
            this.lblPageInfo.Location = new System.Drawing.Point(384, 16);
            this.lblPageInfo.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblPageInfo.Name = "lblPageInfo";
            this.lblPageInfo.Size = new System.Drawing.Size(135, 29);
            this.lblPageInfo.TabIndex = 79;
            this.lblPageInfo.Values.Text = "Page 1 of 1000";
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.DeviceGridview);
            this.panel1.Location = new System.Drawing.Point(17, 125);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(2110, 618);
            this.panel1.TabIndex = 80;
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.btnPrev);
            this.panel2.Controls.Add(this.lblPageInfo);
            this.panel2.Controls.Add(this.btnFirst);
            this.panel2.Controls.Add(this.btnLast);
            this.panel2.Controls.Add(this.btnNext);
            this.panel2.Location = new System.Drawing.Point(406, 760);
            this.panel2.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(990, 74);
            this.panel2.TabIndex = 59;
            // 
            // lblPageof
            // 
            this.lblPageof.AutoSize = true;
            this.lblPageof.Location = new System.Drawing.Point(75, 747);
            this.lblPageof.Name = "lblPageof";
            this.lblPageof.Size = new System.Drawing.Size(51, 20);
            this.lblPageof.TabIndex = 59;
            this.lblPageof.Text = "label1";
            // 
            // lblPageDesc
            // 
            this.lblPageDesc.AutoSize = true;
            this.lblPageDesc.Location = new System.Drawing.Point(89, 784);
            this.lblPageDesc.Name = "lblPageDesc";
            this.lblPageDesc.Size = new System.Drawing.Size(51, 20);
            this.lblPageDesc.TabIndex = 81;
            this.lblPageDesc.Text = "label2";
            // 
            // panel3
            // 
            this.panel3.Controls.Add(this.lblDeviceName);
            this.panel3.Controls.Add(this.lblPageDesc);
            this.panel3.Controls.Add(this.lblLogFrom);
            this.panel3.Controls.Add(this.lblPageof);
            this.panel3.Controls.Add(this.panel2);
            this.panel3.Controls.Add(this.cbLogType);
            this.panel3.Controls.Add(this.FromDTP);
            this.panel3.Controls.Add(this.panel1);
            this.panel3.Controls.Add(this.lblLogType);
            this.panel3.Controls.Add(this.cbUser);
            this.panel3.Controls.Add(this.lblLogTo);
            this.panel3.Controls.Add(this.lblUser);
            this.panel3.Controls.Add(this.cbDevice);
            this.panel3.Controls.Add(this.btnSearch);
            this.panel3.Controls.Add(this.btnCancel);
            this.panel3.Controls.Add(this.ToDTP);
            this.panel3.Location = new System.Drawing.Point(12, 66);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(2173, 854);
            this.panel3.TabIndex = 82;
            // 
            // SearchLog
            // 
            this.AcceptButton = this.btnSearch;
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(2221, 953);
            this.Controls.Add(this.panel3);
            this.Controls.Add(this.kryptonPanel2);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.Name = "SearchLog";
            this.Text = "Search Log - Aegent VMS";
            this.Load += new System.EventHandler(this.SearchDevice_Load);
            ((System.ComponentModel.ISupportInitialize)(this.DeviceGridview)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).EndInit();
            this.kryptonPanel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbLogType)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.cbUser)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.cbDevice)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.panel3.ResumeLayout(false);
            this.panel3.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView DeviceGridview;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel2;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbLogType;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbUser;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker ToDTP;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSearch;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker FromDTP;
        private System.Windows.Forms.Label lblLogFrom;
        private System.Windows.Forms.Label lblLogType;
        private System.Windows.Forms.Label lblUser;
        private System.Windows.Forms.Label lblDeviceName;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderSearchLog;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnFirst;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnPrev;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnNext;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnLast;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblPageInfo;
        private System.Windows.Forms.Label lblLogTo;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.Label lblPageof;
        private System.Windows.Forms.Label lblPageDesc;
        private System.Windows.Forms.Panel panel3;
    }
}