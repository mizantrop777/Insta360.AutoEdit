using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiSelectedPanoView(int OriginalIndex, bool NativeFlag128, bool NativeFlag129);

/// <summary>PanoFovBigboomWithoutImage, Android 0x3b87b40. Does not build temporal tracks.</summary>
public static class MobileApeiPanoViewSelector
{
    public static MobileApeiSelectedPanoView[] Select(IReadOnlyList<ApeiModelResult> candidates,
        double scoreThreshold, double asteroidScoreThreshold, IReadOnlyList<double> retryThresholds,
        MobileApeiNmsSortField sortField, IReadOnlyList<bool>? incomingNativeFlags128 = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(retryThresholds);
        if (sortField is not (MobileApeiNmsSortField.Score or MobileApeiNmsSortField.ViewScore))
            throw new ArgumentException("Pano view selection sorts by score or view score.");
        if (!double.IsFinite(scoreThreshold) || !double.IsFinite(asteroidScoreThreshold) ||
            retryThresholds.Any(value => !double.IsFinite(value)))
            throw new ArgumentException("View thresholds must be finite.");
        if (incomingNativeFlags128 is not null && incomingNativeFlags128.Count != candidates.Count)
            throw new ArgumentException("One incoming flag is required per candidate.");

        var focus = new List<int>();
        var other = new List<int>();
        var forward = new List<int>();
        var asteroid = new List<int>();
        var flags = incomingNativeFlags128?.ToArray() ?? new bool[candidates.Count];
        for (int index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            if (!double.IsFinite(candidate.Scores) || !double.IsFinite(candidate.ViewScores))
                throw new ArgumentException("View selection requires finite candidate scores.");
            switch (MobileApeiViewKindClassifier.Classify(candidate))
            {
                case MobileApeiViewKind.Asteroid:
                    if (candidate.ViewScores > 10 && candidate.Scores > asteroidScoreThreshold)
                    { asteroid.Add(index); flags[index] = true; }
                    break;
                case MobileApeiViewKind.Focus: focus.Add(index); break;
                case MobileApeiViewKind.Forward: forward.Add(index); break;
                default: other.Add(index); break;
            }
        }

        var selected = new List<int>();
        foreach (double threshold in new[] { scoreThreshold }.Concat(retryThresholds))
        {
            foreach (var group in new[] { focus, other, forward })
                selected.AddRange(group.Where(index => candidates[index].Scores > threshold));
            if (selected.Count != 0) break;
        }
        double Key(int index) => sortField == MobileApeiNmsSortField.ViewScore
            ? candidates[index].ViewScores : candidates[index].Scores;
        int[] order = MobileApeiNativeSort.DescendingIndices(selected.Select(Key).ToArray());
        selected = order.Select(index => selected[index]).ToList();
        // Asteroids are appended after the sorted ordinary views, in input order.
        selected.AddRange(asteroid);
        if (selected.Count == 0) return [];

        // Native sorts a temporary combined copy to determine the byte129 annotation.
        // Its empty-copy fallback does not append a candidate to the actual output.
        int[] bestOrder = MobileApeiNativeSort.DescendingIndices(selected.Select(Key).ToArray());
        double bestRawScore = candidates[selected[bestOrder[0]]].Scores;
        return selected.Select(index => new MobileApeiSelectedPanoView(index, flags[index],
            candidates[index].Scores == bestRawScore)).ToArray();
    }
}
