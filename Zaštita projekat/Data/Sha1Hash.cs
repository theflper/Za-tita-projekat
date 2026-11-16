using System.Buffers.Binary;

namespace Zaštita_projekat.Data;

public sealed class Sha1Hash
{
    public const int DigestSize = 20;
    private const int BlockSize = 64;

    public byte[] ComputeHash(ReadOnlySpan<byte> data)
    {
        int paddedLength = checked(((data.Length + 9 + BlockSize - 1) / BlockSize) * BlockSize);
        byte[] padded = new byte[paddedLength];
        data.CopyTo(padded);
        padded[data.Length] = 0x80;

        ulong bitLength = checked((ulong)data.Length * 8);
        BinaryPrimitives.WriteUInt64BigEndian(
            padded.AsSpan(padded.Length - sizeof(ulong)),
            bitLength);

        uint h0 = 0x67452301;
        uint h1 = 0xEFCDAB89;
        uint h2 = 0x98BADCFE;
        uint h3 = 0x10325476;
        uint h4 = 0xC3D2E1F0;
        uint[] schedule = new uint[80];

        for (int offset = 0; offset < padded.Length; offset += BlockSize)
        {
            for (int i = 0; i < 16; i++)
            {
                schedule[i] = BinaryPrimitives.ReadUInt32BigEndian(
                    padded.AsSpan(offset + i * sizeof(uint), sizeof(uint)));
            }

            for (int i = 16; i < schedule.Length; i++)
            {
                schedule[i] = RotateLeft(
                    schedule[i - 3] ^ schedule[i - 8] ^ schedule[i - 14] ^ schedule[i - 16],
                    1);
            }

            uint a = h0;
            uint b = h1;
            uint c = h2;
            uint d = h3;
            uint e = h4;

            for (int i = 0; i < 80; i++)
            {
                (uint function, uint constant) = i switch
                {
                    < 20 => ((b & c) | (~b & d), 0x5A827999u),
                    < 40 => (b ^ c ^ d, 0x6ED9EBA1u),
                    < 60 => ((b & c) | (b & d) | (c & d), 0x8F1BBCDCu),
                    _ => (b ^ c ^ d, 0xCA62C1D6u)
                };

                uint temporary = unchecked(
                    RotateLeft(a, 5) + function + e + constant + schedule[i]);
                e = d;
                d = c;
                c = RotateLeft(b, 30);
                b = a;
                a = temporary;
            }

            h0 = unchecked(h0 + a);
            h1 = unchecked(h1 + b);
            h2 = unchecked(h2 + c);
            h3 = unchecked(h3 + d);
            h4 = unchecked(h4 + e);
        }

        byte[] digest = new byte[DigestSize];
        BinaryPrimitives.WriteUInt32BigEndian(digest.AsSpan(0, 4), h0);
        BinaryPrimitives.WriteUInt32BigEndian(digest.AsSpan(4, 4), h1);
        BinaryPrimitives.WriteUInt32BigEndian(digest.AsSpan(8, 4), h2);
        BinaryPrimitives.WriteUInt32BigEndian(digest.AsSpan(12, 4), h3);
        BinaryPrimitives.WriteUInt32BigEndian(digest.AsSpan(16, 4), h4);
        return digest;
    }

    public string ComputeHashHex(ReadOnlySpan<byte> data)
    {
        return Convert.ToHexString(ComputeHash(data));
    }

    private static uint RotateLeft(uint value, int bits)
    {
        return (value << bits) | (value >> (32 - bits));
    }
}
