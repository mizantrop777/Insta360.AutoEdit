using Newtonsoft.Json;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

[Flags]
public enum MobileApeiViewAspect
{
    Wide16By9 = 1,
    FourByThree = 2,
    Anamorphic235By100 = 4,
    Vertical9By16 = 8,
    Square = 16,
}

public sealed class MobileApeiOneShotVideoInfo
{
    [JsonProperty("video_fps")]
    public required double VideoFps { get; init; }

    [JsonProperty("sample_fps")]
    public required double SampleFps { get; init; }

    // The misspelling is part of the native Android JSON contract.
    [JsonProperty("finial_frame_id")]
    public required int FinialFrameId { get; init; }

    [JsonProperty("scene")]
    public required int Scene { get; init; }
}

public sealed class MobileApeiOneShotConfig
{
    [JsonProperty("video_info")]
    public required MobileApeiOneShotVideoInfo VideoInfo { get; init; }

    [JsonProperty("target_aspect")]
    public required int TargetAspect { get; init; }

    [JsonProperty("more_track")]
    public bool MoreTrack { get; init; }

    [JsonProperty("extern_cfg")]
    public string ExternConfig { get; init; } = string.Empty;

    [JsonProperty("model_version")]
    public required string ModelVersion { get; init; }

    [JsonProperty("bva_model_variant")]
    public required string BvaModelVariant { get; init; }
}

public static class MobileApeiOneShotConfigFactory
{
    public const int RidingSceneCode = 0;
    public const int NonRidingSceneCode = 2;

    public static MobileApeiOneShotConfig Create(
        ApeiFrontEndResult frontEndResult,
        MobileApeiViewAspect targetAspect,
        bool isRidingScene,
        string bvaModelVariant)
    {
        ArgumentNullException.ThrowIfNull(frontEndResult);
        // Empty is the actual PanoFilter caller variant; OneShot selects its native defaults.
        ArgumentNullException.ThrowIfNull(bvaModelVariant);

        VideoInfo videoInfo = frontEndResult.VideoInfo ??
            throw new ArgumentException("The APEI frontend result has no video_info.", nameof(frontEndResult));
        ApeiResultMap resultMap = frontEndResult.ResultMap ??
            throw new ArgumentException("The APEI frontend result has no result_map.", nameof(frontEndResult));
        if (videoInfo.TotalFrameCount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(frontEndResult),
                "The native one-shot stage requires a positive total frame count.");
        }

        return new MobileApeiOneShotConfig
        {
            VideoInfo = new MobileApeiOneShotVideoInfo
            {
                VideoFps = videoInfo.VideoFps,
                SampleFps = videoInfo.SampleFps,
                FinialFrameId = videoInfo.TotalFrameCount - 1,
                Scene = isRidingScene ? RidingSceneCode : NonRidingSceneCode,
            },
            TargetAspect = (int)targetAspect,
            MoreTrack = false,
            ExternConfig = string.Empty,
            ModelVersion = resultMap.ModelVersion,
            BvaModelVariant = bvaModelVariant,
        };
    }
}

public static class MobileApeiOneShotConfigSerializer
{
    public static string Serialize(MobileApeiOneShotConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ApeiNativeJsonWriter.Write(config).ToString(Formatting.None);
    }
}


