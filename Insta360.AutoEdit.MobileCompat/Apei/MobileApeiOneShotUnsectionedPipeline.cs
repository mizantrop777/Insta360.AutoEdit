using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiOneShotUnsectionedResult(MobileApeiOneShotAspectViews[] Views,
    MobileApeiRateIntervalGroup[] Groups, MobileApeiOneShotBranchResult[] Branches);

/// <summary>The non-sectioned __one_shot4648c8c caller: portrait branch first, then wide branch,
/// followed by requested aspect conversions. Long-recording section assembly is a separate caller.</summary>
public static class MobileApeiOneShotUnsectionedPipeline
{
    public static MobileApeiOneShotUnsectionedResult Build(ApeiFrontEndResult frontEnd, int targetAspect,
        int scene, string nativeVersionKey, int platform, CancellationToken cancellationToken = default, bool rawResult = false)
    {
        ArgumentNullException.ThrowIfNull(frontEnd);
        var info = frontEnd.VideoInfo ?? throw new ArgumentException("Missing backend video metadata.", nameof(frontEnd));
        if (frontEnd.ResultMap is null || frontEnd.ResultMap.Entries.Count <= 8)
            throw new ArgumentException("OneShot requires more than eight input frames (native status 511).", nameof(frontEnd));
        var sections = MobileApeiSeekSections.Create(frontEnd.ResultMap.Entries.OrderBy(e => e.Key).Select(e => e.Key).ToArray(),
            info.TotalFrameCount - 1, platform == 1 ? 60 : 30);
        if (sections.Length > 1)
            throw new InvalidOperationException("This recording requires the original section assembly caller before OneShot conversion.");
        var branches = new List<MobileApeiOneShotBranchResult>();
        MobileApeiOneShotAspectViews[] output = [];
        MobileApeiRateIntervalGroup[] groups = [];
        if ((targetAspect & 8) != 0)
        {
            // one_shot4648080 explicitly sets more_track=true after PreDealAnalyzeResult.
            var portrait = MobileApeiOneShotBranchPipeline.Build(frontEnd, info.TotalFrameCount, true,
                scene, nativeVersionKey, true, platform, cancellationToken, rawResult);
            branches.Add(portrait); output = portrait.Views; groups = portrait.Smoothing.Groups;
        }
        if ((targetAspect & 21) != 0)
        {
            var wide = MobileApeiOneShotBranchPipeline.Build(frontEnd, info.TotalFrameCount, false,
                scene, nativeVersionKey, true, platform, cancellationToken, rawResult);
            branches.Add(wide); groups = wide.Smoothing.Groups;
            // Callback4652410 visits 4,16,1 in this order. Conversion merges into an ordered aspect map.
            foreach (int aspect in new[] { 4, 16, 1 })
                if (!rawResult && (targetAspect & aspect) != 0)
                {
                    var tracks = MobileApeiTargetResolution.Transform(wide.Smoothing.Tracks, aspect);
                    output = MobileApeiSmoothToOneShotConverter.Convert(tracks, aspect, true, platform, output);
                }
        }
        return new(output, groups, branches.ToArray());
    }
}
