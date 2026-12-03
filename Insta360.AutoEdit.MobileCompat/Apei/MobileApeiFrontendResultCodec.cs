using Google.Protobuf;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiFrontendResultCodec
{
    public const string CacheFileName = "apei.pb";

    public static ApeiFrontEndResult Parse(ReadOnlySpan<byte> payload)
    {
        return ApeiFrontEndResult.Parser.ParseFrom(payload.ToArray());
    }

    public static byte[] Serialize(ApeiFrontEndResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.ToByteArray();
    }

    public static ApeiFrontEndResult Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Parse(File.ReadAllBytes(path));
    }

    public static void Save(string path, ApeiFrontEndResult result)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(result);

        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(path, Serialize(result));
    }
}
