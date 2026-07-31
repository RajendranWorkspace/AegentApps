namespace AegentVMS
{
    partial class FormSelectDevice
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormSelectDevice));
            this.btnSubmit = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnMoveDeviceToCamList = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnMoveSelecedDevice = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.listBoxAccess = new ComponentFactory.Krypton.Toolkit.KryptonListBox();
            this.listBoxCameras = new ComponentFactory.Krypton.Toolkit.KryptonListBox();
            this.lblSelectDevice = new System.Windows.Forms.Label();
            this.txtSearchCamera = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblFilterDevice = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnSubmit
            // 
            this.btnSubmit.Location = new System.Drawing.Point(285, 605);
            this.btnSubmit.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSubmit.Name = "btnSubmit";
            this.btnSubmit.OverrideDefault.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.OverrideDefault.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.OverrideDefault.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.OverrideFocus.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.OverrideFocus.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.OverrideFocus.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.Size = new System.Drawing.Size(139, 48);
            this.btnSubmit.StateCommon.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StateCommon.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.StateCommon.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSubmit.StateCommon.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.StateCommon.Border.Rounding = 5;
            this.btnSubmit.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSubmit.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSubmit.StateCommon.Content.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.StateCommon.Content.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.btnSubmit.StateNormal.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StateNormal.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.StateNormal.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.StatePressed.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StatePressed.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.StatePressed.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.StateTracking.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StateTracking.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.StateTracking.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnSubmit.TabIndex = 6;
            this.btnSubmit.Values.Text = "Submit";
            this.btnSubmit.Click += new System.EventHandler(this.btnSubmit_Click);
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(462, 605);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.Size = new System.Drawing.Size(132, 48);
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
            this.btnCancel.StatePressed.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StatePressed.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StatePressed.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.StateTracking.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateTracking.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateTracking.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnCancel.TabIndex = 7;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnMoveDeviceToCamList
            // 
            this.btnMoveDeviceToCamList.Location = new System.Drawing.Point(402, 366);
            this.btnMoveDeviceToCamList.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnMoveDeviceToCamList.Name = "btnMoveDeviceToCamList";
            this.btnMoveDeviceToCamList.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.OverrideDefault.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.OverrideFocus.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.Size = new System.Drawing.Size(75, 48);
            this.btnMoveDeviceToCamList.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnMoveDeviceToCamList.StateCommon.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.StateCommon.Border.Rounding = 5;
            this.btnMoveDeviceToCamList.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnMoveDeviceToCamList.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMoveDeviceToCamList.StateCommon.Content.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.StateCommon.Content.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.btnMoveDeviceToCamList.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateNormal.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StatePressed.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.StateTracking.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateTracking.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateTracking.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveDeviceToCamList.TabIndex = 4;
            this.btnMoveDeviceToCamList.Values.Text = "<";
            this.btnMoveDeviceToCamList.Click += new System.EventHandler(this.btnMoveDeviceToCamList_Click);
            // 
            // btnMoveSelecedDevice
            // 
            this.btnMoveSelecedDevice.Location = new System.Drawing.Point(402, 278);
            this.btnMoveSelecedDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnMoveSelecedDevice.Name = "btnMoveSelecedDevice";
            this.btnMoveSelecedDevice.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.OverrideDefault.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveSelecedDevice.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.OverrideFocus.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveSelecedDevice.Size = new System.Drawing.Size(75, 48);
            this.btnMoveSelecedDevice.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveSelecedDevice.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnMoveSelecedDevice.StateCommon.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveSelecedDevice.StateCommon.Border.Rounding = 5;
            this.btnMoveSelecedDevice.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnMoveSelecedDevice.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMoveSelecedDevice.StateCommon.Content.ShortText.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveSelecedDevice.StateCommon.Content.ShortText.Trim = ComponentFactory.Krypton.Toolkit.PaletteTextTrim.Inherit;
            this.btnMoveSelecedDevice.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateNormal.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveSelecedDevice.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StatePressed.Back.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.btnMoveSelecedDevice.TabIndex = 3;
            this.btnMoveSelecedDevice.Values.Text = ">";
            this.btnMoveSelecedDevice.Click += new System.EventHandler(this.btnMoveSelecedDevice_Click);
            // 
            // listBoxAccess
            // 
            this.listBoxAccess.Location = new System.Drawing.Point(504, 142);
            this.listBoxAccess.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.listBoxAccess.Name = "listBoxAccess";
            this.listBoxAccess.Size = new System.Drawing.Size(342, 434);
            this.listBoxAccess.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.listBoxAccess.TabIndex = 5;
            // 
            // listBoxCameras
            // 
            this.listBoxCameras.Location = new System.Drawing.Point(28, 142);
            this.listBoxCameras.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.listBoxCameras.Name = "listBoxCameras";
            this.listBoxCameras.Size = new System.Drawing.Size(342, 434);
            this.listBoxCameras.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.listBoxCameras.TabIndex = 2;
            // 
            // lblSelectDevice
            // 
            this.lblSelectDevice.AutoSize = true;
            this.lblSelectDevice.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblSelectDevice.Location = new System.Drawing.Point(500, 101);
            this.lblSelectDevice.Name = "lblSelectDevice";
            this.lblSelectDevice.Size = new System.Drawing.Size(131, 20);
            this.lblSelectDevice.TabIndex = 61;
            this.lblSelectDevice.Text = "Selected Device";
            // 
            // txtSearchCamera
            // 
            this.txtSearchCamera.Location = new System.Drawing.Point(28, 78);
            this.txtSearchCamera.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtSearchCamera.Name = "txtSearchCamera";
            this.txtSearchCamera.Size = new System.Drawing.Size(342, 42);
            this.txtSearchCamera.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtSearchCamera.StateActive.Border.ImageStyle = ComponentFactory.Krypton.Toolkit.PaletteImageStyle.Inherit;
            this.txtSearchCamera.StateActive.Border.Rounding = 0;
            this.txtSearchCamera.StateActive.Border.Width = 1;
            this.txtSearchCamera.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtSearchCamera.TabIndex = 1;
            // 
            // lblFilterDevice
            // 
            this.lblFilterDevice.AutoSize = true;
            this.lblFilterDevice.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblFilterDevice.Location = new System.Drawing.Point(23, 43);
            this.lblFilterDevice.Name = "lblFilterDevice";
            this.lblFilterDevice.Size = new System.Drawing.Size(185, 20);
            this.lblFilterDevice.TabIndex = 64;
            this.lblFilterDevice.Text = "Filter Available Devices";
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblFilterDevice);
            this.panel1.Controls.Add(this.lblSelectDevice);
            this.panel1.Controls.Add(this.txtSearchCamera);
            this.panel1.Controls.Add(this.listBoxCameras);
            this.panel1.Controls.Add(this.btnSubmit);
            this.panel1.Controls.Add(this.listBoxAccess);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.btnMoveSelecedDevice);
            this.panel1.Controls.Add(this.btnMoveDeviceToCamList);
            this.panel1.Location = new System.Drawing.Point(11, 10);
            this.panel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(884, 681);
            this.panel1.TabIndex = 65;
            // 
            // FormSelectDevice
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(905, 701);
            this.Controls.Add(this.panel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormSelectDevice";
            this.Text = "Select Device - Aegent VMS";
            this.Load += new System.EventHandler(this.SelectDevice_Load);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSubmit;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnMoveDeviceToCamList;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnMoveSelecedDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonListBox listBoxAccess;
        private ComponentFactory.Krypton.Toolkit.KryptonListBox listBoxCameras;
        private System.Windows.Forms.Label lblSelectDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtSearchCamera;
        private System.Windows.Forms.Label lblFilterDevice;
        private System.Windows.Forms.Panel panel1;
    }
}