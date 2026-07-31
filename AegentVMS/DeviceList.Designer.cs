namespace AegentVMS
{
    partial class DeviceList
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
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(DeviceList));
            this.panel1 = new System.Windows.Forms.Panel();
            this.treeView1 = new System.Windows.Forms.TreeView();
            this.panel2 = new System.Windows.Forms.Panel();
            this.button1 = new System.Windows.Forms.Button();
            this.button2 = new System.Windows.Forms.Button();
            this.expanButton2 = new System.Windows.Forms.Button();
            this.expanButton1 = new System.Windows.Forms.Button();
            this.label2 = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.imageList1 = new System.Windows.Forms.ImageList(this.components);
            this.lblHeaderDeviceListBox = new System.Windows.Forms.GroupBox();
            this.cameraBox4 = new System.Windows.Forms.GroupBox();
            this.videoView4 = new LibVLCSharp.WinForms.VideoView();
            this.btnCancel4 = new System.Windows.Forms.Button();
            this.btnCamera4 = new System.Windows.Forms.Button();
            this.cameraBox3 = new System.Windows.Forms.GroupBox();
            this.videoView3 = new LibVLCSharp.WinForms.VideoView();
            this.btnCancel3 = new System.Windows.Forms.Button();
            this.btnCamera3 = new System.Windows.Forms.Button();
            this.cameraBox2 = new System.Windows.Forms.GroupBox();
            this.videoView2 = new LibVLCSharp.WinForms.VideoView();
            this.btnCancel2 = new System.Windows.Forms.Button();
            this.btnCamera2 = new System.Windows.Forms.Button();
            this.cameraBox1 = new System.Windows.Forms.GroupBox();
            this.videoView1 = new LibVLCSharp.WinForms.VideoView();
            this.btnCancel1 = new System.Windows.Forms.Button();
            this.btnCamera1 = new System.Windows.Forms.Button();
            this.panel1.SuspendLayout();
            this.panel2.SuspendLayout();
            this.lblHeaderDeviceListBox.SuspendLayout();
            this.cameraBox4.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.videoView4)).BeginInit();
            this.cameraBox3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.videoView3)).BeginInit();
            this.cameraBox2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.videoView2)).BeginInit();
            this.cameraBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.videoView1)).BeginInit();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.treeView1);
            this.panel1.Controls.Add(this.panel2);
            this.panel1.Location = new System.Drawing.Point(0, 0);
            this.panel1.Margin = new System.Windows.Forms.Padding(4);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(245, 1036);
            this.panel1.TabIndex = 0;
            // 
            // treeView1
            // 
            this.treeView1.Location = new System.Drawing.Point(-4, 0);
            this.treeView1.Margin = new System.Windows.Forms.Padding(4);
            this.treeView1.Name = "treeView1";
            this.treeView1.Size = new System.Drawing.Size(246, 1480);
            this.treeView1.TabIndex = 0;
            this.treeView1.DrawNode += new System.Windows.Forms.DrawTreeNodeEventHandler(this.TreeView1_DrawNode);
            this.treeView1.NodeMouseClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.TreeView1_NodeMouseClick);
            this.treeView1.NodeMouseDoubleClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.TreeView1_NodeMouseDoubleClick);
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.button1);
            this.panel2.Controls.Add(this.button2);
            this.panel2.Controls.Add(this.expanButton2);
            this.panel2.Controls.Add(this.expanButton1);
            this.panel2.Controls.Add(this.label2);
            this.panel2.Controls.Add(this.label1);
            this.panel2.Location = new System.Drawing.Point(200, 600);
            this.panel2.Margin = new System.Windows.Forms.Padding(4);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1837, 68);
            this.panel2.TabIndex = 5;
            // 
            // button1
            // 
            this.button1.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.button1.Image = global::AegentVMS.Properties.Resources.close;
            this.button1.Location = new System.Drawing.Point(1772, 14);
            this.button1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(39, 36);
            this.button1.TabIndex = 12;
            this.button1.Tag = "0";
            this.button1.UseVisualStyleBackColor = false;
            // 
            // button2
            // 
            this.button2.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.button2.Image = global::AegentVMS.Properties.Resources.close;
            this.button2.Location = new System.Drawing.Point(816, 14);
            this.button2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(39, 36);
            this.button2.TabIndex = 11;
            this.button2.Tag = "0";
            this.button2.UseVisualStyleBackColor = false;
            // 
            // expanButton2
            // 
            this.expanButton2.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.expanButton2.Image = ((System.Drawing.Image)(resources.GetObject("expanButton2.Image")));
            this.expanButton2.Location = new System.Drawing.Point(1705, 14);
            this.expanButton2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.expanButton2.Name = "expanButton2";
            this.expanButton2.Size = new System.Drawing.Size(39, 36);
            this.expanButton2.TabIndex = 10;
            this.expanButton2.Tag = "1";
            this.expanButton2.UseVisualStyleBackColor = false;
            this.expanButton2.Click += new System.EventHandler(this.ExpandButton_Click);
            // 
            // expanButton1
            // 
            this.expanButton1.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.expanButton1.Image = ((System.Drawing.Image)(resources.GetObject("expanButton1.Image")));
            this.expanButton1.Location = new System.Drawing.Point(749, 14);
            this.expanButton1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.expanButton1.Name = "expanButton1";
            this.expanButton1.Size = new System.Drawing.Size(39, 36);
            this.expanButton1.TabIndex = 9;
            this.expanButton1.Tag = "0";
            this.expanButton1.UseVisualStyleBackColor = false;
            this.expanButton1.Click += new System.EventHandler(this.ExpandButton_Click);
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(976, 25);
            this.label2.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(63, 16);
            this.label2.TabIndex = 1;
            this.label2.Text = "camera 2";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(4, 25);
            this.label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(65, 16);
            this.label1.TabIndex = 0;
            this.label1.Text = "Camera 1";
            // 
            // imageList1
            // 
            this.imageList1.ImageStream = ((System.Windows.Forms.ImageListStreamer)(resources.GetObject("imageList1.ImageStream")));
            this.imageList1.TransparentColor = System.Drawing.Color.Transparent;
            this.imageList1.Images.SetKeyName(0, "LiveVideoGreen.png");
            this.imageList1.Images.SetKeyName(1, "LiveVideoRed.png");
            this.imageList1.Images.SetKeyName(2, "LiveVideoGrey.png");
            // 
            // lblHeaderDeviceListBox
            // 
            this.lblHeaderDeviceListBox.Controls.Add(this.cameraBox4);
            this.lblHeaderDeviceListBox.Controls.Add(this.cameraBox3);
            this.lblHeaderDeviceListBox.Controls.Add(this.cameraBox2);
            this.lblHeaderDeviceListBox.Controls.Add(this.cameraBox1);
            this.lblHeaderDeviceListBox.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderDeviceListBox.Location = new System.Drawing.Point(249, 0);
            this.lblHeaderDeviceListBox.Name = "lblHeaderDeviceListBox";
            this.lblHeaderDeviceListBox.Size = new System.Drawing.Size(1663, 832);
            this.lblHeaderDeviceListBox.TabIndex = 9;
            this.lblHeaderDeviceListBox.TabStop = false;
            this.lblHeaderDeviceListBox.Text = "Device List";
            // 
            // cameraBox4
            // 
            this.cameraBox4.Controls.Add(this.videoView4);
            this.cameraBox4.Controls.Add(this.btnCancel4);
            this.cameraBox4.Controls.Add(this.btnCamera4);
            this.cameraBox4.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cameraBox4.Location = new System.Drawing.Point(847, 438);
            this.cameraBox4.Name = "cameraBox4";
            this.cameraBox4.Size = new System.Drawing.Size(810, 385);
            this.cameraBox4.TabIndex = 9;
            this.cameraBox4.TabStop = false;
            this.cameraBox4.Text = "CAMERA - 4 ";
            // 
            // videoView4
            // 
            this.videoView4.BackColor = System.Drawing.Color.Black;
            this.videoView4.Location = new System.Drawing.Point(15, 45);
            this.videoView4.MediaPlayer = null;
            this.videoView4.Name = "videoView4";
            this.videoView4.Size = new System.Drawing.Size(798, 334);
            this.videoView4.TabIndex = 21;
            this.videoView4.Text = "videoView4";
            // 
            // btnCancel4
            // 
            this.btnCancel4.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCancel4.BackgroundImage = global::AegentVMS.Properties.Resources.close;
            this.btnCancel4.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCancel4.Location = new System.Drawing.Point(772, 11);
            this.btnCancel4.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel4.Name = "btnCancel4";
            this.btnCancel4.Size = new System.Drawing.Size(30, 30);
            this.btnCancel4.TabIndex = 17;
            this.btnCancel4.Tag = "3";
            this.btnCancel4.UseVisualStyleBackColor = false;
            this.btnCancel4.Click += new System.EventHandler(this.CancelButton_Click);
            // 
            // btnCamera4
            // 
            this.btnCamera4.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCamera4.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnCamera4.BackgroundImage")));
            this.btnCamera4.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCamera4.Location = new System.Drawing.Point(741, 11);
            this.btnCamera4.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCamera4.Name = "btnCamera4";
            this.btnCamera4.Size = new System.Drawing.Size(30, 30);
            this.btnCamera4.TabIndex = 17;
            this.btnCamera4.Tag = "3";
            this.btnCamera4.UseVisualStyleBackColor = false;
            this.btnCamera4.Click += new System.EventHandler(this.ExpandButton_Click);
            // 
            // cameraBox3
            // 
            this.cameraBox3.Controls.Add(this.videoView3);
            this.cameraBox3.Controls.Add(this.btnCancel3);
            this.cameraBox3.Controls.Add(this.btnCamera3);
            this.cameraBox3.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cameraBox3.Location = new System.Drawing.Point(26, 438);
            this.cameraBox3.Name = "cameraBox3";
            this.cameraBox3.Size = new System.Drawing.Size(810, 385);
            this.cameraBox3.TabIndex = 8;
            this.cameraBox3.TabStop = false;
            this.cameraBox3.Text = "CAMERA - 3 ";
            // 
            // videoView3
            // 
            this.videoView3.BackColor = System.Drawing.Color.Black;
            this.videoView3.Location = new System.Drawing.Point(6, 45);
            this.videoView3.MediaPlayer = null;
            this.videoView3.Name = "videoView3";
            this.videoView3.Size = new System.Drawing.Size(798, 334);
            this.videoView3.TabIndex = 20;
            this.videoView3.Text = "videoView3";
            // 
            // btnCancel3
            // 
            this.btnCancel3.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCancel3.BackgroundImage = global::AegentVMS.Properties.Resources.close;
            this.btnCancel3.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCancel3.Location = new System.Drawing.Point(774, 11);
            this.btnCancel3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel3.Name = "btnCancel3";
            this.btnCancel3.Size = new System.Drawing.Size(30, 30);
            this.btnCancel3.TabIndex = 18;
            this.btnCancel3.Tag = "2";
            this.btnCancel3.UseVisualStyleBackColor = false;
            this.btnCancel3.Click += new System.EventHandler(this.CancelButton_Click);
            // 
            // btnCamera3
            // 
            this.btnCamera3.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCamera3.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnCamera3.BackgroundImage")));
            this.btnCamera3.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCamera3.Location = new System.Drawing.Point(738, 11);
            this.btnCamera3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCamera3.Name = "btnCamera3";
            this.btnCamera3.Size = new System.Drawing.Size(30, 30);
            this.btnCamera3.TabIndex = 18;
            this.btnCamera3.Tag = "2";
            this.btnCamera3.UseVisualStyleBackColor = false;
            this.btnCamera3.Click += new System.EventHandler(this.ExpandButton_Click);
            // 
            // cameraBox2
            // 
            this.cameraBox2.Controls.Add(this.videoView2);
            this.cameraBox2.Controls.Add(this.btnCancel2);
            this.cameraBox2.Controls.Add(this.btnCamera2);
            this.cameraBox2.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cameraBox2.Location = new System.Drawing.Point(850, 35);
            this.cameraBox2.Name = "cameraBox2";
            this.cameraBox2.Size = new System.Drawing.Size(810, 385);
            this.cameraBox2.TabIndex = 2;
            this.cameraBox2.TabStop = false;
            this.cameraBox2.Text = "CAMERA - 2 ";
            // 
            // videoView2
            // 
            this.videoView2.BackColor = System.Drawing.Color.Black;
            this.videoView2.Location = new System.Drawing.Point(12, 45);
            this.videoView2.MediaPlayer = null;
            this.videoView2.Name = "videoView2";
            this.videoView2.Size = new System.Drawing.Size(798, 334);
            this.videoView2.TabIndex = 19;
            this.videoView2.Text = "videoView2";
            // 
            // btnCancel2
            // 
            this.btnCancel2.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCancel2.BackgroundImage = global::AegentVMS.Properties.Resources.close;
            this.btnCancel2.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCancel2.Location = new System.Drawing.Point(774, 12);
            this.btnCancel2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel2.Name = "btnCancel2";
            this.btnCancel2.Size = new System.Drawing.Size(30, 30);
            this.btnCancel2.TabIndex = 16;
            this.btnCancel2.Tag = "1";
            this.btnCancel2.UseVisualStyleBackColor = false;
            this.btnCancel2.Click += new System.EventHandler(this.CancelButton_Click);
            // 
            // btnCamera2
            // 
            this.btnCamera2.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCamera2.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnCamera2.BackgroundImage")));
            this.btnCamera2.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCamera2.Location = new System.Drawing.Point(738, 12);
            this.btnCamera2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCamera2.Name = "btnCamera2";
            this.btnCamera2.Size = new System.Drawing.Size(30, 30);
            this.btnCamera2.TabIndex = 16;
            this.btnCamera2.Tag = "1";
            this.btnCamera2.UseVisualStyleBackColor = false;
            this.btnCamera2.Click += new System.EventHandler(this.ExpandButton_Click);
            // 
            // cameraBox1
            // 
            this.cameraBox1.Controls.Add(this.videoView1);
            this.cameraBox1.Controls.Add(this.btnCancel1);
            this.cameraBox1.Controls.Add(this.btnCamera1);
            this.cameraBox1.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cameraBox1.Location = new System.Drawing.Point(26, 35);
            this.cameraBox1.Name = "cameraBox1";
            this.cameraBox1.Size = new System.Drawing.Size(810, 385);
            this.cameraBox1.TabIndex = 3;
            this.cameraBox1.TabStop = false;
            this.cameraBox1.Text = "CAMERA - 1 ";
            // 
            // videoView1
            // 
            this.videoView1.BackColor = System.Drawing.Color.Black;
            this.videoView1.Location = new System.Drawing.Point(6, 45);
            this.videoView1.MediaPlayer = null;
            this.videoView1.Name = "videoView1";
            this.videoView1.Size = new System.Drawing.Size(798, 334);
            this.videoView1.TabIndex = 18;
            this.videoView1.Text = "videoView1";
            // 
            // btnCancel1
            // 
            this.btnCancel1.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCancel1.BackgroundImage = global::AegentVMS.Properties.Resources.close;
            this.btnCancel1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCancel1.Location = new System.Drawing.Point(773, 12);
            this.btnCancel1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel1.Name = "btnCancel1";
            this.btnCancel1.Size = new System.Drawing.Size(30, 30);
            this.btnCancel1.TabIndex = 15;
            this.btnCancel1.Tag = "0";
            this.btnCancel1.UseVisualStyleBackColor = false;
            this.btnCancel1.Click += new System.EventHandler(this.CancelButton_Click);
            // 
            // btnCamera1
            // 
            this.btnCamera1.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCamera1.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnCamera1.BackgroundImage")));
            this.btnCamera1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnCamera1.Location = new System.Drawing.Point(737, 12);
            this.btnCamera1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCamera1.Name = "btnCamera1";
            this.btnCamera1.Size = new System.Drawing.Size(30, 30);
            this.btnCamera1.TabIndex = 15;
            this.btnCamera1.Tag = "0";
            this.btnCamera1.UseVisualStyleBackColor = false;
            this.btnCamera1.Click += new System.EventHandler(this.ExpandButton_Click);
            // 
            // DeviceList
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1924, 843);
            this.Controls.Add(this.lblHeaderDeviceListBox);
            this.Controls.Add(this.panel1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "DeviceList";
            this.Tag = "3";
            this.Text = "Device List - Aegent VMS";
            this.Load += new System.EventHandler(this.DeviceList_Load);
            this.panel1.ResumeLayout(false);
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.lblHeaderDeviceListBox.ResumeLayout(false);
            this.cameraBox4.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.videoView4)).EndInit();
            this.cameraBox3.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.videoView3)).EndInit();
            this.cameraBox2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.videoView2)).EndInit();
            this.cameraBox1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.videoView1)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.TreeView treeView1;
        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.Button expanButton2;
        private System.Windows.Forms.Button expanButton1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ImageList imageList1;
        private System.Windows.Forms.GroupBox lblHeaderDeviceListBox;
        private System.Windows.Forms.GroupBox cameraBox4;
        private System.Windows.Forms.Button btnCancel4;
        private System.Windows.Forms.Button btnCamera4;
        private System.Windows.Forms.GroupBox cameraBox3;
        private System.Windows.Forms.Button btnCancel3;
        private System.Windows.Forms.Button btnCamera3;
        private System.Windows.Forms.GroupBox cameraBox2;
        private System.Windows.Forms.Button btnCancel2;
        private System.Windows.Forms.Button btnCamera2;
        private System.Windows.Forms.GroupBox cameraBox1;
        private System.Windows.Forms.Button btnCancel1;
        private System.Windows.Forms.Button btnCamera1;
        private LibVLCSharp.WinForms.VideoView videoView1;
        private LibVLCSharp.WinForms.VideoView videoView4;
        private LibVLCSharp.WinForms.VideoView videoView3;
        private LibVLCSharp.WinForms.VideoView videoView2;
    }
}