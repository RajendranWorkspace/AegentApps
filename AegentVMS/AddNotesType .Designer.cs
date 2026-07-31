namespace AegentVMS
{
    partial class AddNotesType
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddNotesType));
            this.btnPopupCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.addgroupPanel = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeader = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.btnPopupSave = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.txtNoteTypeName = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblNoteType = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.addgroupPanel)).BeginInit();
            this.addgroupPanel.SuspendLayout();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnPopupCancel
            // 
            this.btnPopupCancel.Location = new System.Drawing.Point(286, 142);
            this.btnPopupCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPopupCancel.Name = "btnPopupCancel";
            this.btnPopupCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnPopupCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnPopupCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnPopupCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnPopupCancel.Size = new System.Drawing.Size(123, 60);
            this.btnPopupCancel.StateCommon.Back.Color1 = System.Drawing.Color.Red;
            this.btnPopupCancel.StateCommon.Back.Color2 = System.Drawing.Color.Red;
            this.btnPopupCancel.StateCommon.Border.Color1 = System.Drawing.Color.Red;
            this.btnPopupCancel.StateCommon.Border.Color2 = System.Drawing.Color.Red;
            this.btnPopupCancel.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnPopupCancel.StateCommon.Border.Rounding = 5;
            this.btnPopupCancel.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnPopupCancel.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPopupCancel.StateNormal.Back.Color1 = System.Drawing.Color.Red;
            this.btnPopupCancel.StateNormal.Back.Color2 = System.Drawing.Color.Red;
            this.btnPopupCancel.TabIndex = 3;
            this.btnPopupCancel.Values.Text = "Cancel";
            this.btnPopupCancel.Click += new System.EventHandler(this.btnPopupCancel_Click);
            // 
            // addgroupPanel
            // 
            this.addgroupPanel.Controls.Add(this.lblHeader);
            this.addgroupPanel.Controls.Add(this.kryptonLabel1);
            this.addgroupPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.addgroupPanel.Location = new System.Drawing.Point(0, 0);
            this.addgroupPanel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.addgroupPanel.Name = "addgroupPanel";
            this.addgroupPanel.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.addgroupPanel.Size = new System.Drawing.Size(533, 54);
            this.addgroupPanel.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.addgroupPanel.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.addgroupPanel.TabIndex = 69;
            // 
            // lblHeader
            // 
            this.lblHeader.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeader.Location = new System.Drawing.Point(12, 9);
            this.lblHeader.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeader.Name = "lblHeader";
            this.lblHeader.Size = new System.Drawing.Size(197, 33);
            this.lblHeader.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeader.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeader.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeader.TabIndex = 59;
            this.lblHeader.Values.Text = "Add Notes Type";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // btnPopupSave
            // 
            this.btnPopupSave.Location = new System.Drawing.Point(112, 142);
            this.btnPopupSave.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPopupSave.Name = "btnPopupSave";
            this.btnPopupSave.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.Size = new System.Drawing.Size(123, 60);
            this.btnPopupSave.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnPopupSave.StateCommon.Border.Rounding = 5;
            this.btnPopupSave.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnPopupSave.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPopupSave.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnPopupSave.TabIndex = 2;
            this.btnPopupSave.Values.Text = "Submit";
            this.btnPopupSave.Click += new System.EventHandler(this.btnPopupSave_Click);
            // 
            // txtNoteTypeName
            // 
            this.txtNoteTypeName.Location = new System.Drawing.Point(13, 49);
            this.txtNoteTypeName.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtNoteTypeName.Name = "txtNoteTypeName";
            this.txtNoteTypeName.Size = new System.Drawing.Size(510, 46);
            this.txtNoteTypeName.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtNoteTypeName.StateActive.Border.Rounding = 0;
            this.txtNoteTypeName.StateActive.Border.Width = 1;
            this.txtNoteTypeName.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtNoteTypeName.TabIndex = 1;
            // 
            // lblNoteType
            // 
            this.lblNoteType.AutoSize = true;
            this.lblNoteType.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblNoteType.Location = new System.Drawing.Point(12, 0);
            this.lblNoteType.Name = "lblNoteType";
            this.lblNoteType.Size = new System.Drawing.Size(111, 25);
            this.lblNoteType.TabIndex = 68;
            this.lblNoteType.Text = "Note Type";
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblNoteType);
            this.panel1.Controls.Add(this.btnPopupCancel);
            this.panel1.Controls.Add(this.txtNoteTypeName);
            this.panel1.Controls.Add(this.btnPopupSave);
            this.panel1.Location = new System.Drawing.Point(0, 60);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(533, 297);
            this.panel1.TabIndex = 70;
            // 
            // AddNotesType
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(533, 360);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.addgroupPanel);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "AddNotesType";
            this.Text = "Add NotesType - Aegent VMS";
            ((System.ComponentModel.ISupportInitialize)(this.addgroupPanel)).EndInit();
            this.addgroupPanel.ResumeLayout(false);
            this.addgroupPanel.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonButton btnPopupCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel addgroupPanel;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeader;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnPopupSave;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtNoteTypeName;
        private System.Windows.Forms.Label lblNoteType;
        private System.Windows.Forms.Panel panel1;
    }
}