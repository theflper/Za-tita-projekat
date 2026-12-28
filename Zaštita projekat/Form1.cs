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
        private readonly Dictionary<string, Button> keyboardButtons = new(StringComparer.OrdinalIgnoreCase);
        private readonly Panel keyboardPanel = new();
        private bool applyingRemoteAlgorithm;

        private sealed record ThemePalette(
            Color FormBackground,
            Color ChatBackground,
            Color KeyboardBackground,
            Color KeyBackground,
            Color KeyText,
            Color SecondaryButton,
            Color Primary,
            Color IncomingBubble,
            Color IncomingText,
            Color LogBackground);

        private readonly ThemePalette slateTheme = new(
            Color.FromArgb(241, 245, 249),
            Color.White,
            Color.FromArgb(226, 232, 240),
            Color.White,
            Color.FromArgb(30, 41, 59),
            Color.FromArgb(226, 232, 240),
            Color.FromArgb(37, 99, 235),
            Color.FromArgb(241, 245, 249),
            Color.FromArgb(15, 23, 42),
            Color.FromArgb(248, 250, 252));

        private readonly ThemePalette oceanTheme = new(
            Color.FromArgb(236, 254, 255),
            Color.White,
            Color.FromArgb(207, 250, 254),
            Color.FromArgb(248, 250, 252),
            Color.FromArgb(22, 78, 99),
            Color.FromArgb(224, 242, 254),
            Color.FromArgb(14, 165, 233),
            Color.FromArgb(224, 242, 254),
            Color.FromArgb(12, 74, 110),
            Color.FromArgb(240, 249, 255));

        private readonly ThemePalette lavenderTheme = new(
            Color.FromArgb(250, 245, 255),
            Color.White,
            Color.FromArgb(243, 232, 255),
            Color.FromArgb(253, 244, 255),
            Color.FromArgb(88, 28, 135),
            Color.FromArgb(237, 233, 254),
            Color.FromArgb(124, 58, 237),
            Color.FromArgb(245, 243, 255),
            Color.FromArgb(46, 16, 101),
            Color.FromArgb(250, 250, 255));

        private ThemePalette ActivePalette => cmbTheme?.SelectedItem?.ToString() switch
        {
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
            //MessageBox.Show(AppDomain.CurrentDomain.BaseDirectory);
            LoadLogsFromFile(); // Učitavanje iz .txt fajla prilikom pokretanja aplikacije
            await LoadConversationHistoryAsync();
        }
        public void LogActivity(string activityType, bool success, string details, string senderReceiver)
        {
            string statusText = success ? "USPEH" : "NEUSPEH";
            string timestamp = DateTime.Now.ToString("HH:mm:ss");

            // Format za log (bez tajni i čistog teksta poruka, u skladu sa zahtevima)
            string logLine = $"[{timestamp}] | [{activityType}] | {statusText} | Učesnik: {senderReceiver} | {details}";

            // 1. Upis u .txt fajl na disku (bin/Debug)
            try
            {
                File.AppendAllText(logFilePath, logLine + Environment.NewLine);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Greška pri upisu u fajl: {ex.Message}");
            }

            // 2. Ispis u konzolu (za brzu proveru)
            Console.WriteLine(logLine);

            // 3. Dodavanje u bafer za prikaz na formi (poslednjih 5)
            if (logBuffer.Count >= MaxLogBuffer)
            {
                logBuffer.Dequeue(); // Ukloni najstariji
            }
            logBuffer.Enqueue(logLine);

            // Ažuriranje ListBox-a na formi
            UpdateLogUI();
        }

        // Učitavanje poslednjih logova iz .txt fajla pri pokretanju (Load aplikacije)
        private void LoadLogsFromFile()
        {
            if (File.Exists(logFilePath))
            {
                try
                {
                    // Čitamo sve linije i odbacujemo skroz prazne redove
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
                        // Ako je fajl stvarno prazan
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

        // Osvežavanje ListBox kontrole na ekranu
        private void UpdateLogUI()
        {
            listActivityLog.Items.Clear();
            foreach (var log in logBuffer)
            {
                listActivityLog.Items.Add(log);
            }

            // Automatski skroluj na poslednju stavku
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
                FileTransferService service = new(peer, SelectedAlgorithm);
                await service.SendFileAsync(txtSenderName.Text.Trim(), dialog.FileName);
                AddSystemMessage($"Poslat fajl: {Path.GetFileName(dialog.FileName)}", DateTime.Now);
                await historyStore.AppendAsync(new ConversationHistoryEntry
                {
                    TimestampUtc = DateTime.UtcNow,
                    Direction = "Outgoing",
                    SenderName = txtSenderName.Text.Trim(),
                    ContentType = ContentType.File,
                    Content = Path.GetFileName(dialog.FileName)
                });
                LogActivity("SLANJE FAJLA", true, Path.GetFileName(dialog.FileName), "druga instanca");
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
                    AddSystemMessage($"Primljen fajl: {Path.GetFileName(savedPath)}", DateTime.Now);
                    await historyStore.AppendAsync(new ConversationHistoryEntry
                    {
                        TimestampUtc = packet.Metadata.SentAtUtc,
                        Direction = "Incoming",
                        SenderName = packet.Metadata.SenderName,
                        ContentType = ContentType.File,
                        Content = Path.GetFileName(savedPath)
                    });
                    LogActivity("PRIJEM FAJLA", true, Path.GetFileName(savedPath), packet.Metadata.SenderName);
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
            MinimumSize = new Size(980, 870);
            ClientSize = new Size(1216, 870);
            StartPosition = FormStartPosition.CenterScreen;

            Color slate = Color.FromArgb(51, 65, 85);
            Color blue = Color.FromArgb(37, 99, 235);
            Color blueHover = Color.FromArgb(29, 78, 216);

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

            chatPanel.BackColor = Color.White;
            listActivityLog.BackColor = slateTheme.LogBackground;
            listActivityLog.ForeColor = Color.FromArgb(100, 116, 139);

            txtMessage.Location = new Point(16, 454);
            txtMessage.Size = new Size(858, 27);
            txtMessage.Font = new Font("Segoe UI", 11F);
            btnSendMessage.Location = new Point(886, 452);
            btnSendMessage.Size = new Size(150, 40);
            btnSendFile.Location = new Point(1048, 452);
            btnSendFile.Size = new Size(152, 40);

            txtTargetDirectory.Location = new Point(17, 65);
            txtTargetDirectory.Size = new Size(332, 27);
            btnStartWatcher.Location = new Point(361, 63);
            btnStartWatcher.Size = new Size(190, 31);
            btnStopWatcher.Location = new Point(561, 63);
            btnStopWatcher.Size = new Size(150, 31);

            lblTheme.Location = new Point(1034, 69);
            lblTheme.Size = new Size(48, 20);
            cmbTheme.Location = new Point(1082, 66);
            cmbTheme.Size = new Size(118, 28);

            ConfigureOnScreenKeyboard();
            ApplyTheme();
            listActivityLog.Location = new Point(16, 686);
            listActivityLog.Size = new Size(1184, 145);

            KeyPreview = true;
            KeyDown += Form1_KeyDown;
            KeyUp += Form1_KeyUp;

            lblConnectionStatus.Location = new Point(943, 19);
            lblConnectionStatus.Padding = new Padding(10, 2, 10, 2);
            lblConnectionStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblConnectionStatus.AutoSize = false;
            lblConnectionStatus.Size = new Size(220, 24);
            SetConnectionStatus("Nije povezano");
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

        private static void ConfigureListBox(ListBox listBox)
        {
            listBox.BackColor = Color.White;
            listBox.ForeColor = Color.FromArgb(30, 41, 59);
            listBox.BorderStyle = BorderStyle.FixedSingle;
        }

        private void ConfigureOnScreenKeyboard()
        {
            keyboardPanel.Location = new Point(16, 500);
            keyboardPanel.Size = new Size(1184, 176);
            keyboardPanel.BackColor = Color.White;
            keyboardPanel.BorderStyle = BorderStyle.FixedSingle;

            AddKeyboardRow(new[]
            {
                "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "."
            });
            AddKeyboardRow(new[]
            {
                "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "Š", "Ž"
            });
            AddKeyboardRow(new[]
            {
                "A", "S", "D", "F", "G", "H", "J", "K", "L", "Č", "Ć"
            });
            AddKeyboardRow(new[]
            {
                "Z", "X", "C", "V", "B", "N", "M", "Đ", "-", ".", ","
            });

            Panel bottomRow = CreateKeyboardRow();
            AddKeyboardButton(bottomRow, "← BACKSPACE", "BACKSPACE", 140);
            AddKeyboardButton(bottomRow, "RAZMAK", "SPACE", 560);
            AddKeyboardButton(bottomRow, "OČISTI", "CLEAR", 140);
            AddKeyboardButton(bottomRow, "POŠALJI", "ENTER", 140);
            keyboardPanel.Controls.Add(bottomRow);

            Controls.Add(keyboardPanel);
        }

        private void AddKeyboardRow(IEnumerable<string> keys)
        {
            Panel row = CreateKeyboardRow();
            foreach (string key in keys)
            {
                AddKeyboardButton(row, key, key, 44);
            }

            keyboardPanel.Controls.Add(row);
        }

        private Panel CreateKeyboardRow()
        {
            return new Panel
            {
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(4)
            };
        }

        private void AddKeyboardButton(Panel row, string text, string action, int width)
        {
            Button button = new()
            {
                Text = text,
                Size = new Size(width, 30),
                Dock = DockStyle.Left,
                Margin = new Padding(3, 0, 3, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = action is "BACKSPACE" or "CLEAR" or "ENTER"
                    ? Color.FromArgb(203, 213, 225)
                    : Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Tag = action
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            button.Click += OnScreenKeyClicked;
            row.Controls.Add(button);
            keyboardButtons[action] = button;
        }

        private void OnScreenKeyClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.Tag is not string action)
            {
                return;
            }

            switch (action)
            {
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
                case "ENTER":
                    btnSendMessage.PerformClick();
                    break;
                default:
                    InsertAtCaret(action);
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
            if (!keyboardButtons.TryGetValue(action, out Button? button))
            {
                return;
            }

            ThemePalette palette = ActivePalette;
            button.BackColor = pressed
                ? palette.Primary
                : (action is "BACKSPACE" or "CLEAR" or "ENTER"
                    ? Color.FromArgb(203, 213, 225)
                    : palette.KeyBackground);
            button.ForeColor = pressed
                ? Color.White
                : Color.FromArgb(30, 41, 59);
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
            BackColor = palette.FormBackground;
            chatPanel.BackColor = palette.ChatBackground;
            keyboardPanel.BackColor = palette.KeyboardBackground;
            listActivityLog.BackColor = palette.LogBackground;

            ConfigureCombo(cmbAlgorithm);
            ConfigureCombo(cmbTheme);
            ConfigureTextBox(txtHost);
            ConfigureTextBox(txtPort);
            ConfigureTextBox(txtSenderName);
            ConfigureTextBox(txtTargetDirectory);
            ConfigureTextBox(txtMessage);

            ConfigureButton(btnListen, palette.SecondaryButton);
            btnListen.ForeColor = palette.KeyText;
            ConfigureButton(btnConnect, palette.Primary);
            ConfigureButton(btnDisconnect, Color.FromArgb(71, 85, 105));
            ConfigureButton(btnSendMessage, palette.Primary);
            ConfigureButton(btnSendFile, palette.SecondaryButton);
            btnSendFile.ForeColor = palette.KeyText;
            ConfigureButton(btnStartWatcher, palette.Primary);
            ConfigureButton(btnStopWatcher, Color.FromArgb(71, 85, 105));

            foreach (Button button in keyboardButtons.Values)
            {
                string? action = button.Tag?.ToString();
                button.BackColor = action is "BACKSPACE" or "CLEAR"
                    ? Color.FromArgb(203, 213, 225)
                    : action == "ENTER"
                        ? palette.Primary
                        : palette.KeyBackground;
                button.ForeColor = action == "ENTER"
                    ? Color.White
                    : palette.KeyText;
            }

            SetConnectionStatus(lblConnectionStatus.Text);
        }

        private void AddOutgoingMessage(string text, DateTime timestamp)
        {
            AddChatBubble(null, text, timestamp, outgoing: true);
        }

        private void AddIncomingMessage(string senderName, string text, DateTime timestamp)
        {
            AddChatBubble(senderName, text, timestamp, outgoing: false);
        }

        private void AddSystemMessage(string text, DateTime timestamp)
        {
            AddChatBubble(null, text, timestamp, outgoing: null);
        }

        private void AddChatBubble(string? senderName, string text, DateTime timestamp, bool? outgoing)
        {
            ThemePalette palette = ActivePalette;
            Panel row = new()
            {
                Width = chatPanel.ClientSize.Width - 24,
                Height = 82,
                Margin = new Padding(0, 4, 0, 4),
                BackColor = palette.ChatBackground
            };

            Panel bubble = new()
            {
                BackColor = outgoing == true
                    ? palette.Primary
                    : outgoing == false
                        ? palette.IncomingBubble
                        : Color.FromArgb(254, 243, 199),
                Padding = new Padding(12, 8, 12, 6)
            };

            Label content = new()
            {
                Text = text,
                AutoSize = true,
                MaximumSize = new Size(520, 0),
                ForeColor = outgoing == true
                    ? Color.White
                    : outgoing == false
                        ? palette.IncomingText
                        : Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 10F, outgoing == null ? FontStyle.Italic : FontStyle.Regular)
            };

            if (!string.IsNullOrWhiteSpace(senderName) && outgoing == false)
            {
                content.Text = $"{senderName}\n{text}";
            }

            bubble.Controls.Add(content);
            bubble.Size = new Size(Math.Min(620, content.PreferredSize.Width + 24), content.PreferredSize.Height + 38);

            Label time = new()
            {
                Text = timestamp.ToString("HH:mm"),
                Font = new Font("Segoe UI", 8F),
                ForeColor = outgoing == true
                    ? Color.FromArgb(219, 234, 254)
                    : Color.FromArgb(100, 116, 139),
                AutoSize = true
            };
            time.Location = new Point(bubble.Width - time.PreferredSize.Width - 8, bubble.Height - time.PreferredSize.Height - 4);
            bubble.Controls.Add(time);

            bubble.Location = outgoing == true
                ? new Point(row.Width - bubble.Width - 10, 4)
                : outgoing == false
                    ? new Point(10, 4)
                    : new Point((row.Width - bubble.Width) / 2, 4);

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
                    if (entry.Direction == "Incoming")
                    {
                        AddIncomingMessage(entry.SenderName, entry.Content, entry.TimestampUtc.ToLocalTime());
                    }
                    else if (entry.Direction == "Outgoing")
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
