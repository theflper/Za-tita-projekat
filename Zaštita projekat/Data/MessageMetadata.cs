using System.Text.Json;
using System.Text.Json.Serialization;

namespace Zaštita_projekat.Data;

public enum ContentType
{
    Text,
    File,
    Control
}

public static class CipherAlgorithms
{
    public const string Playfair = "Playfair";
    public const string Rc6Pcbc = "RC6-PCBC";
}

public sealed class MessageMetadata
{
    [JsonPropertyName("contentType")]
    public ContentType ContentType { get; init; }

    [JsonPropertyName("senderName")]
    public string SenderName { get; init; } = string.Empty;

    [JsonPropertyName("encryptedSizeBytes")]
    public long EncryptedSizeBytes { get; init; }

    [JsonPropertyName("sentAtUtc")]
    public DateTime SentAtUtc { get; init; }

    [JsonPropertyName("algorithm")]
    public string Algorithm { get; init; } = CipherAlgorithms.Playfair;

    [JsonPropertyName("originalFileName")]
    public string? OriginalFileName { get; init; }

    [JsonPropertyName("sha1")]
    public string Sha1 { get; init; } = string.Empty;

    [JsonPropertyName("command")]
    public string? Command { get; init; }

    [JsonPropertyName("ivBase64")]
    public string? IvBase64 { get; init; }
}

public static class MessageMetadataSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static byte[] Serialize(MessageMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        return JsonSerializer.SerializeToUtf8Bytes(metadata, Options);
    }

    public static MessageMetadata Deserialize(ReadOnlySpan<byte> json)
    {
        MessageMetadata? metadata = JsonSerializer.Deserialize<MessageMetadata>(json, Options);

        return metadata ?? throw new InvalidDataException("Metadata header je prazan ili neispravan.");
    }
}

public static class TcpProtocol
{
    public const int LengthPrefixSize = sizeof(long);
    public const int MaxHeaderSize = 64 * 1024;
    public const long MaxPayloadSize = 1024L * 1024 * 1024;
}
