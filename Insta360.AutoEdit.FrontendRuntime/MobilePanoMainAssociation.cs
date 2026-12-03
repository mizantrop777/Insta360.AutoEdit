namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoMainDetectionMatch(int TrackIndex,float Overlap,bool Valid);
public sealed record MobilePanoMainAssociationCache(IReadOnlyList<int> TrackBestDetections,IReadOnlyList<MobilePanoMainDetectionMatch> DetectionBestTracks);

/// <summary>Original TopObjectsTracker::GetDetPpsCache mutual winner cache.
/// Preserve traversal and strict comparisons; this is not a global assignment solver.</summary>
public static class MobilePanoMainAssociation
{
    public static MobilePanoMainAssociationCache Build(IReadOnlyList<MobilePanoMainProposal> tracks,
        IReadOnlyList<MobilePanoMainTrackerObject> detections,int sourceWidth,int sourceHeight,float minimumOverlap=.3f)
    {
        int[] best=Enumerable.Repeat(-1,tracks.Count).ToArray();
        var winners=Enumerable.Range(0,detections.Count).Select(_=>new MobilePanoMainDetectionMatch(0,0,false)).ToArray();
        for (int i=0;i<tracks.Count;i++)
        {
            var track=tracks[i];if (!track.IsActive) break;
            track.MatchDetectionId=-1;
            if (track.Positions.Count==0) throw new InvalidDataException("Active native proposal requires a last position.");
            var a=track.Positions[^1].Box;float runningBest=0;
            for (int d=0;d<detections.Count;d++)
            {
                var b=detections[d].Box;
                float overlap=MobilePanoMainGeometry.Overlap(new(0,0,a.X,a.Y,a.Width,a.Height),new(0,0,b.X,b.Y,b.Width,b.Height),sourceWidth,sourceHeight);
                if (!(minimumOverlap<overlap && overlap>runningBest)) continue;
                best[i]=d;runningBest=overlap;
                if (!winners[d].Valid || overlap>winners[d].Overlap) winners[d]=new(i,overlap,true);
            }
        }
        return new(Array.AsReadOnly(best),Array.AsReadOnly(winners));
    }
}

