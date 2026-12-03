using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiSmoothTrack(int Id, MobileApeiSmoothView[] Views);

/// <summary>2.34.7 MultiSotBigboom46a70ec. Extends temporal seed tracks before ViewGraph connection.
/// The caller supplies post-PreDeal frame maps and the current OneShot caller profiles.</summary>
public static class MobileApeiMultiSot
{
    public static MobileApeiSmoothTrack[] Build(MobileApeiFovByteTracker tracker,
        IReadOnlyList<MobileApeiSotFrame> allFrames, IReadOnlyList<MobileApeiSotFrame> preferredFrames,
        IReadOnlyList<MobileApeiSotTrack> initialTracks, bool portrait, MobileApeiSotConfig config,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(allFrames);
        ArgumentNullException.ThrowIfNull(preferredFrames);
        ArgumentNullException.ThrowIfNull(initialTracks);
        ArgumentNullException.ThrowIfNull(config);
        var all = allFrames.OrderBy(f => f.FrameIndex).ToArray();
        var preferred = preferredFrames.ToDictionary(f => f.FrameIndex, f => f.Candidates);
        var processed = new HashSet<int>();
        var accepted = new List<MobileApeiSotTrack>();
        try
        {
            foreach (var track in initialTracks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!processed.Add(track.Id)) continue;
                if (track.Views.Length == 0) throw new ArgumentException("MultiSot requires a nonempty seed track.", nameof(initialTracks));
                var views = track.Views.Select(Clone).ToList();
                var original = track.Views.ToDictionary(v => v.FrameIndex);
                var start = views[0]; var seed = start;
                foreach (var frame in all.Where(f => f.FrameIndex < start.FrameIndex).Reverse())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    seed = Extend(frame, seed); views.Insert(0, seed);
                }
                seed = start;
                foreach (var frame in all.Where(f => f.FrameIndex > start.FrameIndex))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (original.TryGetValue(frame.FrameIndex, out var existing)) { seed = existing; continue; }
                    seed = Extend(frame, seed); views.Add(seed);
                }
                views.Sort((a, b) => a.FrameIndex.CompareTo(b.FrameIndex));
                // The raw/shared and Smooth overloads use the same stored geometry/asteroid fields.
                if (MobileApeiSectionSot.ShouldSuppress(views, accepted, config.SuppressionThreshold, config.VideoFps)) continue;
                foreach (var other in initialTracks)
                    if (!processed.Contains(other.Id) && MobileApeiSectionSot.TrackSimilarity(views, other.Views, .3, false)
                        > config.SuppressionThreshold + .25) processed.Add(other.Id);
                accepted.Add(new(track.Id, views.ToArray()));

                MobileApeiSotView Extend(MobileApeiSotFrame frame, MobileApeiSotView previous)
                {
                    bool asteroid = MobileApeiViewKindClassifier.IsAsteroid(previous.Sfovs, portrait);
                    int[] slots = MobileApeiMultiSotCandidateSelector.Select(frame.Candidates,
                        asteroid ? config.AsteroidCandidateScore : config.MissingViewScore, previous, asteroid, portrait);
                    var fallback = slots.Select(i => frame.Candidates[i]).ToArray();
                    var preferredCandidates = preferred.TryGetValue(frame.FrameIndex, out var candidates)
                        ? candidates.Where(v => v.IsAsteroid == asteroid).ToArray() : [];
                    var match = tracker.TrackFovWithSource(ToModel(previous), fallback.Select(ToModel).ToArray(),
                        preferredCandidates.Select(ToModel).ToArray(), frame.FrameIndex,
                        config.PreferredMatchThreshold, config.FallbackMatchThreshold);
                    if (match is null) return Clone(previous) with { FrameIndex=frame.FrameIndex,
                        Score=config.MissingViewScore, IsAsteroid=asteroid, NativeLabel="sot" };
                    var candidate = (match.Preferred ? preferredCandidates : fallback)[match.Track.DetectionIndex];
                    return Clone(candidate) with { FrameIndex=frame.FrameIndex, TrackId=track.Id,
                        DetectionIndex=match.Track.DetectionIndex, Kind=match.Track.Kind, IsAsteroid=asteroid,
                        Attributes=candidate.Attributes.OrderDescending().ToArray(), NativeLabel="sot",
                        NativeTag=-1, NativeAuxiliary=0 };
                }
            }
            return accepted.Select(t => new MobileApeiSmoothTrack(t.Id,
                MobileApeiTrackToSmoothConverter.Convert(t.Views))).ToArray();
        }
        finally { tracker.Reset(); }
    }

    private static MobileApeiSotView Clone(MobileApeiSotView v) => v with {
        Sfovs=(double[])v.Sfovs.Clone(), AttributeIndices=(int[])v.AttributeIndices.Clone(), Attributes=(double[])v.Attributes.Clone() };
    private static ApeiModelResult ToModel(MobileApeiSotView view)
    {
        var model = new ApeiModelResult { Scores=view.Score, ViewScores=view.ViewScore };
        model.Sfovs.Add(view.Sfovs); var attrs = new double[8];
        for (int i=0; i<view.AttributeIndices.Length; i++)
            if (view.AttributeIndices[i] is >=0 and <8)
                attrs[view.AttributeIndices[i]] = i<view.Attributes.Length ? view.Attributes[i] : 1;
        model.Attrs.Add(attrs); return model;
    }
}
