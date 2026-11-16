namespace Zaštita_projekat.Data;

public static class FileWatcherCommands
{
    public const string Start = "StartFileWatcher";
    public const string Stop = "StopFileWatcher";
    public const string ChangeAlgorithm = "ChangeAlgorithm";
}

public sealed class FileWatcherControlService
{
    private readonly TcpPeer peer;

    public FileWatcherControlService(TcpPeer peer)
    {
        this.peer = peer ?? throw new ArgumentNullException(nameof(peer));
    }

    public Task SendStartAsync(
        string senderName,
        string algorithm,
        CancellationToken cancellationToken = default)
    {
        return SendCommandAsync(senderName, algorithm, FileWatcherCommands.Start, cancellationToken);
    }

    public Task SendStopAsync(
        string senderName,
        string algorithm,
        CancellationToken cancellationToken = default)
    {
        return SendCommandAsync(senderName, algorithm, FileWatcherCommands.Stop, cancellationToken);
    }

    public Task SendAlgorithmChangeAsync(
        string senderName,
        string algorithm,
        CancellationToken cancellationToken = default)
    {
        return SendCommandAsync(
            senderName,
            algorithm,
            FileWatcherCommands.ChangeAlgorithm,
            cancellationToken);
    }

    private async Task SendCommandAsync(
        string senderName,
        string algorithm,
        string command,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senderName);

        MessageMetadata metadata = new()
        {
            ContentType = ContentType.Control,
            SenderName = senderName,
            EncryptedSizeBytes = 0,
            SentAtUtc = DateTime.UtcNow,
            Algorithm = algorithm,
            Sha1 = IntegrityService.ComputeSha1Hex(ReadOnlySpan<byte>.Empty),
            Command = command
        };

        await peer.SendAsync(metadata, ReadOnlyMemory<byte>.Empty, cancellationToken);
    }
}
