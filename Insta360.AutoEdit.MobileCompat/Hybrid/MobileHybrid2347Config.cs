using Newtonsoft.Json;
using Insta360.AutoEdit.MobileCompat.Backend;
namespace Insta360.AutoEdit.MobileCompat.Hybrid;

/// <summary>2.34.7 request codes, executed from original DEX. Older result/semantic
/// enums use a different3/4 order and must never be cast directly into this contract.</summary>
public enum MobileHybrid2347TaskType { First=0, Add=1, AdjustDuration=2, SwitchTemplate=3, SwitchMusic=4, Reset=5 }
public static class MobileHybrid2347TaskMapping
{
    public static MobileHybrid2347TaskType FromLegacySemantic(MobileHybridTaskType task)=>task switch
    {
        MobileHybridTaskType.First=>MobileHybrid2347TaskType.First,
        MobileHybridTaskType.Add=>MobileHybrid2347TaskType.Add,
        MobileHybridTaskType.AdjustDuration=>MobileHybrid2347TaskType.AdjustDuration,
        MobileHybridTaskType.SwitchTemplate=>MobileHybrid2347TaskType.SwitchTemplate,
        MobileHybridTaskType.SwitchMusic=>MobileHybrid2347TaskType.SwitchMusic,
        _=>throw new ArgumentOutOfRangeException(nameof(task))
    };
}
/// <summary>Versioned current Android wire contract. Deliberately separate from
/// older config/factory. This does not implement or enable the Hybrid backend.</summary>
public sealed class MobileHybrid2347AnalyzeConfig
{
    [JsonProperty("abTestConfig")]
    public MobileHybrid2347AbTestConfig? AbTestConfig { get; init; }

    [JsonProperty("allowDuplicateSection")]
    public bool AllowDuplicateSection { get; init; }

    [JsonProperty("business")]
    public int Business { get; init; } = (int)MobileHybridBusiness.Unknown;

    [JsonProperty("configList")]
    public List<MobileHybridSingleConfig>? ConfigList { get; init; }

    [JsonProperty("currentSessionDir")]
    public string? CurrentSessionDir { get; init; }

    [JsonProperty("editorModelIDPathList")]
    public MobileHybridModelPath[]? EditorModelIdPathList { get; init; }

    [JsonProperty("hybridEditMusicJson")]
    public string? HybridEditMusicJson { get; init; }

    [JsonProperty("hybridEditRootDir")]
    public string? HybridEditRootDir { get; init; }

    [JsonProperty("inputClipList")]
    public List<MobileHybrid2347InputClip>? InputClipList { get; init; }

    [JsonProperty("lastStartTimeMs")]
    public double LastStartTimeMs { get; init; }

    [JsonProperty("maxOutputDuration")]
    public float MaxOutputDuration { get; init; }

    [JsonProperty("minOutputDuration")]
    public float MinOutputDuration { get; init; }


    [JsonProperty("returnMaxDuration")]
    public bool ReturnMaxDuration { get; init; }

    [JsonProperty("taskType")]
    public MobileHybrid2347TaskType TaskType { get; init; }
    [JsonProperty("apeiModelVariant")]
    public int ApeiModelVariant { get; init; }
    [JsonProperty("isDebug")]
    public bool IsDebug { get; init; }
}


public sealed class MobileHybrid2347AbTestConfig
{
    [JsonProperty("applyTimeFix")]
    public bool ApplyTimeFix { get; init; }

    [JsonProperty("enableStartEndingOptimization")]
    public bool EnableStartEndingOptimization { get; init; }

    [JsonProperty("selectBest")]
    public bool SelectBest { get; init; }
    [JsonProperty("enableHttpReconnect")]
    public bool EnableHttpReconnect { get; init; }
    [JsonProperty("durationExperiment")]
    public int DurationExperiment { get; init; }
    [JsonProperty("naturalLandscapeExperiment")]
    public int NaturalLandscapeExperiment { get; init; }
    [JsonProperty("enableShortVideoAPEISelOpt")]
    public bool EnableShortVideoApeiSelection { get; init; }
    [JsonProperty("enableShortVideoArrangeOpt")]
    public bool EnableShortVideoArrange { get; init; }
    [JsonProperty("enableShortVideoSegmentOpt")]
    public bool EnableShortVideoSegment { get; init; }
    [JsonProperty("loadAPEIOneshotResult")]
    public bool LoadApeiOneShotResult { get; init; }
}


public sealed class MobileHybrid2347InputClip
{
    [JsonProperty("clipCurrentInfo")]
    public MobileHybrid2347ClipCurrentInfo? ClipCurrentInfo { get; init; }

    [JsonProperty("clipStatus")]
    public int ClipStatus { get; init; }

    [JsonProperty("videoName")]
    public string? VideoName { get; init; }
    [JsonProperty("extraInfo")]
    public MobileHybrid2347InputExtraInfo? ExtraInfo { get; init; }
}


public sealed class MobileHybrid2347ClipCurrentInfo
{
    [JsonProperty("adjustEndMs")]
    public double AdjustEndMs { get; init; }

    [JsonProperty("adjustStartMs")]
    public double AdjustStartMs { get; init; }

    [JsonProperty("hashId")]
    public string HashId { get; init; } = string.Empty;

    [JsonProperty("speedList")]
    public List<MobileHybridConfigSpeedInfo>? SpeedList { get; init; }
    [JsonProperty("speedDurMs")]
    public double SpeedDurationMs { get; init; } = -1;
}

public sealed class MobileHybrid2347InputExtraInfo
{
    [JsonProperty("businessId")]
    public string? BusinessId { get; init; }
}
