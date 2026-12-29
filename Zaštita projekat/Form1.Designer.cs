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
            lblTheme = new Label();
            cmbTheme = new ComboBox();
            chatPanel = new FlowLayoutPanel();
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
            txtHost.Location = new Point(16, 16);
            txtHost.Name = "txtHost";
            txtHost.PlaceholderText = "Host ili IP adresa";
            txtHost.Size = new Size(180, 27);
            txtHost.TabIndex = 0;
            txtHost.Text = "127.0.0.1";
            // 
            // txtPort
            // 
            txtPort.Location = new Point(204, 16);
            txtPort.Name = "txtPort";
            txtPort.Size = new Size(80, 27);
            txtPort.TabIndex = 1;
            txtPort.Text = "5000";
            // 
            // txtSenderName
            // 
            txtSenderName.Location = new Point(292, 16);
            txtSenderName.Name = "txtSenderName";
            txtSenderName.PlaceholderText = "Ime pošiljaoca";
            txtSenderName.Size = new Size(160, 27);
            txtSenderName.TabIndex = 2;
            txtSenderName.Text = "Korisnik";
            // 
            // btnListen
            // 
            btnListen.Location = new Point(464, 14);
            btnListen.Name = "btnListen";
            btnListen.Size = new Size(100, 31);
            btnListen.TabIndex = 3;
            btnListen.Text = "Slušaj";
            btnListen.UseVisualStyleBackColor = false;
            btnListen.Click += btnListen_Click;
            // 
            // btnConnect
            // 
            btnConnect.Location = new Point(570, 14);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(100, 31);
            btnConnect.TabIndex = 4;
            btnConnect.Text = "Poveži se";
            btnConnect.UseVisualStyleBackColor = false;
            btnConnect.Click += btnConnect_Click;
            // 
            // btnDisconnect
            // 
            btnDisconnect.Location = new Point(676, 14);
            btnDisconnect.Name = "btnDisconnect";
            btnDisconnect.Size = new Size(100, 31);
            btnDisconnect.TabIndex = 5;
            btnDisconnect.Text = "Prekini";
            btnDisconnect.UseVisualStyleBackColor = false;
            btnDisconnect.Click += btnDisconnect_Click;
            // 
            // cmbAlgorithm
            // 
            cmbAlgorithm.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAlgorithm.FormattingEnabled = true;
            cmbAlgorithm.Items.AddRange(new object[] { "Playfair", "RC6-PCBC" });
            cmbAlgorithm.Location = new Point(788, 15);
            cmbAlgorithm.Name = "cmbAlgorithm";
            cmbAlgorithm.Size = new Size(130, 28);
            cmbAlgorithm.TabIndex = 6;
            cmbAlgorithm.SelectedIndexChanged += cmbAlgorithm_SelectedIndexChanged;
            // 
            // lblConnectionStatus
            // 
            lblConnectionStatus.Location = new Point(943, 19);
            lblConnectionStatus.Name = "lblConnectionStatus";
            lblConnectionStatus.Size = new Size(220, 24);
            lblConnectionStatus.TabIndex = 9;
            lblConnectionStatus.Text = "Nije povezano";
            // 
            // lblTheme
            // 
            lblTheme.Location = new Point(1034, 69);
            lblTheme.Name = "lblTheme";
            lblTheme.Size = new Size(48, 20);
            lblTheme.TabIndex = 7;
            lblTheme.Text = "Tema:";
            // 
            // cmbTheme
            // 
            cmbTheme.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTheme.FormattingEnabled = true;
            cmbTheme.Items.AddRange(new object[] { "Ice Blue", "Dark", "Slate", "Ocean", "Lavender" });
            cmbTheme.Location = new Point(1082, 66);
            cmbTheme.Name = "cmbTheme";
            cmbTheme.Size = new Size(118, 28);
            cmbTheme.TabIndex = 8;
            cmbTheme.SelectedIndexChanged += cmbTheme_SelectedIndexChanged;
            // 
            // chatPanel
            // 
            chatPanel.AutoScroll = true;
            chatPanel.BackColor = Color.White;
            chatPanel.BorderStyle = BorderStyle.FixedSingle;
            chatPanel.FlowDirection = FlowDirection.TopDown;
            chatPanel.Location = new Point(16, 112);
            chatPanel.Name = "chatPanel";
            chatPanel.Padding = new Padding(10);
            chatPanel.Size = new Size(1184, 330);
            chatPanel.TabIndex = 13;
            chatPanel.WrapContents = false;
            // 
            // txtMessage
            // 
            txtMessage.Location = new Point(16, 454);
            txtMessage.Name = "txtMessage";
            txtMessage.PlaceholderText = "Unesite poruku";
            txtMessage.Size = new Size(858, 27);
            txtMessage.TabIndex = 14;
            // 
            // btnSendMessage
            // 
            btnSendMessage.Location = new Point(886, 452);
            btnSendMessage.Name = "btnSendMessage";
            btnSendMessage.Size = new Size(150, 40);
            btnSendMessage.TabIndex = 15;
            btnSendMessage.Text = "Pošalji poruku";
            btnSendMessage.UseVisualStyleBackColor = false;
            btnSendMessage.Click += btnSendMessage_Click;
            // 
            // btnSendFile
            // 
            btnSendFile.Location = new Point(1048, 452);
            btnSendFile.Name = "btnSendFile";
            btnSendFile.Size = new Size(152, 40);
            btnSendFile.TabIndex = 16;
            btnSendFile.Text = "Pošalji fajl";
            btnSendFile.UseVisualStyleBackColor = false;
            btnSendFile.Click += btnSendFile_Click;
            // 
            // txtTargetDirectory
            // 
            txtTargetDirectory.Location = new Point(17, 65);
            txtTargetDirectory.Name = "txtTargetDirectory";
            txtTargetDirectory.PlaceholderText = "Direktorijum za praćenje fajlova";
            txtTargetDirectory.Size = new Size(332, 27);
            txtTargetDirectory.TabIndex = 10;
            txtTargetDirectory.Text = "Target";
            // 
            // btnStartWatcher
            // 
            btnStartWatcher.Location = new Point(361, 63);
            btnStartWatcher.Name = "btnStartWatcher";
            btnStartWatcher.Size = new Size(190, 31);
            btnStartWatcher.TabIndex = 11;
            btnStartWatcher.Text = "Aktiviraj FSW";
            btnStartWatcher.UseVisualStyleBackColor = false;
            btnStartWatcher.Click += btnStartWatcher_Click;
            // 
            // btnStopWatcher
            // 
            btnStopWatcher.Location = new Point(561, 63);
            btnStopWatcher.Name = "btnStopWatcher";
            btnStopWatcher.Size = new Size(150, 31);
            btnStopWatcher.TabIndex = 12;
            btnStopWatcher.Text = "Zaustavi FSW";
            btnStopWatcher.UseVisualStyleBackColor = false;
            btnStopWatcher.Click += btnStopWatcher_Click;
            // 
            // listActivityLog
            // 
            listActivityLog.FormattingEnabled = true;
            listActivityLog.Location = new Point(16, 510);
            listActivityLog.Name = "listActivityLog";
            listActivityLog.Size = new Size(1184, 144);
            listActivityLog.TabIndex = 11;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1216, 670);
            Controls.Add(txtHost);
            Controls.Add(txtPort);
            Controls.Add(txtSenderName);
            Controls.Add(btnListen);
            Controls.Add(btnConnect);
            Controls.Add(btnDisconnect);
            Controls.Add(cmbAlgorithm);
            Controls.Add(lblTheme);
            Controls.Add(cmbTheme);
            Controls.Add(lblConnectionStatus);
            Controls.Add(txtTargetDirectory);
            Controls.Add(btnStartWatcher);
            Controls.Add(btnStopWatcher);
            Controls.Add(chatPanel);
            Controls.Add(txtMessage);
            Controls.Add(btnSendMessage);
            Controls.Add(btnSendFile);
            Controls.Add(listActivityLog);
            Name = "Form1";
            Text = "Sigurna komunikacija";
            Load += Form1_Load;
            ResumeLayout(false);
            PerformLayout();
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
        private Label lblTheme;
        private ComboBox cmbTheme;
        private FlowLayoutPanel chatPanel;
        private TextBox txtMessage;
        private Button btnSendMessage;
        private Button btnSendFile;
        private TextBox txtTargetDirectory;
        private Button btnStartWatcher;
        private Button btnStopWatcher;
    }
}
