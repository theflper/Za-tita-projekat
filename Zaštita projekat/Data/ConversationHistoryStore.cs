using System.Text.Json;

namespace Zaštita_projekat.Data;

public sealed class ConversationHistoryEntry
{
    public DateTime TimestampUtc { get; init; }
    public string Direction { get; init; } = string.Empty;
    public string SenderName { get; init; } = string.Empty;
    public ContentType ContentType { get; init; }
    public string Content { get; init; } = string.Empty;
}

public sealed class ConversationHistoryStore
{
    private readonly string filePath;
    private readonly PlayfairPayloadCodec codec;
    private readonly SemaphoreSlim fileLock = new(1, 1);

    public ConversationHistoryStore(
        string? filePath = null,
        PlayfairPayloadCodec? codec = null)
    {
        this.filePath = filePath ?? Path.Combine(
            AppContext.BaseDirectory,
            "conversation.history");
        this.codec = codec ?? new PlayfairPayloadCodec();
    }

    public async Task AppendAsync(
        ConversationHistoryEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        string json = JsonSerializer.Serialize(entry);
        byte[] encryptedEntry = codec.EncryptText(json);
        string line = Convert.ToBase64String(encryptedEntry) + Environment.NewLine;

        await fileLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(filePath, line, cancellationToken);
        }
        finally
        {
            fileLock.Release();
        }
    }

    public async Task<IReadOnlyList<ConversationHistoryEntry>> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return Array.Empty<ConversationHistoryEntry>();
        }

        string[] lines = await File.ReadAllLinesAsync(filePath, cancellationToken);
        List<ConversationHistoryEntry> entries = new();

        foreach (string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            byte[] encryptedEntry;
            try
            {
                encryptedEntry = Convert.FromBase64String(line);
            }
            catch (FormatException exception)
            {
                throw new InvalidDataException(
                    "Istorija sadrži neispravan zapis.",
                    exception);
            }

            string json = codec.DecryptText(encryptedEntry);
            ConversationHistoryEntry? entry = JsonSerializer.Deserialize<ConversationHistoryEntry>(json);

            if (entry is null)
            {
                throw new InvalidDataException("Istorija sadrži prazan zapis.");
            }

            entries.Add(entry);
        }

        return entries;
    }
}
