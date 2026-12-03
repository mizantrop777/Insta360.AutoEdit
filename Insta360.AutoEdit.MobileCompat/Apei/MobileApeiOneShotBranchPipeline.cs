using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiOneShotBranchResult(MobileApeiOneShotTemporalResult Temporal,
    MobileApeiGraphConnectionResult Connection, MobileApeiMultiSmoothingResult Smoothing,
    MobileApeiOneShotAspectViews[] Views);

/// <summary>One __one_shot_imple_more464f198 branch from model rows through final view conversion.
/// The input metadata uses the backend clock. Root aspect aggregation and PanoFilter source-clock
/// expansion are subsequent callers, not implicit resampling here.</summary>
public static class MobileApeiOneShotBranchPipeline
{
    public static MobileApeiOneShotBranchResult Build(ApeiFrontEndResult frontEnd, int totalFrames,
        bool portrait, int scene, string nativeVersionKey, bool includeSecondary, int platform,
        CancellationToken cancellationToken = default, bool rawResult = false)
    {
        ArgumentNullException.ThrowIfNull(frontEnd);
        var info = frontEnd.VideoInfo ?? throw new ArgumentException("Missing backend video metadata.", nameof(frontEnd));
        int sampleFps = checked((int)info.SampleFps);
        int smoothingFps = checked((int)Math.Ceiling((double)info.VideoFps));
        if (sampleFps <= 0 || smoothingFps <= 0) throw new ArgumentOutOfRangeException(nameof(frontEnd));
        var temporal = MobileApeiOneShotTemporalPipeline.Build(frontEnd, totalFrames, portrait,
            nativeVersionKey, cancellationToken);
        var first = temporal.Tracks.FirstOrDefault(t => t.Views.Length != 0)
            ?? throw new InvalidOperationException("OneShot branch has no trajectory for ViewGraph construction.");
        // ViewGraph ctor gathers frame IDs from the first nonempty input track, preserving their order.
        var frames = first.Views.Select(v => v.FrameIndex).ToArray();
        var trackIds = temporal.Tracks.Select(t => t.Id).ToArray();
        var connectionProfile = MobileApeiConnectionProfiles.Apply(MobileApeiConnectionProfiles.CreateDefaults(),
            nativeVersionKey, portrait, 0);
        var connection = MobileApeiViewGraphConnector.Connect(temporal.Tracks, frames, trackIds,
            connectionProfile.Graph, scene, sampleFps, totalFrames - 1, true);
        cancellationToken.ThrowIfCancellationRequested();
        var parameters = MobileApeiSmoothingProfiles.Apply(MobileApeiSmoothingProfiles.CreateDefaults(),
            nativeVersionKey, 0, portrait, false, false);
        var smoothing = MobileApeiMultiTracksSmoothing.Process(connection.Tracks, [], 0, smoothingFps,
            totalFrames - 1, 30, "both", portrait, true, scene == 0 ? 1 : 0, parameters,
            nativeVersionKey, true);
        cancellationToken.ThrowIfCancellationRequested();
        var views = rawResult ? [] : MobileApeiSmoothToOneShotConverter.Convert(smoothing.Tracks, portrait ? 8 : 1,
            includeSecondary, platform);
        return new(temporal, connection, smoothing, views);
    }
}

