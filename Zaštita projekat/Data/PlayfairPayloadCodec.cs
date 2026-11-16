using System.Text;

namespace Zaštita_projekat.Data;

public sealed class PlayfairPayloadCodec
{
    private static readonly Encoding Utf8 = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

    private readonly PlayfairCipher cipher;

    public PlayfairPayloadCodec(PlayfairCipher? cipher = null)
    {
        this.cipher = cipher ?? PlayfairCipher.Instance;
    }

    public byte[] EncryptText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return EncryptBytes(Utf8.GetBytes(text));
    }

    public string DecryptText(ReadOnlySpan<byte> encryptedPayload)
    {
        return Utf8.GetString(DecryptBytes(encryptedPayload));
    }

    public byte[] EncryptBytes(ReadOnlySpan<byte> data)
    {
        string hex = Convert.ToHexString(data).ToLowerInvariant();
        string encryptedHex = cipher.Encrypt(hex);
        return Encoding.ASCII.GetBytes(encryptedHex);
    }

    public byte[] DecryptBytes(ReadOnlySpan<byte> encryptedPayload)
    {
        string encryptedHex = Encoding.ASCII.GetString(encryptedPayload);
        string decryptedHex = cipher.Decrypt(encryptedHex)
            .Replace(PlayfairCipher.Filler.ToString(), string.Empty, StringComparison.Ordinal);

        if (decryptedHex.Length % 2 != 0)
        {
            throw new InvalidDataException("Dešifrovani hex payload ima neparan broj znakova.");
        }

        try
        {
            return Convert.FromHexString(decryptedHex);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException(
                "Dešifrovani payload nije validan hex sadržaj.",
                exception);
        }
    }
}
