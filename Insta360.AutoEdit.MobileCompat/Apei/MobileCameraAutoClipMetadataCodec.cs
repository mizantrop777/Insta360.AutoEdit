using Google.Protobuf;
using Insta360.AutoEdit.MobileCompat.ExtraMetadataProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileCameraAutoClipMetadataCodec
{
    public const int AutoClipParamFieldNumber = 71;

    public static ExtraMetadata Parse(ReadOnlySpan<byte> payload)
    {
        return ExtraMetadata.Parser.ParseFrom(payload.ToArray());
    }

    public static byte[] Serialize(ExtraMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        return metadata.ToByteArray();
    }
}
