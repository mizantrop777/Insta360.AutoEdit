namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoMainKeyframeMatches(IReadOnlyList<bool> ConsumedDetections,IReadOnlyList<int> PopIndices);

/// <summary>Original GetPopTrackIdx parent control. Image/model work is supplied
/// by the owned tracker and current deduper; no association heuristic is inserted.</summary>
public static class MobilePanoMainKeyframeMatching
{
    public static MobilePanoMainKeyframeMatches Process(MobilePanoMainTrackPool pool,
        IReadOnlyList<MobilePanoMainTrackerObject> detections,MobilePanoMainAssociationCache cache,
        int sourceFrameIndex,bool sourceFlag,Func<int,long,MobilePanoMainCropBox,int> initialize,
        Func<int,MobilePanoMainPosition,int> track,Func<MobilePanoMainCropBox,IReadOnlyList<float>> feature,
        float sourceScale=.5f,int maximumDecayCount=5)
    {
        bool[] consumed=new bool[detections.Count];var pop=new List<int>();
        for (int i=0;i<pool.Slots.Count;i++)
        {
            var slot=pool.Slots[i];var proposal=slot.Proposal;if (!proposal.IsActive) break;
            int d=cache.TrackBestDetections[i];
            if (d!=-1 && cache.DetectionBestTracks[d].Valid && cache.DetectionBestTracks[d].TrackIndex==i)
            {
                var detection=detections[d];proposal.MatchDetectionId=detection.FrameDetectionId;consumed[d]=true;proposal.DecayCount=0;
                if (detection.WeightItems.TryGetValue(4,out float cfo)) proposal.CfoStatus=(int)cfo;
                var b=detection.Box;
                var scaled=new MobilePanoMainCropBox(b.X*sourceScale,b.Y*sourceScale,b.Width*sourceScale,b.Height*sourceScale);
                var rounded=new MobilePanoMainCropBox(Math.Round(scaled.X,MidpointRounding.AwayFromZero),Math.Round(scaled.Y,MidpointRounding.AwayFromZero),Math.Round(scaled.Width,MidpointRounding.AwayFromZero),Math.Round(scaled.Height,MidpointRounding.AwayFromZero));
                if (initialize(slot.TrackerSlot,unchecked(sourceFrameIndex*33),rounded)!=0) {proposal.StopStatus=2;pop.Add(i);continue;}
                proposal.Append(sourceFrameIndex,b,detection.DisplayName,detection.Weight,detection.WeightItems,sourceFlag,feature(scaled));
            }
            else
            {
                proposal.DecayCount++;
                if (proposal.DecayCount>maximumDecayCount) {proposal.StopStatus=9;pop.Add(i);continue;}
                var decayed=MobilePanoMainPositionDecay.Apply(proposal.Positions[^1],proposal.UnmatchedWeightDecay);
                int status=track(i,decayed);
                if (status!=0) {proposal.StopStatus=status;pop.Add(i);}
            }
        }
        return new(Array.AsReadOnly(consumed),pop.AsReadOnly());
    }
}
