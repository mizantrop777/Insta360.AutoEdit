namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiGraphPreprocessConfig(double VideoFps, int FinalFrame, bool Portrait, bool MoreTracks,
    int ShortVideoSeconds = 10, int HeadSeconds = 2, int ShortHeadSeconds = 1,
    int TailSeconds = 3, int ShortTailSeconds = 1, double DuplicateThreshold = .6,
    double DiscontinuityThreshold = .8, double MissingScore = -10000);

public static class MobileApeiFrameGraphPreprocessor
{
    /// <summary>FrameGraph::PreprocessTracks0x3bde450: discontinuity mask,
    /// duration-dependent head/tail mask, then duplicate tags in original track order.</summary>
    public static MobileApeiSotTrack[] Prepare(IReadOnlyList<MobileApeiSotTrack> tracks,
        MobileApeiGraphPreprocessConfig config, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (!double.IsFinite(config.VideoFps) || config.VideoFps <= 0 || config.FinalFrame < 0)
            throw new ArgumentException("FrameGraph requires positive fps and a nonnegative final frame.", nameof(config));
        int minimumFrame = 0, maximumFrame = config.FinalFrame;
        if (config.MoreTracks)
        {
            bool shortVideo = config.FinalFrame / config.VideoFps - config.ShortVideoSeconds <= .000001;
            minimumFrame = (int)(config.VideoFps * (shortVideo ? config.ShortHeadSeconds : config.HeadSeconds) + .5);
            maximumFrame -= (int)(config.VideoFps * (shortVideo ? config.ShortTailSeconds : config.TailSeconds) + .5);
        }
        var result = MaskDiscontinuities(tracks, config.DiscontinuityThreshold, config.MissingScore, cancellationToken);
        var frameSlots = new SortedDictionary<int, List<(int Track, int View)>>();
        for (int t = 0; t < result.Length; t++)
        {
            var seen = new HashSet<int>();
            for (int i = 0; i < result[t].Views.Length; i++)
            {
                int frame = result[t].Views[i].FrameIndex;
                if (frame < minimumFrame || frame > maximumFrame)
                    result[t].Views[i] = result[t].Views[i] with { ViewScore = config.MissingScore };
                // Native linear lookup uses the first view if an input has duplicate frame keys.
                if (!seen.Add(frame)) continue;
                if (!frameSlots.TryGetValue(frame, out var slots)) frameSlots.Add(frame, slots = []);
                slots.Add((t, i));
            }
        }
        foreach (var slots in frameSlots.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (slots.Count < 2) continue;
            var marked = MarkDuplicateViews(slots.Select(slot => result[slot.Track].Views[slot.View]).ToArray(),
                config.Portrait, (float)config.DuplicateThreshold);
            for (int i = 0; i < slots.Count; i++) result[slots[i].Track].Views[slots[i].View] = marked[i];
        }
        return result;
    }

    /// <summary>MarkDeduplicationFrames0x3b30d2c preserves incoming view order.
    /// Later views inherit the first view's tag or track ID, including transitive tags.</summary>
    public static MobileApeiSotView[] MarkDuplicateViews(IReadOnlyList<MobileApeiSotView> views,
        bool portrait, float similarityThreshold)
    {
        ArgumentNullException.ThrowIfNull(views);
        var result = views.ToArray();
        for (int i = 0; i < result.Length; i++)
            for (int j = i + 1; j < result.Length; j++)
            {
                if (MobileApeiPanoSimilarity.Compare(result[i].Sfovs, result[j].Sfovs, false, .5) - similarityThreshold <= .000001 &&
                    !(MobileApeiViewKindClassifier.IsAsteroid(result[i].Sfovs, portrait) &&
                      MobileApeiViewKindClassifier.IsAsteroid(result[j].Sfovs, portrait))) continue;
                int[] indices = result[j].AttributeIndices;
                int index = Array.IndexOf(indices, 7);
                if (result[j].Kind == 2 && index >= 0)
                    indices = indices.Where((_, position) => position != index).ToArray();
                result[j] = result[j] with {
                    NativeTag = result[i].NativeTag == -1 ? result[i].TrackId : result[i].NativeTag,
                    Kind = result[j].Kind == 2 ? 3 : result[j].Kind, AttributeIndices = indices };
            }
        return result;
    }

    /// <summary>FrameGraph::NonContinuousDetection0x3bdf538. Uses sample adjacency,
    /// including the native three-sample exception for high-scoring transitions.</summary>
    public static MobileApeiSotTrack[] MaskDiscontinuities(IReadOnlyList<MobileApeiSotTrack> tracks,
        double similarityThreshold, double missingScore = -10000,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var result = new MobileApeiSotTrack[tracks.Count];
        for (int t = 0; t < tracks.Count; t++)
        {
            var views = (MobileApeiSotView[])tracks[t].Views.Clone();
            for (int i = 0; i + 1 < views.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                double adjacent = Similarity(i, i + 1);
                if (adjacent >= similarityThreshold) continue;
                if (views[i].ViewScore + views[i + 1].ViewScore > 150 && i + 3 < views.Length &&
                    adjacent + Similarity(i, i + 2) + Similarity(i, i + 3) > .75) continue;
                views[i] = views[i] with { ViewScore = missingScore };
            }
            result[t] = new(tracks[t].Id, views);

            double Similarity(int first, int second) =>
                MobileApeiPanoSimilarity.Compare(views[first].Sfovs, views[second].Sfovs, false, .5);
        }
        return result;
    }
}
