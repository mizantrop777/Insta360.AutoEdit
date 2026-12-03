using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Insta360.AutoEdit.ModelCompat;

/// <summary>
/// Decodes the model container consumed by ModelDencrypt in libarvbmg.so.
/// The caller must supply model files from their own Insta360 installation.
/// </summary>
public sealed class Insta360ModelDecryptor
{
    public const byte PlainTextMarker = 0xFF;

    private const int BlockSize = 16;
    private const int EncryptedEdgeSize = 2000;

    // Order matches ModelDencrypt's vector construction, not the string addresses in .rodata.
    private static readonly string[] EncodedKeys =
    [
        "1ngmcybo2f5n27vi6kjgv4hseuwhvhm4",
        "742q77qpo443310n20796953oqqro66r",
        "84p3o814719prr9334o1p698mp152322",
        "978n776mm3985p69902r4q8o4m7n5qm6",
        "7nn3oo525q3q56194ppnp07o0r20n1qn",
        "or9rqm6q5350425r9rrr1953398om7or"
    ];

    public byte[] DecryptFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Decrypt(File.ReadAllBytes(path));
    }

    public byte[] Decrypt(ReadOnlySpan<byte> container)
    {
        if (container.Length < 2)
        {
            throw new Insta360ModelFormatException("The model container is too short.");
        }

        byte keyIndex = container[^1];
        if (keyIndex == PlainTextMarker)
        {
            return container[..^1].ToArray();
        }

        if (keyIndex >= EncodedKeys.Length)
        {
            throw new Insta360ModelFormatException($"Unknown model key index: {keyIndex}.");
        }

        int declaredPadding = container[0];
        if (declaredPadding > BlockSize - 1)
        {
            throw new Insta360ModelFormatException($"Invalid model padding value: {declaredPadding}.");
        }

        int modelLength = container.Length - 2;
        if (modelLength < EncryptedEdgeSize * 2)
        {
            throw new Insta360ModelFormatException(
                $"Encrypted model payload is too short: {modelLength} bytes; expected at least {EncryptedEdgeSize * 2}.");
        }

        byte[] result = container[1..^1].ToArray();
        byte[] key = Encoding.ASCII.GetBytes(DecodeKey(EncodedKeys[keyIndex]));
        try
        {
            DecryptEdge(result.AsSpan(0, EncryptedEdgeSize), key);
            DecryptEdge(result.AsSpan(result.Length - EncryptedEdgeSize, EncryptedEdgeSize), key);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        // DecryptStart uses this byte to account for stream padding. The native
        // ModelDencrypt wrapper still returns the fixed container payload [1..^1].
        return result;
    }

    public static bool IsLikelyMnnFlatBuffer(ReadOnlySpan<byte> data)
    {
        if (data.Length < 12)
        {
            return false;
        }

        uint rootOffset = BinaryPrimitives.ReadUInt32LittleEndian(data);
        if (rootOffset < 4 || rootOffset > data.Length - sizeof(int))
        {
            return false;
        }

        int table = checked((int)rootOffset);
        int vtableDistance = BinaryPrimitives.ReadInt32LittleEndian(data[table..]);
        int vtable = table - vtableDistance;
        if (vtable < 0 || vtable > data.Length - 4)
        {
            return false;
        }

        ushort vtableLength = BinaryPrimitives.ReadUInt16LittleEndian(data[vtable..]);
        ushort objectLength = BinaryPrimitives.ReadUInt16LittleEndian(data[(vtable + 2)..]);
        return vtableLength >= 4
            && objectLength >= 4
            && vtable + vtableLength <= data.Length
            && table + objectLength <= data.Length;
    }

    internal static string DecodeKey(string encoded)
    {
        Span<char> decoded = stackalloc char[encoded.Length];
        for (int index = 0; index < encoded.Length; index++)
        {
            char value = encoded[index];
            decoded[index] = value switch
            {
                >= '0' and <= '9' => RotateBack(value, '0', 10, 2),
                >= 'a' and <= 'z' => RotateBack(value, 'a', 26, 12),
                >= 'A' and <= 'Z' => RotateBack(value, 'A', 26, 22),
                _ => value
            };
        }

        return new string(decoded);
    }

    private static char RotateBack(char value, char first, int alphabetLength, int shift)
    {
        int offset = value - first;
        return (char)(first + (offset - shift + alphabetLength) % alphabetLength);
    }

    private static void DecryptEdge(Span<byte> edge, ReadOnlySpan<byte> key)
    {
        if (edge.Length % BlockSize != 0)
        {
            throw new Insta360ModelFormatException("Encrypted model edge is not AES block-aligned.");
        }

        using Aes aes = Aes.Create();
        aes.KeySize = 256;
        aes.BlockSize = 128;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        aes.Key = key.ToArray();

        byte[] encrypted = edge.ToArray();
        byte[] decrypted;
        using (ICryptoTransform decryptor = aes.CreateDecryptor())
        {
            decrypted = decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
        }

        decrypted.CopyTo(edge);
        CryptographicOperations.ZeroMemory(encrypted);
        CryptographicOperations.ZeroMemory(decrypted);
    }
}
