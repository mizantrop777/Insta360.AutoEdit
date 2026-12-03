namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiIntersectionConfig(int MinimumSamples, int MaximumSamples,
    int AsteroidMinimumSamples, int AsteroidMaximumSamples, int ScoreThreshold, int Percentile,
    double ThresholdCap, double MinimumAverage, double ShortPeakThreshold, string Mode = "avg",
    int SampleOffset = 0, bool AllowFallback = true, double MissingScore = -10000);

public sealed record MobileApeiInnerSection(int TrackId, double Score, double RelativeScore,
    int StartSample, int EndSample, IReadOnlyDictionary<int, double> ViewScores, int StartFrame = 0, int EndFrame = 0);

public sealed record MobileApeiIntersectionTrack(int TrackId, IReadOnlyList<double> Scores,
    IReadOnlyList<double> RawViewScores, IReadOnlyList<bool> Asteroid);

/// <summary>Original FrameGraph::GetIntersection0x3be0a5c interval selection.</summary>
public static class MobileApeiSectionIntersection
{
    private const double Epsilon = .000001;

    public static MobileApeiInnerSection[] Select(int trackId, IReadOnlyList<double> scores,
        IReadOnlyList<double> rawViewScores, IReadOnlyList<bool> asteroid, MobileApeiIntersectionConfig config,
        CancellationToken cancellationToken = default) =>
        SelectMany([new(trackId, scores, rawViewScores, asteroid)], config, cancellationToken);

    /// <summary>Processes the native ordered score map. Fallback observes sections from earlier tracks.</summary>
    public static MobileApeiInnerSection[] SelectMany(IReadOnlyList<MobileApeiIntersectionTrack> tracks,
        MobileApeiIntersectionConfig config, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(config);
        if (tracks.Select(track => track.TrackId).Distinct().Count() != tracks.Count)
            throw new ArgumentException("The native score map requires unique track IDs.", nameof(tracks));
        var normal = new List<MobileApeiInnerSection>();
        var auxiliary = new List<MobileApeiInnerSection>();
        foreach (var track in tracks.OrderBy(track => track.TrackId))
        {
            cancellationToken.ThrowIfCancellationRequested();
            SelectInto(track.TrackId, track.Scores, track.RawViewScores, track.Asteroid, config,
                normal, auxiliary, cancellationToken);
        }
        auxiliary.AddRange(normal);
        return auxiliary.ToArray();
    }

    private static void SelectInto(int trackId, IReadOnlyList<double> scores,
        IReadOnlyList<double> rawViewScores, IReadOnlyList<bool> asteroid, MobileApeiIntersectionConfig config,
        List<MobileApeiInnerSection> normal, List<MobileApeiInnerSection> auxiliary,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scores);
        ArgumentNullException.ThrowIfNull(rawViewScores);
        ArgumentNullException.ThrowIfNull(asteroid);
        ArgumentNullException.ThrowIfNull(config);
        if (rawViewScores.Count != scores.Count || config.SampleOffset < 0 ||
            asteroid.Count < scores.Count + config.SampleOffset)
            throw new ArgumentException("Intersection input ranges do not agree.");
        if (scores.Count == 0) return;
        if (scores.Any(value => !double.IsFinite(value)) || rawViewScores.Any(value => !double.IsFinite(value)))
            throw new ArgumentException("Source scores must be finite; masking is internal.");

