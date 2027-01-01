using System.Net;
using System.Net.Sockets;
using Zaštita_projekat.Data;

namespace Zaštita_projekat
{
    public partial class Form1 : Form
    {
        private readonly string logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "activity.txt");
        private const int MaxLogBuffer = 5; // Čuvamo poslednjih 5 statusa u baferu/formi
        private Queue<string> logBuffer = new Queue<string>();
        private TcpListener? listener;
        private TcpPeer? peer;
        private CancellationTokenSource? connectionCts;
        private readonly ConversationHistoryStore historyStore = new();
        private readonly FileWatcherService fileWatcher = new();
        private readonly Dictionary<string, List<Button>> keyboardButtons = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Button, string> keyBaseLabels = new();
        private readonly List<Button> letterButtons = new();
        private readonly Panel keyboardPanel = new();
        private bool applyingRemoteAlgorithm;
        private bool capsLockOn;

        private bool ShouldUseUppercase => capsLockOn;

        private sealed record ThemePalette(
            Color FormBackground,
            Color ChatBackground,
            Color KeyboardBackground,
            Color KeyBackground,
            Color KeyText,
            Color KeyBorder,
            Color SpecialKeyBackground,
            Color SpecialKeyText,
            Color SecondaryButton,
            Color Primary,
            Color IncomingBubble,
            Color IncomingText,
            Color LogBackground);

        private readonly ThemePalette iceBlueTheme = new(
            FormBackground: Color.FromArgb(240, 249, 255),
            ChatBackground: Color.White,
            KeyboardBackground: Color.FromArgb(125, 211, 252),
            KeyBackground: Color.FromArgb(250, 252, 255),
            KeyText: Color.FromArgb(14, 165, 233),
            KeyBorder: Color.FromArgb(186, 230, 253),
            SpecialKeyBackground: Color.FromArgb(241, 245, 249),
            SpecialKeyText: Color.FromArgb(2, 132, 199),
            SecondaryButton: Color.FromArgb(224, 242, 254),
            Primary: Color.FromArgb(14, 165, 233),
            IncomingBubble: Color.FromArgb(224, 242, 254),
            IncomingText: Color.FromArgb(12, 74, 110),
            LogBackground: Color.FromArgb(240, 249, 255));

        private readonly ThemePalette darkTheme = new(
            FormBackground: Color.FromArgb(15, 23, 42),
            ChatBackground: Color.FromArgb(15, 23, 42),
            KeyboardBackground: Color.FromArgb(2, 6, 23),
            KeyBackground: Color.FromArgb(30, 41, 59),
            KeyText: Color.FromArgb(226, 232, 240),
            KeyBorder: Color.FromArgb(51, 65, 85),
            SpecialKeyBackground: Color.FromArgb(51, 65, 85),
            SpecialKeyText: Color.FromArgb(248, 250, 252),
            SecondaryButton: Color.FromArgb(51, 65, 85),
            Primary: Color.FromArgb(14, 165, 233),
            IncomingBubble: Color.FromArgb(30, 41, 59),
            IncomingText: Color.FromArgb(241, 245, 249),
            LogBackground: Color.FromArgb(30, 41, 59));

        private readonly ThemePalette slateTheme = new(
            FormBackground: Color.FromArgb(241, 245, 249),
            ChatBackground: Color.White,
            KeyboardBackground: Color.FromArgb(203, 213, 225),
            KeyBackground: Color.White,
            KeyText: Color.FromArgb(30, 41, 59),
            KeyBorder: Color.FromArgb(148, 163, 184),
            SpecialKeyBackground: Color.FromArgb(226, 232, 240),
            SpecialKeyText: Color.FromArgb(15, 23, 42),
            SecondaryButton: Color.FromArgb(226, 232, 240),
            Primary: Color.FromArgb(37, 99, 235),
            IncomingBubble: Color.FromArgb(241, 245, 249),
            IncomingText: Color.FromArgb(15, 23, 42),
            LogBackground: Color.FromArgb(248, 250, 252));

        private readonly ThemePalette oceanTheme = new(
            FormBackground: Color.FromArgb(236, 254, 255),
            ChatBackground: Color.White,
            KeyboardBackground: Color.FromArgb(165, 243, 252),
            KeyBackground: Color.FromArgb(248, 250, 252),
            KeyText: Color.FromArgb(22, 78, 99),
            KeyBorder: Color.FromArgb(103, 232, 249),
            SpecialKeyBackground: Color.FromArgb(207, 250, 254),
            SpecialKeyText: Color.FromArgb(21, 94, 117),
            SecondaryButton: Color.FromArgb(224, 242, 254),
            Primary: Color.FromArgb(8, 145, 178),
            IncomingBubble: Color.FromArgb(224, 242, 254),
            IncomingText: Color.FromArgb(12, 74, 110),
            LogBackground: Color.FromArgb(240, 249, 255));

