namespace AegentVMS
{
    partial class ReceiveDevice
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ReceiveDevice));
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderReceiveDevice = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.lblStartDate = new System.Windows.Forms.Label();
            this.cbUser = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.txtDeviceName = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.DTPstartdate = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnSubmit = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.lblUser = new System.Windows.Forms.Label();
            this.lblCamera = new System.Windows.Forms.Label();
            this.lblEndDate = new System.Windows.Forms.Label();
            this.DTPenddate = new ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbUser)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtDeviceName)).BeginInit();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderReceiveDevice);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Location = new System.Drawing.Point(-1, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(659, 54);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 87;
            // 
            // lblHeaderReceiveDevice
            // 
            this.lblHeaderReceiveDevice.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderReceiveDevice.Location = new System.Drawing.Point(12, 9);
            this.lblHeaderReceiveDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderReceiveDevice.Name = "lblHeaderReceiveDevice";
            this.lblHeaderReceiveDevice.Size = new System.Drawing.Size(193, 33);
            this.lblHeaderReceiveDevice.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderReceiveDevice.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderReceiveDevice.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderReceiveDevice.TabIndex = 59;
            this.lblHeaderReceiveDevice.Values.Text = "Receive Device";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // lblStartDate
            // 
            this.lblStartDate.AutoSize = true;
            this.lblStartDate.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStartDate.Location = new System.Drawing.Point(14, 290);
            this.lblStartDate.Name = "lblStartDate";
            this.lblStartDate.Size = new System.Drawing.Size(108, 25);
            this.lblStartDate.TabIndex = 86;
            this.lblStartDate.Text = "Start Date";
            // 
            // cbUser
            // 
            this.cbUser.DropDownWidth = 200;
            this.cbUser.Location = new System.Drawing.Point(181, 161);
            this.cbUser.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbUser.MaxDropDownItems = 10;
            this.cbUser.MinimumSize = new System.Drawing.Size(0, 40);
            this.cbUser.Name = "cbUser";
            this.cbUser.Size = new System.Drawing.Size(411, 40);
            this.cbUser.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbUser.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbUser.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbUser.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbUser.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbUser.TabIndex = 2;
            // 
            // txtDeviceName
            // 
            this.txtDeviceName.DropDownWidth = 200;
            this.txtDeviceName.Location = new System.Drawing.Point(181, 56);
            this.txtDeviceName.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtDeviceName.MaxDropDownItems = 10;
            this.txtDeviceName.MinimumSize = new System.Drawing.Size(0, 40);
            this.txtDeviceName.Name = "txtDeviceName";
            this.txtDeviceName.Size = new System.Drawing.Size(411, 40);
            this.txtDeviceName.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtDeviceName.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtDeviceName.StateCommon.ComboBox.Border.Rounding = 0;
            this.txtDeviceName.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtDeviceName.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtDeviceName.TabIndex = 1;
            // 
            // DTPstartdate
            // 
            this.DTPstartdate.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.DTPstartdate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.DTPstartdate.Location = new System.Drawing.Point(181, 277);
            this.DTPstartdate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.DTPstartdate.MaximumSize = new System.Drawing.Size(450, 42);
            this.DTPstartdate.MinimumSize = new System.Drawing.Size(267, 42);
            this.DTPstartdate.Name = "DTPstartdate";
            this.DTPstartdate.Size = new System.Drawing.Size(411, 42);
            this.DTPstartdate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.DTPstartdate.StateCommon.Border.Rounding = 0;
            this.DTPstartdate.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.DTPstartdate.TabIndex = 3;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(424, 487);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(153, 52);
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
            this.btnCancel.TabIndex = 6;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnSubmit
            // 
            this.btnSubmit.Location = new System.Drawing.Point(181, 487);
            this.btnSubmit.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSubmit.Name = "btnSubmit";
            this.btnSubmit.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.Size = new System.Drawing.Size(205, 52);
            this.btnSubmit.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSubmit.StateCommon.Border.Rounding = 5;
            this.btnSubmit.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSubmit.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSubmit.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.TabIndex = 5;
            this.btnSubmit.Values.Text = "Submit";
            this.btnSubmit.Click += new System.EventHandler(this.btnSubmit_Click);
            // 
            // lblUser
            // 
            this.lblUser.AutoSize = true;
            this.lblUser.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblUser.Location = new System.Drawing.Point(14, 178);
            this.lblUser.Name = "lblUser";
            this.lblUser.Size = new System.Drawing.Size(57, 25);
            this.lblUser.TabIndex = 80;
            this.lblUser.Text = "User";
            // 
            // lblCamera
            // 
            this.lblCamera.AutoSize = true;
            this.lblCamera.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCamera.Location = new System.Drawing.Point(14, 67);
            this.lblCamera.Name = "lblCamera";
            this.lblCamera.Size = new System.Drawing.Size(87, 25);
            this.lblCamera.TabIndex = 79;
            this.lblCamera.Text = "Camera";
            // 
            // lblEndDate
            // 
            this.lblEndDate.AutoSize = true;
            this.lblEndDate.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblEndDate.Location = new System.Drawing.Point(14, 394);
            this.lblEndDate.Name = "lblEndDate";
            this.lblEndDate.Size = new System.Drawing.Size(101, 25);
            this.lblEndDate.TabIndex = 89;
            this.lblEndDate.Text = "End Date";
            // 
            // DTPenddate
            // 
            this.DTPenddate.CustomFormat = "MM/dd/yyyy hh:mm tt";
            this.DTPenddate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.DTPenddate.Location = new System.Drawing.Point(181, 380);
            this.DTPenddate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.DTPenddate.MaximumSize = new System.Drawing.Size(450, 42);
            this.DTPenddate.MinimumSize = new System.Drawing.Size(267, 42);
            this.DTPenddate.Name = "DTPenddate";
            this.DTPenddate.Size = new System.Drawing.Size(411, 42);
            this.DTPenddate.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.DTPenddate.StateCommon.Border.Rounding = 0;
            this.DTPenddate.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.DTPenddate.TabIndex = 4;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblCamera);
            this.panel1.Controls.Add(this.lblEndDate);
            this.panel1.Controls.Add(this.lblUser);
            this.panel1.Controls.Add(this.DTPenddate);
            this.panel1.Controls.Add(this.btnSubmit);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.lblStartDate);
            this.panel1.Controls.Add(this.DTPstartdate);
            this.panel1.Controls.Add(this.cbUser);
            this.panel1.Controls.Add(this.txtDeviceName);
            this.panel1.Location = new System.Drawing.Point(11, 59);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(647, 587);
            this.panel1.TabIndex = 90;
            // 
            // ReceiveDevice
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(670, 660);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.kryptonPanel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ReceiveDevice";
            this.Text = "ReceiveDevice - Aegent VMS";
            this.Load += new System.EventHandler(this.ReceiveDevice_Load);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbUser)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.txtDeviceName)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderReceiveDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private System.Windows.Forms.Label lblStartDate;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbUser;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox txtDeviceName;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker DTPstartdate;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSubmit;
        private System.Windows.Forms.Label lblUser;
        private System.Windows.Forms.Label lblCamera;
        private System.Windows.Forms.Label lblEndDate;
        private ComponentFactory.Krypton.Toolkit.KryptonDateTimePicker DTPenddate;
        private System.Windows.Forms.Panel panel1;
    }
}