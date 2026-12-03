namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameMotionPools(MobileAutoFrameSourcePools Pools,bool KeepStaticFallback);
/// <summary>Original IsShotMotional, synchronous Forward range and riding
/// PickMotionalShots. Four or fewer moving shots retain static alternatives.</summary>
public static class MobileAutoFrameMotionSelector
{
    public static bool IsMotional(MobilePanoMainProposal forward,MobilePanoMainProposal target)
    {
        if(forward.Positions.Count==0||target.Positions.Count==0)return false;
        int first=forward.Positions[0].FrameIndex,begin=target.Positions[0].FrameIndex,end=target.Positions[^1].FrameIndex;
        if(begin<first||end>forward.Positions[^1].FrameIndex)return false;
        // Native intentionally uses frame differences as position offsets.
        var cut=MobileAutoFrameProposalCuts.CopyIndices(forward,begin-first,end-first).Proposal;
        if(cut.Positions.Count==0)return false;
        int positive=cut.Positions.Count(p=>p.Weights.TryGetValue(7,out float value)&&value>0);
        return (float)positive/cut.Positions.Count>=.8f;
    }
    public static MobileAutoFrameMotionPools Select(MobileAutoFrameSourcePools input,MobilePanoFilterShotCoreResult raw,string activity)
    {
        if(activity!="riding")return new(input,false);
        if(!raw.Primary.TryGetValue("forward_orient",out var forwards))throw new InvalidDataException("Motion routing requires original Forward category.");
        if(forwards.Count==0)return new(input,false);
        var forward=forwards[0].Proposal;int moving=0;
        IReadOnlyList<MobilePanoFilterShot> Filter(IReadOnlyList<MobilePanoFilterShot> pool)
        {
            var output=new List<MobilePanoFilterShot>();
            foreach(var shot in pool)
            {
                if(IsMotional(forward,shot.Proposal)){moving++;output.Add(shot with{Proposal=shot.Proposal.Copy()});}
                else shot.IsStatic=true;
            }
            return output.AsReadOnly();
        }
        var filtered=new MobileAutoFrameSourcePools(Filter(input.Primary),Filter(input.PrimaryApei),Filter(input.Secondary),Filter(input.SecondaryApei));
        return moving>4?new(filtered,false):new(input,true);
    }
    public static MobileAutoFrameMotionPools Refine(MobileAutoFrameSourcePools input,MobilePanoFilterShotCoreResult raw,string activity)
    {
        var result=Select(input,raw,activity);
        var pools=new MobileAutoFrameSourcePools(MobilePanoFilterProjectSort.Time(result.Pools.Primary),MobilePanoFilterProjectSort.Time(result.Pools.PrimaryApei),
            MobilePanoFilterProjectSort.Time(result.Pools.Secondary),MobilePanoFilterProjectSort.Time(result.Pools.SecondaryApei));
        if(activity=="riding")pools=pools with{Primary=MobileAutoFrameSouthPoleFilter.Remove(pools.Primary),Secondary=MobileAutoFrameSouthPoleFilter.Remove(pools.Secondary)};
        return result with{Pools=pools};
    }
}
