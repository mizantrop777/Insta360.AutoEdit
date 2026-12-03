namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Original 45f09fc/45f2500 priority: score descending, then track and first sample ascending.
/// Equal tuples retain the libc++ sort permutation, including different end samples.</summary>
public static class MobileApeiViewGraphPriority
{
    public static MobileApeiTrajectorySection[] Sort(IReadOnlyList<MobileApeiTrajectorySection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        if(sections.Any(s=>!double.IsFinite(s.Score)))throw new ArgumentException("Section priority requires finite scores.",nameof(sections));
        var ranks=sections.Select(s=>(s.Score,s.TrackId,s.First)).Distinct()
            .OrderByDescending(s=>s.Score).ThenBy(s=>s.TrackId).ThenBy(s=>s.First)
            .Select((key,index)=>(key,index)).ToDictionary(s=>s.key,s=>s.index);
        return MobileApeiNativeSort.DescendingIndices(sections.Select(s=>-(double)ranks[(s.Score,s.TrackId,s.First)]).ToArray())
            .Select(i=>sections[i]).ToArray();
    }
}
