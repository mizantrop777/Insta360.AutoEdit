using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed class MobileApeiModelRuntimeConfig
{
    [JsonProperty("model_config")]
    public required MobileApeiModelRuntimePaths ModelConfig { get; init; }

    [JsonProperty("analysis_context")]
    public required MobileApeiModelAnalysisContext AnalysisContext { get; init; }

    [JsonProperty("extract_config")]
    public required MobileApeiModelExtractConfig ExtractConfig { get; init; }
}

public sealed class MobileApeiModelRuntimePaths
{
    [JsonProperty("variant")]
    public required string Variant { get; init; }

    [JsonProperty("model_path")]
    public required string ModelPath { get; init; }

    [JsonProperty("snpe_model_path")]
    public required string SnpeModelPath { get; init; }

    [JsonProperty("backbone_model_path")]
    public required string BackboneModelPath { get; init; }

    [JsonProperty("transformer_model_path")]
    public required string TransformerModelPath { get; init; }

    [JsonProperty("cache_path")]
    public required string CachePath { get; init; }

    [JsonProperty("nnapi_cache_path")]
    public required string NnapiCachePath { get; init; }
}

public sealed class MobileApeiModelAnalysisContext
{
    [JsonProperty("trim_start_ms")]
    public double TrimStartMs { get; init; }

    [JsonProperty("trim_end_ms")]
    public double TrimEndMs { get; init; }

    [JsonProperty("video_root_dir")]
    public required string VideoRootDirectory { get; init; }
}

public sealed class MobileApeiModelExtractConfig
{
    [JsonProperty("interval")]
    public double Interval { get; init; }

    [JsonProperty("urls_count")]
    public ulong UrlsCount { get; init; }
}

public sealed record MobileApeiModelRuntimeInput
{
    public required MobileApeiAlgorithmType ModelType { get; init; }

    public required MobileApeiModelSet ModelSet { get; init; }

    public required string OpenClTuningCachePath { get; init; }

    public required string NnapiCachePath { get; init; }

    public required double TrimStartMs { get; init; }

    public required double TrimEndMs { get; init; }

    public required string VideoRootDirectory { get; init; }

    public required double ExtractionInterval { get; init; }

    public required ulong UrlsCount { get; init; }
}

public static class MobileApeiModelRuntimeConfigFactory
{
    public static MobileApeiModelRuntimeConfig Create(MobileApeiModelRuntimeInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.ModelSet);
        ArgumentNullException.ThrowIfNull(input.OpenClTuningCachePath);
        ArgumentNullException.ThrowIfNull(input.NnapiCachePath);
        ArgumentNullException.ThrowIfNull(input.VideoRootDirectory);

        string variant = input.ModelType switch
        {
            MobileApeiAlgorithmType.Standard => "STANDARD",
            MobileApeiAlgorithmType.Light => "LIGHT_V1",
            _ => throw new ArgumentOutOfRangeException(
                nameof(input.ModelType),
                input.ModelType,
                "The mobile APEI frontend accepts only Standard (0) and Light (1).")
        };

        return new MobileApeiModelRuntimeConfig
        {
            ModelConfig = new MobileApeiModelRuntimePaths
            {
                Variant = variant,
                ModelPath = input.ModelSet.ModelPath ?? string.Empty,
                SnpeModelPath = input.ModelSet.ModelPathSnpe ?? string.Empty,
                BackboneModelPath = input.ModelSet.BackboneModelPath ?? string.Empty,
                TransformerModelPath = input.ModelSet.TransformerModelPath ?? string.Empty,
                CachePath = input.OpenClTuningCachePath,
                NnapiCachePath = input.NnapiCachePath
            },
            AnalysisContext = new MobileApeiModelAnalysisContext
            {
                TrimStartMs = input.TrimStartMs,
                TrimEndMs = input.TrimEndMs,
                VideoRootDirectory = input.VideoRootDirectory
            },
            ExtractConfig = new MobileApeiModelExtractConfig
            {
                Interval = input.ExtractionInterval,
                UrlsCount = input.UrlsCount
            }
        };
    }
}
