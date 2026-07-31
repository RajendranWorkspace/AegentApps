namespace AegentVMS
{
    partial class AlertDialog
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
            this.AlertDialogMessage = new ComponentFactory.Krypton.Toolkit.KryptonRichTextBox();
            this.btnAlertDialogCancel = new ComponentFactory.Krypton.Toolkit.KryptonButton();
            this.SuspendLayout();
            // 
            // AlertDialogMessage
            // 
            this.AlertDialogMessage.Location = new System.Drawing.Point(12, 2);
            this.AlertDialogMessage.Name = "AlertDialogMessage";
            this.AlertDialogMessage.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.ForcedVertical;
            this.AlertDialogMessage.Size = new System.Drawing.Size(580, 395);
            this.AlertDialogMessage.TabIndex = 0;
            this.AlertDialogMessage.Text = "";
            // 
            // btnAlertDialogCancel
            // 
            this.btnAlertDialogCancel.Location = new System.Drawing.Point(217, 414);
            this.btnAlertDialogCancel.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnAlertDialogCancel.Name = "btnAlertDialogCancel";
            this.btnAlertDialogCancel.OverrideDefault.Back.Color1 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.OverrideDefault.Back.Color2 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.OverrideFocus.Back.Color1 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.OverrideFocus.Back.Color2 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.Size = new System.Drawing.Size(123, 60);
            this.btnAlertDialogCancel.StateCommon.Back.Color1 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.StateCommon.Back.Color2 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.StateCommon.Border.Color1 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.StateCommon.Border.Color2 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.StateCommon.Border.DrawBorders = ((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders)((((ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Top | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Bottom) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Left) 
            | ComponentFactory.Krypton.Toolkit.PaletteDrawBorders.Right)));
            this.btnAlertDialogCancel.StateCommon.Border.Rounding = 5;
            this.btnAlertDialogCancel.StateCommon.Content.ShortText.Color1 = System.Drawing.Color.White;
            this.btnAlertDialogCancel.StateCommon.Content.ShortText.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAlertDialogCancel.StateNormal.Back.Color1 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.StateNormal.Back.Color2 = System.Drawing.Color.Red;
            this.btnAlertDialogCancel.TabIndex = 4;
            this.btnAlertDialogCancel.Values.Text = "Close";
            this.btnAlertDialogCancel.Click += new System.EventHandler(this.btnAlertDialogCancel_Click);
            // 
            // AlertDialog
            // 
            this.ClientSize = new System.Drawing.Size(600, 483);
            this.Controls.Add(this.btnAlertDialogCancel);
            this.Controls.Add(this.AlertDialogMessage);
            this.Name = "AlertDialog";
            this.ResumeLayout(false);

        }


        #endregion

        private ComponentFactory.Krypton.Toolkit.KryptonRichTextBox AlertDialogMessage;
        private ComponentFactory.Krypton.Toolkit.KryptonButton btnAlertDialogCancel;
    }
}