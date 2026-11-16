using System.Text;

namespace Zaštita_projekat.Data;

public sealed class PlayfairCipher
{
    public const char Filler = '@';

    private static readonly Lazy<PlayfairCipher> lazy =
        new(() => new PlayfairCipher());

    private char[,] matrix = new char[0, 0];
    private int rowCount;
    private int columnCount;
    private readonly Dictionary<char, (int Row, int Column)> positions = new();

    public static PlayfairCipher Instance => lazy.Value;

    private PlayfairCipher()
    {
        string keyPath = Path.Combine(
            AppContext.BaseDirectory,
            "Data",
            "PlayfairCipherKey.txt");

        LoadKey(keyPath);
    }

    public string Encrypt(string plainText)
    {
        ArgumentNullException.ThrowIfNull(plainText);

        string preparedText = PreparePlainText(plainText);
        StringBuilder encryptedText = new(preparedText.Length);

        for (int i = 0; i < preparedText.Length; i += 2)
        {
            encryptedText.Append(TransformPair(preparedText[i], preparedText[i + 1], encrypt: true));
        }

        return encryptedText.ToString();
    }

    public string Decrypt(string cipherText)
    {
        ArgumentNullException.ThrowIfNull(cipherText);

        if (cipherText.Length % 2 != 0)
        {
            throw new ArgumentException(
                "Šifrat mora imati paran broj simbola.",
                nameof(cipherText));
        }

        foreach (char symbol in cipherText)
        {
            EnsureKnownSymbol(symbol, nameof(cipherText));
        }

        StringBuilder plainText = new(cipherText.Length);

        for (int i = 0; i < cipherText.Length; i += 2)
        {
            plainText.Append(TransformPair(cipherText[i], cipherText[i + 1], encrypt: false));
        }

        return plainText.ToString();
    }

    private void LoadKey(string keyPath)
    {
        if (!File.Exists(keyPath))
        {
            throw new FileNotFoundException(
                $"Playfair ključ nije pronađen: {keyPath}",
                keyPath);
        }

        string[] lines = File.ReadAllLines(keyPath);

        if (lines.Length == 0)
        {
            throw new InvalidDataException(
                "Playfair ključ mora imati najmanje jedan red.");
        }

        string[][] rows = lines
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToArray();

        int expectedColumnCount = rows[0].Length;

        if (expectedColumnCount == 0)
        {
            throw new InvalidDataException(
                "Playfair ključ ne sme sadržati prazan red.");
        }

        for (int row = 0; row < rows.Length; row++)
        {
            string[] symbols = rows[row];

            if (symbols.Length != expectedColumnCount)
            {
                throw new InvalidDataException(
                    $"Red {row + 1} Playfair ključa mora imati {expectedColumnCount} simbola.");
            }
        }

        rowCount = rows.Length;
        columnCount = expectedColumnCount;
        matrix = new char[rowCount, columnCount];

        for (int row = 0; row < rowCount; row++)
        {
            string[] symbols = rows[row];

            for (int column = 0; column < columnCount; column++)
            {
                if (symbols[column].Length != 1 && symbols[column] != "<SPACE>")
                {
                    throw new InvalidDataException(
                        $"Neispravan simbol '{symbols[column]}' u Playfair ključu.");
                }

                char symbol = symbols[column] == "<SPACE>"
                    ? ' '
                    : symbols[column][0];

                if (!positions.TryAdd(symbol, (row, column)))
                {
                    throw new InvalidDataException(
                        $"Simbol '{symbol}' se u Playfair ključu pojavljuje više puta.");
                }

                matrix[row, column] = symbol;
            }
        }

        if (!positions.ContainsKey(Filler))
        {
            throw new InvalidDataException("Playfair ključ mora sadržati '@' filler simbol.");
        }
    }

    private string PreparePlainText(string plainText)
    {
        StringBuilder preparedText = new(plainText.Length + 1);

        for (int i = 0; i < plainText.Length; i++)
        {
            char first = plainText[i];
            EnsureKnownSymbol(first, nameof(plainText));

            if (first == Filler)
            {
                throw new ArgumentException(
                    "Simbol '@' je rezervisan za Playfair filler i ne može biti deo otvorenog teksta.",
                    nameof(plainText));
            }

            preparedText.Append(first);

            if (i + 1 < plainText.Length)
            {
                char second = plainText[i + 1];
                EnsureKnownSymbol(second, nameof(plainText));

                if (second == Filler)
                {
                    throw new ArgumentException(
                        "Simbol '@' je rezervisan za Playfair filler i ne može biti deo otvorenog teksta.",
                        nameof(plainText));
                }

                if (first == second)
                {
                    preparedText.Append(Filler);
                }
                else
                {
                    preparedText.Append(second);
                    i++;
                }
            }
            else
            {
                preparedText.Append(Filler);
            }
        }

        return preparedText.ToString();
    }

    private string TransformPair(char first, char second, bool encrypt)
    {
        EnsureKnownSymbol(first, "pair");
        EnsureKnownSymbol(second, "pair");

        (int firstRow, int firstColumn) = positions[first];
        (int secondRow, int secondColumn) = positions[second];

        if (firstRow == secondRow)
        {
            int direction = encrypt ? 1 : -1;
            firstColumn = Wrap(firstColumn + direction, columnCount);
            secondColumn = Wrap(secondColumn + direction, columnCount);
        }
        else if (firstColumn == secondColumn)
        {
            int direction = encrypt ? 1 : -1;
            firstRow = Wrap(firstRow + direction, rowCount);
            secondRow = Wrap(secondRow + direction, rowCount);
        }
        else
        {
            (firstColumn, secondColumn) = (secondColumn, firstColumn);
        }

        return $"{matrix[firstRow, firstColumn]}{matrix[secondRow, secondColumn]}";
    }

    private void EnsureKnownSymbol(char symbol, string parameterName)
    {
        if (!positions.ContainsKey(symbol))
        {
            throw new ArgumentException(
                $"Simbol '{symbol}' ne postoji u Playfair matrici.",
                parameterName);
        }
    }

    private static int Wrap(int value, int size)
    {
        return (value + size) % size;
    }
}
