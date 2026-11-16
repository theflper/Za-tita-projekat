namespace Zaštita_projekat.Data;

public sealed class FileTransferService
{
    private readonly TcpPeer peer;
    private readonly PayloadCryptoService crypto;
    private readonly string algorithm;

    public FileTransferService(
        TcpPeer peer,
        string algorithm = CipherAlgorithms.Rc6Pcbc,
        PayloadCryptoService? crypto = null)
    {
        this.peer = peer ?? throw new ArgumentNullException(nameof(peer));
        this.algorithm = algorithm;
        this.crypto = crypto ?? new PayloadCryptoService();
    }

    public async Task SendFileAsync(
        string senderName,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senderName);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Fajl za slanje nije pronađen.", filePath);
        }

        string originalFileName = Path.GetFileName(filePath);
        byte[] fileBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
        DateTime sentAtUtc = DateTime.UtcNow;
        EncryptedContent encrypted = crypto.EncryptBytes(fileBytes, algorithm, sentAtUtc);

        MessageMetadata metadata = new()
        {
            ContentType = ContentType.File,
            SenderName = senderName,
            EncryptedSizeBytes = encrypted.Data.LongLength,
            SentAtUtc = sentAtUtc,
            Algorithm = algorithm,
            OriginalFileName = originalFileName,
            Sha1 = IntegrityService.ComputeSha1Hex(encrypted.Data),
            IvBase64 = encrypted.Iv is null ? null : Convert.ToBase64String(encrypted.Iv)
        };

        await peer.SendAsync(metadata, encrypted.Data, cancellationToken);
    }

    public async Task<string> ReceiveFileAsync(
        ReceivedPacket packet,
        string targetDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(packet);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDirectory);
        ValidatePacket(packet);

        Directory.CreateDirectory(targetDirectory);

        string fileName = Path.GetFileName(packet.Metadata.OriginalFileName);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new InvalidDataException("Primljeni fajl nema validan naziv.");
        }

        string temporaryPath = Path.Combine(
            targetDirectory,
            $".{Guid.NewGuid():N}.part");
        string destinationPath = Path.Combine(targetDirectory, fileName);

        try
        {
            byte[] fileBytes = crypto.DecryptBytes(
                packet.Payload,
                packet.Metadata.Algorithm,
                packet.Metadata.IvBase64,
                packet.Metadata.SentAtUtc);
            await File.WriteAllBytesAsync(temporaryPath, fileBytes, cancellationToken);
            File.Move(temporaryPath, destinationPath, overwrite: true);
            return destinationPath;
        }
        catch
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            throw;
        }
    }

    private static void ValidatePacket(ReceivedPacket packet)
    {
        if (packet.Metadata.ContentType != ContentType.File)
        {
            throw new InvalidDataException("Primljeni paket nije fajl.");
        }

        if (packet.Metadata.Algorithm is not CipherAlgorithms.Playfair and not CipherAlgorithms.Rc6Pcbc)
        {
            throw new InvalidDataException(
                $"Nepodržan algoritam: {packet.Metadata.Algorithm}");
        }

        if (!IntegrityService.VerifySha1(packet.Payload, packet.Metadata.Sha1))
        {
            throw new InvalidDataException(
                "Provera integriteta fajla nije uspešna.");
        }
    }
}
