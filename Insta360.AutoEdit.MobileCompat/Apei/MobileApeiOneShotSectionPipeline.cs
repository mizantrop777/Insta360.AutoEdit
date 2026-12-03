using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiOneShotSectionResult(MobileApeiOneShotAspectViews[] Views,
    MobileApeiRateIntervalGroup[] Groups, MobileApeiSeekSection[] Sections,
    IReadOnlyDictionary<int, double> Similarities);

/// <summary>Original __one_shot_section4645f4c orchestration, including raw branch outputs
/// and separate finalization of zero and secondary trajectories. Backend clock remains explicit.</summary>
public static class MobileApeiOneShotSectionPipeline
{
    public static MobileApeiOneShotSectionResult Build(ApeiFrontEndResult frontEnd, int targetAspect,
        int scene, string nativeVersionKey, int platform, CancellationToken cancellationToken = default)
    {
        var info = frontEnd.VideoInfo ?? throw new ArgumentException("Missing backend metadata.", nameof(frontEnd));
        var entries = frontEnd.ResultMap.Entries.OrderBy(e => e.Key).ToArray();
        var plan = MobileApeiSeekSections.Create(entries.Select(e => e.Key).ToArray(), info.TotalFrameCount - 1, platform == 1 ? 60 : 30);
        if (plan.Length <= 1)
        {
            var single = MobileApeiOneShotUnsectionedPipeline.Build(frontEnd, targetAspect, scene, nativeVersionKey, platform, cancellationToken);
            return new(single.Views, single.Groups, plan, single.Branches.ToDictionary(b => b.Temporal.Prepared.Portrait ? 8 : 1, b => b.Smoothing.Similarity));
        }
        var chunks = new Dictionary<int, MobileApeiSectionChunks>();
        var groups = new SortedDictionary<int, List<(int First, int Last)>>();
        var similarities = new Dictionary<int, List<double>>();
        foreach (var section in plan)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var input = new ApeiFrontEndResult { VideoInfo = info.Clone(), ResultMap = new ApeiResultMap { ModelVersion = frontEnd.ResultMap.ModelVersion } };
            input.VideoInfo.TotalFrameCount = section.FrameCount;
            for (int i = section.StartSampleIndex; i <= section.EndSampleIndex; i++)
            {
                var entry = entries[i].Clone(); entry.Key -= section.StartFrame; input.ResultMap.Entries.Add(entry);
            }
            var result = MobileApeiOneShotUnsectionedPipeline.Build(input, targetAspect, scene, nativeVersionKey, platform, cancellationToken, rawResult: true);
            foreach (var branch in result.Branches)
            {
                int aspect = branch.Temporal.Prepared.Portrait ? 8 : 1;
                if (!chunks.TryGetValue(aspect, out var current)) current = new([], []);
                chunks[aspect] = MobileApeiSectionAccumulator.Append(current,
                    new Dictionary<int, IReadOnlyList<MobileApeiSmoothTrack>> { [aspect] = branch.Smoothing.Tracks }, aspect);
                if (!similarities.TryGetValue(aspect, out var values)) similarities[aspect] = values = [];
                values.Add(branch.Smoothing.Similarity);
            }
            foreach (var group in result.Groups)
            {
                if (!groups.TryGetValue(group.TrackId, out var ranges)) groups[group.TrackId] = ranges = [];
                ranges.AddRange(group.Ranges.Select(r => (r.First + section.StartFrame, r.Last + section.StartFrame)));
            }
        }
        MobileApeiOneShotAspectViews[] output = [];
        int buffer = checked(2 * info.VideoFps);
        foreach (int aspect in new[] { 1, 8 })
            if (chunks.TryGetValue(aspect, out var collected))
                foreach (var list in new[] { collected.Zero, collected.Secondary })
                    output = MobileApeiSectionFinalizer.Finalize(list, aspect, buffer, nativeVersionKey, true, platform, output);
        return new(output, groups.Select(g => new MobileApeiRateIntervalGroup(g.Key, g.Value.ToArray())).ToArray(),
            plan, similarities.ToDictionary(p => p.Key, p => p.Value.Aggregate(0d, (sum, value) => sum + value) / p.Value.Count));
    }
}
