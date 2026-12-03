namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiTrackedView(int FrameIndex, int OriginalSlot, double Score, double ViewScore,
    bool IsAsteroid, double[] Sfovs, int[] AttributeIndices, double[] Attributes);
public sealed record MobileApeiTemporalTrack(int Id, MobileApeiTrackedView[] Views);

/// <summary>TrackBigboom0x3bccee4: frame tracking, length/gap filtering, native ranking and track suppression.</summary>
public static class MobileApeiTrackPostprocessor
{
    public static MobileApeiTemporalTrack[] Build(MobileApeiTemporalPreparationResult prepared, double videoFps,
        int sampleFps, double durationSeconds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(prepared);
        if (sampleFps <= 0) throw new ArgumentOutOfRangeException(nameof(sampleFps));
        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0 || durationSeconds / 120 > int.MaxValue / (double)(2L * sampleFps))
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        var tracker = new MobileApeiFovByteTracker(videoFps, prepared.TrackerConfig);
        var tracks = new SortedDictionary<int, List<MobileApeiTrackedView>>();
        foreach (var frame in prepared.Frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var track in tracker.Update(frame.Candidates, frame.FrameIndex))
            {
                var candidate = frame.Candidates[track.DetectionIndex];
                var attributes = MobileApeiOneShotCandidatePreprocessor.PrepareAttributes(candidate);
                // The native TBB extraction inserts a -1 sentinel when no positive attribute exists.
                if (attributes.Indices.Length == 0) attributes = new([-1], [-1]);
                // SingleObjectTrack sorts its attribute values in descending order
                // independently of the retained original attribute-index vector.
                double[] sortedValues = attributes.Values.OrderDescending().ToArray();
                if (!tracks.TryGetValue(track.Id, out var views)) tracks.Add(track.Id, views = []);
                views.Add(new(frame.FrameIndex, frame.OriginalSlots[track.DetectionIndex], track.Score, track.ViewScore,
                    MobileApeiViewKindClassifier.IsAsteroid(track.Sfovs, prepared.Portrait), track.Sfovs.ToArray(),
                    attributes.Indices, sortedValues));
            }
        }
        int minimumSamples = Math.Max(2, checked(2 * Math.Max(1, (int)(durationSeconds / 60 * .5)) * sampleFps));
        int maxGap = checked((int)Math.Round(videoFps, MidpointRounding.AwayFromZero) * (1 + prepared.TrackerConfig.MaxLostTimeInSecond));
        var accepted = tracks.Where(entry => entry.Value.Count > minimumSamples &&
            entry.Value.Zip(entry.Value.Skip(1)).All(pair => pair.Second.FrameIndex - pair.First.FrameIndex <= maxGap))
            .Select(entry => new MobileApeiTemporalTrack(entry.Key, entry.Value.ToArray())).ToArray();
        return Suppress(Rank(accepted), .5);
    }

    public static MobileApeiTemporalTrack[] Rank(IReadOnlyList<MobileApeiTemporalTrack> tracks)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var keys = tracks.Select(track => (Score:NativeRound6(Average(track.Views, false)),
            Count:track.Views.Length, View:NativeRound6(Average(track.Views, true)))).ToArray();
        // The native comparator is lexicographic. Compressing equivalent keys to
        // integer ranks preserves both comparator outcomes and libc++ tie ordering.
        var ranks = keys.Distinct().Order().Select((key, index) => (key, index)).ToDictionary(pair => pair.key, pair => pair.index);
        return MobileApeiNativeSort.DescendingIndices(keys.Select(key => (double)ranks[key]).ToArray())
            .Select(index => tracks[index]).ToArray();
    }

    public static MobileApeiTemporalTrack[] Suppress(IReadOnlyList<MobileApeiTemporalTrack> orderedTracks, double threshold)
    {
        ArgumentNullException.ThrowIfNull(orderedTracks);
        var keep = Enumerable.Repeat(true, orderedTracks.Count).ToArray();
        for (int i = 0; i < orderedTracks.Count; i++)
        {
            if (!keep[i]) continue;
            for (int j = i + 1; j < orderedTracks.Count; j++)
                if (keep[j] && SequenceSimilarity(orderedTracks[i].Views, orderedTracks[j].Views) >= threshold) keep[j] = false;
        }
        return orderedTracks.Where((_, index) => keep[index]).ToArray();
    }

    /// <summary>TrackIous0x3bcae38 mode "seq", diagonal panorama similarities at shared frame IDs.</summary>
    public static double SequenceSimilarity(IReadOnlyList<MobileApeiTrackedView> first, IReadOnlyList<MobileApeiTrackedView> second)
    {
        var firstFrames = first.Select(view => view.FrameIndex).ToHashSet();
        var secondFrames = second.Select(view => view.FrameIndex).ToHashSet();
        var a = first.Where(view => secondFrames.Contains(view.FrameIndex)).ToArray();
        var b = second.Where(view => firstFrames.Contains(view.FrameIndex)).ToArray();
        int count = Math.Min(a.Length, b.Length);
        if (count == 0) return 0;
        int asteroidA = a.Count(view => MobileApeiViewKindClassifier.IsAsteroid(view.Sfovs));
        int asteroidB = b.Count(view => MobileApeiViewKindClassifier.IsAsteroid(view.Sfovs));
        var similarities = new double[count];
        for (int i = 0; i < count; i++)
            similarities[i] = MobileApeiPanoSimilarity.Compare(a[i].Sfovs, b[i].Sfovs, false, .5);
        int identical = similarities.Count(value => value > .99000001);
        if ((ulong)identical > (ulong)(float)((float)count * .9) || asteroidA >= 1 && asteroidA == asteroidB) return 1;
        if (asteroidA >= 1 && asteroidB == 0 || asteroidA == 0 && asteroidB > 0) return 0;
        var filtered = similarities.Where(value => value <= .99000001).ToArray();
        if (filtered.Length == 0) filtered = similarities;
        // Native accumulates into float32 after each double addition, then divides
        // in double. A double-only average changes suppression near its threshold.
        float sum = 0;
        foreach (double value in filtered) sum = (float)(sum + value);
        return (double)sum / filtered.Length;
    }

    // Android BankersRound0x3b2a4b4 has a literal negative epsilon and a special
    // [0.499999,0.5] scaled interval. Math.Round(value,6) is not equivalent.
    public static double NativeRound6(double value)
    {
        const double scale = 1_000_000;
        double scaled = scale * value, rounded = 1;
        if (scaled < .499999 || scaled > .5)
        {
            rounded = Math.Round((value - .000001) * scale, MidpointRounding.AwayFromZero);
            if (rounded / scale - value == .5 / scale)
            {
                double halfFloor = Math.Floor(scaled) * .5;
                if (Math.Floor(halfFloor) != halfFloor) rounded -= 1;
            }
        }
        return rounded / scale;
    }

    private static double Average(MobileApeiTrackedView[] views, bool viewScore)
    {
        double sum = 0;
        foreach (var view in views) sum += viewScore ? view.ViewScore : view.Score;
        return sum / views.Length;
    }
}
