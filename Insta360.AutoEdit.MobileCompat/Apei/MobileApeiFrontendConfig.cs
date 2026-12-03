using Newtonsoft.Json;
using Insta360.AutoEdit.MobileCompat.Hybrid;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public enum MobileApeiAlgorithmType
{
    Standard = 0,
    Light = 1
}

public sealed class MobileApeiFrontendConfig
{
    [JsonProperty("cachePath")]
    public string? CachePath { get; init; }

    [JsonProperty("debugConfig")]
    public MobileApeiDebugConfig? DebugConfig { get; init; }

    [JsonProperty("modelIDPaths")]
    public MobileHybridModelPath[]? ModelIdPaths { get; init; }

    [JsonProperty("modelPath")]
    public string? ModelPath { get; init; }

    [JsonProperty("modelPathSnpe")]
    public string? ModelPathSnpe { get; init; }

    [JsonProperty("modelVariant")]
    public int ModelVariant { get; init; }

    [JsonProperty("nnapicachePath")]
    public string? NnapiCachePath { get; init; }

    [JsonProperty("parallel")]
    public bool Parallel { get; init; }

    [JsonProperty("renderConfig")]
    public MobileApeiRenderConfig? RenderConfig { get; init; }

    [JsonProperty("rootDir")]
    public string? RootDirectory { get; init; }

    [JsonProperty("saveResultJson")]
    public bool SaveResultJson { get; init; }

    [JsonProperty("stabCachePath")]
    public string? StabilizerCachePath { get; init; }

    [JsonProperty("thumbnailColorAdjustEnable")]
    public bool ThumbnailColorAdjustEnable { get; init; }

    [JsonProperty("thumbnailHeight")]
    public int ThumbnailHeight { get; init; }

    [JsonProperty("thumbnailStitchOffset")]
    public string? ThumbnailStitchOffset { get; init; }

    [JsonProperty("thumbnailWidth")]
    public int ThumbnailWidth { get; init; }

    [JsonProperty("triggerSource")]
    public string? TriggerSource { get; init; }

    [JsonProperty("trimEndInMsArray")]
    public double[] TrimEndInMsArray { get; init; } = [-1d];

    [JsonProperty("trimStartInMsArray")]
    public double[] TrimStartInMsArray { get; init; } = [-1d];

    [JsonProperty("urls")]
    public string[]? Urls { get; init; }
}

public sealed class MobileApeiDebugConfig
{
    [JsonProperty("inputFrameDir")]
    public string? InputFrameDirectory { get; init; }

    [JsonProperty("saveFrame")]
    public bool SaveFrame { get; init; }

    [JsonProperty("saveFrameDir")]
    public string? SaveFrameDirectory { get; init; }
}

public sealed class MobileApeiRenderConfig
{
    [JsonProperty("isStitchedImage")]
    public bool IsStitchedImage { get; init; }
}

public sealed record MobileApeiFrontendInput
{
    public required string[] Urls { get; init; }

    public required IReadOnlyList<MobileHybridModelPath> ModelPaths { get; init; }

    public required MobileApeiAlgorithmType ModelType { get; init; }

    public required bool IsStitchedImage { get; init; }

    public required string OpenClTuningCachePath { get; init; }

    public required string NnapiCachePath { get; init; }

    public required string RootDirectory { get; init; }

    public required bool EnableTrim { get; init; }

    public required double DurationMs { get; init; }

    public required double TrimStartMs { get; init; }

    public required double TrimEndMs { get; init; }

    public IReadOnlyList<MobileHybridTrimRange>? MultiTrimRanges { get; init; }

    public string? ThumbnailStitchOffset { get; init; }

    public required string TriggerSource { get; init; }

    public bool Debug { get; init; }

    public string? DebugFrameDirectory { get; init; }
}

public static class MobileApeiFrontendConfigFactory
{
    public static MobileApeiFrontendConfig Create(MobileApeiFrontendInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Urls);
        ArgumentNullException.ThrowIfNull(input.ModelPaths);
        ArgumentException.ThrowIfNullOrEmpty(input.OpenClTuningCachePath);
        ArgumentException.ThrowIfNullOrEmpty(input.NnapiCachePath);
        ArgumentException.ThrowIfNullOrEmpty(input.RootDirectory);
        ArgumentException.ThrowIfNullOrEmpty(input.TriggerSource);

        (double[] starts, double[] ends) = GetTrimArrays(input);
        return new MobileApeiFrontendConfig
        {
            CachePath = input.OpenClTuningCachePath,
            DebugConfig = new MobileApeiDebugConfig
            {
                SaveFrame = input.Debug,
                SaveFrameDirectory = input.Debug ? input.DebugFrameDirectory : null
            },
            ModelIdPaths = input.ModelPaths.ToArray(),
            ModelVariant = (int)input.ModelType,
            NnapiCachePath = input.NnapiCachePath,
            Parallel = true,
            RenderConfig = new MobileApeiRenderConfig
            {
                IsStitchedImage = input.IsStitchedImage
            },
            RootDirectory = input.RootDirectory,
            SaveResultJson = true,
            ThumbnailColorAdjustEnable = true,
            ThumbnailStitchOffset = input.ThumbnailStitchOffset,
            TriggerSource = input.TriggerSource,
            TrimStartInMsArray = starts,
            TrimEndInMsArray = ends,
            Urls = input.Urls
        };
    }

    private static (double[] Starts, double[] Ends) GetTrimArrays(MobileApeiFrontendInput input)
    {
        if (!input.EnableTrim)
        {
            return ([0d], [input.DurationMs]);
        }

        if (input.MultiTrimRanges is null)
        {
            return ([input.TrimStartMs], [input.TrimEndMs]);
        }

        return (
            input.MultiTrimRanges.Select(range => range.StartTimeMs).ToArray(),
            input.MultiTrimRanges.Select(range => range.EndTimeMs).ToArray());
    }
}
