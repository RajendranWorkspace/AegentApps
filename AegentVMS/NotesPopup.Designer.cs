namespace AegentVMS
{
    partial class NotesPopup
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NotesPopup));
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderDeviceNotes = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.NotesGridView = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.panel1 = new System.Windows.Forms.Panel();
            this.btnAddType = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblNotes = new System.Windows.Forms.Label();
            this.lblNotesType = new System.Windows.Forms.Label();
            this.cbNotesType = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.txt_Notes = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnAddNotes = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.panel2 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.NotesGridView)).BeginInit();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbNotesType)).BeginInit();
            this.panel2.SuspendLayout();
            this.SuspendLayout();
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderDeviceNotes);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Location = new System.Drawing.Point(3, 6);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(1079, 54);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.kryptonPanel1.TabIndex = 68;
            // 
            // lblHeaderDeviceNotes
            // 
            this.lblHeaderDeviceNotes.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderDeviceNotes.Location = new System.Drawing.Point(12, 9);
            this.lblHeaderDeviceNotes.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderDeviceNotes.Name = "lblHeaderDeviceNotes";
            this.lblHeaderDeviceNotes.Size = new System.Drawing.Size(82, 33);
            this.lblHeaderDeviceNotes.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderDeviceNotes.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderDeviceNotes.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderDeviceNotes.StateCommon.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.lblHeaderDeviceNotes.StateCommon.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.lblHeaderDeviceNotes.TabIndex = 59;
            this.lblHeaderDeviceNotes.Values.Text = "Notes";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // NotesGridView
            // 
            this.NotesGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.NotesGridView.Location = new System.Drawing.Point(4, 437);
            this.NotesGridView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.NotesGridView.Name = "NotesGridView";
            this.NotesGridView.RowHeadersWidth = 51;
            this.NotesGridView.RowTemplate.Height = 24;
            this.NotesGridView.Size = new System.Drawing.Size(1063, 396);
            this.NotesGridView.StateCommon.Background.Color1 = System.Drawing.Color.White;
            this.NotesGridView.StateCommon.Background.Color2 = System.Drawing.Color.White;
            this.NotesGridView.StateCommon.Background.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.NotesGridView.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.NotesGridView.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.NotesGridView.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.NotesGridView.StateCommon.HeaderColumn.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.NotesGridView.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.NotesGridView.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.NotesGridView.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.NotesGridView.StateCommon.HeaderColumn.Content.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.NotesGridView.StateCommon.HeaderColumn.Content.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.NotesGridView.TabIndex = 6;
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.WhiteSmoke;
            this.panel1.Controls.Add(this.btnAddType);
            this.panel1.Controls.Add(this.lblNotes);
            this.panel1.Controls.Add(this.lblNotesType);
            this.panel1.Controls.Add(this.cbNotesType);
            this.panel1.Controls.Add(this.txt_Notes);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.btnAddNotes);
            this.panel1.Location = new System.Drawing.Point(3, 62);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1064, 369);
            this.panel1.TabIndex = 72;
            // 
            // btnAddType
            // 
            this.btnAddType.Location = new System.Drawing.Point(440, 46);
            this.btnAddType.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnAddType.Name = "btnAddType";
            this.btnAddType.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.OverrideDefault.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddType.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.OverrideFocus.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddType.Size = new System.Drawing.Size(51, 52);
            this.btnAddType.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddType.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddType.StateCommon.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddType.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnAddType.StateCommon.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddType.StateCommon.Border.Rounding = 5;
            this.btnAddType.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnAddType.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddType.StateCommon.Content.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddType.StateCommon.Content.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.btnAddType.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnAddType.StateNormal.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddType.StateNormal.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddType.StateNormal.Content.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddType.StateNormal.Content.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.btnAddType.TabIndex = 2;
            this.btnAddType.Values.Text = "+";
            this.btnAddType.Click += new System.EventHandler(this.btnAddType_Click);
            // 
            // lblNotes
            // 
            this.lblNotes.AutoSize = true;
            this.lblNotes.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblNotes.Location = new System.Drawing.Point(26, 128);
            this.lblNotes.Name = "lblNotes";
            this.lblNotes.Size = new System.Drawing.Size(68, 25);
            this.lblNotes.TabIndex = 179;
            this.lblNotes.Text = "Notes";
            // 
            // lblNotesType
            // 
            this.lblNotesType.AutoSize = true;
            this.lblNotesType.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblNotesType.Location = new System.Drawing.Point(22, 14);
            this.lblNotesType.Name = "lblNotesType";
            this.lblNotesType.Size = new System.Drawing.Size(122, 25);
            this.lblNotesType.TabIndex = 178;
            this.lblNotesType.Text = "Notes Type";
            // 
            // cbNotesType
            // 
            this.cbNotesType.DropDownWidth = 200;
            this.cbNotesType.Location = new System.Drawing.Point(36, 58);
            this.cbNotesType.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbNotesType.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbNotesType.Name = "cbNotesType";
            this.cbNotesType.Size = new System.Drawing.Size(374, 40);
            this.cbNotesType.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbNotesType.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0);
            this.cbNotesType.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbNotesType.TabIndex = 1;
            // 
            // txt_Notes
            // 
            this.txt_Notes.Location = new System.Drawing.Point(27, 155);
            this.txt_Notes.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txt_Notes.MinimumSize = new System.Drawing.Size(0, 400);
            this.txt_Notes.Multiline = true;
            this.txt_Notes.Name = "txt_Notes";
            this.txt_Notes.Size = new System.Drawing.Size(750, 400);
            this.txt_Notes.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txt_Notes.StateActive.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.txt_Notes.StateActive.Border.Rounding = 0;
            this.txt_Notes.StateActive.Border.Width = 1;
            this.txt_Notes.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txt_Notes.TabIndex = 3;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(825, 256);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.Size = new System.Drawing.Size(200, 60);
            this.btnCancel.StateCommon.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.StateCommon.Border.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnCancel.StateCommon.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.StateCommon.Border.Rounding = 5;
            this.btnCancel.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnCancel.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCancel.StateCommon.Content.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.StateCommon.Content.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.btnCancel.StateNormal.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateNormal.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateNormal.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.TabIndex = 5;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnAddNotes
            // 
            this.btnAddNotes.Location = new System.Drawing.Point(825, 155);
            this.btnAddNotes.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnAddNotes.Name = "btnAddNotes";
            this.btnAddNotes.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.OverrideDefault.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddNotes.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.OverrideFocus.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddNotes.Size = new System.Drawing.Size(200, 60);
            this.btnAddNotes.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.StateCommon.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddNotes.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnAddNotes.StateCommon.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddNotes.StateCommon.Border.Rounding = 5;
            this.btnAddNotes.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnAddNotes.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddNotes.StateCommon.Content.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddNotes.StateCommon.Content.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.btnAddNotes.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddNotes.StateNormal.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnAddNotes.TabIndex = 4;
            this.btnAddNotes.Values.Text = "Add Notes";
            this.btnAddNotes.Click += new System.EventHandler(this.btnAddNotes_Click);
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.kryptonPanel1);
            this.panel2.Controls.Add(this.panel1);
            this.panel2.Controls.Add(this.NotesGridView);
            this.panel2.Location = new System.Drawing.Point(8, -2);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1082, 872);
            this.panel2.TabIndex = 73;
            // 
            // NotesPopup
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1098, 878);
            this.Controls.Add(this.panel2);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "NotesPopup";
            this.Text = "Notes Popup - Aegent VMS";
            this.Load += new System.EventHandler(this.NotesPopup_Load);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.NotesGridView)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbNotesType)).EndInit();
            this.panel2.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderDeviceNotes;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView NotesGridView;
        private System.Windows.Forms.Panel panel1;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txt_Notes;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnAddNotes;
        private System.Windows.Forms.Label lblNotesType;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbNotesType;
        private System.Windows.Forms.Label lblNotes;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnAddType;
        private System.Windows.Forms.Panel panel2;
    }
}