        private readonly ThemePalette lavenderTheme = new(
            FormBackground: Color.FromArgb(250, 245, 255),
            ChatBackground: Color.White,
            KeyboardBackground: Color.FromArgb(216, 180, 254),
            KeyBackground: Color.FromArgb(253, 244, 255),
            KeyText: Color.FromArgb(88, 28, 135),
            KeyBorder: Color.FromArgb(192, 132, 252),
            SpecialKeyBackground: Color.FromArgb(233, 213, 255),
            SpecialKeyText: Color.FromArgb(59, 7, 100),
            SecondaryButton: Color.FromArgb(237, 233, 254),
            Primary: Color.FromArgb(124, 58, 237),
            IncomingBubble: Color.FromArgb(245, 243, 255),
            IncomingText: Color.FromArgb(46, 16, 101),
            LogBackground: Color.FromArgb(250, 250, 255));

        private ThemePalette ActivePalette => cmbTheme?.SelectedItem?.ToString() switch
        {
            "Ice Blue" => iceBlueTheme,
            "Dark" => darkTheme,
            "Ocean" => oceanTheme,
            "Lavender" => lavenderTheme,
            _ => slateTheme
        };

        public Form1()
        {
            InitializeComponent();
            ConfigureAppearance();
            FormClosing += Form1_FormClosing;
        }

        private async void cmbAlgorithm_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (applyingRemoteAlgorithm || peer is null)
            {
                return;
            }

