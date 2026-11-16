using System.Text;

namespace Zaštita_projekat.Data;

public sealed record EncryptedContent(byte[] Data, byte[]? Iv);

public sealed class PayloadCryptoService
{
    private readonly PlayfairPayloadCodec playfairCodec;
    private readonly Rc6PcbcPayloadCodec rc6Codec;

    public PayloadCryptoService(
        PlayfairPayloadCodec? playfairCodec = null,
        Rc6PcbcPayloadCodec? rc6Codec = null)
    {
        this.playfairCodec = playfairCodec ?? new PlayfairPayloadCodec();
        this.rc6Codec = rc6Codec ?? new Rc6PcbcPayloadCodec();
    }

    public EncryptedContent EncryptText(
        string text,
        string algorithm,
        DateTime sentAtUtc)
    {
        ArgumentNullException.ThrowIfNull(text);
        return algorithm switch
        {
            CipherAlgorithms.Playfair => new EncryptedContent(
                playfairCodec.EncryptText(text),
                null),
            CipherAlgorithms.Rc6Pcbc => EncryptBytes(
                Encoding.UTF8.GetBytes(text),
                algorithm,
                sentAtUtc),
            _ => throw new NotSupportedException($"Nepodržan algoritam: {algorithm}")
        };
    }

    public EncryptedContent EncryptBytes(
        ReadOnlySpan<byte> data,
        string algorithm,
        DateTime sentAtUtc)
    {
        return algorithm switch
        {
            CipherAlgorithms.Playfair => new EncryptedContent(
                playfairCodec.EncryptBytes(data),
                null),
            CipherAlgorithms.Rc6Pcbc =>
                ToEncryptedContent(rc6Codec.Encrypt(data, sentAtUtc)),
            _ => throw new NotSupportedException($"Nepodržan algoritam: {algorithm}")
        };
    }

    public string DecryptText(
        ReadOnlySpan<byte> encryptedData,
        string algorithm,
        string? ivBase64,
        DateTime sentAtUtc)
    {
        byte[] data = DecryptBytes(encryptedData, algorithm, ivBase64, sentAtUtc);
        return Encoding.UTF8.GetString(data);
    }

    public byte[] DecryptBytes(
        ReadOnlySpan<byte> encryptedData,
        string algorithm,
        string? ivBase64,
        DateTime sentAtUtc)
    {
        return algorithm switch
        {
            CipherAlgorithms.Playfair => playfairCodec.DecryptBytes(encryptedData),
            CipherAlgorithms.Rc6Pcbc => rc6Codec.Decrypt(
                encryptedData,
                DecodeIv(ivBase64),
                sentAtUtc),
            _ => throw new NotSupportedException($"Nepodržan algoritam: {algorithm}")
        };
    }

    private static EncryptedContent ToEncryptedContent(EncryptedPayload payload)
    {
        return new EncryptedContent(payload.Data, payload.Iv);
    }

    private static byte[] DecodeIv(string? ivBase64)
    {
        if (string.IsNullOrWhiteSpace(ivBase64))
        {
            throw new InvalidDataException("RC6-PCBC paket ne sadrži IV.");
        }

        try
        {
            byte[] iv = Convert.FromBase64String(ivBase64);
            if (iv.Length != PcbcMode.BlockSize)
            {
                throw new InvalidDataException("RC6-PCBC IV nije odgovarajuće dužine.");
            }

            return iv;
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException("RC6-PCBC IV nije validan Base64.", exception);
        }
    }
}
