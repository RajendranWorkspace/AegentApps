namespace AegentVMS
{
    partial class FormGenerateDeviceList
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormGenerateDeviceList));
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.lblHeaderGenerateDeviceList = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.pnlCustomFields = new ComponentFactory.Krypton.Docking.KryptonDockableNavigator();
            this.tabVehicle = new ComponentFactory.Krypton.Navigator.KryptonPage();
            this.panel3 = new System.Windows.Forms.Panel();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.txt_xmldata = new System.Windows.Forms.TextBox();
            this.btnGenerate = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblVehicle = new System.Windows.Forms.Label();
            this.cbVehicle = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.tabConnString = new ComponentFactory.Krypton.Navigator.KryptonPage();
            this.panel2 = new System.Windows.Forms.Panel();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.txtResult = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.txtIPAddress = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnGenerateConnString = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblResult = new System.Windows.Forms.Label();
            this.lblIPAddress = new System.Windows.Forms.Label();
            this.lblConnectionString = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pnlCustomFields)).BeginInit();
            this.pnlCustomFields.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.tabVehicle)).BeginInit();
            this.tabVehicle.SuspendLayout();
            this.panel3.SuspendLayout();
            this.groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbVehicle)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabConnString)).BeginInit();
            this.tabConnString.SuspendLayout();
            this.panel2.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(48, 24);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // lblHeaderGenerateDeviceList
            // 
            this.lblHeaderGenerateDeviceList.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderGenerateDeviceList.Location = new System.Drawing.Point(11, 7);
            this.lblHeaderGenerateDeviceList.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderGenerateDeviceList.Name = "lblHeaderGenerateDeviceList";
            this.lblHeaderGenerateDeviceList.Size = new System.Drawing.Size(174, 28);
            this.lblHeaderGenerateDeviceList.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderGenerateDeviceList.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderGenerateDeviceList.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderGenerateDeviceList.TabIndex = 59;
            this.lblHeaderGenerateDeviceList.Values.Text = "Generate Scripts";
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderGenerateDeviceList);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(1221, 43);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 47;
            // 
            // pnlCustomFields
            // 
            this.pnlCustomFields.Button.ButtonDisplayLogic = ComponentFactory.Krypton.Navigator.ButtonDisplayLogic.None;
            this.pnlCustomFields.Button.CloseButtonAction = ComponentFactory.Krypton.Navigator.CloseButtonAction.None;
            this.pnlCustomFields.Button.CloseButtonDisplay = ComponentFactory.Krypton.Navigator.ButtonDisplay.Hide;
            this.pnlCustomFields.Location = new System.Drawing.Point(11, 9);
            this.pnlCustomFields.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.pnlCustomFields.Name = "pnlCustomFields";
            this.pnlCustomFields.Pages.AddRange(new ComponentFactory.Krypton.Navigator.KryptonPage[] {
            this.tabVehicle,
            this.tabConnString});
            this.pnlCustomFields.SelectedIndex = 0;
            this.pnlCustomFields.Size = new System.Drawing.Size(1170, 807);
            this.pnlCustomFields.StateCommon.Tab.Content.Padding = new System.Windows.Forms.Padding(10);
            this.pnlCustomFields.TabIndex = 271;
            this.pnlCustomFields.Text = "kryptonDockableNavigator1";
            // 
            // tabVehicle
            // 
            this.tabVehicle.AutoHiddenSlideSize = new System.Drawing.Size(200, 200);
            this.tabVehicle.Controls.Add(this.panel3);
            this.tabVehicle.Flags = 65534;
            this.tabVehicle.LastVisibleSet = true;
            this.tabVehicle.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.tabVehicle.MinimumSize = new System.Drawing.Size(51, 50);
            this.tabVehicle.Name = "tabVehicle";
            this.tabVehicle.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.tabVehicle.Size = new System.Drawing.Size(1168, 761);
            this.tabVehicle.Text = "Vehicle";
            this.tabVehicle.ToolTipTitle = "Page ToolTip";
            this.tabVehicle.UniqueName = "DFA7571B91B9406E7E9AE828C119D79F";
            // 
            // panel3
            // 
            this.panel3.Controls.Add(this.groupBox1);
            this.panel3.Location = new System.Drawing.Point(5, 12);
            this.panel3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(685, 590);
            this.panel3.TabIndex = 271;
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.txt_xmldata);
            this.groupBox1.Controls.Add(this.btnGenerate);
            this.groupBox1.Controls.Add(this.lblVehicle);
            this.groupBox1.Controls.Add(this.cbVehicle);
            this.groupBox1.Location = new System.Drawing.Point(16, 6);
            this.groupBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Padding = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBox1.Size = new System.Drawing.Size(652, 575);
            this.groupBox1.TabIndex = 270;
            this.groupBox1.TabStop = false;
            // 
            // txt_xmldata
            // 
            this.txt_xmldata.Location = new System.Drawing.Point(25, 94);
            this.txt_xmldata.Multiline = true;
            this.txt_xmldata.Name = "txt_xmldata";
            this.txt_xmldata.Size = new System.Drawing.Size(600, 477);
            this.txt_xmldata.TabIndex = 268;
            // 
            // btnGenerate
            // 
            this.btnGenerate.Location = new System.Drawing.Point(473, 26);
            this.btnGenerate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnGenerate.Name = "btnGenerate";
            this.btnGenerate.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.Size = new System.Drawing.Size(153, 48);
            this.btnGenerate.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnGenerate.StateCommon.Border.Rounding = 5;
            this.btnGenerate.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnGenerate.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnGenerate.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerate.TabIndex = 2;
            this.btnGenerate.Values.Text = "Generate";
            this.btnGenerate.Click += new System.EventHandler(this.btnGenerate_Click);
            // 
            // lblVehicle
            // 
            this.lblVehicle.AutoSize = true;
            this.lblVehicle.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVehicle.Location = new System.Drawing.Point(21, 10);
            this.lblVehicle.Name = "lblVehicle";
            this.lblVehicle.Size = new System.Drawing.Size(64, 20);
            this.lblVehicle.TabIndex = 265;
            this.lblVehicle.Text = "Vehicle";
            // 
            // cbVehicle
            // 
            this.cbVehicle.DropDownWidth = 250;
            this.cbVehicle.Location = new System.Drawing.Point(26, 40);
            this.cbVehicle.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbVehicle.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbVehicle.Name = "cbVehicle";
            this.cbVehicle.Size = new System.Drawing.Size(387, 40);
            this.cbVehicle.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbVehicle.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0);
            this.cbVehicle.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbVehicle.TabIndex = 1;
            // 
            // tabConnString
            // 
            this.tabConnString.AutoHiddenSlideSize = new System.Drawing.Size(200, 200);
            this.tabConnString.Controls.Add(this.panel2);
            this.tabConnString.Flags = 65534;
            this.tabConnString.LastVisibleSet = true;
            this.tabConnString.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.tabConnString.MinimumSize = new System.Drawing.Size(51, 50);
            this.tabConnString.Name = "tabConnString";
            this.tabConnString.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.tabConnString.Size = new System.Drawing.Size(1168, 761);
            this.tabConnString.StateCommon.Tab.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.tabConnString.Text = "Connection String";
            this.tabConnString.ToolTipTitle = "Page ToolTip";
            this.tabConnString.UniqueName = "2BD37E91EA9E4499F3B75E4AB847BE8C";
            this.tabConnString.Click += new System.EventHandler(this.tabConnString_Click);
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.groupBox2);
            this.panel2.Location = new System.Drawing.Point(3, 12);
            this.panel2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1033, 592);
            this.panel2.TabIndex = 272;
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.txtResult);
            this.groupBox2.Controls.Add(this.txtIPAddress);
            this.groupBox2.Controls.Add(this.btnCancel);
            this.groupBox2.Controls.Add(this.btnGenerateConnString);
            this.groupBox2.Controls.Add(this.lblResult);
            this.groupBox2.Controls.Add(this.lblIPAddress);
            this.groupBox2.Controls.Add(this.lblConnectionString);
            this.groupBox2.Location = new System.Drawing.Point(19, 10);
            this.groupBox2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Padding = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBox2.Size = new System.Drawing.Size(1004, 567);
            this.groupBox2.TabIndex = 271;
            this.groupBox2.TabStop = false;
            // 
            // txtResult
            // 
            this.txtResult.Location = new System.Drawing.Point(169, 161);
            this.txtResult.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtResult.Multiline = true;
            this.txtResult.Name = "txtResult";
            this.txtResult.Size = new System.Drawing.Size(820, 387);
            this.txtResult.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtResult.StateActive.Border.Rounding = 0;
            this.txtResult.StateActive.Border.Width = 1;
            this.txtResult.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtResult.TabIndex = 4;
            this.txtResult.WordWrap = false;
            // 
            // txtIPAddress
            // 
            this.txtIPAddress.Location = new System.Drawing.Point(169, 94);
            this.txtIPAddress.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtIPAddress.Name = "txtIPAddress";
            this.txtIPAddress.Size = new System.Drawing.Size(419, 42);
            this.txtIPAddress.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtIPAddress.StateActive.Border.Rounding = 0;
            this.txtIPAddress.StateActive.Border.Width = 1;
            this.txtIPAddress.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtIPAddress.TabIndex = 1;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(838, 83);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.Size = new System.Drawing.Size(151, 48);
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
            this.btnCancel.TabIndex = 3;
            this.btnCancel.Values.Text = "Cancel";
            // 
            // btnGenerateConnString
            // 
            this.btnGenerateConnString.Location = new System.Drawing.Point(657, 83);
            this.btnGenerateConnString.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnGenerateConnString.Name = "btnGenerateConnString";
            this.btnGenerateConnString.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.Size = new System.Drawing.Size(154, 48);
            this.btnGenerateConnString.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnGenerateConnString.StateCommon.Border.Rounding = 5;
            this.btnGenerateConnString.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnGenerateConnString.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnGenerateConnString.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnGenerateConnString.TabIndex = 2;
            this.btnGenerateConnString.Values.Text = "Generate";
            this.btnGenerateConnString.Click += new System.EventHandler(this.btnGenerateConnString_Click);
            // 
            // lblResult
            // 
            this.lblResult.AutoSize = true;
            this.lblResult.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblResult.Location = new System.Drawing.Point(15, 161);
            this.lblResult.Name = "lblResult";
            this.lblResult.Size = new System.Drawing.Size(67, 20);
            this.lblResult.TabIndex = 269;
            this.lblResult.Text = "Result :";
            // 
            // lblIPAddress
            // 
            this.lblIPAddress.AutoSize = true;
            this.lblIPAddress.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblIPAddress.Location = new System.Drawing.Point(15, 94);
            this.lblIPAddress.Name = "lblIPAddress";
            this.lblIPAddress.Size = new System.Drawing.Size(101, 20);
            this.lblIPAddress.TabIndex = 267;
            this.lblIPAddress.Text = "IP Address :";
            // 
            // lblConnectionString
            // 
            this.lblConnectionString.AutoSize = true;
            this.lblConnectionString.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblConnectionString.Location = new System.Drawing.Point(15, 18);
            this.lblConnectionString.Name = "lblConnectionString";
            this.lblConnectionString.Size = new System.Drawing.Size(216, 20);
            this.lblConnectionString.TabIndex = 266;
            this.lblConnectionString.Text = "Generate Connection String";
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.pnlCustomFields);
            this.panel1.Location = new System.Drawing.Point(11, 47);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1148, 813);
            this.panel1.TabIndex = 272;
            // 
            // FormGenerateDeviceList
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1221, 844);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.kryptonPanel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormGenerateDeviceList";
            this.Text = "Generate DeviceList - Aegent VMS";
            this.Load += new System.EventHandler(this.GenerateDeviceList_Load);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pnlCustomFields)).EndInit();
            this.pnlCustomFields.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.tabVehicle)).EndInit();
            this.tabVehicle.ResumeLayout(false);
            this.panel3.ResumeLayout(false);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbVehicle)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.tabConnString)).EndInit();
            this.tabConnString.ResumeLayout(false);
            this.panel2.ResumeLayout(false);
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderGenerateDeviceList;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Docking.KryptonDockableNavigator pnlCustomFields;
        private ComponentFactory.Krypton.Navigator.KryptonPage tabVehicle;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.TextBox txt_xmldata;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnGenerate;
        private System.Windows.Forms.Label lblVehicle;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbVehicle;
        private ComponentFactory.Krypton.Navigator.KryptonPage tabConnString;
        private System.Windows.Forms.GroupBox groupBox2;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnGenerateConnString;
        private System.Windows.Forms.Label lblResult;
        private System.Windows.Forms.Label lblIPAddress;
        private System.Windows.Forms.Label lblConnectionString;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtResult;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtIPAddress;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.Panel panel3;
    }
}