namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original UpdateKeyFrame orchestration after detector ordering: match,
/// save incremental output, remove failed slots in reverse, sort, insert unmatched
/// observations using the last physical tracker, and save again.</summary>
public static class MobilePanoMainKeyframeUpdate
{
    public static void Process(MobilePanoMainTrackPool pool,IReadOnlyList<MobilePanoMainTrackerObject> detections,
        int sourceFrameIndex,bool sourceFlag,Func<int,long,MobilePanoMainCropBox,int> initialize,
        Func<int,MobilePanoMainPosition,int> track,Func<MobilePanoMainCropBox,IReadOnlyList<float>> feature,
        Func<MobilePanoMainTrackerObject,int,MobilePanoMainProposal> createProposal,
        int sourceWidth=1280,int sourceHeight=640,float sourceScale=.5f)
    {
        var cache=MobilePanoMainAssociation.Build(pool.Slots.Select(s=>s.Proposal).ToArray(),detections,sourceWidth,sourceHeight);
        var matches=MobilePanoMainKeyframeMatching.Process(pool,detections,cache,sourceFrameIndex,sourceFlag,initialize,track,feature,sourceScale);
        pool.SaveCurrent(sourceWidth,sourceHeight);
        foreach (int index in matches.PopIndices.Reverse()) pool.Pop(index);
        pool.Sort();
        for (int d=0;d<detections.Count;d++)
        {
            if (matches.ConsumedDetections[d]) continue;
            var detection=detections[d];var last=pool.Slots[^1];
            if (last.Proposal.IsActive && detection.Weight<last.Proposal.Positions[^1].Weight) break;
            int insert=-1;
            for (int i=0;i<pool.Slots.Count;i++)
            {
                var p=pool.Slots[i].Proposal;
                if (!p.IsActive) {insert=i;break;}
                if (p.Positions[^1].DisplayName.Contains("Camholder",StringComparison.Ordinal)) continue;
                if (detection.Weight>p.Positions[^1].Weight) {insert=i;break;}
            }
            if (insert<0) continue;
            int status=initialize(last.TrackerSlot,unchecked(sourceFrameIndex*33),ScaledRounded(detection.Box,sourceScale));
            if (status!=0)
            {
                if (!last.Proposal.IsActive || last.Proposal.Positions.Count==0) continue;
                int restored=initialize(last.TrackerSlot,unchecked(sourceFrameIndex*33),ScaledRounded(last.Proposal.Positions[^1].Box,sourceScale));
                if (restored==0) continue;
                var finished=last.Proposal.Copy();finished.StopStatus=1;pool.Collector.SaveFinished(finished);
                pool.ReplaceSlot(pool.Slots.Count-1,last with {Proposal=new(0,1280,640,0){IsActive=false}});
                continue;
            }
            if (last.Proposal.IsActive)
            {
                var finished=last.Proposal.Copy();finished.StopStatus=1;pool.Collector.SaveFinished(finished);
            }
            for (int i=pool.Slots.Count-1;i>insert;i--) pool.ReplaceSlot(i,pool.Slots[i-1]);
            pool.ReplaceSlot(insert,new(last.TrackerSlot,createProposal(detection,last.TrackerSlot)));
        }
        pool.SaveCurrent(sourceWidth,sourceHeight);
    }
    private static MobilePanoMainCropBox ScaledRounded(MobilePanoMainCropBox b,float scale)=>
        new(Math.Round(b.X*scale,MidpointRounding.AwayFromZero),Math.Round(b.Y*scale,MidpointRounding.AwayFromZero),Math.Round(b.Width*scale,MidpointRounding.AwayFromZero),Math.Round(b.Height*scale,MidpointRounding.AwayFromZero));
}
