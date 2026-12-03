using Insta360.AutoEdit.MobileCompat.AutoFrame;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>PanoAEFilter.RunFilter47d4e8c view/range expansion before View2APEIResult.
/// The denominator is OneShotConfig.video_fps (from PB VideoInfo.video_fps), not model sample_fps.</summary>
public static class MobilePanoApeiSourceFrameExpansion
{
    /// <summary>Original View2APEIResult requires primary group(track.Id), even when empty;
    /// optional low-score ranges are group(track.Id+2). Unrelated groups must not be broadcast.</summary>
    public static IReadOnlyList<MobilePanoApeiExpandedTrack> ExpandForFilter(
        IReadOnlyList<MobilePanoApeiExpandedTrack> backendTracks,
        IReadOnlyDictionary<int, IReadOnlyList<MobilePanoApeiFrameRange>> intervalGroups,
        int sourceFramesPerSecond, int backendFramesPerSecond)
    {
        ArgumentNullException.ThrowIfNull(backendTracks);
        ArgumentNullException.ThrowIfNull(intervalGroups);
        var associated = new List<MobilePanoApeiExpandedTrack>();
        foreach (var track in backendTracks)
        {
            if (!intervalGroups.TryGetValue(track.Id, out var primary)) continue;
            intervalGroups.TryGetValue(unchecked(track.Id + 2), out var secondary);
            associated.Add(track with { PrimaryRanges = primary, SecondaryRanges = secondary ?? [] });
        }
        return Expand(associated, sourceFramesPerSecond, backendFramesPerSecond);
    }

    public static IReadOnlyList<MobilePanoApeiExpandedTrack> Expand(
        IReadOnlyList<MobilePanoApeiExpandedTrack> backendTracks, int sourceFramesPerSecond, int backendFramesPerSecond)
    {
        ArgumentNullException.ThrowIfNull(backendTracks);
        if (sourceFramesPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(sourceFramesPerSecond));
        if (backendFramesPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(backendFramesPerSecond));
        // Both rates originate in integer VideoInfo fields. Preserve the original float/GetPython3Round
        // conversion of OneShotConfig.video_fps; model sample_fps is a separate field.
        int backendRate = MobilePanoViewTransformer.OriginalRound((float)backendFramesPerSecond);
        int factor = sourceFramesPerSecond / backendRate;
        if (factor < 2) return backendTracks.ToArray();
        return backendTracks.Select(track => {
            var views = new MobilePanoApeiExpandedView[checked(track.Views.Count * factor)];
            for (int i = 0; i < views.Length; i++)
            {
                var view = track.Views[i / factor];
                views[i] = view with { FrameIndex = i, Geometry = view.Geometry.ToArray(),
                    AttributeIndices = view.AttributeIndices.ToArray() };
            }
            MobilePanoApeiFrameRange[] Ranges(IReadOnlyList<MobilePanoApeiFrameRange> ranges) =>
                ranges.Select(range => new MobilePanoApeiFrameRange(unchecked(range.First * factor),
                    unchecked(range.Last * factor + factor - 1))).ToArray();
            return track with { Views = views, PrimaryRanges = Ranges(track.PrimaryRanges),
                SecondaryRanges = Ranges(track.SecondaryRanges) };
        }).ToArray();
    }
}
