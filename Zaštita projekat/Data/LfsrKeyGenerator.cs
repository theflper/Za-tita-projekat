namespace Zaštita_projekat.Data;

public static class LfsrKeyGenerator
{
    public const uint DefaultSeed = 0xA5C3F17D;
    // Vremenski seed je javan kroz metadata, a ovaj seed predstavlja
    // zajedničku tajnu vrednost koja mora biti ista na obe instance.
    private const uint PrivateSeed = 0xA7F8BC12;
    private const uint FeedbackPolynomial = 0x80200003;

    public static byte[] GenerateKey(
        int length,
        uint seed = DefaultSeed)
    {
        if (length <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length));
        }

        if (seed == 0)
        {
            throw new ArgumentException(
                "LFSR seed ne sme biti nula.",
                nameof(seed));
        }

        uint state = seed;
        byte[] key = new byte[length];

        for (int i = 0; i < key.Length; i++)
        {
            byte value = 0;

            for (int bit = 0; bit < 8; bit++)
            {
                uint leastSignificantBit = state & 1;
                state >>= 1;

                if (leastSignificantBit != 0)
                {
                    state ^= FeedbackPolynomial;
                }

                value = (byte)((value << 1) | (state & 1));
            }

            key[i] = value;
        }

        return key;
    }

    public static uint SeedFromTimestamp(DateTime timestampUtc)
    {
        DateTime time = timestampUtc.ToUniversalTime();
        int h1 = time.Hour / 10;
        int h2 = time.Hour % 10;
        int m1 = time.Minute / 10;
        int m2 = time.Minute % 10;
        int s1 = time.Second / 10;
        int s2 = time.Second % 10;

        int aValue = (h1 + m2 + s2) % 16;
        int bValue = (h2 + m1 + s1) % 16;
        int a = (~aValue) & 0xF;
        int b = (~bValue) & 0xF;

        uint timestampSeed = (uint)(
            (m2 << 28) |
            (s1 << 24) |
            (h1 << 20) |
            (a << 16) |
            (h2 << 12) |
            (s2 << 8) |
            (m1 << 4) |
            b);

        // Konačni seed kombinuje javni vremenski deo i zajedničku tajnu.
        return timestampSeed ^ PrivateSeed;
    }

    public static byte[] GenerateKeyFromTimestamp(
        DateTime timestampUtc,
        int length = 16)
    {
        return GenerateKey(length, SeedFromTimestamp(timestampUtc));
    }
}
