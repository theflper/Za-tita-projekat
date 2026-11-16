using System.Security.Cryptography;

namespace Zaštita_projekat.Data;

public sealed class PcbcMode
{
    public const int BlockSize = Rc6Cipher.BlockSize;

    private readonly Rc6Cipher cipher;

    public PcbcMode(Rc6Cipher cipher)
    {
        this.cipher = cipher ?? throw new ArgumentNullException(nameof(cipher));
    }

    public static byte[] CreateRandomIv()
    {
        byte[] iv = new byte[BlockSize];
        RandomNumberGenerator.Fill(iv);
        return iv;
    }

    public byte[] Encrypt(ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> iv)
    {
        ValidateIv(iv);

        int paddingLength = BlockSize - plaintext.Length % BlockSize;
        byte[] padded = new byte[checked(plaintext.Length + paddingLength)];
        plaintext.CopyTo(padded);
        padded.AsSpan(plaintext.Length).Fill((byte)paddingLength);

        byte[] ciphertext = new byte[padded.Length];
        byte[] previousPlaintext = new byte[BlockSize];
        byte[] previousCiphertext = iv.ToArray();
        byte[] inputBlock = new byte[BlockSize];
        byte[] outputBlock = new byte[BlockSize];

        for (int offset = 0; offset < padded.Length; offset += BlockSize)
        {
            ReadOnlySpan<byte> plaintextBlock = padded.AsSpan(offset, BlockSize);
            Xor(plaintextBlock, previousCiphertext, inputBlock);
            Xor(inputBlock, previousPlaintext, inputBlock);
            cipher.EncryptBlock(inputBlock, outputBlock);
            outputBlock.CopyTo(ciphertext, offset);

            plaintextBlock.ToArray().CopyTo(previousPlaintext, 0);
            outputBlock.CopyTo(previousCiphertext, 0);
        }

        return ciphertext;
    }

    public byte[] Decrypt(ReadOnlySpan<byte> ciphertext, ReadOnlySpan<byte> iv)
    {
        ValidateIv(iv);

        if (ciphertext.Length == 0 || ciphertext.Length % BlockSize != 0)
        {
            throw new ArgumentException(
                "PCBC šifrat mora imati najmanje jedan ceo blok.",
                nameof(ciphertext));
        }

        byte[] plaintextWithPadding = new byte[ciphertext.Length];
        byte[] previousPlaintext = new byte[BlockSize];
        byte[] previousCiphertext = iv.ToArray();
        byte[] decryptedBlock = new byte[BlockSize];
        byte[] plaintextBlock = new byte[BlockSize];

        for (int offset = 0; offset < ciphertext.Length; offset += BlockSize)
        {
            ReadOnlySpan<byte> ciphertextBlock = ciphertext.Slice(offset, BlockSize);
            cipher.DecryptBlock(ciphertextBlock, decryptedBlock);
            Xor(decryptedBlock, previousCiphertext, plaintextBlock);
            Xor(plaintextBlock, previousPlaintext, plaintextBlock);
            plaintextBlock.CopyTo(plaintextWithPadding, offset);

            plaintextBlock.CopyTo(previousPlaintext);
            ciphertextBlock.ToArray().CopyTo(previousCiphertext, 0);
        }

        int paddingLength = plaintextWithPadding[^1];
        if (paddingLength < 1 || paddingLength > BlockSize)
        {
            throw new InvalidDataException("PCBC padding nije validan.");
        }

        ReadOnlySpan<byte> padding = plaintextWithPadding.AsSpan(
            plaintextWithPadding.Length - paddingLength,
            paddingLength);
        for (int i = 0; i < padding.Length; i++)
        {
            if (padding[i] != paddingLength)
            {
                throw new InvalidDataException("PCBC padding nije validan.");
            }
        }

        return plaintextWithPadding[..^paddingLength];
    }

    private static void ValidateIv(ReadOnlySpan<byte> iv)
    {
        if (iv.Length != BlockSize)
        {
            throw new ArgumentException(
                $"PCBC IV mora imati tačno {BlockSize} bajtova.",
                nameof(iv));
        }
    }

    private static void Xor(
        ReadOnlySpan<byte> left,
        ReadOnlySpan<byte> right,
        Span<byte> result)
    {
        for (int i = 0; i < BlockSize; i++)
        {
            result[i] = (byte)(left[i] ^ right[i]);
        }
    }
}
