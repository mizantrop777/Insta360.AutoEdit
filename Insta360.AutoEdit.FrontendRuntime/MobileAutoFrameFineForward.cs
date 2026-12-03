namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFineForwardSplit(IReadOnlyList<MobilePanoFilterShot> Remaining,IReadOnlyList<MobilePanoFilterShot> Forward);
public sealed record MobileAutoFrameFineForwardPools(MobileAutoFrameSourcePools Pools,IReadOnlyList<MobilePanoFilterShot> Forward);
/// <summary>Both original FineShots DetachForward overloads. An unusable
/// Forward candidate is removed, not restored to the ordinary candidate pool.</summary>
public static class MobileAutoFrameFineForward
{
    private static bool Usable(MobilePanoMainProposal proposal,bool riding)
    {
        // Native FCMP followed by MI/PL treats the two 0/0 ratios as accepted.
        // Whole Plan controls include failed synchronous cuts with empty output.
        if(proposal.Positions.Count==0)return true;
        float Ratio(int key)=>(float)proposal.Positions.Count(p=>p.Weights.TryGetValue(key,out float value)&&Math.Abs((double)value)>.000001)/proposal.Positions.Count;
        return Ratio(6)>=(riding?.5f:.3f)&&Ratio(7)>=.8f;
    }
    public static MobileAutoFrameFineForwardSplit Detach(IReadOnlyList<MobilePanoFilterShot> shots,bool riding,bool onChest,MobilePanoFilterShot? reference)
    {
        var remaining=new List<MobilePanoFilterShot>();var detached=new List<MobilePanoFilterShot>();
        foreach(var shot in shots)
        {
            bool accept;
            if(shot.AssociatedCategory=="forward_orient")
            {
                accept=!riding||onChest;
                if(!accept&&reference is {Id:not -1})
                {
                    var source=reference.Proposal;var target=shot.Proposal;
                    // Original caller ignores synchronous-cut failure, then tests
                    // its default empty proposal (which native usability accepts).
                    accept=true;
                    if(source.Positions.Count>0&&target.Positions.Count>0&&target.Positions[0].FrameIndex>=source.Positions[0].FrameIndex&&target.Positions[^1].FrameIndex<=source.Positions[^1].FrameIndex)
                    {
                        int start=source.Positions[0].FrameIndex;
                        var cut=MobileAutoFrameProposalCuts.CopyIndices(source,target.Positions[0].FrameIndex-start,target.Positions[^1].FrameIndex-start);
                        accept=Usable(cut.Proposal,riding);
                    }
                }
            }
            else if(shot.Category=="cutted_forward")accept=onChest||Usable(shot.Proposal,riding);
            else {remaining.Add(shot with{Proposal=shot.Proposal.Copy()});continue;}
            if(accept)detached.Add(shot with{Proposal=shot.Proposal.Copy()});
        }
        return new(remaining.AsReadOnly(),detached.AsReadOnly());
    }
    public static MobileAutoFrameFineForwardPools DetachPools(MobileAutoFrameSourcePools pools,MobilePanoFilterShotCoreResult raw,string activity,bool onChest)
    {
        var all=new List<MobilePanoFilterShot>();
        var reference=raw.Primary.TryGetValue("forward_orient",out var values)&&values.Count>0?values[0]:null;
        IReadOnlyList<MobilePanoFilterShot> Part(IReadOnlyList<MobilePanoFilterShot> source)
        {var split=Detach(source,activity=="riding",onChest,reference);all.AddRange(split.Forward);return split.Remaining;}
        var remaining=new MobileAutoFrameSourcePools(Part(pools.Primary),Part(pools.PrimaryApei),Part(pools.Secondary),Part(pools.SecondaryApei));
        return new(remaining,MobilePanoFilterProjectSort.Time(all));
    }
}
