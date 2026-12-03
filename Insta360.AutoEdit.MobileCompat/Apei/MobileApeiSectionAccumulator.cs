namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiSectionChunks(MobileApeiSmoothTrack[] Zero, MobileApeiSmoothTrack[] Secondary);

/// <summary>Raw-section append closure4649cf8: retain all zero/secondary chunks of the selected aspect,
/// including duplicates and empty vectors. Other IDs are ignored.</summary>
public static class MobileApeiSectionAccumulator
{
    public static MobileApeiSectionChunks Append(MobileApeiSectionChunks current,
        IReadOnlyDictionary<int, IReadOnlyList<MobileApeiSmoothTrack>> sections, int aspect)
    {
        var zero = current.Zero.Select(Clone).ToList();
        var secondary = current.Secondary.Select(Clone).ToList();
        if (sections.TryGetValue(aspect, out var tracks))
            foreach (var track in tracks)
                if (track.Id == 0) zero.Add(Clone(track));
                else if (track.Id == -1) secondary.Add(Clone(track));
        return new(zero.ToArray(), secondary.ToArray());
    }

    private static MobileApeiSmoothTrack Clone(MobileApeiSmoothTrack track) => new(track.Id,
        track.Views.Select(v => v with { Sfovs = (double[])v.Sfovs.Clone(), AttributeIndices = (int[])v.AttributeIndices.Clone() }).ToArray());
}
