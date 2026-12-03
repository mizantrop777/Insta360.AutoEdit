namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiSectionSelectionConfig(double VideoFps, int FinalFrame, int SampleFps = 2,
    int SplitWindowSeconds = 60, int ShortVideoSeconds = 10, int LongVideoSeconds = 600,
    string ScoreMode = "high_confidence_view_score", double ConfidenceThreshold = .7, double AsteroidScale = 1,
    int MinimumSeconds = 3, int MaximumSeconds = 20, int AsteroidMinimumSeconds = 6,
    int AsteroidMaximumSeconds = 10, int ShortAsteroidMinimumSeconds = 3, int ScoreThreshold = -1,
    int Percentile = 50, int ShortPercentile = 40, double ThresholdCap = 70, double MinimumAverage = 0,
    double ShortPeakThreshold = 85, string IntervalMode = "avg", double MissingScore = -10000);

/// <summary>FrameGraph::SelectSection0x3be3ec8 on dense SOT tracks.
/// Results still use sample indices; PostProcessSections resolves actual frame indices.</summary>
public static class MobileApeiSectionSelection
{
    public static MobileApeiInnerSection[][] Select(IReadOnlyList<MobileApeiSotTrack> tracks,
        IReadOnlyDictionary<int, double[]> rawViewScores, MobileApeiSectionSelectionConfig config,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(rawViewScores);
        ArgumentNullException.ThrowIfNull(config);
        if (!double.IsFinite(config.VideoFps) || config.VideoFps <= 0 || config.FinalFrame < 0 || config.SampleFps <= 0)
            throw new ArgumentException("Section selection requires positive rates and a nonnegative final frame.", nameof(config));
        int[] frames = tracks.SelectMany(track => track.Views).Select(view => view.FrameIndex).Distinct().Order().ToArray();
        foreach (var track in tracks)
            if (!track.Views.Select(view => view.FrameIndex).SequenceEqual(frames) ||
                !rawViewScores.TryGetValue(track.Id, out var raw) || raw.Length != frames.Length)
                throw new ArgumentException("Section selection requires dense aligned tracks and original raw view scores.", nameof(tracks));
        bool shortVideo = config.FinalFrame / config.VideoFps - config.ShortVideoSeconds <= .000001;
        bool longVideo = config.LongVideoSeconds - config.FinalFrame / config.VideoFps <= .000001;
        var interval = new MobileApeiIntersectionConfig(config.MinimumSeconds * config.SampleFps,
            config.MaximumSeconds * config.SampleFps,
            (shortVideo ? config.ShortAsteroidMinimumSeconds : config.AsteroidMinimumSeconds) * config.SampleFps,
            config.AsteroidMaximumSeconds * config.SampleFps, config.ScoreThreshold,
            shortVideo ? config.ShortPercentile : config.Percentile, config.ThresholdCap,
            config.MinimumAverage, config.ShortPeakThreshold, config.IntervalMode, MissingScore: config.MissingScore);
        var scores = MobileApeiFrameGraphScores.CalculateTracks(tracks, config.ScoreMode,
            config.ConfidenceThreshold, config.AsteroidScale, config.MissingScore);
        if (longVideo)
        {
            int first = 0, second = 0;
            int window = (int)(config.VideoFps * config.SplitWindowSeconds + .5);
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] <= window) first = i;
                if (frames[i] <= config.FinalFrame - window) second = i;
            }
            return [Slice(tracks, 0, first), Slice(tracks, first, second), Slice(tracks, second, frames.Length)];
        }
        var ordinary = new List<MobileApeiInnerSection>();
        var groups = new List<MobileApeiInnerSection[]>();
        foreach (var track in tracks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int forward = track.Views.Count(view => view.AttributeIndices.Contains(7));
            bool split = !shortVideo && !(.7f - (float)forward / track.Views.Length > .000001);
            if (split)
            {
                int third = frames.Length / 3;
                // Native replacement is intentional: the last forward track supplies these groups.
                groups = [Slice([track], 0, third), Slice([track], third, frames.Length - third),
                    Slice([track], frames.Length - third, frames.Length)];
            }
            else ordinary.AddRange(Slice([track], 0, frames.Length));
        }
        groups.Insert(0, ordinary.ToArray());
        return groups.ToArray();

        MobileApeiInnerSection[] Slice(IReadOnlyList<MobileApeiSotTrack> selected, int first, int last)
        {
            var source = selected.Select(track => new MobileApeiIntersectionTrack(track.Id,
                scores[track.Id][first..last], rawViewScores[track.Id][..(last - first)],
                track.Views.Select(view => view.IsAsteroid).ToArray())).ToArray();
            var sections = MobileApeiSectionIntersection.SelectMany(source, interval with { SampleOffset = first }, cancellationToken);
            return sections.Select(section => section with {
                StartSample = section.StartSample + first, EndSample = section.EndSample + first }).ToArray();
        }
    }
}
