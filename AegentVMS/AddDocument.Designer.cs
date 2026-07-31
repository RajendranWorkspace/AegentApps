namespace AegentVMS
{
    partial class AddDocument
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddDocument));
            this.DocGridView = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.View = new System.Windows.Forms.DataGridViewImageColumn();
            this.panel1 = new System.Windows.Forms.Panel();
            this.btnDocType = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblDocType = new System.Windows.Forms.Label();
            this.cbDocType = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnAddDoc = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblDesc = new System.Windows.Forms.Label();
            this.txt_Description = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.btnlocalfolder = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.txtFolderPath = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblChooseFile = new System.Windows.Forms.Label();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderAddDocument = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.dataGridViewImageColumn1 = new System.Windows.Forms.DataGridViewImageColumn();
            this.panel2 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.DocGridView)).BeginInit();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbDocType)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            this.panel2.SuspendLayout();
            this.SuspendLayout();
            // 
            // DocGridView
            // 
            this.DocGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.DocGridView.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.View});
            this.DocGridView.Location = new System.Drawing.Point(13, 294);
            this.DocGridView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.DocGridView.Name = "DocGridView";
            this.DocGridView.RowHeadersWidth = 51;
            this.DocGridView.RowTemplate.Height = 24;
            this.DocGridView.Size = new System.Drawing.Size(1453, 448);
            this.DocGridView.StateCommon.Background.Color1 = System.Drawing.Color.White;
            this.DocGridView.StateCommon.Background.Color2 = System.Drawing.Color.White;
            this.DocGridView.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.DocGridView.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.DocGridView.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.DocGridView.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.DocGridView.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.DocGridView.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.DocGridView.TabIndex = 165;
            this.DocGridView.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DocGridView_CellContentClick);
            // 
            // View
            // 
            this.View.HeaderText = "View";
            this.View.Image = ((System.Drawing.Image)(resources.GetObject("View.Image")));
            this.View.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.View.MinimumWidth = 6;
            this.View.Name = "View";
            this.View.Width = 125;
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.WhiteSmoke;
            this.panel1.Controls.Add(this.btnDocType);
            this.panel1.Controls.Add(this.lblDocType);
            this.panel1.Controls.Add(this.cbDocType);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.btnAddDoc);
            this.panel1.Controls.Add(this.lblDesc);
            this.panel1.Controls.Add(this.txt_Description);
            this.panel1.Controls.Add(this.btnlocalfolder);
            this.panel1.Controls.Add(this.txtFolderPath);
            this.panel1.Controls.Add(this.lblChooseFile);
            this.panel1.Location = new System.Drawing.Point(12, 13);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1443, 275);
            this.panel1.TabIndex = 168;
            // 
            // btnDocType
            // 
            this.btnDocType.Location = new System.Drawing.Point(435, 62);
            this.btnDocType.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnDocType.Name = "btnDocType";
            this.btnDocType.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.Size = new System.Drawing.Size(51, 52);
            this.btnDocType.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnDocType.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnDocType.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnDocType.StateCommon.Border.Rounding = 5;
            this.btnDocType.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnDocType.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDocType.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnDocType.StateNormal.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDocType.TabIndex = 2;
            this.btnDocType.Values.Text = "+";
            this.btnDocType.Click += new System.EventHandler(this.btnDocType_Click);
            // 
            // lblDocType
            // 
            this.lblDocType.AutoSize = true;
            this.lblDocType.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDocType.Location = new System.Drawing.Point(19, 26);
            this.lblDocType.Name = "lblDocType";
            this.lblDocType.Size = new System.Drawing.Size(163, 25);
            this.lblDocType.TabIndex = 176;
            this.lblDocType.Text = "Document Type";
            // 
            // cbDocType
            // 
            this.cbDocType.DropDownWidth = 200;
            this.cbDocType.Location = new System.Drawing.Point(24, 72);
            this.cbDocType.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbDocType.MinimumSize = new System.Drawing.Size(0, 50);
            this.cbDocType.Name = "cbDocType";
            this.cbDocType.Size = new System.Drawing.Size(387, 50);
            this.cbDocType.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbDocType.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0);
            this.cbDocType.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbDocType.TabIndex = 1;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(1202, 172);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.Size = new System.Drawing.Size(233, 60);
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
            this.btnCancel.TabIndex = 7;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnAddDoc
            // 
            this.btnAddDoc.Location = new System.Drawing.Point(1202, 62);
            this.btnAddDoc.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnAddDoc.Name = "btnAddDoc";
            this.btnAddDoc.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.Size = new System.Drawing.Size(233, 60);
            this.btnAddDoc.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnAddDoc.StateCommon.Border.Rounding = 5;
            this.btnAddDoc.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnAddDoc.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddDoc.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnAddDoc.TabIndex = 6;
            this.btnAddDoc.Values.Text = "Add Document";
            this.btnAddDoc.Click += new System.EventHandler(this.btnAddDoc_Click);
            // 
            // lblDesc
            // 
            this.lblDesc.AutoSize = true;
            this.lblDesc.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDesc.Location = new System.Drawing.Point(584, 26);
            this.lblDesc.Name = "lblDesc";
            this.lblDesc.Size = new System.Drawing.Size(120, 25);
            this.lblDesc.TabIndex = 172;
            this.lblDesc.Text = "Description";
            // 
            // txt_Description
            // 
            this.txt_Description.Location = new System.Drawing.Point(589, 62);
            this.txt_Description.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txt_Description.MinimumSize = new System.Drawing.Size(0, 200);
            this.txt_Description.Multiline = true;
            this.txt_Description.Name = "txt_Description";
            this.txt_Description.Size = new System.Drawing.Size(584, 400);
            this.txt_Description.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txt_Description.StateActive.Border.Rounding = 0;
            this.txt_Description.StateActive.Border.Width = 1;
            this.txt_Description.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txt_Description.TabIndex = 5;
            // 
            // btnlocalfolder
            // 
            this.btnlocalfolder.Location = new System.Drawing.Point(435, 180);
            this.btnlocalfolder.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnlocalfolder.Name = "btnlocalfolder";
            this.btnlocalfolder.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.Size = new System.Drawing.Size(128, 52);
            this.btnlocalfolder.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnlocalfolder.StateCommon.Border.Rounding = 5;
            this.btnlocalfolder.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnlocalfolder.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnlocalfolder.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StateTracking.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.StateTracking.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnlocalfolder.TabIndex = 3;
            this.btnlocalfolder.Values.Text = "Browse";
            this.btnlocalfolder.Click += new System.EventHandler(this.btnlocalfolder_Click);
            // 
            // txtFolderPath
            // 
            this.txtFolderPath.Location = new System.Drawing.Point(24, 186);
            this.txtFolderPath.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.txtFolderPath.Name = "txtFolderPath";
            this.txtFolderPath.Size = new System.Drawing.Size(387, 46);
            this.txtFolderPath.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtFolderPath.StateActive.Border.Rounding = 0;
            this.txtFolderPath.StateActive.Border.Width = 1;
            this.txtFolderPath.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtFolderPath.TabIndex = 4;
            // 
            // lblChooseFile
            // 
            this.lblChooseFile.AutoSize = true;
            this.lblChooseFile.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblChooseFile.Location = new System.Drawing.Point(19, 144);
            this.lblChooseFile.Name = "lblChooseFile";
            this.lblChooseFile.Size = new System.Drawing.Size(127, 25);
            this.lblChooseFile.TabIndex = 170;
            this.lblChooseFile.Text = "Choose File";
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderAddDocument);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(1469, 54);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 175;
            // 
            // lblHeaderAddDocument
            // 
            this.lblHeaderAddDocument.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderAddDocument.Location = new System.Drawing.Point(12, 9);
            this.lblHeaderAddDocument.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderAddDocument.Name = "lblHeaderAddDocument";
            this.lblHeaderAddDocument.Size = new System.Drawing.Size(131, 33);
            this.lblHeaderAddDocument.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderAddDocument.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderAddDocument.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderAddDocument.TabIndex = 59;
            this.lblHeaderAddDocument.Values.Text = "Document";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // dataGridViewImageColumn1
            // 
            this.dataGridViewImageColumn1.HeaderText = "View";
            this.dataGridViewImageColumn1.Image = ((System.Drawing.Image)(resources.GetObject("dataGridViewImageColumn1.Image")));
            this.dataGridViewImageColumn1.ImageLayout = System.Windows.Forms.DataGridViewImageCellLayout.Zoom;
            this.dataGridViewImageColumn1.MinimumWidth = 6;
            this.dataGridViewImageColumn1.Name = "dataGridViewImageColumn1";
            this.dataGridViewImageColumn1.Width = 125;
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.panel1);
            this.panel2.Controls.Add(this.DocGridView);
            this.panel2.Location = new System.Drawing.Point(0, 59);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1467, 771);
            this.panel2.TabIndex = 176;
            // 
            // AddDocument
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1469, 840);
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.kryptonPanel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "AddDocument";
            this.Text = "Add Document - Aegent VMS";
            this.Load += new System.EventHandler(this.AddDocument_Load);
            ((System.ComponentModel.ISupportInitialize)(this.DocGridView)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbDocType)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            this.panel2.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView DocGridView;
        private System.Windows.Forms.Panel panel1;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnAddDoc;
        private System.Windows.Forms.Label lblDesc;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txt_Description;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnlocalfolder;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtFolderPath;
        private System.Windows.Forms.Label lblChooseFile;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderAddDocument;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private System.Windows.Forms.DataGridViewImageColumn View;
        private System.Windows.Forms.DataGridViewImageColumn dataGridViewImageColumn1;
        private System.Windows.Forms.Label lblDocType;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbDocType;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnDocType;
        private System.Windows.Forms.Panel panel2;
    }
}