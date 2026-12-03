namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiOneShotView(int FrameIndex, double[] Geometry, bool IsAsteroid,
    double Weight, int[] AttributeIndices, float Confidence, int DetectionIndex, double[] AttributeValues);
public sealed record MobileApeiOneShotViewTrack(int Id, MobileApeiOneShotView[] Views);
public sealed record MobileApeiOneShotAspectViews(int Aspect, MobileApeiOneShotViewTrack[] Tracks);

/// <summary>Original SmoothResutl2OneShotResult45a103c. Merges selected tracks into the aspect map;
/// duplicate input IDs use the first value, as in the original temporary ordered map.</summary>
public static class MobileApeiSmoothToOneShotConverter
{
    public static MobileApeiOneShotAspectViews[] Convert(IReadOnlyList<MobileApeiSmoothTrack> tracks,
        int aspect, bool includeSecondary, int platform,
        IReadOnlyList<MobileApeiOneShotAspectViews>? existing = null)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        // The original returns status 900 on an empty track vector. Do not manufacture a successful result.
        if (tracks.Count == 0) throw new ArgumentException("SmoothResult2OneShotResult requires a nonempty track vector (native status 900).", nameof(tracks));
        var result = new SortedDictionary<int, SortedDictionary<int, MobileApeiOneShotView[]>>();
        if (existing is not null)
            foreach (var item in existing)
                result[item.Aspect] = new(item.Tracks.ToDictionary(t => t.Id, t => t.Views.Select(Clone).ToArray()));
        var selected = new HashSet<int>();
        foreach (var track in tracks)
        {
            if (track.Id != 0 && !(includeSecondary && track.Id == -1)) continue;
            if (!selected.Add(track.Id)) continue;
            var views = track.Views.Select(view =>
            {
                if (view.Sfovs.Length != 6) throw new ArgumentException("OneShot views require six geometry components.", nameof(tracks));
                double weight = platform switch { 0 => view.Score * view.ViewScore, 1 => view.ViewScore, _ => 0 };
                return new MobileApeiOneShotView(view.FrameIndex, (double[])view.Sfovs.Clone(), view.IsAsteroid,
                    weight, (int[])view.AttributeIndices.Clone(), (float)view.Score, view.DetectionIndex, []);
            }).ToArray();
            if (!result.TryGetValue(aspect, out var target)) result[aspect] = target = new();
            target[track.Id] = views;
        }
        return result.Select(a => new MobileApeiOneShotAspectViews(a.Key,
            a.Value.Select(t => new MobileApeiOneShotViewTrack(t.Key, t.Value)).ToArray())).ToArray();
    }

    private static MobileApeiOneShotView Clone(MobileApeiOneShotView v) => v with
    {
        Geometry = (double[])v.Geometry.Clone(), AttributeIndices = (int[])v.AttributeIndices.Clone(),
        AttributeValues = (double[])v.AttributeValues.Clone()
    };
}