            try
            {
                await new FileWatcherControlService(peer)
                    .SendAlgorithmChangeAsync(
                        txtSenderName.Text.Trim(),
                        SelectedAlgorithm);
                LogActivity("ALGORITAM", true, $"Izabran: {SelectedAlgorithm}", "druga instanca");
            }
            catch (Exception exception)
            {
                LogActivity("ALGORITAM", false, exception.Message, "druga instanca");
                MessageBox.Show($"Promena algoritma nije poslata: {exception.Message}");
            }
        }

        private async void btnStartWatcher_Click(object? sender, EventArgs e)
        {
            if (peer is null)
            {
                MessageBox.Show("Prvo uspostavite TCP vezu.");
                return;
            }

            try
            {
                await new FileWatcherControlService(peer)
                    .SendStartAsync(txtSenderName.Text.Trim(), SelectedAlgorithm);
                LogActivity("FSW", true, "Poslat zahtev za aktiviranje", "druga instanca");
            }
            catch (Exception exception)
            {
                LogActivity("FSW", false, exception.Message, "druga instanca");
                MessageBox.Show($"Zahtev za FSW nije poslat: {exception.Message}");
            }
        }

        private async void btnStopWatcher_Click(object? sender, EventArgs e)
        {
            if (peer is null)
            {
                MessageBox.Show("Prvo uspostavite TCP vezu.");
                return;
            }

            try
            {
                await new FileWatcherControlService(peer)
                    .SendStopAsync(txtSenderName.Text.Trim(), SelectedAlgorithm);
                LogActivity("FSW", true, "Poslat zahtev za zaustavljanje", "druga instanca");
            }
            catch (Exception exception)
            {
                LogActivity("FSW", false, exception.Message, "druga instanca");
                MessageBox.Show($"Zahtev za FSW nije poslat: {exception.Message}");
            }
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            LoadLogsFromFile();
            await LoadConversationHistoryAsync();
        }

        public void LogActivity(string activityType, bool success, string details, string senderReceiver)
        {
            string statusText = success ? "USPEH" : "NEUSPEH";
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            string logLine = $"[{timestamp}] | [{activityType}] | {statusText} | Učesnik: {senderReceiver} | {details}";

            try
            {
                File.AppendAllText(logFilePath, logLine + Environment.NewLine);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Greška pri upisu u fajl: {ex.Message}");
            }

            Console.WriteLine(logLine);

            if (logBuffer.Count >= MaxLogBuffer)
            {
                logBuffer.Dequeue();
            }
            logBuffer.Enqueue(logLine);

            UpdateLogUI();
        }

        private void LoadLogsFromFile()
        {
            if (File.Exists(logFilePath))
            {
                try
                {
                    string[] allLines = File.ReadAllLines(logFilePath)
                                            .Where(line => !string.IsNullOrWhiteSpace(line))
                                            .ToArray();

                    if (allLines.Length > 0)
                    {
                        int startIndex = Math.Max(0, allLines.Length - MaxLogBuffer);
                        for (int i = startIndex; i < allLines.Length; i++)
                        {
                            logBuffer.Enqueue(allLines[i]);
                        }
                        UpdateLogUI();
                    }
                    else
                    {
                        listActivityLog.Items.Clear();
                        listActivityLog.Items.Add("Nema prethodnih logova.");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Greška pri učitavanju log fajla: {ex.Message}");
                }
            }
            else
            {
                listActivityLog.Items.Clear();
                listActivityLog.Items.Add("Nema prethodnih logova.");
            }
        }

        private void UpdateLogUI()
        {
            listActivityLog.Items.Clear();
            foreach (var log in logBuffer)
            {
                listActivityLog.Items.Add(log);
            }

            if (listActivityLog.Items.Count > 0)
            {
                listActivityLog.TopIndex = listActivityLog.Items.Count - 1;
            }
        }

        private async void btnListen_Click(object? sender, EventArgs e)
        {
            if (!TryReadPort(out int port) || peer is not null)
            {
                return;
            }

            try
            {
                connectionCts = new CancellationTokenSource();
                listener = new TcpListener(IPAddress.Any, port);
                listener.Start();
                SetConnectionStatus($"Slušanje na portu {port}...");
                LogActivity("VEZA", true, $"Slušanje na portu {port}", "lokalno");

                TcpPeer connectedPeer = await TcpPeer.AcceptAsync(
                    listener,
                    connectionCts.Token);

                listener.Stop();
                listener = null;
                AttachPeer(connectedPeer);
            }
            catch (OperationCanceledException)
            {
                SetConnectionStatus("Slušanje je prekinuto");
            }
            catch (Exception exception)
            {
                SetConnectionStatus("Greška pri slušanju");
                LogActivity("VEZA", false, exception.Message, "lokalno");
                listener?.Stop();
                listener = null;
            }
        }

        private async void btnConnect_Click(object? sender, EventArgs e)
        {
            if (!TryReadPort(out int port) || peer is not null)
            {
                return;
            }

            try
            {
                connectionCts = new CancellationTokenSource();
                SetConnectionStatus($"Povezivanje sa {txtHost.Text}:{port}...");

                TcpPeer connectedPeer = await TcpPeer.ConnectAsync(
                    txtHost.Text.Trim(),
                    port,
                    connectionCts.Token);

                AttachPeer(connectedPeer);
                LogActivity("VEZA", true, "TCP veza je uspostavljena", connectedPeer.RemoteEndPoint?.ToString() ?? "druga instanca");
            }
            catch (OperationCanceledException)
            {
                SetConnectionStatus("Povezivanje je prekinuto");
            }
            catch (Exception exception)
            {
                SetConnectionStatus("Veza nije uspostavljena");
                LogActivity("VEZA", false, exception.Message, txtHost.Text.Trim());
                DisconnectPeer();
            }
        }

        private void btnDisconnect_Click(object? sender, EventArgs e)
        {
            DisconnectPeer();
        }

        private async void btnSendMessage_Click(object? sender, EventArgs e)
        {
            if (peer is null)
            {
                MessageBox.Show("Prvo uspostavite TCP vezu.");
                return;
            }

            try
            {
                string text = txtMessage.Text;
                TextMessageService service = new(peer, SelectedAlgorithm);
                await service.SendTextAsync(txtSenderName.Text.Trim(), text);

                AddOutgoingMessage(text, DateTime.Now);
                await historyStore.AppendAsync(new ConversationHistoryEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    Direction = "Outgoing",
                    SenderName = txtSenderName.Text.Trim(),
                    ContentType = ContentType.Text,
                    Content = text
                });
                LogActivity("SLANJE PORUKE", true, $"Dužina: {text.Length}", "druga instanca");
                txtMessage.Clear();
            }
            catch (Exception exception)
            {
                LogActivity("SLANJE PORUKE", false, exception.Message, "druga instanca");
                MessageBox.Show($"Poruka nije poslata: {exception.Message}");
            }
        }

        private async void btnSendFile_Click(object? sender, EventArgs e)
        {
            if (peer is null)
            {
                MessageBox.Show("Prvo uspostavite TCP vezu.");
                return;
            }

            using OpenFileDialog dialog = new();
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                string fileName = Path.GetFileName(dialog.FileName);
                FileTransferService service = new(peer, SelectedAlgorithm);
                await service.SendFileAsync(txtSenderName.Text.Trim(), dialog.FileName);
                AddSystemMessage($"Poslat fajl: {fileName}", DateTime.Now, outgoing: true);
                await historyStore.AppendAsync(new ConversationHistoryEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    Direction = "Outgoing",
                    SenderName = txtSenderName.Text.Trim(),
                    ContentType = ContentType.File,
                    Content = fileName
                });
                LogActivity("SLANJE FAJLA", true, fileName, "druga instanca");
            }
            catch (Exception exception)
            {
                LogActivity("SLANJE FAJLA", false, exception.Message, "druga instanca");
                MessageBox.Show($"Fajl nije poslat: {exception.Message}");
            }
        }

        private void AttachPeer(TcpPeer connectedPeer)
        {
            peer = connectedPeer;
            SetConnectionStatus($"Povezano: {connectedPeer.RemoteEndPoint}");
            _ = ReceiveLoopAsync(connectedPeer, connectionCts?.Token ?? CancellationToken.None);
        }

        private async Task ReceiveLoopAsync(TcpPeer connectedPeer, CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    ReceivedPacket packet = await connectedPeer.ReceiveAsync(cancellationToken);

                    if (IsDisposed)
                    {
                        return;
                    }

                    BeginInvoke(() => ProcessReceivedPacket(connectedPeer, packet));
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                if (!IsDisposed)
                {
                    BeginInvoke(() =>
                    {
                        SetConnectionStatus("Veza je prekinuta");
                        LogActivity("VEZA", false, exception.Message, "druga instanca");
                    });
                }
            }
        }

        private async void ProcessReceivedPacket(TcpPeer connectedPeer, ReceivedPacket packet)
        {
            try
            {
                if (packet.Metadata.ContentType == ContentType.Text)
                {
                    string text = new TextMessageService(connectedPeer)
                        .DecryptReceivedText(packet);
                    AddIncomingMessage(packet.Metadata.SenderName, text, DateTime.Now);
                    await historyStore.AppendAsync(new ConversationHistoryEntry
                    {
                        TimestampUtc = packet.Metadata.SentAtUtc,
                        Direction = "Incoming",
                        SenderName = packet.Metadata.SenderName,
                        ContentType = ContentType.Text,
                        Content = text
                    });
                    LogActivity("PRIJEM PORUKE", true, $"Dužina: {text.Length}", packet.Metadata.SenderName);
                }
                else if (packet.Metadata.ContentType == ContentType.Control)
                {
                    await ProcessWatcherCommandAsync(connectedPeer, packet.Metadata);
                }
                else if (packet.Metadata.ContentType == ContentType.File)
                {
                    string targetDirectory = Path.Combine(
                        AppContext.BaseDirectory,
                        "ReceivedFiles");
                    string savedPath = await new FileTransferService(connectedPeer)
                        .ReceiveFileAsync(packet, targetDirectory);
                    string fileName = Path.GetFileName(savedPath);
                    AddSystemMessage($"Primljen fajl: {fileName}", DateTime.Now, outgoing: false);
                    await historyStore.AppendAsync(new ConversationHistoryEntry
                    {
                        TimestampUtc = packet.Metadata.SentAtUtc,
                        Direction = "Incoming",
                        SenderName = packet.Metadata.SenderName,
                        ContentType = ContentType.File,
                        Content = fileName
                    });
                    LogActivity("PRIJEM FAJLA", true, fileName, packet.Metadata.SenderName);
                }
            }
            catch (Exception exception)
            {
                LogActivity("PRIJEM", false, exception.Message, packet.Metadata.SenderName);
                MessageBox.Show($"Primljeni sadržaj nije obrađen: {exception.Message}");
            }
        }

        private void DisconnectPeer()
        {
            connectionCts?.Cancel();
            connectionCts?.Dispose();
            connectionCts = null;
            listener?.Stop();
            listener = null;
            peer?.Disconnect();
            peer = null;
            SetConnectionStatus("Nije povezano");
        }

        private bool TryReadPort(out int port)
        {
            if (!int.TryParse(txtPort.Text, out port) || port is < 1 or > 65535)
            {
                MessageBox.Show("Port mora biti broj od 1 do 65535.");
                return false;
            }

            return true;
        }

        private void SetConnectionStatus(string status)
        {
            lblConnectionStatus.Text = status;

            if (status.StartsWith("Povezano:", StringComparison.Ordinal) ||
                status.Contains("Slušanje na portu", StringComparison.Ordinal))
            {
                lblConnectionStatus.ForeColor = Color.FromArgb(34, 197, 94);
                lblConnectionStatus.BackColor = Color.FromArgb(220, 252, 231);
            }
            else if (status.Contains("Greška", StringComparison.OrdinalIgnoreCase) ||
                     status.Contains("prekinuta", StringComparison.OrdinalIgnoreCase) ||
                     status.Contains("nije", StringComparison.OrdinalIgnoreCase))
            {
                lblConnectionStatus.ForeColor = Color.FromArgb(220, 38, 38);
                lblConnectionStatus.BackColor = Color.FromArgb(254, 226, 226);
            }
            else
            {
                lblConnectionStatus.ForeColor = Color.FromArgb(37, 99, 235);
                lblConnectionStatus.BackColor = Color.FromArgb(219, 234, 254);
            }
        }

        private void ConfigureAppearance()
        {
            BackColor = Color.FromArgb(241, 245, 249);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            Text = "Sigurna komunikacija - Zaštita projekta";
            MinimumSize = new Size(1280, 960);
            ClientSize = new Size(1320, 990);
            StartPosition = FormStartPosition.CenterScreen;

            Color slate = Color.FromArgb(51, 65, 85);
            Color blue = Color.FromArgb(37, 99, 235);

            ConfigureTextBox(txtHost);
            ConfigureTextBox(txtPort);
            ConfigureTextBox(txtSenderName);
            ConfigureTextBox(txtTargetDirectory);
            ConfigureTextBox(txtMessage);

            ConfigureCombo(cmbAlgorithm);

            ConfigureButton(btnListen, blue);
            ConfigureButton(btnConnect, blue);
            ConfigureButton(btnDisconnect, slate);
            ConfigureButton(btnSendMessage, blue);
            ConfigureButton(btnSendFile, slate);
            ConfigureButton(btnStartWatcher, blue);
            ConfigureButton(btnStopWatcher, slate);

            int margin = 16;
            int contentWidth = ClientSize.Width - (margin * 2);

            txtTargetDirectory.Location = new Point(margin, 65);
            txtTargetDirectory.Size = new Size(360, 27);
            btnStartWatcher.Location = new Point(388, 63);
            btnStartWatcher.Size = new Size(190, 31);
            btnStopWatcher.Location = new Point(588, 63);
            btnStopWatcher.Size = new Size(150, 31);

            lblTheme.Location = new Point(ClientSize.Width - 198, 69);
            lblTheme.Size = new Size(48, 20);
            cmbTheme.Location = new Point(ClientSize.Width - 146, 66);
            cmbTheme.Size = new Size(130, 28);

            lblConnectionStatus.Location = new Point(ClientSize.Width - 252, 19);
            lblConnectionStatus.Padding = new Padding(10, 2, 10, 2);
            lblConnectionStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblConnectionStatus.AutoSize = false;
            lblConnectionStatus.Size = new Size(236, 24);
            SetConnectionStatus("Nije povezano");

            chatPanel.Location = new Point(margin, 112);
            chatPanel.Size = new Size(contentWidth, 355);

            int messageRowY = chatPanel.Bottom + 12;
            txtMessage.Location = new Point(margin, messageRowY + 6);
            txtMessage.Size = new Size(contentWidth - 328, 28);
            txtMessage.Font = new Font("Segoe UI", 11F);

            btnSendMessage.Location = new Point(txtMessage.Right + 12, messageRowY);
            btnSendMessage.Size = new Size(154, 40);

            btnSendFile.Location = new Point(btnSendMessage.Right + 12, messageRowY);
            btnSendFile.Size = new Size(152, 40);

            ConfigureOnScreenKeyboard();
            ApplyTheme();
            if (cmbTheme.SelectedIndex < 0 && cmbTheme.Items.Count > 0)
            {
                cmbTheme.SelectedIndex = 0;
            }

            listActivityLog.Location = new Point(margin, keyboardPanel.Bottom + 14);
            listActivityLog.Size = new Size(contentWidth, ClientSize.Height - (keyboardPanel.Bottom + 14) - margin);

            KeyPreview = true;
            KeyDown += Form1_KeyDown;
            KeyUp += Form1_KeyUp;
        }

        private static void ConfigureTextBox(TextBox textBox)
        {
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.BackColor = Color.White;
            textBox.ForeColor = Color.FromArgb(30, 41, 59);
        }

        private static void ConfigureCombo(ComboBox comboBox)
        {
            comboBox.FlatStyle = FlatStyle.Flat;
            comboBox.BackColor = Color.White;
            comboBox.ForeColor = Color.FromArgb(30, 41, 59);
        }

        private static void ConfigureButton(Button button, Color backColor)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = backColor;
            button.BackColor = backColor;
            button.ForeColor = Color.White;
            button.Cursor = Cursors.Hand;
        }

        private void ConfigureOnScreenKeyboard()
        {
            keyboardPanel.Controls.Clear();
            keyboardButtons.Clear();
            keyBaseLabels.Clear();
            letterButtons.Clear();

            int margin = 16;
            int kbTop = txtMessage.Top + 46;
            int kbWidth = ClientSize.Width - (margin * 2);
            int kbHeight = 268;

            keyboardPanel.Location = new Point(margin, kbTop);
            keyboardPanel.Size = new Size(kbWidth, kbHeight);
            keyboardPanel.BorderStyle = BorderStyle.None;
            keyboardPanel.Padding = new Padding(10);

            int h = 44;
            int gap = 6;
            int frameWidth = 1140;
            int frameHeight = (h * 5) + (gap * 4) + 12;

            Panel keyFrame = new()
            {
                Name = "keyFrame",
                Size = new Size(frameWidth, frameHeight),
                Location = new Point((kbWidth - frameWidth) / 2, (kbHeight - frameHeight) / 2)
            };
            keyboardPanel.Controls.Add(keyFrame);

            // Red 1: Brojevi + Backspace
            int y = 6;
            int x = 6;
            string[] row1 = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "." };
            foreach (string k in row1)
            {
                AddKey(keyFrame, k, k, x, y, 72, h);
                x += 72 + gap;
            }
            AddKey(keyFrame, "← BACK", "BACKSPACE", x, y, 152, h);

            // Red 2: Q..Ž (12 tastera, x = 42, širina 78)
            y += h + gap;
            x = 42;
            string[] row2 = { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "Š", "Ž" };
            foreach (string k in row2)
            {
                AddKey(keyFrame, k, k, x, y, 78, h);
                x += 78 + gap;
            }

            // Red 3: CAPS + A..Ć (poravnato identično sa 2. redom: 12 tastera, x = 42, širina 78)
            y += h + gap;
            x = 42;
            AddKey(keyFrame, "CAPS", "CAPS", x, y, 78, h);
            x += 78 + gap;
            string[] row3 = { "A", "S", "D", "F", "G", "H", "J", "K", "L", "Č", "Ć" };
            foreach (string k in row3)
            {
                AddKey(keyFrame, k, k, x, y, 78, h);
                x += 78 + gap;
            }

            // Red 4: Z.., (centrirano u odnosu na 2. i 3. red)
            y += h + gap;
            x = 126;
            string[] row4 = { "Z", "X", "C", "V", "B", "N", "M", "Đ", ",", "." };
            foreach (string k in row4)
            {
                AddKey(keyFrame, k, k, x, y, 78, h);
                x += 78 + gap;
            }

            // Red 5: OČISTI (DEL) + široki RAZMAK
            y += h + gap;
            x = 200;
            AddKey(keyFrame, "OČISTI (DEL)", "CLEAR", x, y, 185, h);
            x += 185 + gap;
            AddKey(keyFrame, "━━━━━━━━━━━━", "SPACE", x, y, 505, h);

            if (!Controls.Contains(keyboardPanel))
            {
                Controls.Add(keyboardPanel);
            }

            UpdateKeyboardCaseLabels();
        }

        private void AddKey(Panel parent, string text, string action, int x, int y, int width, int height)
        {
            Button button = new()
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, height),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = action,
                TabStop = false
            };
            button.FlatAppearance.BorderSize = 1;
            button.Click += OnScreenKeyClicked;
            parent.Controls.Add(button);

            if (!keyboardButtons.TryGetValue(action, out List<Button>? list))
            {
                list = new List<Button>();
                keyboardButtons[action] = list;
            }
            list.Add(button);

            if (action.Length == 1 && char.IsLetter(action[0]))
            {
                letterButtons.Add(button);
                keyBaseLabels[button] = text;
            }
        }

        private void UpdateKeyboardCaseLabels()
        {
            bool upper = ShouldUseUppercase;
            foreach (Button btn in letterButtons)
            {
                if (keyBaseLabels.TryGetValue(btn, out string? baseText))
                {
                    btn.Text = upper ? baseText.ToUpperInvariant() : baseText.ToLowerInvariant();
                }
            }

            ThemePalette palette = ActivePalette;
            if (keyboardButtons.TryGetValue("CAPS", out List<Button>? capsBtns))
            {
                foreach (Button btn in capsBtns)
                {
                    btn.BackColor = capsLockOn ? palette.Primary : palette.SpecialKeyBackground;
                    btn.ForeColor = capsLockOn ? Color.White : palette.SpecialKeyText;
                }
            }
        }

        private void OnScreenKeyClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.Tag is not string action)
            {
                return;
            }

            switch (action)
            {
                case "CAPS":
                    capsLockOn = !capsLockOn;
                    UpdateKeyboardCaseLabels();
                    txtMessage.Focus();
                    return;
                case "BACKSPACE":
                    if (txtMessage.SelectionLength > 0)
                    {
                        txtMessage.SelectedText = string.Empty;
                    }
                    else if (txtMessage.SelectionStart > 0)
                    {
                        int position = txtMessage.SelectionStart - 1;
                        txtMessage.Text = txtMessage.Text.Remove(position, 1);
                        txtMessage.SelectionStart = position;
                    }
                    break;
                case "SPACE":
                    InsertAtCaret(" ");
                    break;
                case "CLEAR":
                    txtMessage.Clear();
                    break;
                default:
                    string output = action;
                    if (action.Length == 1 && char.IsLetter(action[0]))
                    {
                        output = ShouldUseUppercase ? action.ToUpperInvariant() : action.ToLowerInvariant();
                    }
                    InsertAtCaret(output);
                    break;
            }

            txtMessage.Focus();
        }

        private void InsertAtCaret(string text)
        {
            int selectionStart = txtMessage.SelectionStart;
            txtMessage.SelectedText = text;
            txtMessage.SelectionStart = selectionStart + text.Length;
            txtMessage.SelectionLength = 0;
        }

        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                e.SuppressKeyPress = true;
                txtMessage.Clear();
                HighlightKeyboardKey("CLEAR", true);
                return;
            }

            if (e.KeyCode == Keys.CapsLock)
            {
                capsLockOn = Control.IsKeyLocked(Keys.CapsLock);
                UpdateKeyboardCaseLabels();
            }

            string? action = GetPhysicalKeyAction(e.KeyCode);
            if (action is not null)
            {
                HighlightKeyboardKey(action, true);
            }

            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnSendMessage.PerformClick();
            }
        }

        private void Form1_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                HighlightKeyboardKey("CLEAR", false);
                return;
            }

            string? action = GetPhysicalKeyAction(e.KeyCode);
            if (action is not null)
            {
                HighlightKeyboardKey(action, false);
            }
        }

        private static string? GetPhysicalKeyAction(Keys key)
        {
            if (key is >= Keys.A and <= Keys.Z)
            {
                return key.ToString();
            }

            return key switch
            {
                Keys.D0 or Keys.NumPad0 => "0",
                Keys.D1 or Keys.NumPad1 => "1",
                Keys.D2 or Keys.NumPad2 => "2",
                Keys.D3 or Keys.NumPad3 => "3",
                Keys.D4 or Keys.NumPad4 => "4",
                Keys.D5 or Keys.NumPad5 => "5",
                Keys.D6 or Keys.NumPad6 => "6",
                Keys.D7 or Keys.NumPad7 => "7",
                Keys.D8 or Keys.NumPad8 => "8",
                Keys.D9 or Keys.NumPad9 => "9",
                Keys.Space => "SPACE",
                Keys.Back => "BACKSPACE",
                Keys.Enter => "ENTER",
                Keys.Oemcomma => ",",
                Keys.OemPeriod => ".",
                Keys.OemMinus => "-",
                _ => null
            };
        }

        private void HighlightKeyboardKey(string action, bool pressed)
        {
            if (!keyboardButtons.TryGetValue(action, out List<Button>? buttons))
            {
                return;
            }

            ThemePalette palette = ActivePalette;
            bool isSpecial = action is "BACKSPACE" or "CLEAR" or "CAPS";

            foreach (Button button in buttons)
            {
                button.BackColor = pressed
                    ? palette.Primary
                    : (isSpecial ? palette.SpecialKeyBackground : palette.KeyBackground);
                button.ForeColor = pressed
                    ? Color.White
                    : (isSpecial ? palette.SpecialKeyText : palette.KeyText);
            }
        }

        private string SelectedAlgorithm =>
            cmbAlgorithm.SelectedItem?.ToString() ?? CipherAlgorithms.Playfair;

        private void cmbTheme_SelectedIndexChanged(object? sender, EventArgs e)
        {
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            ThemePalette palette = ActivePalette;
            bool isDark = ReferenceEquals(palette, darkTheme);

            BackColor = palette.FormBackground;
            lblTheme.ForeColor = palette.KeyText;
            chatPanel.BackColor = palette.ChatBackground;
            keyboardPanel.BackColor = palette.KeyboardBackground;

            if (keyboardPanel.Controls.ContainsKey("keyFrame"))
            {
                keyboardPanel.Controls["keyFrame"]!.BackColor = palette.KeyboardBackground;
            }

            listActivityLog.BackColor = palette.LogBackground;
            listActivityLog.ForeColor = palette.KeyText;

            Color inputBg = isDark ? Color.FromArgb(30, 41, 59) : Color.White;
            Color inputFg = isDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(30, 41, 59);

            foreach (ComboBox combo in new[] { cmbAlgorithm, cmbTheme })
            {
                combo.FlatStyle = FlatStyle.Flat;
                combo.BackColor = inputBg;
                combo.ForeColor = inputFg;
            }

            foreach (TextBox tb in new[] { txtHost, txtPort, txtSenderName, txtTargetDirectory, txtMessage })
            {
                tb.BorderStyle = BorderStyle.FixedSingle;
                tb.BackColor = inputBg;
                tb.ForeColor = inputFg;
            }

            ConfigureButton(btnListen, palette.SecondaryButton);
            btnListen.ForeColor = palette.KeyText;
            ConfigureButton(btnConnect, palette.Primary);
            ConfigureButton(btnDisconnect, Color.FromArgb(71, 85, 105));
            ConfigureButton(btnSendMessage, palette.Primary);
            ConfigureButton(btnSendFile, palette.SecondaryButton);
            btnSendFile.ForeColor = palette.KeyText;
            ConfigureButton(btnStartWatcher, palette.Primary);
            ConfigureButton(btnStopWatcher, Color.FromArgb(71, 85, 105));

            foreach (var pair in keyboardButtons)
            {
                string action = pair.Key;
                bool isSpecial = action is "BACKSPACE" or "CLEAR" or "CAPS";

                foreach (Button button in pair.Value)
                {
                    if (action == "CAPS" && capsLockOn)
                    {
                        button.BackColor = palette.Primary;
                        button.ForeColor = Color.White;
                    }
                    else
                    {
                        button.BackColor = isSpecial ? palette.SpecialKeyBackground : palette.KeyBackground;
                        button.ForeColor = isSpecial ? palette.SpecialKeyText : palette.KeyText;
                    }

                    button.FlatAppearance.BorderColor = palette.KeyBorder;
                    button.FlatAppearance.MouseOverBackColor = palette.KeyBorder;
                }
            }

            RefreshChatPanelTheme(palette);
            SetConnectionStatus(lblConnectionStatus.Text);
        }

        private void RefreshChatPanelTheme(ThemePalette palette)
        {
            foreach (Control ctrl in chatPanel.Controls)
            {
                if (ctrl is Panel row)
                {
                    row.BackColor = palette.ChatBackground;
                }
            }
        }

        private void AddOutgoingMessage(string text, DateTime timestamp)
        {
            AddChatBubble(null, text, timestamp, outgoing: true);
        }

        private void AddIncomingMessage(string senderName, string text, DateTime timestamp)
        {
            AddChatBubble(senderName, text, timestamp, outgoing: false);
        }

        private void AddSystemMessage(string text, DateTime timestamp, bool? outgoing = null)
        {
            AddChatBubble(null, text, timestamp, outgoing);
        }

        private void AddChatBubble(string? senderName, string text, DateTime timestamp, bool? outgoing)
        {
            ThemePalette palette = ActivePalette;
            bool isFileMessage =
                text.StartsWith("Poslat fajl:", StringComparison.OrdinalIgnoreCase) ||
                text.StartsWith("Primljen fajl:", StringComparison.OrdinalIgnoreCase);

            Panel row = new()
            {
                Width = Math.Max(120, chatPanel.ClientSize.Width - 24),
                Height = 82,
                Margin = new Padding(0, 4, 0, 4),
                BackColor = palette.ChatBackground
            };

            Panel bubble = new()
            {
                BackColor = isFileMessage
                    ? Color.FromArgb(254, 243, 199)
                    : outgoing == true
                        ? palette.Primary
                        : outgoing == false
                            ? palette.IncomingBubble
                            : Color.FromArgb(254, 243, 199),
                Padding = new Padding(12, 8, 12, 6)
            };

            string displayText = (outgoing == false && !string.IsNullOrWhiteSpace(senderName))
                ? $"{senderName}: {text}"
                : text;

            Label content = new()
            {
                Text = displayText,
                AutoSize = true,
                MaximumSize = new Size(520, 0),
                ForeColor = isFileMessage
                    ? Color.FromArgb(100, 116, 139)
                    : outgoing == true
                        ? Color.White
                        : outgoing == false
                            ? palette.IncomingText
                            : Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 10F, isFileMessage || outgoing == null ? FontStyle.Italic : FontStyle.Regular)
            };

            bubble.Controls.Add(content);
            bubble.Size = new Size(
                Math.Min(620, content.PreferredSize.Width + 28),
                content.PreferredSize.Height + 38);

            Label time = new()
            {
                Text = timestamp.ToString("HH:mm"),
                Font = new Font("Segoe UI", 8F),
                ForeColor = (!isFileMessage && outgoing == true)
                    ? Color.FromArgb(219, 234, 254)
                    : Color.FromArgb(100, 116, 139),
                AutoSize = true
            };
            time.Location = new Point(
                Math.Max(8, bubble.Width - time.PreferredSize.Width - 8),
                Math.Max(4, bubble.Height - time.PreferredSize.Height - 4));
            bubble.Controls.Add(time);

            bubble.Location = outgoing == true
                ? new Point(Math.Max(10, row.Width - bubble.Width - 10), 4)
                : outgoing == false
                    ? new Point(10, 4)
                    : new Point(Math.Max(10, (row.Width - bubble.Width) / 2), 4);

            row.Controls.Add(bubble);
            row.Height = bubble.Height + 12;
            chatPanel.Controls.Add(row);
            chatPanel.VerticalScroll.Value = chatPanel.VerticalScroll.Maximum;
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            fileWatcher.Dispose();
            DisconnectPeer();
        }

        private async Task ProcessWatcherCommandAsync(
            TcpPeer connectedPeer,
            MessageMetadata metadata)
        {
            if (metadata.Command == FileWatcherCommands.ChangeAlgorithm)
            {
                if (metadata.Algorithm is not CipherAlgorithms.Playfair and not CipherAlgorithms.Rc6Pcbc)
                {
                    throw new InvalidDataException(
                        $"Primljen je nepodržan algoritam: {metadata.Algorithm}");
                }

                applyingRemoteAlgorithm = true;
                try
                {
                    cmbAlgorithm.SelectedItem = metadata.Algorithm;
                }
                finally
                {
                    applyingRemoteAlgorithm = false;
                }

                AddSystemMessage($"Algoritam promenjen na: {metadata.Algorithm}", DateTime.Now);
                LogActivity("ALGORITAM", true, $"Primljen izbor: {metadata.Algorithm}", metadata.SenderName);
            }
            else if (metadata.Command == FileWatcherCommands.Start)
            {
                string targetDirectory = Path.GetFullPath(txtTargetDirectory.Text.Trim());
                string senderName = txtSenderName.Text.Trim();
                fileWatcher.Start(
                    targetDirectory,
                    (filePath, cancellationToken) =>
                        new FileTransferService(connectedPeer, metadata.Algorithm).SendFileAsync(
                            senderName,
                            filePath,
                            cancellationToken),
                    connectionCts?.Token ?? CancellationToken.None);
                AddSystemMessage($"FSW aktiviran: {targetDirectory}", DateTime.Now);
                LogActivity("FSW", true, "Automatsko slanje je aktivirano", metadata.SenderName);
            }
            else if (metadata.Command == FileWatcherCommands.Stop)
            {
                fileWatcher.Stop();
                AddSystemMessage("FSW zaustavljen", DateTime.Now);
                LogActivity("FSW", true, "Automatsko slanje je zaustavljeno", metadata.SenderName);
            }

            await Task.CompletedTask;
        }

        private async Task LoadConversationHistoryAsync()
        {
            try
            {
                IReadOnlyList<ConversationHistoryEntry> entries =
                    await historyStore.LoadAsync();

                foreach (ConversationHistoryEntry entry in entries)
                {
                    bool isOutgoing = entry.Direction == "Outgoing";
                    if (entry.ContentType == ContentType.File)
                    {
                        string prefix = isOutgoing ? "Poslat fajl:" : "Primljen fajl:";
                        AddSystemMessage($"{prefix} {entry.Content}", entry.TimestampUtc.ToLocalTime(), outgoing: isOutgoing);
                    }
                    else if (entry.Direction == "Incoming")
                    {
                        AddIncomingMessage(entry.SenderName, entry.Content, entry.TimestampUtc.ToLocalTime());
                    }
                    else if (isOutgoing)
                    {
                        AddOutgoingMessage(entry.Content, entry.TimestampUtc.ToLocalTime());
                    }
                }
            }
            catch (Exception exception)
            {
                LogActivity("ISTORIJA", false, exception.Message, "lokalno");
            }
        }
    }
}