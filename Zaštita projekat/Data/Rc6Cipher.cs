using System.Buffers.Binary;

namespace Zaštita_projekat.Data;

public sealed class Rc6Cipher
{
    public const int BlockSize = 16;
    public const int WordSize = 32;
    public const int Rounds = 20;

    private const uint Pw = 0xB7E15163;
    private const uint Qw = 0x9E3779B9;
    private readonly uint[] roundKeys;

    public Rc6Cipher(ReadOnlySpan<byte> key)
    {
        if (key.Length is not (16 or 24 or 32))
        {
            throw new ArgumentException(
                "RC6 ključ mora imati 16, 24 ili 32 bajta.",
                nameof(key));
        }

        roundKeys = ExpandKey(key);
    }

    public void EncryptBlock(ReadOnlySpan<byte> input, Span<byte> output)
    {
        ValidateBlock(input, nameof(input));
        ValidateBlock(output, nameof(output));

        uint a = BinaryPrimitives.ReadUInt32LittleEndian(input[0..4]);
        uint b = BinaryPrimitives.ReadUInt32LittleEndian(input[4..8]);
        uint c = BinaryPrimitives.ReadUInt32LittleEndian(input[8..12]);
        uint d = BinaryPrimitives.ReadUInt32LittleEndian(input[12..16]);

        b = unchecked(b + roundKeys[0]);
        d = unchecked(d + roundKeys[1]);

        for (int i = 1; i <= Rounds; i++)
        {
            uint t = RotateLeft(unchecked(b * (2 * b + 1)), 5);
            uint u = RotateLeft(unchecked(d * (2 * d + 1)), 5);
            a = unchecked(RotateLeft(a ^ t, (int)u) + roundKeys[2 * i]);
            c = unchecked(RotateLeft(c ^ u, (int)t) + roundKeys[2 * i + 1]);
            (a, b, c, d) = (b, c, d, a);
        }

        a = unchecked(a + roundKeys[2 * Rounds + 2]);
        c = unchecked(c + roundKeys[2 * Rounds + 3]);

        BinaryPrimitives.WriteUInt32LittleEndian(output[0..4], a);
        BinaryPrimitives.WriteUInt32LittleEndian(output[4..8], b);
        BinaryPrimitives.WriteUInt32LittleEndian(output[8..12], c);
        BinaryPrimitives.WriteUInt32LittleEndian(output[12..16], d);
    }

    public void DecryptBlock(ReadOnlySpan<byte> input, Span<byte> output)
    {
        ValidateBlock(input, nameof(input));
        ValidateBlock(output, nameof(output));

        uint a = BinaryPrimitives.ReadUInt32LittleEndian(input[0..4]);
        uint b = BinaryPrimitives.ReadUInt32LittleEndian(input[4..8]);
        uint c = BinaryPrimitives.ReadUInt32LittleEndian(input[8..12]);
        uint d = BinaryPrimitives.ReadUInt32LittleEndian(input[12..16]);

        c = unchecked(c - roundKeys[2 * Rounds + 3]);
        a = unchecked(a - roundKeys[2 * Rounds + 2]);

        for (int i = Rounds; i >= 1; i--)
        {
            (a, b, c, d) = (d, a, b, c);
            uint u = RotateLeft(unchecked(d * (2 * d + 1)), 5);
            uint t = RotateLeft(unchecked(b * (2 * b + 1)), 5);
            c = RotateRight(unchecked(c - roundKeys[2 * i + 1]), (int)t) ^ u;
            a = RotateRight(unchecked(a - roundKeys[2 * i]), (int)u) ^ t;
        }

        d = unchecked(d - roundKeys[1]);
        b = unchecked(b - roundKeys[0]);

        BinaryPrimitives.WriteUInt32LittleEndian(output[0..4], a);
        BinaryPrimitives.WriteUInt32LittleEndian(output[4..8], b);
        BinaryPrimitives.WriteUInt32LittleEndian(output[8..12], c);
        BinaryPrimitives.WriteUInt32LittleEndian(output[12..16], d);
    }

    private static uint[] ExpandKey(ReadOnlySpan<byte> key)
    {
        int wordCount = (key.Length + 3) / 4;
        uint[] l = new uint[wordCount];

        for (int i = key.Length - 1; i >= 0; i--)
        {
            l[i / 4] = unchecked(RotateLeft(l[i / 4], 8) + key[i]);
        }

        uint[] s = new uint[2 * Rounds + 4];
        s[0] = Pw;
        for (int i = 1; i < s.Length; i++)
        {
            s[i] = unchecked(s[i - 1] + Qw);
        }

        uint a = 0;
        uint b = 0;
        int iterations = 3 * Math.Max(s.Length, l.Length);
        int iIndex = 0;
        int jIndex = 0;

        for (int i = 0; i < iterations; i++)
        {
            a = s[iIndex] = RotateLeft(unchecked(s[iIndex] + a + b), 3);
            b = l[jIndex] = RotateLeft(
                unchecked(l[jIndex] + a + b),
                (int)(a + b));
            iIndex = (iIndex + 1) % s.Length;
            jIndex = (jIndex + 1) % l.Length;
        }

        return s;
    }

    private static void ValidateBlock(ReadOnlySpan<byte> block, string parameterName)
    {
        if (block.Length != BlockSize)
        {
            throw new ArgumentException(
                $"RC6 blok mora imati tačno {BlockSize} bajtova.",
                parameterName);
        }
    }

    private static uint RotateLeft(uint value, int bits)
    {
        bits &= 31;
        return bits == 0 ? value : (value << bits) | (value >> (32 - bits));
    }

    private static uint RotateRight(uint value, int bits)
    {
        bits &= 31;
        return bits == 0 ? value : (value >> bits) | (value << (32 - bits));
    }
}
