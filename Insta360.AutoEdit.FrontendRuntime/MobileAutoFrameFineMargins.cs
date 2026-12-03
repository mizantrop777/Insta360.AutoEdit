namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FineShotsPlanner::CutMarginShots with default 4-second
/// margins. End is derived from raw Forward POSITION COUNT, not final frame ID.
/// Native cached Shot.Duration is retained when its proposal is trimmed.</summary>
public static class MobileAutoFrameFineMargins
{
    public static MobileAutoFrameSourcePools CutPools(MobileAutoFrameSourcePools pools,MobilePanoMainProposal? rawForward)=>new(
        Cut(pools.Primary,rawForward),Cut(pools.PrimaryApei,rawForward),Cut(pools.Secondary,rawForward),Cut(pools.SecondaryApei,rawForward));
    public static IReadOnlyList<MobilePanoFilterShot> Cut(IReadOnlyList<MobilePanoFilterShot> shots,MobilePanoMainProposal? rawForward)
    {
        float endSeconds=rawForward is {Positions.Count:>0}?(float)rawForward.Positions.Count/rawForward.FramesPerSecond-4f:1000000f;
        var working=shots.Select(s=>s with{Proposal=s.Proposal.Copy()}).ToArray();
        var result=new List<MobilePanoFilterShot>();
        foreach(var shot in working)
        {
            var p=shot.Proposal;
            if(shot.Priority==5){result.Add(shot);continue;}
            if(p.Positions.Count==0)throw new InvalidDataException("Fine-shot margins require a nonempty candidate.");
            int low=(int)(4f*p.FramesPerSecond),high=(int)(endSeconds*p.FramesPerSecond),begin=p.Positions[0].FrameIndex,last=p.Positions[^1].FrameIndex;
            if(last<=low||begin>=high)continue;
            if(low>begin||high<last)
            {
                if(p.ClipType is 2 or 3)continue;
                int cutBegin=low>begin?low-begin:0,cutEnd=high<last?p.Positions.Count+high-last:p.Positions.Count;
                MobileAutoFrameProposalCuts.CutIndicesInPlace(p,cutBegin,cutEnd);
            }
            if(MobilePanoFilterShotCore.Duration(p)>=3f)result.Add(shot);
        }
        // Native restores its (possibly already trimmed) input if every candidate was removed.
        return result.Count==0?Array.AsReadOnly(working):result.AsReadOnly();
    }
}
