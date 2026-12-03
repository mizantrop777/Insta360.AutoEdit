using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>The readable sample schedule, distinct from inclusive video_info.total_frame_count.</summary>
public sealed record MobileApeiAnalysisSampling(TimeSpan Duration, double FramesPerSecond,
    IReadOnlyList<int> FrameIndices, MobileApeiVideoInfo VideoInfo)
{
    public string? StoredModelVersion {get;init;}
    public int StoredComeFrom {get;init;}=1;
    public static MobileApeiAnalysisSampling Create(TimeSpan duration, double framesPerSecond,
        MobileApeiFrontendRoute route=MobileApeiFrontendRoute.Standalone2346)
    {
        if(route==MobileApeiFrontendRoute.PanoHighlight2347)return MobilePanoApeiFrontendContract.Sampling(duration,framesPerSecond);
        if(route!=MobileApeiFrontendRoute.Standalone2346)throw new ArgumentOutOfRangeException(nameof(route));
        if (duration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(duration));
        if (!double.IsFinite(framesPerSecond) || framesPerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        int readableFrames = Math.Max(1, checked((int)Math.Round(
            duration.TotalSeconds * framesPerSecond, MidpointRounding.AwayFromZero)));
        int[] indices = MobileApeiFrameIndexCalculator.BuildDefault(framesPerSecond,
                [new MobileApeiTrimRange(0, duration.TotalMilliseconds)])
            .Where(index => index >= 0 && index < readableFrames).Distinct().ToArray();
        if (indices.Length == 0) throw new InvalidDataException("Для анализа нет доступных кадров.");
        return new(duration, framesPerSecond, Array.AsReadOnly(indices),
            MobileApeiVideoInfoFactory.FromSource(duration.TotalSeconds, framesPerSecond));
    }

    /// <summary>A parsed or interrupted protobuf is not necessarily a completed analysis.</summary>
    public bool IsComplete(ApeiFrontEndResult result, string modelVersion)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelVersion);
        return result.VideoInfo is { } video && result.ResultMap is { } map &&
            video.TotalFrameCount == VideoInfo.TotalFrameCount &&
            video.VideoFps == VideoInfo.VideoFps && video.SampleFps == VideoInfo.SampleFps &&
            map.ModelVersion == (StoredModelVersion??modelVersion) && map.ComeFrom == StoredComeFrom &&
            map.Entries.Count == FrameIndices.Count &&
            map.Entries.Select(entry => entry.Key).SequenceEqual(FrameIndices) &&
            map.Entries.All(entry => entry.Value.Count > 0);
    }
}
