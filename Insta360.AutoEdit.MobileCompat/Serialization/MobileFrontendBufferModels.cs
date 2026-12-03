namespace Insta360.AutoEdit.MobileCompat.Serialization;

public sealed record MobileScoreSeries(int[] FrameIds, float[] Scores)
{
    public static MobileScoreSeries Empty { get; } = new([], []);
}

public sealed record MobileFeatureSeries(int[] FrameIds, float[][] Features)
{
    public static MobileFeatureSeries Empty { get; } = new([], []);
}

/// <summary>
/// The mobile native structure stores these values at byte offsets 0, 4 and 12.
/// Their semantic names are intentionally not inferred until the owning C++ fields
/// are confirmed independently.
/// </summary>
public readonly record struct MobilePackedVideoInfo(int Value0, double Value1, float Value2);

public sealed record MobileFrontendBuffer(
    MobilePackedVideoInfo VideoInfo,
    MobileScoreSeries Motion,
    MobileScoreSeries Occlusion,
    MobileScoreSeries Relic,
    MobileScoreSeries Highlight,
    MobileScoreSeries Animal,
    MobileScoreSeries Baby,
    MobileScoreSeries Emotion,
    MobileScoreSeries Doing,
    MobileScoreSeries Person,
    MobileScoreSeries VoiceActivity,
    MobileScoreSeries Places,
    MobileScoreSeries Pov,
    MobileScoreSeries Face,
    MobileFeatureSeries DedupFeatures,
    bool Flag0,
    bool Flag1,
    bool Flag2);

public sealed class MobileFrontendBufferException(string message) : IOException(message);
