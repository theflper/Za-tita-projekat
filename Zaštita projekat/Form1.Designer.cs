namespace Zaštita_projekat
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            txtHost = new TextBox();
            txtPort = new TextBox();
            txtSenderName = new TextBox();
            btnListen = new Button();
            btnConnect = new Button();
            btnDisconnect = new Button();
            cmbAlgorithm = new ComboBox();
            lblConnectionStatus = new Label();
            listConversation = new ListBox();
            txtMessage = new TextBox();
            btnSendMessage = new Button();
            btnSendFile = new Button();
            txtTargetDirectory = new TextBox();
            btnStartWatcher = new Button();
            btnStopWatcher = new Button();
            listActivityLog = new ListBox();
            SuspendLayout();
            // 
            // txtHost
            // 
            txtHost.Location = new Point(6, 12);
            txtHost.Name = "txtHost";
            txtHost.PlaceholderText = "Host ili IP adresa";
            txtHost.Size = new Size(180, 27);
            txtHost.TabIndex = 0;
            txtHost.Text = "127.0.0.1";
            // 
            // txtPort
            // 
            txtPort.Location = new Point(192, 12);
            txtPort.Name = "txtPort";
            txtPort.Size = new Size(80, 27);
            txtPort.TabIndex = 1;
            txtPort.Text = "5000";
            // 
            // txtSenderName
            // 
            txtSenderName.Location = new Point(278, 12);
            txtSenderName.Name = "txtSenderName";
            txtSenderName.PlaceholderText = "Ime pošiljaoca";
            txtSenderName.Size = new Size(160, 27);
            txtSenderName.TabIndex = 2;
            txtSenderName.Text = "Korisnik";
            // 
            // btnListen
            // 
            btnListen.Location = new Point(444, 10);
            btnListen.Name = "btnListen";
            btnListen.Size = new Size(100, 31);
            btnListen.TabIndex = 3;
            btnListen.Text = "Slušaj";
            btnListen.UseVisualStyleBackColor = true;
            btnListen.Click += btnListen_Click;
            // 
            // btnConnect
            // 
            btnConnect.Location = new Point(550, 10);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(100, 31);
            btnConnect.TabIndex = 4;
            btnConnect.Text = "Poveži se";
            btnConnect.UseVisualStyleBackColor = true;
            btnConnect.Click += btnConnect_Click;
            // 
            // btnDisconnect
            // 
            btnDisconnect.Location = new Point(656, 10);
            btnDisconnect.Name = "btnDisconnect";
            btnDisconnect.Size = new Size(100, 31);
            btnDisconnect.TabIndex = 5;
            btnDisconnect.Text = "Prekini";
            btnDisconnect.UseVisualStyleBackColor = true;
            btnDisconnect.Click += btnDisconnect_Click;
            // 
            // cmbAlgorithm
            // 
            cmbAlgorithm.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAlgorithm.FormattingEnabled = true;
            cmbAlgorithm.Items.AddRange(new object[] { "Playfair", "RC6-PCBC" });
            cmbAlgorithm.Location = new Point(764, 11);
            cmbAlgorithm.Name = "cmbAlgorithm";
            cmbAlgorithm.Size = new Size(206, 28);
            cmbAlgorithm.TabIndex = 6;
            cmbAlgorithm.SelectedIndex = 0;
            cmbAlgorithm.SelectedIndexChanged += cmbAlgorithm_SelectedIndexChanged;
            // 
            // lblConnectionStatus
            // 
            lblConnectionStatus.AutoSize = true;
            lblConnectionStatus.Location = new Point(6, 48);
            lblConnectionStatus.Name = "lblConnectionStatus";
            lblConnectionStatus.Size = new Size(116, 20);
            lblConnectionStatus.TabIndex = 7;
            lblConnectionStatus.Text = "Nije povezano";
            // 
            // txtTargetDirectory
            // 
            txtTargetDirectory.Location = new Point(6, 75);
            txtTargetDirectory.Name = "txtTargetDirectory";
            txtTargetDirectory.PlaceholderText = "Target direktorijum za FSW";
            txtTargetDirectory.Size = new Size(440, 27);
            txtTargetDirectory.TabIndex = 7;
            txtTargetDirectory.Text = "Target";
            // 
            // btnStartWatcher
            // 
            btnStartWatcher.Location = new Point(452, 73);
            btnStartWatcher.Name = "btnStartWatcher";
            btnStartWatcher.Size = new Size(150, 31);
            btnStartWatcher.TabIndex = 8;
            btnStartWatcher.Text = "Aktiviraj FSW kod druge instance";
            btnStartWatcher.UseVisualStyleBackColor = true;
            btnStartWatcher.Click += btnStartWatcher_Click;
            // 
            // btnStopWatcher
            // 
            btnStopWatcher.Location = new Point(608, 73);
            btnStopWatcher.Name = "btnStopWatcher";
            btnStopWatcher.Size = new Size(150, 31);
            btnStopWatcher.TabIndex = 9;
            btnStopWatcher.Text = "Zaustavi FSW";
            btnStopWatcher.UseVisualStyleBackColor = true;
            btnStopWatcher.Click += btnStopWatcher_Click;
            // 
            // listConversation
            // 
            listConversation.FormattingEnabled = true;
            listConversation.Location = new Point(6, 112);
            listConversation.Name = "listConversation";
            listConversation.Size = new Size(964, 247);
            listConversation.TabIndex = 10;
            // 
            // txtMessage
            // 
            txtMessage.Location = new Point(6, 370);
            txtMessage.Name = "txtMessage";
            txtMessage.PlaceholderText = "Unesite poruku";
            txtMessage.Size = new Size(690, 27);
            txtMessage.TabIndex = 11;
            // 
            // btnSendMessage
            // 
            btnSendMessage.Location = new Point(702, 368);
            btnSendMessage.Name = "btnSendMessage";
            btnSendMessage.Size = new Size(128, 31);
            btnSendMessage.TabIndex = 12;
            btnSendMessage.Text = "Pošalji poruku";
            btnSendMessage.UseVisualStyleBackColor = true;
            btnSendMessage.Click += btnSendMessage_Click;
            // 
            // btnSendFile
            // 
            btnSendFile.Location = new Point(836, 368);
            btnSendFile.Name = "btnSendFile";
            btnSendFile.Size = new Size(134, 31);
            btnSendFile.TabIndex = 13;
            btnSendFile.Text = "Pošalji fajl";
            btnSendFile.UseVisualStyleBackColor = true;
            btnSendFile.Click += btnSendFile_Click;
            // 
            // listActivityLog
            // 
            listActivityLog.FormattingEnabled = true;
            listActivityLog.Location = new Point(6, 438);
            listActivityLog.Name = "listActivityLog";
            listActivityLog.Size = new Size(964, 144);
            listActivityLog.TabIndex = 11;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(982, 603);
            Controls.Add(btnSendFile);
            Controls.Add(btnSendMessage);
            Controls.Add(txtMessage);
            Controls.Add(btnStopWatcher);
            Controls.Add(btnStartWatcher);
            Controls.Add(txtTargetDirectory);
            Controls.Add(listConversation);
            Controls.Add(lblConnectionStatus);
            Controls.Add(btnDisconnect);
            Controls.Add(btnConnect);
            Controls.Add(btnListen);
            Controls.Add(txtSenderName);
            Controls.Add(txtPort);
            Controls.Add(txtHost);
            Controls.Add(cmbAlgorithm);
            Controls.Add(listActivityLog);
            Name = "Form1";
            Text = "Form1";
            Load += Form1_Load;
            ResumeLayout(false);
        }

        #endregion

        private ListBox listActivityLog;
        private TextBox txtHost;
        private TextBox txtPort;
        private TextBox txtSenderName;
        private Button btnListen;
        private Button btnConnect;
        private Button btnDisconnect;
        private ComboBox cmbAlgorithm;
        private Label lblConnectionStatus;
        private ListBox listConversation;
        private TextBox txtMessage;
        private Button btnSendMessage;
        private Button btnSendFile;
        private TextBox txtTargetDirectory;
        private Button btnStartWatcher;
        private Button btnStopWatcher;
    }
}
