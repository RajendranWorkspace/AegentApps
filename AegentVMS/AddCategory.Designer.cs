namespace AegentVMS
{
    partial class AddCategory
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddCategory));
            this.addgroupPanel = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeader = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.btnPopupCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnPopupSave = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.txtCategoryName = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblCategoryName = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.addgroupPanel)).BeginInit();
            this.addgroupPanel.SuspendLayout();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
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
            this.addgroupPanel.Size = new System.Drawing.Size(712, 54);
            this.addgroupPanel.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.addgroupPanel.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.addgroupPanel.TabIndex = 64;
            this.addgroupPanel.Paint += new System.Windows.Forms.PaintEventHandler(this.addgroupPanel_Paint);
            // 
            // lblHeader
            // 
            this.lblHeader.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeader.Location = new System.Drawing.Point(12, 9);
            this.lblHeader.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeader.Name = "lblHeader";
            this.lblHeader.Size = new System.Drawing.Size(171, 33);
            this.lblHeader.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeader.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeader.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeader.TabIndex = 59;
            this.lblHeader.Values.Text = "Add Category";
            this.lblHeader.Paint += new System.Windows.Forms.PaintEventHandler(this.lblHeader_Paint);
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            this.kryptonLabel1.Paint += new System.Windows.Forms.PaintEventHandler(this.kryptonLabel1_Paint);
            // 
            // btnPopupCancel
            // 
            this.btnPopupCancel.Location = new System.Drawing.Point(479, 180);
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
            // btnPopupSave
            // 
            this.btnPopupSave.Location = new System.Drawing.Point(307, 180);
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
            // txtCategoryName
            // 
            this.txtCategoryName.Location = new System.Drawing.Point(17, 86);
            this.txtCategoryName.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtCategoryName.Name = "txtCategoryName";
            this.txtCategoryName.Size = new System.Drawing.Size(585, 46);
            this.txtCategoryName.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtCategoryName.StateActive.Border.Rounding = 0;
            this.txtCategoryName.StateActive.Border.Width = 1;
            this.txtCategoryName.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtCategoryName.TabIndex = 1;
            this.txtCategoryName.TextChanged += new System.EventHandler(this.txtCategoryName_TextChanged);
            // 
            // lblCategoryName
            // 
            this.lblCategoryName.AutoSize = true;
            this.lblCategoryName.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCategoryName.Location = new System.Drawing.Point(12, 27);
            this.lblCategoryName.Name = "lblCategoryName";
            this.lblCategoryName.Size = new System.Drawing.Size(161, 25);
            this.lblCategoryName.TabIndex = 63;
            this.lblCategoryName.Text = "Category Name";
            this.lblCategoryName.Click += new System.EventHandler(this.lblCategoryName_Click);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblCategoryName);
            this.panel1.Controls.Add(this.txtCategoryName);
            this.panel1.Controls.Add(this.btnPopupCancel);
            this.panel1.Controls.Add(this.btnPopupSave);
            this.panel1.Location = new System.Drawing.Point(0, 59);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(703, 331);
            this.panel1.TabIndex = 65;
            // 
            // AddCategory
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(712, 400);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.addgroupPanel);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.Name = "AddCategory";
            this.Text = "Add Category - Aegent VMS";
            ((System.ComponentModel.ISupportInitialize)(this.addgroupPanel)).EndInit();
            this.addgroupPanel.ResumeLayout(false);
            this.addgroupPanel.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonPanel addgroupPanel;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeader;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnPopupCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnPopupSave;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtCategoryName;
        private System.Windows.Forms.Label lblCategoryName;
        private System.Windows.Forms.Panel panel1;
    }
}