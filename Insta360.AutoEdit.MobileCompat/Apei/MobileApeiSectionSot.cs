using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiSotView(int FrameIndex, int TrackId, int DetectionIndex, int Kind,
    double Score, double ViewScore, bool IsAsteroid, double[] Sfovs, int[] AttributeIndices, double[] Attributes,
    int NativeTag = -1, string NativeLabel = "", int NativeAuxiliary = 0);
public sealed record MobileApeiSotFrame(int FrameIndex, MobileApeiSotView[] Candidates);
public sealed record MobileApeiSotTrack(int Id, MobileApeiSotView[] Views);

/// <summary>SectionSotBigboom0x3bd08b4, before CorrectPolarFovs and FrameGraph section selection.</summary>
public static class MobileApeiSectionSot
{
    /// <summary>CorrectPolarFovs0x3bcd4ac mutates owned SFOV arrays before FrameGraph.</summary>
    public static void CorrectPolarFovs(IReadOnlyList<MobileApeiSotTrack> tracks)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        foreach (var track in tracks)
            foreach (var view in track.Views)
                if (view.IsAsteroid && Math.Abs(90 - Math.Abs(view.Sfovs[1])) - 10 <= .000001)
                    view.Sfovs[1] = view.Sfovs[1] <= .000001 ? -80 : 80;
    }

    public static MobileApeiSotTrack[] Build(MobileApeiFovByteTracker tracker,
        IReadOnlyList<MobileApeiSotFrame> allFrames, IReadOnlyList<MobileApeiSotFrame> preferredFrames,
        IReadOnlyList<MobileApeiSotTrack> initialTracks, bool portrait, MobileApeiSotConfig config,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(allFrames);
        ArgumentNullException.ThrowIfNull(preferredFrames);
        ArgumentNullException.ThrowIfNull(initialTracks);
        ArgumentNullException.ThrowIfNull(config);
        if (initialTracks.Count == 0) return [];
        var all = allFrames.OrderBy(frame => frame.FrameIndex).ToArray();
        var preferred = preferredFrames.ToDictionary(frame => frame.FrameIndex, frame => frame.Candidates);
        var processed = new HashSet<int>();
        var accepted = new List<MobileApeiSotTrack>();
        try
        {
            foreach (var track in initialTracks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!processed.Add(track.Id)) continue;
                if (track.Views.Length == 0) throw new ArgumentException("Native SOT requires a nonempty seed track.", nameof(initialTracks));
                var views = track.Views.Select(Clone).ToList();
                var original = track.Views.ToDictionary(view => view.FrameIndex);
                MobileApeiSotView start = views[0], seed = start;
                foreach (var frame in all.Where(frame => frame.FrameIndex < start.FrameIndex).Reverse())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    seed = Extend(frame, seed, config.PreferredMatchThreshold, config.FallbackMatchThreshold);
                    views.Insert(0, seed);
                }
                seed = start;
                foreach (var frame in all.Where(frame => frame.FrameIndex > start.FrameIndex))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (original.TryGetValue(frame.FrameIndex, out var existing)) { seed = existing; continue; }
                    // The forward branch uses literal .45 for both assignments.
                    seed = Extend(frame, seed, .45, .45);
                    views.Add(seed);
                }
                views.Sort((left, right) => left.FrameIndex.CompareTo(right.FrameIndex));
                if (ShouldSuppress(views, accepted, config.SuppressionThreshold, config.VideoFps)) continue;
                foreach (var other in initialTracks)
                {
                    if (processed.Contains(other.Id)) continue;
                    if (TrackSimilarity(views, other.Views, .3, false) > config.SuppressionThreshold + .25) processed.Add(other.Id);
                }
                accepted.Add(new(track.Id, views.ToArray()));

                MobileApeiSotView Extend(MobileApeiSotFrame frame, MobileApeiSotView previous,
                    double preferredThreshold, double fallbackThreshold)
                {
                    bool asteroid = MobileApeiViewKindClassifier.IsAsteroid(previous.Sfovs, portrait);
                    var seedModel = ToModel(previous);
                    var models = frame.Candidates.Select(ToModel).ToArray();
                    int[] fallbackSlots = MobileApeiSotCandidateSelector.Select(models,
                        asteroid ? config.AsteroidCandidateScore : config.MissingViewScore, seedModel, asteroid, portrait);
                    var fallback = fallbackSlots.Select(index => frame.Candidates[index]).ToArray();
                    var preferredCandidates = preferred.TryGetValue(frame.FrameIndex, out var items)
                        ? items.Where(item => item.IsAsteroid == asteroid).ToArray() : [];
                    var match = tracker.TrackFovWithSource(seedModel, fallback.Select(ToModel).ToArray(),
                        preferredCandidates.Select(ToModel).ToArray(), frame.FrameIndex, preferredThreshold, fallbackThreshold);
                    if (match is null) return Clone(previous) with { FrameIndex=frame.FrameIndex,
                        Score=config.MissingViewScore, IsAsteroid=asteroid };
                    var candidate = (match.Preferred ? preferredCandidates : fallback)[match.Track.DetectionIndex];
                    return Clone(candidate) with { FrameIndex=frame.FrameIndex, TrackId=track.Id,
                        DetectionIndex=match.Track.DetectionIndex, Kind=match.Track.Kind, IsAsteroid=asteroid,
                        Attributes=candidate.Attributes.OrderDescending().ToArray() };
                }
            }
            return accepted.ToArray();
        }
        finally { tracker.Reset(); }
    }

    // The SOT overloads use stored asteroid flags, double accumulation and their
    // own epsilons. TrackBigboom's value-vector overload has different semantics.
    internal static bool ShouldSuppress(IReadOnlyList<MobileApeiSotView> views,
        IReadOnlyList<MobileApeiSotTrack> accepted, double threshold, float videoFps) =>
        views.Zip(views.Skip(1)).Any(pair => (float)(pair.Second.FrameIndex - pair.First.FrameIndex) > videoFps * 4f) ||
        accepted.Any(other => threshold - TrackSimilarity(views, other.Views, 0, true) <= .000001);

    internal static double TrackSimilarity(IReadOnlyList<MobileApeiSotView> first,
        IReadOnlyList<MobileApeiSotView> second, double minimumSharedRatio, bool suppression)
    {
        var common = first.Select(view => view.FrameIndex).Intersect(second.Select(view => view.FrameIndex)).Order().ToArray();
        if (common.Length < (int)(Math.Min(first.Count, second.Count) * minimumSharedRatio) || common.Length == 0) return 0;
        if (common.Length >= 2301)
        {
            int stride = common.Length / 2000, count = common.Length / stride;
            common = Enumerable.Range(0, count).Select(index => common[index * stride]).ToArray();
        }
        var frames = common.ToHashSet();
        var a = first.Where(view => frames.Contains(view.FrameIndex)).ToArray();
        var b = second.Where(view => frames.Contains(view.FrameIndex)).ToArray();
        int countPairs = Math.Min(a.Length, b.Length);
        int asteroidA = a.Count(view => view.IsAsteroid), asteroidB = b.Count(view => view.IsAsteroid);
        var similarities = Enumerable.Range(0, countPairs).Select(index =>
            MobileApeiPanoSimilarity.Compare(a[index].Sfovs, b[index].Sfovs, false, .5)).ToArray();
        int near = similarities.Count(value => value - .99 > .000001);
        if (near - (int)(countPairs * .9) > .000001 || asteroidA >= 1 && asteroidA == asteroidB) return 1;
        if (asteroidA >= 1 && asteroidB == 0 || asteroidA == 0 && asteroidB > 0) return 0;
        var selected = similarities.Where(value => suppression ? value < .99 : .99 - value > .000001).ToArray();
        if (selected.Length == 0) selected = similarities;
        double sum = 0;
        foreach (double value in selected) sum += value;
        return selected.Length == 0 ? 0 : sum / selected.Length;
    }

    private static MobileApeiSotView Clone(MobileApeiSotView view) => view with {
        Sfovs=(double[])view.Sfovs.Clone(), AttributeIndices=(int[])view.AttributeIndices.Clone(), Attributes=(double[])view.Attributes.Clone() };

    private static ApeiModelResult ToModel(MobileApeiSotView view)
    {
        var model = new ApeiModelResult { Scores=view.Score, ViewScores=view.ViewScore };
        model.Sfovs.Add(view.Sfovs);
        var attributes = new double[8];
        for (int i = 0; i < view.AttributeIndices.Length; i++)
            if (view.AttributeIndices[i] is >= 0 and < 8)
                attributes[view.AttributeIndices[i]] = i < view.Attributes.Length ? view.Attributes[i] : 1;
        model.Attrs.Add(attributes);
        return model;
    }
}

