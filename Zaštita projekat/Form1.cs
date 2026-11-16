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
        private bool applyingRemoteAlgorithm;

        public Form1()
        {
            InitializeComponent();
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

                AddConversation($"[{DateTime.Now:HH:mm:ss}] Vi: {text}");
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
                AddConversation($"[{DateTime.Now:HH:mm:ss}] Poslat fajl: {Path.GetFileName(dialog.FileName)}");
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
                    AddConversation($"[{DateTime.Now:HH:mm:ss}] {packet.Metadata.SenderName}: {text}");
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
                    AddConversation($"[{DateTime.Now:HH:mm:ss}] Primljen fajl: {Path.GetFileName(savedPath)}");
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
        }

        private string SelectedAlgorithm =>
            cmbAlgorithm.SelectedItem?.ToString() ?? CipherAlgorithms.Playfair;

        private void AddConversation(string text)
        {
            listConversation.Items.Add(text);
            listConversation.TopIndex = listConversation.Items.Count - 1;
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

                AddConversation($"[{DateTime.Now:HH:mm:ss}] Algoritam promenjen na: {metadata.Algorithm}");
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
                AddConversation($"[{DateTime.Now:HH:mm:ss}] FSW aktiviran: {targetDirectory}");
                LogActivity("FSW", true, "Automatsko slanje je aktivirano", metadata.SenderName);
            }
            else if (metadata.Command == FileWatcherCommands.Stop)
            {
                fileWatcher.Stop();
                AddConversation($"[{DateTime.Now:HH:mm:ss}] FSW zaustavljen");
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
                    string prefix = entry.Direction == "Incoming"
                        ? entry.SenderName
                        : "Vi";
                    AddConversation($"[{entry.TimestampUtc.ToLocalTime():HH:mm:ss}] {prefix}: {entry.Content}");
                }
            }
            catch (Exception exception)
            {
                LogActivity("ISTORIJA", false, exception.Message, "lokalno");
            }
        }
    }
}