        bool[] unused = Enumerable.Repeat(true, scores.Count).ToArray();
        double baseline = 0, threshold = config.ScoreThreshold;
        if (config.ScoreThreshold <= 0)
        {
            double[] positive = scores.Where(value => value > Epsilon).ToArray();
            if (positive.Length <= 1) return;
            double sum = 0;
            foreach (double value in positive) sum += value;
            baseline = sum / positive.Length;
            threshold = Math.Min(MobileApeiSectionSignals.Percentile(positive, config.Percentile) ?? threshold, config.ThresholdCap);
        }
        var prefix = new double[scores.Count];
        var adjusted = new double[scores.Count];
        double cumulative = 0;
        for (int i = 0; i < scores.Count; i++)
        {
            cumulative += scores[i]; prefix[i] = cumulative; adjusted[i] = scores[i] - threshold;
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sums = MobileApeiSectionSignals.MaxCumulativeSum(adjusted);
            int[] order = MobileApeiSectionRanking.DescendingIndices(config.Mode == "sum" ? sums.Sums : sums.Means);
            bool restart = false, accepted = false;
            foreach (int ending in order)
            {
                int start = sums.Ranges[ending].Start, end = sums.Ranges[ending].End;
                int length = end - start;
                double mean = (prefix[end - 1] - (start == 0 ? 0 : prefix[start - 1])) / length;
                double[] bad = Enumerable.Range(start, length).Select(i => scores[i] < 10 ? 1d : 0d).ToArray();
                double[] filtered = MobileApeiSectionSignals.UniformFilter(bad, 3);
                for (int i = 0; i < filtered.Length; i++)
                    if (1 - filtered[i] > Epsilon) filtered[i] = 0;
                if (MobileApeiSectionSignals.ContinuousOnes(filtered).Any(range => range.End - range.Start > 4)) continue;

                int asteroidCount = 0;
                for (int i = start; i < end; i++) if (asteroid[i + config.SampleOffset]) asteroidCount++;
                bool hasAsteroid = (float)asteroidCount / length > Epsilon;
                int minimum = hasAsteroid ? config.AsteroidMinimumSamples : config.MinimumSamples;
                int maximum = hasAsteroid ? config.AsteroidMaximumSamples : config.MaximumSamples;
                if (config.MinimumAverage - mean > Epsilon) continue;

                SortedDictionary<int, double> Snapshot(int first, int last)
                {
                    var map = new SortedDictionary<int, double>();
                    for (int i = first; i < last; i++) map.Add(i, rawViewScores[i]);
                    return map;
                }
                if (length < minimum && config.ShortPeakThreshold - scores.Skip(start).Take(length).Max() <= Epsilon)
                {
                    var raw = Snapshot(start, end);
                    start = Math.Max(0, start - (minimum - length) / 2);
                    end = Math.Min(scores.Count, start + minimum);
                    length = end - start;
                    if (scores.Skip(start).Take(length).Min() - config.MissingScore <= Epsilon) continue;
                    auxiliary.Add(new(trackId, mean, mean - baseline, start, end, raw));
                }
                if (length < minimum || length > maximum) continue;
                if (Enumerable.Range(start, length).Any(i => !unused[i])) continue;
                var viewMap = Snapshot(start, end);
                double peak = adjusted.Skip(start).Take(length).Max();
                if (Math.Abs(peak - adjusted[start]) < Epsilon)
                {
                    if (scores[start] - config.MissingScore > Epsilon) start = Math.Max(0, start - 1);
                }
                else if (Math.Abs(peak - adjusted[end - 1]) < Epsilon && scores[end - 1] - config.MissingScore > Epsilon)
                    end = Math.Min(scores.Count, end + 1);
                for (int i = start; i < end; i++) unused[i] = false;
                normal.Add(new(trackId, mean, mean - baseline, start, end, viewMap));
                accepted = true;
                double[] remaining = Enumerable.Range(0, scores.Count).Where(i => unused[i] && scores[i] > Epsilon)
                    .Select(i => scores[i]).ToArray();
                if (remaining.Length > minimum)
                {
                    threshold = Math.Min(MobileApeiSectionSignals.Percentile(remaining, config.Percentile) ?? threshold, config.ThresholdCap);
                    for (int i = 0; i < scores.Count; i++) adjusted[i] = unused[i] ? scores[i] - threshold : double.NegativeInfinity;
                    restart = true;
                }
                break;
            }
            if (restart) continue;
            if (accepted || !config.AllowFallback || normal.Count != 0 || auxiliary.Count != 0) break;
            double[] negative = adjusted.Where(value => value < 0).ToArray();
            if (negative.Length == 0) break;
            double largest = negative.Max();
            if (largest == config.MissingScore) break;
            for (int i = 0; i < adjusted.Length; i++) if (adjusted[i] == largest) adjusted[i] = 0;
        }
    }
}
