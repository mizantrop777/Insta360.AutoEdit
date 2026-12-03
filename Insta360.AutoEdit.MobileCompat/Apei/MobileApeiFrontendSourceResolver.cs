using Insta360.AutoEdit.MobileCompat.Container;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public enum MobileApeiFrontendSourceKind
{
    Cache,
    Camera,
    LocalAnalysis
}

public sealed record MobileApeiFrontendSource(
    MobileApeiFrontendSourceKind Kind,
    string? CachePath,
    byte[] CameraPayload)
{
    public bool RequiresLocalAnalysis => Kind == MobileApeiFrontendSourceKind.LocalAnalysis;
}

/// <summary>
/// Selects the APEI frontend source in the same order as OneClickFilmWholeTask
/// and ApeiFrontAnalyzeTask in the mobile application.
/// </summary>
public static class MobileApeiFrontendSourceResolver
{
    public static MobileApeiFrontendSource Resolve(
        string mediaPath,
        string aiDirectory,
        double durationMs,
        double trimStartMs,
        double trimEndMs,
        Func<string, bool>? fileExists = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(aiDirectory);

        using Insta360ExtraInfoReader reader = Insta360ExtraInfoReader.Open(mediaPath);
        bool hasCameraApei = reader.FindLastFrame(Insta360ExtraInfoFrameType.Apei) is not null;
        string? cachePath = MobileApeiCacheLayout.FindOneClickCache(
            aiDirectory,
            hasCameraApei,
            durationMs,
            trimStartMs,
            trimEndMs,
            fileExists);
        if (cachePath is not null)
        {
            return new MobileApeiFrontendSource(
                MobileApeiFrontendSourceKind.Cache,
                cachePath,
                []);
        }

        if (hasCameraApei)
        {
            return new MobileApeiFrontendSource(
                MobileApeiFrontendSourceKind.Camera,
                null,
                reader.ReadFrame(Insta360ExtraInfoFrameType.Apei));
        }

        return new MobileApeiFrontendSource(
            MobileApeiFrontendSourceKind.LocalAnalysis,
            null,
            []);
    }
}
