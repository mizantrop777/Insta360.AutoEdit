using Insta360.AutoEdit.MobileCompat.Storage;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiCacheLayout
{
    public const string StandardTag = "apei";
    public const string LightTag = "apei_light";
    public const string HybridSelectionTag = "hybrid_edit";
    public const string FrontendResultFileName = "apei.pb";

    public static MobileFileManLayout CreateFrontend(
        string aiDirectory,
        MobileApeiAlgorithmType modelType,
        bool enableTrim,
        bool hasResultInCamera,
        double durationMs,
        double trimStartMs,
        double trimEndMs)
    {
        string tag = modelType switch
        {
            MobileApeiAlgorithmType.Standard => StandardTag,
            MobileApeiAlgorithmType.Light => LightTag,
            _ => throw new ArgumentOutOfRangeException(nameof(modelType))
        };

        bool useFullDuration = !enableTrim || hasResultInCamera;
        return new MobileFileManLayout(
            aiDirectory,
            tag,
            useFullDuration ? 0 : (int)trimStartMs,
            useFullDuration ? (int)durationMs : (int)trimEndMs);
    }

    public static MobileFileManLayout CreateHybridSelection(
        string aiDirectory,
        int segmentStart,
        int segmentEnd) =>
        new(aiDirectory, HybridSelectionTag, segmentStart, segmentEnd);

    public static IReadOnlyList<string> GetOneClickCacheCandidates(
        string aiDirectory,
        bool hasApeiDataInCamera,
        double durationMs,
        double trimStartMs,
        double trimEndMs)
    {
        var primary = new MobileFileManLayout(
            aiDirectory,
            StandardTag,
            hasApeiDataInCamera ? 0 : (int)trimStartMs,
            hasApeiDataInCamera ? (int)durationMs : (int)trimEndMs);
        var legacy = new MobileFileManLayout(aiDirectory, StandardTag, -1, -1);
        return
        [
            primary.OutputFile(FrontendResultFileName),
            legacy.OutputFile(FrontendResultFileName)
        ];
    }

    public static string? FindOneClickCache(
        string aiDirectory,
        bool hasApeiDataInCamera,
        double durationMs,
        double trimStartMs,
        double trimEndMs,
        Func<string, bool>? fileExists = null)
    {
        fileExists ??= File.Exists;
        return GetOneClickCacheCandidates(
                aiDirectory,
                hasApeiDataInCamera,
                durationMs,
                trimStartMs,
                trimEndMs)
            .FirstOrDefault(fileExists);
    }
}
