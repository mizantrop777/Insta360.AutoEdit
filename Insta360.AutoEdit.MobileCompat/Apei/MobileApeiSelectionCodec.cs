using Google.Protobuf;
using Insta360.AutoEdit.MobileCompat.ApeiProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Full typed Hybrid APEI sections, including SectionView scores,
/// confidence and ratio views; distinct from geometry-only OneShot output
/// and the frontend model cache.</summary>
public static class MobileApeiSelectionCodec
{
    public const string CacheFileName = "apei_selection.pb";

    public static VideoSectionResult Parse(ReadOnlySpan<byte> payload)
    {
        return VideoSectionResult.Parser.ParseFrom(payload.ToArray());
    }

    public static byte[] Serialize(VideoSectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.ToByteArray();
    }

    public static VideoSectionResult Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Parse(File.ReadAllBytes(path));
    }

    public static void Save(string path, VideoSectionResult result)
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
