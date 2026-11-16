namespace Zaštita_projekat.Data;

public sealed class TextMessageService
{
    private readonly TcpPeer peer;
    private readonly PayloadCryptoService crypto;
    private readonly string algorithm;

    public TextMessageService(
        TcpPeer peer,
        string algorithm = CipherAlgorithms.Playfair,
        PayloadCryptoService? crypto = null)
    {
        this.peer = peer ?? throw new ArgumentNullException(nameof(peer));
        this.algorithm = algorithm;
        this.crypto = crypto ?? new PayloadCryptoService();
    }

    public async Task SendTextAsync(
        string senderName,
        string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senderName);
        ArgumentNullException.ThrowIfNull(text);

        DateTime sentAtUtc = DateTime.UtcNow;
        EncryptedContent encrypted = crypto.EncryptText(text, algorithm, sentAtUtc);
        MessageMetadata metadata = new()
        {
            ContentType = ContentType.Text,
            SenderName = senderName,
            EncryptedSizeBytes = encrypted.Data.LongLength,
            SentAtUtc = sentAtUtc,
            Algorithm = algorithm,
            Sha1 = IntegrityService.ComputeSha1Hex(encrypted.Data),
            IvBase64 = encrypted.Iv is null ? null : Convert.ToBase64String(encrypted.Iv)
        };

        await peer.SendAsync(metadata, encrypted.Data, cancellationToken);
    }

    public string DecryptReceivedText(ReceivedPacket packet)
    {
        ArgumentNullException.ThrowIfNull(packet);
        ValidatePacket(packet, ContentType.Text);
        return crypto.DecryptText(
            packet.Payload,
            packet.Metadata.Algorithm,
            packet.Metadata.IvBase64,
            packet.Metadata.SentAtUtc);
    }

    private static void ValidatePacket(ReceivedPacket packet, ContentType expectedType)
    {
        if (packet.Metadata.ContentType != expectedType)
        {
            throw new InvalidDataException("Primljeni paket nije tekstualna poruka.");
        }

        if (packet.Metadata.Algorithm is not CipherAlgorithms.Playfair and not CipherAlgorithms.Rc6Pcbc)
        {
            throw new InvalidDataException(
                $"Nepodržan algoritam: {packet.Metadata.Algorithm}");
        }

        if (!IntegrityService.VerifySha1(packet.Payload, packet.Metadata.Sha1))
        {
            throw new InvalidDataException(
                "Provera integriteta tekstualne poruke nije uspešna.");
        }
    }
}
