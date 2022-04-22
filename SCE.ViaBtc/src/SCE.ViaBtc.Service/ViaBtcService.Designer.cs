
namespace SCE.ViaBtc.Service
{
    partial class ViaBtcService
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.tmrMain = new System.Timers.Timer();
            this.tmrTelegramUsers = new System.Timers.Timer();
            ((System.ComponentModel.ISupportInitialize)(this.tmrMain)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.tmrTelegramUsers)).BeginInit();
            // 
            // tmrMain
            // 
            this.tmrMain.Interval = 2000D;
            this.tmrMain.Elapsed += new System.Timers.ElapsedEventHandler(this.tmrMain_Elapsed);
            // 
            // tmrTelegramUsers
            // 
            this.tmrTelegramUsers.Interval = 10000D;
            this.tmrTelegramUsers.Elapsed += new System.Timers.ElapsedEventHandler(this.tmrTelegramUsers_Elapsed);
            // 
            // ViaBtcService
            // 
            this.ServiceName = "SCE.ViaBtc.Service";
            ((System.ComponentModel.ISupportInitialize)(this.tmrMain)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.tmrTelegramUsers)).EndInit();

        }

        #endregion

        internal System.Timers.Timer tmrMain;
        internal System.Timers.Timer tmrTelegramUsers;
    }
}
