namespace AegentVMS
{
    partial class MapUserAccess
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MapUserAccess));
            this.kryptonPanel1 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderMapUserAccess = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.kryptonLabel1 = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.cbUser = new ComponentFactory.Krypton.Toolkit.KryptonComboBox();
            this.lblUserName = new System.Windows.Forms.Label();
            this.lblDeviceAccess = new System.Windows.Forms.Label();
            this.lblAvailableDevices = new System.Windows.Forms.Label();
            this.listBoxCameras = new ComponentFactory.Krypton.Toolkit.KryptonListBox();
            this.listBoxAccess = new ComponentFactory.Krypton.Toolkit.KryptonListBox();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnMoveDeviceToCamList = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnMoveSelecedDevice = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnSubmit = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnMoveAllToAccessList = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnMoveAlltoCameraList = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).BeginInit();
            this.kryptonPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbUser)).BeginInit();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // kryptonPanel1
            // 
            this.kryptonPanel1.Controls.Add(this.lblHeaderMapUserAccess);
            this.kryptonPanel1.Controls.Add(this.kryptonLabel1);
            this.kryptonPanel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonPanel1.Name = "kryptonPanel1";
            this.kryptonPanel1.PanelBackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.ContextMenuHeading;
            this.kryptonPanel1.Size = new System.Drawing.Size(1394, 54);
            this.kryptonPanel1.StateCommon.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.StateCommon.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel1.TabIndex = 46;
            // 
            // lblHeaderMapUserAccess
            // 
            this.lblHeaderMapUserAccess.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderMapUserAccess.Location = new System.Drawing.Point(12, 9);
            this.lblHeaderMapUserAccess.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderMapUserAccess.Name = "lblHeaderMapUserAccess";
            this.lblHeaderMapUserAccess.Size = new System.Drawing.Size(238, 33);
            this.lblHeaderMapUserAccess.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderMapUserAccess.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderMapUserAccess.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderMapUserAccess.TabIndex = 59;
            this.lblHeaderMapUserAccess.Values.Text = "Map Device Access";
            // 
            // kryptonLabel1
            // 
            this.kryptonLabel1.Location = new System.Drawing.Point(0, 0);
            this.kryptonLabel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.kryptonLabel1.Name = "kryptonLabel1";
            this.kryptonLabel1.Size = new System.Drawing.Size(56, 29);
            this.kryptonLabel1.TabIndex = 0;
            // 
            // cbUser
            // 
            this.cbUser.DropDownHeight = 500;
            this.cbUser.DropDownWidth = 250;
            this.cbUser.Location = new System.Drawing.Point(112, 29);
            this.cbUser.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cbUser.MaximumSize = new System.Drawing.Size(654, 27);
            this.cbUser.MinimumSize = new System.Drawing.Size(338, 20);
            this.cbUser.Name = "cbUser";
            this.cbUser.Size = new System.Drawing.Size(456, 27);
            this.cbUser.StateActive.ComboBox.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.cbUser.StateCommon.ComboBox.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.cbUser.StateCommon.ComboBox.Border.Rounding = 0;
            this.cbUser.StateCommon.ComboBox.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbUser.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(10);
            this.cbUser.TabIndex = 1;
            // 
            // lblUserName
            // 
            this.lblUserName.AutoSize = true;
            this.lblUserName.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblUserName.Location = new System.Drawing.Point(23, 29);
            this.lblUserName.Name = "lblUserName";
            this.lblUserName.Size = new System.Drawing.Size(57, 25);
            this.lblUserName.TabIndex = 47;
            this.lblUserName.Text = "User";
            // 
            // lblDeviceAccess
            // 
            this.lblDeviceAccess.AutoSize = true;
            this.lblDeviceAccess.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDeviceAccess.Location = new System.Drawing.Point(875, 96);
            this.lblDeviceAccess.Name = "lblDeviceAccess";
            this.lblDeviceAccess.Size = new System.Drawing.Size(154, 25);
            this.lblDeviceAccess.TabIndex = 49;
            this.lblDeviceAccess.Text = "Device Access";
            // 
            // lblAvailableDevices
            // 
            this.lblAvailableDevices.AutoSize = true;
            this.lblAvailableDevices.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblAvailableDevices.Location = new System.Drawing.Point(107, 96);
            this.lblAvailableDevices.Name = "lblAvailableDevices";
            this.lblAvailableDevices.Size = new System.Drawing.Size(183, 25);
            this.lblAvailableDevices.TabIndex = 50;
            this.lblAvailableDevices.Text = "Available Devices";
            // 
            // listBoxCameras
            // 
            this.listBoxCameras.Location = new System.Drawing.Point(112, 139);
            this.listBoxCameras.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.listBoxCameras.Name = "listBoxCameras";
            this.listBoxCameras.Size = new System.Drawing.Size(456, 495);
            this.listBoxCameras.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.listBoxCameras.TabIndex = 2;
            // 
            // listBoxAccess
            // 
            this.listBoxAccess.Location = new System.Drawing.Point(879, 139);
            this.listBoxAccess.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.listBoxAccess.Name = "listBoxAccess";
            this.listBoxAccess.Size = new System.Drawing.Size(456, 495);
            this.listBoxAccess.StateCommon.Item.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.listBoxAccess.TabIndex = 3;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(750, 682);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.Size = new System.Drawing.Size(148, 60);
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
            this.btnCancel.TabIndex = 9;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnMoveDeviceToCamList
            // 
            this.btnMoveDeviceToCamList.Location = new System.Drawing.Point(682, 282);
            this.btnMoveDeviceToCamList.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnMoveDeviceToCamList.Name = "btnMoveDeviceToCamList";
            this.btnMoveDeviceToCamList.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.Size = new System.Drawing.Size(84, 60);
            this.btnMoveDeviceToCamList.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnMoveDeviceToCamList.StateCommon.Border.Rounding = 5;
            this.btnMoveDeviceToCamList.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnMoveDeviceToCamList.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMoveDeviceToCamList.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateTracking.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.StateTracking.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveDeviceToCamList.TabIndex = 5;
            this.btnMoveDeviceToCamList.Values.Text = "<";
            this.btnMoveDeviceToCamList.Click += new System.EventHandler(this.btnMoveDeviceToCamList_Click);
            // 
            // btnMoveSelecedDevice
            // 
            this.btnMoveSelecedDevice.Location = new System.Drawing.Point(682, 139);
            this.btnMoveSelecedDevice.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnMoveSelecedDevice.Name = "btnMoveSelecedDevice";
            this.btnMoveSelecedDevice.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.Size = new System.Drawing.Size(84, 60);
            this.btnMoveSelecedDevice.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnMoveSelecedDevice.StateCommon.Border.Rounding = 5;
            this.btnMoveSelecedDevice.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnMoveSelecedDevice.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMoveSelecedDevice.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveSelecedDevice.TabIndex = 4;
            this.btnMoveSelecedDevice.Values.Text = ">";
            this.btnMoveSelecedDevice.Click += new System.EventHandler(this.btnMoveSelecedDevice_Click);
            // 
            // btnSubmit
            // 
            this.btnSubmit.Location = new System.Drawing.Point(587, 682);
            this.btnSubmit.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSubmit.Name = "btnSubmit";
            this.btnSubmit.OverrideDefault.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.OverrideDefault.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.OverrideFocus.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.OverrideFocus.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.Size = new System.Drawing.Size(156, 60);
            this.btnSubmit.StateCommon.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StateCommon.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnSubmit.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnSubmit.StateCommon.Border.Rounding = 5;
            this.btnSubmit.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnSubmit.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSubmit.StateNormal.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StateNormal.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.StatePressed.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StatePressed.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.StateTracking.Back.Color1 = System.Drawing.Color.Green;
            this.btnSubmit.StateTracking.Back.Color2 = System.Drawing.Color.Green;
            this.btnSubmit.TabIndex = 8;
            this.btnSubmit.Values.Text = "Submit";
            this.btnSubmit.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // btnMoveAllToAccessList
            // 
            this.btnMoveAllToAccessList.Location = new System.Drawing.Point(682, 415);
            this.btnMoveAllToAccessList.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnMoveAllToAccessList.Name = "btnMoveAllToAccessList";
            this.btnMoveAllToAccessList.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.Size = new System.Drawing.Size(84, 60);
            this.btnMoveAllToAccessList.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnMoveAllToAccessList.StateCommon.Border.Rounding = 5;
            this.btnMoveAllToAccessList.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnMoveAllToAccessList.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMoveAllToAccessList.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnMoveAllToAccessList.TabIndex = 6;
            this.btnMoveAllToAccessList.Values.Text = ">>";
            this.btnMoveAllToAccessList.Click += new System.EventHandler(this.btnMoveAllToAccessList_Click);
            // 
            // btnMoveAlltoCameraList
            // 
            this.btnMoveAlltoCameraList.Location = new System.Drawing.Point(682, 552);
            this.btnMoveAlltoCameraList.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnMoveAlltoCameraList.Name = "btnMoveAlltoCameraList";
            this.btnMoveAlltoCameraList.OverrideDefault.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.OverrideDefault.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.OverrideFocus.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.OverrideFocus.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.Size = new System.Drawing.Size(84, 60);
            this.btnMoveAlltoCameraList.StateCommon.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.StateCommon.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.StateCommon.Border.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.StateCommon.Border.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnMoveAlltoCameraList.StateCommon.Border.Rounding = 5;
            this.btnMoveAlltoCameraList.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnMoveAlltoCameraList.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMoveAlltoCameraList.StateNormal.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.StateNormal.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.StatePressed.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.StatePressed.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.btnMoveAlltoCameraList.TabIndex = 7;
            this.btnMoveAlltoCameraList.Values.Text = "<<";
            this.btnMoveAlltoCameraList.Click += new System.EventHandler(this.btnMoveAlltoCameraList_Click);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblUserName);
            this.panel1.Controls.Add(this.btnMoveAlltoCameraList);
            this.panel1.Controls.Add(this.cbUser);
            this.panel1.Controls.Add(this.btnMoveAllToAccessList);
            this.panel1.Controls.Add(this.lblDeviceAccess);
            this.panel1.Controls.Add(this.btnSubmit);
            this.panel1.Controls.Add(this.lblAvailableDevices);
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.listBoxCameras);
            this.panel1.Controls.Add(this.btnMoveDeviceToCamList);
            this.panel1.Controls.Add(this.listBoxAccess);
            this.panel1.Controls.Add(this.btnMoveSelecedDevice);
            this.panel1.Location = new System.Drawing.Point(12, 69);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1376, 774);
            this.panel1.TabIndex = 51;
            // 
            // MapUserAccess
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1394, 848);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.kryptonPanel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "MapUserAccess";
            this.Text = "Map User Access - Aegent VMS";
            this.Load += new System.EventHandler(this.MapUserAccess_Load);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel1)).EndInit();
            this.kryptonPanel1.ResumeLayout(false);
            this.kryptonPanel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.cbUser)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel1;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderMapUserAccess;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel kryptonLabel1;
        private ComponentFactory.Krypton.Toolkit.KryptonComboBox cbUser;
        private System.Windows.Forms.Label lblUserName;
        private System.Windows.Forms.Label lblDeviceAccess;
        private System.Windows.Forms.Label lblAvailableDevices;
        private ComponentFactory.Krypton.Toolkit.KryptonListBox listBoxCameras;
        private ComponentFactory.Krypton.Toolkit.KryptonListBox listBoxAccess;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnMoveDeviceToCamList;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnMoveSelecedDevice;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnSubmit;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnMoveAllToAccessList;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnMoveAlltoCameraList;
        private System.Windows.Forms.Panel panel1;
    }
}