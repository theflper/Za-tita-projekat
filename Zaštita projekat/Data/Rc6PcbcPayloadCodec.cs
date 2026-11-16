namespace Zaštita_projekat.Data;

public sealed record EncryptedPayload(byte[] Data, byte[] Iv);

public sealed class Rc6PcbcPayloadCodec
{
    private readonly byte[]? configuredKey;

    public Rc6PcbcPayloadCodec(ReadOnlySpan<byte> key)
    {
        configuredKey = key.ToArray();
        _ = new Rc6Cipher(configuredKey);
    }

    public Rc6PcbcPayloadCodec()
    {
    }

    public EncryptedPayload Encrypt(
        ReadOnlySpan<byte> data,
        DateTime sentAtUtc)
    {
        byte[] iv = PcbcMode.CreateRandomIv();
        byte[] encrypted = new PcbcMode(CreateCipher(sentAtUtc)).Encrypt(data, iv);
        return new EncryptedPayload(encrypted, iv);
    }

    public byte[] Decrypt(
        ReadOnlySpan<byte> encryptedData,
        ReadOnlySpan<byte> iv,
        DateTime sentAtUtc)
    {
        return new PcbcMode(CreateCipher(sentAtUtc)).Decrypt(encryptedData, iv);
    }

    private Rc6Cipher CreateCipher(DateTime timestampUtc)
    {
        byte[] key = configuredKey ??
            LfsrKeyGenerator.GenerateKeyFromTimestamp(timestampUtc);
        return new Rc6Cipher(key);
    }
}
