namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiPeerSectionResult(MobileApeiInnerSection[] Kept, MobileApeiInnerSection[] Removed);

/// <summary>FrameGraph::PeerDedupSections0x3be5e6c. A strong overlapping section
/// can discard weak peers; any asteroid view protects its whole section.</summary>
public static class MobileApeiPeerSections
{
    public static MobileApeiPeerSectionResult Deduplicate(IReadOnlyList<MobileApeiInnerSection> sections,
        IReadOnlyList<MobileApeiSotTrack> tracks, IReadOnlyDictionary<int, double[]> rawViewScores,
        int sampleCount, double peakThreshold, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(rawViewScores);
        var trackMap = tracks.ToDictionary(track => track.Id);
        var kept = sections.ToList();
        var removed = new List<MobileApeiInnerSection>();
        for (int sample = 0; sample < sampleCount; sample++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var peers = kept.Where(section => section.StartSample <= sample && sample < section.EndSample &&
                (!trackMap.TryGetValue(section.TrackId, out var track) ||
                 !track.Views.Skip(section.StartSample).Take(section.EndSample - section.StartSample).Any(view => view.IsAsteroid))).ToArray();
            if (peers.Length < 2) continue;
            var peaks = peers.Select(section => rawViewScores[section.TrackId]
                .Skip(section.StartSample).Take(section.EndSample - section.StartSample).Max()).ToArray();
            int winner = Array.IndexOf(peaks, peaks.Max());
            var best = peers[winner];
            double sum = 0;
            for (int i = best.StartSample; i < best.EndSample; i++) sum += rawViewScores[best.TrackId][i];
            if (peakThreshold - peaks[winner] > .000001 || sum / (best.EndSample - best.StartSample) - 85 <= .000001) continue;
            for (int i = 0; i < peers.Length; i++)
                if (70 - peaks[i] > .000001)
                {
                    var section = peers[i];
                    removed.Add(section);
                    kept.RemoveAll(other => other.TrackId == section.TrackId &&
                        other.StartSample == section.StartSample && other.EndSample == section.EndSample);
                }
        }
        return new(kept.ToArray(), removed.ToArray());
    }
}
