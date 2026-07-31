namespace AegentVMS
{
    partial class FormPlayAIVideo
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormPlayAIVideo));
            this.panelGrid = new System.Windows.Forms.Panel();
            this.VideoGridView = new ComponentFactory.Krypton.Toolkit.KryptonDataGridView();
            this.panelVideo = new System.Windows.Forms.Panel();
            this.videoView = new LibVLCSharp.WinForms.VideoView();
            this.lblTime = new System.Windows.Forms.Label();
            this.lbl_Time = new System.Windows.Forms.Label();
            this.progressBar = new System.Windows.Forms.TrackBar();
            this.groupBoxCrop = new System.Windows.Forms.GroupBox();
            this.btnCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.btnCrop = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.txtEndTime = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.txtStartTime = new ComponentFactory.Krypton.Toolkit.KryptonTextBox();
            this.lblEndTime = new System.Windows.Forms.Label();
            this.lblStartTime = new System.Windows.Forms.Label();
            this.groupBoxPlay = new System.Windows.Forms.GroupBox();
            this.btn_ZoomOut = new System.Windows.Forms.Button();
            this.btn_Zoom = new System.Windows.Forms.Button();
            this.btnNext = new System.Windows.Forms.Button();
            this.btnPrev = new System.Windows.Forms.Button();
            this.btnAll = new System.Windows.Forms.Button();
            this.btnReplay = new System.Windows.Forms.Button();
            this.btnRightVideo = new System.Windows.Forms.Button();
            this.btnCenterVideo = new System.Windows.Forms.Button();
            this.btnLeftVideo = new System.Windows.Forms.Button();
            this.btnNormal = new System.Windows.Forms.Button();
            this.btnFullScreen = new System.Windows.Forms.Button();
            this.btnDownload = new System.Windows.Forms.Button();
            this.btnPause = new System.Windows.Forms.Button();
            this.btnPlay = new System.Windows.Forms.Button();
            this.kryptonPanel2 = new ComponentFactory.Krypton.Toolkit.KryptonPanel();
            this.lblHeaderPlayAIVideo = new ComponentFactory.Krypton.Toolkit.KryptonLabel();
            this.panelgridandview = new System.Windows.Forms.Panel();
            this.panelicon = new System.Windows.Forms.Panel();
            this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
            this.panelGrid.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.VideoGridView)).BeginInit();
            this.panelVideo.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.videoView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.progressBar)).BeginInit();
            this.groupBoxCrop.SuspendLayout();
            this.groupBoxPlay.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).BeginInit();
            this.kryptonPanel2.SuspendLayout();
            this.panelgridandview.SuspendLayout();
            this.panelicon.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelGrid
            // 
            this.panelGrid.Controls.Add(this.VideoGridView);
            this.panelGrid.Dock = System.Windows.Forms.DockStyle.Left;
            this.panelGrid.Location = new System.Drawing.Point(0, 0);
            this.panelGrid.Name = "panelGrid";
            this.panelGrid.Size = new System.Drawing.Size(318, 752);
            this.panelGrid.TabIndex = 0;
            // 
            // VideoGridView
            // 
            this.VideoGridView.AllowUserToAddRows = false;
            this.VideoGridView.AllowUserToDeleteRows = false;
            this.VideoGridView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.VideoGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.VideoGridView.Location = new System.Drawing.Point(3, 2);
            this.VideoGridView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.VideoGridView.Name = "VideoGridView";
            this.VideoGridView.ReadOnly = true;
            this.VideoGridView.RowHeadersVisible = false;
            this.VideoGridView.RowHeadersWidth = 51;
            this.VideoGridView.RowTemplate.Height = 24;
            this.VideoGridView.Size = new System.Drawing.Size(312, 575);
            this.VideoGridView.StateCommon.Background.Color1 = System.Drawing.Color.White;
            this.VideoGridView.StateCommon.Background.Color2 = System.Drawing.Color.White;
            this.VideoGridView.StateCommon.BackStyle = ComponentFactory.Krypton.Toolkit.PaletteBackStyle.GridBackgroundList;
            this.VideoGridView.StateCommon.HeaderColumn.Back.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.VideoGridView.StateCommon.HeaderColumn.Back.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.VideoGridView.StateCommon.HeaderColumn.Content.Color1 = System.Drawing.Color.White;
            this.VideoGridView.StateCommon.HeaderColumn.Content.Color2 = System.Drawing.Color.White;
            this.VideoGridView.StateCommon.HeaderColumn.Content.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.VideoGridView.TabIndex = 79;
            this.VideoGridView.CellContentDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.VideoGridView_CellContentDoubleClick);
            // 
            // panelVideo
            // 
            this.panelVideo.Controls.Add(this.videoView);
            this.panelVideo.Location = new System.Drawing.Point(324, 3);
            this.panelVideo.Name = "panelVideo";
            this.panelVideo.Size = new System.Drawing.Size(1582, 576);
            this.panelVideo.TabIndex = 1;
            // 
            // videoView
            // 
            this.videoView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.videoView.BackColor = System.Drawing.Color.Black;
            this.videoView.Location = new System.Drawing.Point(3, 2);
            this.videoView.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.videoView.MediaPlayer = null;
            this.videoView.Name = "videoView";
            this.videoView.Size = new System.Drawing.Size(1564, 572);
            this.videoView.TabIndex = 1;
            this.videoView.Text = "videoView";
            // 
            // lblTime
            // 
            this.lblTime.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.lblTime.AutoSize = true;
            this.lblTime.Location = new System.Drawing.Point(1466, 13);
            this.lblTime.Name = "lblTime";
            this.lblTime.Size = new System.Drawing.Size(38, 16);
            this.lblTime.TabIndex = 78;
            this.lblTime.Text = "Time";
            // 
            // lbl_Time
            // 
            this.lbl_Time.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.lbl_Time.AutoSize = true;
            this.lbl_Time.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_Time.Location = new System.Drawing.Point(1390, 13);
            this.lbl_Time.Name = "lbl_Time";
            this.lbl_Time.Size = new System.Drawing.Size(50, 16);
            this.lbl_Time.TabIndex = 77;
            this.lbl_Time.Text = "Time :";
            // 
            // progressBar
            // 
            this.progressBar.Anchor = System.Windows.Forms.AnchorStyles.None;
            this.progressBar.Location = new System.Drawing.Point(3, 7);
            this.progressBar.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.progressBar.Maximum = 100;
            this.progressBar.MaximumSize = new System.Drawing.Size(1432, 30);
            this.progressBar.MinimumSize = new System.Drawing.Size(900, 10);
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(1368, 56);
            this.progressBar.TabIndex = 76;
            this.progressBar.TickStyle = System.Windows.Forms.TickStyle.None;
            // 
            // groupBoxCrop
            // 
            this.groupBoxCrop.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxCrop.BackColor = System.Drawing.SystemColors.Control;
            this.groupBoxCrop.Controls.Add(this.btnCancel);
            this.groupBoxCrop.Controls.Add(this.btnCrop);
            this.groupBoxCrop.Controls.Add(this.txtEndTime);
            this.groupBoxCrop.Controls.Add(this.txtStartTime);
            this.groupBoxCrop.Controls.Add(this.lblEndTime);
            this.groupBoxCrop.Controls.Add(this.lblStartTime);
            this.groupBoxCrop.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxCrop.Location = new System.Drawing.Point(816, 66);
            this.groupBoxCrop.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBoxCrop.Name = "groupBoxCrop";
            this.groupBoxCrop.Padding = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBoxCrop.Size = new System.Drawing.Size(699, 87);
            this.groupBoxCrop.TabIndex = 75;
            this.groupBoxCrop.TabStop = false;
            this.groupBoxCrop.Text = "Split Video";
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(582, 25);
            this.btnCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(111, 42);
            this.btnCancel.StateCommon.Back.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Back.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.Color1 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.Color2 = System.Drawing.Color.Red;
            this.btnCancel.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnCancel.StateCommon.Border.Rounding = 0;
            this.btnCancel.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnCancel.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCancel.TabIndex = 17;
            this.btnCancel.Values.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancelMP4_Click);
            // 
            // btnCrop
            // 
            this.btnCrop.Location = new System.Drawing.Point(412, 25);
            this.btnCrop.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCrop.Name = "btnCrop";
            this.btnCrop.OverrideDefault.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.OverrideDefault.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.OverrideFocus.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.OverrideFocus.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.Size = new System.Drawing.Size(164, 42);
            this.btnCrop.StateCommon.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.StateCommon.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.StateCommon.Border.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.StateCommon.Border.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnCrop.StateCommon.Border.Rounding = 0;
            this.btnCrop.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnCrop.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCrop.StateNormal.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.StateNormal.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.StatePressed.Back.Color1 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.StatePressed.Back.Color2 = System.Drawing.SystemColors.Highlight;
            this.btnCrop.TabIndex = 16;
            this.btnCrop.Values.Text = "Split Video";
            this.btnCrop.Click += new System.EventHandler(this.btnCrop_Click);
            // 
            // txtEndTime
            // 
            this.txtEndTime.Location = new System.Drawing.Point(300, 25);
            this.txtEndTime.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtEndTime.Name = "txtEndTime";
            this.txtEndTime.Size = new System.Drawing.Size(92, 42);
            this.txtEndTime.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtEndTime.StateActive.Border.Rounding = 0;
            this.txtEndTime.StateActive.Border.Width = 1;
            this.txtEndTime.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtEndTime.TabIndex = 15;
            // 
            // txtStartTime
            // 
            this.txtStartTime.Location = new System.Drawing.Point(107, 26);
            this.txtStartTime.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtStartTime.Name = "txtStartTime";
            this.txtStartTime.Size = new System.Drawing.Size(81, 42);
            this.txtStartTime.StateActive.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.txtStartTime.StateActive.Border.Rounding = 0;
            this.txtStartTime.StateActive.Border.Width = 1;
            this.txtStartTime.StateCommon.Content.Padding = new System.Windows.Forms.Padding(0, 10, 0, 10);
            this.txtStartTime.TabIndex = 14;
            // 
            // lblEndTime
            // 
            this.lblEndTime.AutoSize = true;
            this.lblEndTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblEndTime.Location = new System.Drawing.Point(199, 38);
            this.lblEndTime.Name = "lblEndTime";
            this.lblEndTime.Size = new System.Drawing.Size(95, 20);
            this.lblEndTime.TabIndex = 1;
            this.lblEndTime.Text = "End Time  :";
            // 
            // lblStartTime
            // 
            this.lblStartTime.AutoSize = true;
            this.lblStartTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStartTime.Location = new System.Drawing.Point(4, 38);
            this.lblStartTime.Name = "lblStartTime";
            this.lblStartTime.Size = new System.Drawing.Size(97, 20);
            this.lblStartTime.TabIndex = 0;
            this.lblStartTime.Text = "Start Time :";
            // 
            // groupBoxPlay
            // 
            this.groupBoxPlay.BackColor = System.Drawing.SystemColors.Control;
            this.groupBoxPlay.Controls.Add(this.btn_ZoomOut);
            this.groupBoxPlay.Controls.Add(this.btn_Zoom);
            this.groupBoxPlay.Controls.Add(this.btnNext);
            this.groupBoxPlay.Controls.Add(this.btnPrev);
            this.groupBoxPlay.Controls.Add(this.btnAll);
            this.groupBoxPlay.Controls.Add(this.btnReplay);
            this.groupBoxPlay.Controls.Add(this.btnRightVideo);
            this.groupBoxPlay.Controls.Add(this.btnCenterVideo);
            this.groupBoxPlay.Controls.Add(this.btnLeftVideo);
            this.groupBoxPlay.Controls.Add(this.btnNormal);
            this.groupBoxPlay.Controls.Add(this.btnFullScreen);
            this.groupBoxPlay.Controls.Add(this.btnDownload);
            this.groupBoxPlay.Controls.Add(this.btnPause);
            this.groupBoxPlay.Controls.Add(this.btnPlay);
            this.groupBoxPlay.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxPlay.Location = new System.Drawing.Point(3, 64);
            this.groupBoxPlay.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBoxPlay.Name = "groupBoxPlay";
            this.groupBoxPlay.Padding = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.groupBoxPlay.Size = new System.Drawing.Size(807, 89);
            this.groupBoxPlay.TabIndex = 9;
            this.groupBoxPlay.TabStop = false;
            this.groupBoxPlay.Text = "Play Video";
            // 
            // btn_ZoomOut
            // 
            this.btn_ZoomOut.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btn_ZoomOut.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.btn_ZoomOut.Image = ((System.Drawing.Image)(resources.GetObject("btn_ZoomOut.Image")));
            this.btn_ZoomOut.Location = new System.Drawing.Point(746, 25);
            this.btn_ZoomOut.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btn_ZoomOut.Name = "btn_ZoomOut";
            this.btn_ZoomOut.Size = new System.Drawing.Size(55, 55);
            this.btn_ZoomOut.TabIndex = 13;
            this.btn_ZoomOut.Tag = "Play";
            this.btn_ZoomOut.UseVisualStyleBackColor = false;
            this.btn_ZoomOut.Click += new System.EventHandler(this.btn_ZoomOut_Click);
            // 
            // btn_Zoom
            // 
            this.btn_Zoom.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btn_Zoom.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.btn_Zoom.Image = ((System.Drawing.Image)(resources.GetObject("btn_Zoom.Image")));
            this.btn_Zoom.Location = new System.Drawing.Point(690, 26);
            this.btn_Zoom.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btn_Zoom.Name = "btn_Zoom";
            this.btn_Zoom.Size = new System.Drawing.Size(55, 55);
            this.btn_Zoom.TabIndex = 12;
            this.btn_Zoom.Tag = "Play";
            this.btn_Zoom.UseVisualStyleBackColor = false;
            this.btn_Zoom.Click += new System.EventHandler(this.btn_Zoom_Click);
            // 
            // btnNext
            // 
            this.btnNext.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnNext.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.btnNext.Image = ((System.Drawing.Image)(resources.GetObject("btnNext.Image")));
            this.btnNext.Location = new System.Drawing.Point(634, 26);
            this.btnNext.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnNext.Name = "btnNext";
            this.btnNext.Size = new System.Drawing.Size(55, 55);
            this.btnNext.TabIndex = 11;
            this.btnNext.Tag = "Play";
            this.btnNext.UseVisualStyleBackColor = false;
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);
            // 
            // btnPrev
            // 
            this.btnPrev.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnPrev.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.btnPrev.Image = ((System.Drawing.Image)(resources.GetObject("btnPrev.Image")));
            this.btnPrev.Location = new System.Drawing.Point(575, 25);
            this.btnPrev.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPrev.Name = "btnPrev";
            this.btnPrev.Size = new System.Drawing.Size(55, 55);
            this.btnPrev.TabIndex = 10;
            this.btnPrev.Tag = "Play";
            this.btnPrev.UseVisualStyleBackColor = false;
            this.btnPrev.Click += new System.EventHandler(this.btnPrev_Click);
            // 
            // btnAll
            // 
            this.btnAll.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnAll.Image = ((System.Drawing.Image)(resources.GetObject("btnAll.Image")));
            this.btnAll.Location = new System.Drawing.Point(280, 25);
            this.btnAll.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnAll.Name = "btnAll";
            this.btnAll.Size = new System.Drawing.Size(55, 55);
            this.btnAll.TabIndex = 9;
            this.btnAll.UseVisualStyleBackColor = false;
            this.btnAll.Click += new System.EventHandler(this.btnAll_Click);
            // 
            // btnReplay
            // 
            this.btnReplay.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnReplay.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.btnReplay.Image = ((System.Drawing.Image)(resources.GetObject("btnReplay.Image")));
            this.btnReplay.Location = new System.Drawing.Point(111, 26);
            this.btnReplay.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnReplay.Name = "btnReplay";
            this.btnReplay.Size = new System.Drawing.Size(55, 55);
            this.btnReplay.TabIndex = 8;
            this.btnReplay.Tag = "Play";
            this.btnReplay.UseVisualStyleBackColor = false;
            this.btnReplay.Click += new System.EventHandler(this.btnReplay_Click);
            // 
            // btnRightVideo
            // 
            this.btnRightVideo.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnRightVideo.Image = ((System.Drawing.Image)(resources.GetObject("btnRightVideo.Image")));
            this.btnRightVideo.Location = new System.Drawing.Point(455, 26);
            this.btnRightVideo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnRightVideo.Name = "btnRightVideo";
            this.btnRightVideo.Size = new System.Drawing.Size(55, 55);
            this.btnRightVideo.TabIndex = 7;
            this.btnRightVideo.UseVisualStyleBackColor = false;
            this.btnRightVideo.Click += new System.EventHandler(this.btnRightVideo_Click);
            // 
            // btnCenterVideo
            // 
            this.btnCenterVideo.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnCenterVideo.Image = ((System.Drawing.Image)(resources.GetObject("btnCenterVideo.Image")));
            this.btnCenterVideo.Location = new System.Drawing.Point(397, 25);
            this.btnCenterVideo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCenterVideo.Name = "btnCenterVideo";
            this.btnCenterVideo.Size = new System.Drawing.Size(55, 55);
            this.btnCenterVideo.TabIndex = 6;
            this.btnCenterVideo.UseVisualStyleBackColor = false;
            this.btnCenterVideo.Click += new System.EventHandler(this.btnCenterVideo_Click);
            // 
            // btnLeftVideo
            // 
            this.btnLeftVideo.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnLeftVideo.Image = ((System.Drawing.Image)(resources.GetObject("btnLeftVideo.Image")));
            this.btnLeftVideo.Location = new System.Drawing.Point(337, 25);
            this.btnLeftVideo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnLeftVideo.Name = "btnLeftVideo";
            this.btnLeftVideo.Size = new System.Drawing.Size(55, 55);
            this.btnLeftVideo.TabIndex = 5;
            this.btnLeftVideo.UseVisualStyleBackColor = false;
            this.btnLeftVideo.Click += new System.EventHandler(this.btnLeftVideo_Click);
            // 
            // btnNormal
            // 
            this.btnNormal.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnNormal.Image = ((System.Drawing.Image)(resources.GetObject("btnNormal.Image")));
            this.btnNormal.Location = new System.Drawing.Point(223, 26);
            this.btnNormal.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnNormal.Name = "btnNormal";
            this.btnNormal.Size = new System.Drawing.Size(55, 55);
            this.btnNormal.TabIndex = 4;
            this.btnNormal.UseVisualStyleBackColor = false;
            this.btnNormal.Click += new System.EventHandler(this.btnNormal_Click);
            // 
            // btnFullScreen
            // 
            this.btnFullScreen.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnFullScreen.Image = ((System.Drawing.Image)(resources.GetObject("btnFullScreen.Image")));
            this.btnFullScreen.Location = new System.Drawing.Point(168, 26);
            this.btnFullScreen.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnFullScreen.Name = "btnFullScreen";
            this.btnFullScreen.Size = new System.Drawing.Size(55, 55);
            this.btnFullScreen.TabIndex = 3;
            this.btnFullScreen.UseVisualStyleBackColor = false;
            this.btnFullScreen.Click += new System.EventHandler(this.btnFullScreen_Click);
            // 
            // btnDownload
            // 
            this.btnDownload.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnDownload.Image = ((System.Drawing.Image)(resources.GetObject("btnDownload.Image")));
            this.btnDownload.Location = new System.Drawing.Point(515, 28);
            this.btnDownload.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnDownload.Name = "btnDownload";
            this.btnDownload.Size = new System.Drawing.Size(55, 55);
            this.btnDownload.TabIndex = 2;
            this.btnDownload.UseVisualStyleBackColor = false;
            this.btnDownload.Click += new System.EventHandler(this.btnDownload_Click);
            // 
            // btnPause
            // 
            this.btnPause.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnPause.Image = ((System.Drawing.Image)(resources.GetObject("btnPause.Image")));
            this.btnPause.Location = new System.Drawing.Point(56, 26);
            this.btnPause.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPause.Name = "btnPause";
            this.btnPause.Size = new System.Drawing.Size(55, 55);
            this.btnPause.TabIndex = 1;
            this.btnPause.UseVisualStyleBackColor = false;
            this.btnPause.Click += new System.EventHandler(this.btnPause_Click);
            // 
            // btnPlay
            // 
            this.btnPlay.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnPlay.ForeColor = System.Drawing.SystemColors.ButtonFace;
            this.btnPlay.Image = ((System.Drawing.Image)(resources.GetObject("btnPlay.Image")));
            this.btnPlay.Location = new System.Drawing.Point(0, 26);
            this.btnPlay.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPlay.Name = "btnPlay";
            this.btnPlay.Size = new System.Drawing.Size(55, 55);
            this.btnPlay.TabIndex = 0;
            this.btnPlay.Tag = "Play";
            this.btnPlay.UseVisualStyleBackColor = false;
            this.btnPlay.Click += new System.EventHandler(this.btnPlay_Click);
            // 
            // kryptonPanel2
            // 
            this.kryptonPanel2.Controls.Add(this.lblHeaderPlayAIVideo);
            this.kryptonPanel2.Dock = System.Windows.Forms.DockStyle.Top;
            this.kryptonPanel2.Location = new System.Drawing.Point(0, 0);
            this.kryptonPanel2.Name = "kryptonPanel2";
            this.kryptonPanel2.Size = new System.Drawing.Size(1283, 41);
            this.kryptonPanel2.StateNormal.Color1 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.StateNormal.Color2 = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(59)))), ((int)(((byte)(106)))));
            this.kryptonPanel2.TabIndex = 61;
            // 
            // lblHeaderPlayAIVideo
            // 
            this.lblHeaderPlayAIVideo.LabelStyle = ComponentFactory.Krypton.Toolkit.LabelStyle.BoldControl;
            this.lblHeaderPlayAIVideo.Location = new System.Drawing.Point(14, 5);
            this.lblHeaderPlayAIVideo.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.lblHeaderPlayAIVideo.Name = "lblHeaderPlayAIVideo";
            this.lblHeaderPlayAIVideo.Size = new System.Drawing.Size(180, 28);
            this.lblHeaderPlayAIVideo.StateCommon.ShortText.Color1 = System.Drawing.Color.White;
            this.lblHeaderPlayAIVideo.StateCommon.ShortText.Color2 = System.Drawing.Color.White;
            this.lblHeaderPlayAIVideo.StateCommon.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHeaderPlayAIVideo.TabIndex = 59;
            this.lblHeaderPlayAIVideo.Values.Text = "Play AI Video List";
            // 
            // panelgridandview
            // 
            this.panelgridandview.Controls.Add(this.panelGrid);
            this.panelgridandview.Controls.Add(this.panelicon);
            this.panelgridandview.Controls.Add(this.panelVideo);
            this.panelgridandview.Location = new System.Drawing.Point(0, 47);
            this.panelgridandview.Name = "panelgridandview";
            this.panelgridandview.Size = new System.Drawing.Size(1909, 752);
            this.panelgridandview.TabIndex = 80;
            // 
            // panelicon
            // 
            this.panelicon.Controls.Add(this.progressBar);
            this.panelicon.Controls.Add(this.lblTime);
            this.panelicon.Controls.Add(this.groupBoxPlay);
            this.panelicon.Controls.Add(this.lbl_Time);
            this.panelicon.Controls.Add(this.groupBoxCrop);
            this.panelicon.Location = new System.Drawing.Point(327, 578);
            this.panelicon.Name = "panelicon";
            this.panelicon.Size = new System.Drawing.Size(1582, 171);
            this.panelicon.TabIndex = 0;
            // 
            // FormPlayAIVideo
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(1283, 675);
            this.Controls.Add(this.panelgridandview);
            this.Controls.Add(this.kryptonPanel2);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormPlayAIVideo";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = " Play AI Video - Aegent VMS";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.SearchPlayVideo_FormClosing);
            this.Load += new System.EventHandler(this.SearchPlayVideo_Load);
            this.panelGrid.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.VideoGridView)).EndInit();
            this.panelVideo.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.videoView)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.progressBar)).EndInit();
            this.groupBoxCrop.ResumeLayout(false);
            this.groupBoxCrop.PerformLayout();
            this.groupBoxPlay.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.kryptonPanel2)).EndInit();
            this.kryptonPanel2.ResumeLayout(false);
            this.kryptonPanel2.PerformLayout();
            this.panelgridandview.ResumeLayout(false);
            this.panelicon.ResumeLayout(false);
            this.panelicon.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelGrid;
        private System.Windows.Forms.Panel panelVideo;
        private ComponentFactory.Krypton.Toolkit.KryptonDataGridView VideoGridView;
        private System.Windows.Forms.GroupBox groupBoxPlay;
        private System.Windows.Forms.Button btnNext;
        private System.Windows.Forms.Button btnPrev;
        private System.Windows.Forms.Button btnAll;
        private System.Windows.Forms.Button btnReplay;
        private System.Windows.Forms.Button btnRightVideo;
        private System.Windows.Forms.Button btnCenterVideo;
        private System.Windows.Forms.Button btnLeftVideo;
        private System.Windows.Forms.Button btnNormal;
        private System.Windows.Forms.Button btnFullScreen;
        private System.Windows.Forms.Button btnDownload;
        private System.Windows.Forms.Button btnPause;
        private System.Windows.Forms.Button btnPlay;
        private System.Windows.Forms.GroupBox groupBoxCrop;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCancel;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnCrop;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtEndTime;
        private ComponentFactory.Krypton.Toolkit.KryptonTextBox txtStartTime;
        private System.Windows.Forms.Label lblEndTime;
        private System.Windows.Forms.Label lblStartTime;
        private System.Windows.Forms.TrackBar progressBar;
        private System.Windows.Forms.Label lbl_Time;
        private System.Windows.Forms.Label lblTime;
        private ComponentFactory.Krypton.Toolkit.KryptonPanel kryptonPanel2;
        private ComponentFactory.Krypton.Toolkit.KryptonLabel lblHeaderPlayAIVideo;
        private System.Windows.Forms.Button btn_Zoom;
        private System.Windows.Forms.Button btn_ZoomOut;
        private System.Windows.Forms.Panel panelgridandview;
        private System.Windows.Forms.Panel panelicon;
        private System.Windows.Forms.ToolTip toolTip1;
        private LibVLCSharp.WinForms.VideoView videoView;
    }
}