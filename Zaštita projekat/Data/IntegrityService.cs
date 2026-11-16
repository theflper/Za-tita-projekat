namespace Zaštita_projekat.Data;

public static class IntegrityService
{
    private static readonly Sha1Hash Sha1 = new();

    public static string ComputeSha1Hex(ReadOnlySpan<byte> data)
    {
        return Sha1.ComputeHashHex(data);
    }

    public static bool VerifySha1(
        ReadOnlySpan<byte> data,
        string expectedHash)
    {
        if (string.IsNullOrWhiteSpace(expectedHash))
        {
            return false;
        }

        try
        {
            byte[] actualHash = Sha1.ComputeHash(data);
            byte[] receivedHash = Convert.FromHexString(expectedHash);

            if (actualHash.Length != receivedHash.Length)
            {
                return false;
            }

            byte difference = 0;
            for (int i = 0; i < actualHash.Length; i++)
            {
                difference |= (byte)(actualHash[i] ^ receivedHash[i]);
            }

            return difference == 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
