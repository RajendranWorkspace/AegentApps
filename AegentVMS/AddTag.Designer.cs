namespace AegentVMS
{
    partial class AddTag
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddTag));
            this.btnPopupCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.addgroupPanel = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeader = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.btnPopupSave = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.txtTagName = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblTagPrompt = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.addgroupPanel)).BeginInit();
            this.addgroupPanel.SuspendLayout();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnPopupCancel
            // 
            this.btnPopupCancel.Location = new System.Drawing.Point(278, 176);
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
            this.addgroupPanel.Size = new System.Drawing.Size(553, 54);
            this.addgroupPanel.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.addgroupPanel.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.addgroupPanel.TabIndex = 64;
            // 
            // lblHeader
            // 
            this.lblHeader.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeader.Location = new System.Drawing.Point(12, 9);
            this.lblHeader.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeader.Name = "lblHeader";
            this.lblHeader.Size = new System.Drawing.Size(111, 33);
            this.lblHeader.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeader.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeader.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeader.TabIndex = 59;
            this.lblHeader.Values.Text = "Add Tag";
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
            this.btnPopupSave.Location = new System.Drawing.Point(105, 176);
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
            // txtTagName
            // 
            this.txtTagName.Location = new System.Drawing.Point(19, 80);
            this.txtTagName.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtTagName.Name = "txtTagName";
            this.txtTagName.Size = new System.Drawing.Size(510, 46);
            this.txtTagName.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtTagName.StateActive.Border.Rounding = 0;
            this.txtTagName.StateActive.Border.Width = 1;
            this.txtTagName.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtTagName.TabIndex = 1;
            // 
            // lblTagPrompt
            // 
            this.lblTagPrompt.AutoSize = true;
            this.lblTagPrompt.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTagPrompt.Location = new System.Drawing.Point(14, 22);
            this.lblTagPrompt.Name = "lblTagPrompt";
            this.lblTagPrompt.Size = new System.Drawing.Size(111, 25);
            this.lblTagPrompt.TabIndex = 63;
            this.lblTagPrompt.Text = "Tag Name";
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblTagPrompt);
            this.panel1.Controls.Add(this.btnPopupCancel);
            this.panel1.Controls.Add(this.txtTagName);
            this.panel1.Controls.Add(this.btnPopupSave);
            this.panel1.Location = new System.Drawing.Point(0, 52);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(547, 291);
            this.panel1.TabIndex = 65;
            // 
            // AddTag
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(553, 342);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.addgroupPanel);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "AddTag";
            this.Text = "Add Tag - Aegent VMS";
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
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtTagName;
        private System.Windows.Forms.Label lblTagPrompt;
        private System.Windows.Forms.Panel panel1;
    }
}