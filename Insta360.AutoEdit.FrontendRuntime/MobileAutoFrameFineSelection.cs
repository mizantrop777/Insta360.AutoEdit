namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original SelectClips no-APEI route: add only secondary candidates
/// with no temporal overlap with any primary, then time-sort the combined pool.</summary>
public static class MobileAutoFrameFineSelection
{
    private static bool Overlap(MobilePanoFilterShot a,MobilePanoFilterShot b)=>
        Math.Max(a.Proposal.Positions[0].FrameIndex,b.Proposal.Positions[0].FrameIndex)<Math.Min(a.Proposal.Positions[^1].FrameIndex,b.Proposal.Positions[^1].FrameIndex);
    public static MobileAutoFrameSourcePools SelectWithoutApei(MobileAutoFrameSourcePools pools)
    {
        if(pools.PrimaryApei.Count>0||pools.SecondaryApei.Count>0)throw new InvalidDataException("APEI SelectClips requires associated-category precedence rules.");
        return Select(pools);
    }
    /// <summary>Whole SelectClips4b0fbf0 and HandleShots4b1065c. The APEI
    /// associated category and fixed replaceable categories decide precedence;
    /// priorities are not used in this particular stage.</summary>
    public static MobileAutoFrameSourcePools Select(MobileAutoFrameSourcePools pools)
    {
        static MobilePanoFilterShot Copy(MobilePanoFilterShot s)=>s with{Proposal=s.Proposal.Copy()};
        static (IReadOnlyList<MobilePanoFilterShot> Ordinary,IReadOnlyList<MobilePanoFilterShot> Apei) Handle(
            IReadOnlyList<MobilePanoFilterShot> ordinary,IReadOnlyList<MobilePanoFilterShot> apei)
        {
            var removedOrdinary=new bool[ordinary.Count];var removedApei=new bool[apei.Count];
            for(int a=0;a<apei.Count;a++)for(int n=0;n<ordinary.Count;n++)
            {
                if(!Overlap(apei[a],ordinary[n]))continue;
                if(apei[a].AssociatedCategory==ordinary[n].Category ||
                    ordinary[n].Category is "hero" or "cutted_forward" or "main_role_and_partners")
                    removedOrdinary[n]=true;
                else removedApei[a]=true;
            }
            return(ordinary.Where((_,i)=>!removedOrdinary[i]).Select(Copy).ToArray(),
                apei.Where((_,i)=>!removedApei[i]).Select(Copy).ToArray());
        }
        var primary=Handle(pools.Primary,pools.PrimaryApei);
        var secondary=Handle(pools.Secondary,pools.SecondaryApei);
        var blockers=primary.Apei.Concat(primary.Ordinary).ToArray();
        var ordinary=primary.Ordinary.Concat(secondary.Ordinary.Where(s=>!blockers.Any(p=>Overlap(p,s)))).Select(Copy).ToArray();
        var apei=primary.Apei.Concat(secondary.Apei.Where(s=>!blockers.Any(p=>Overlap(p,s)))).Select(Copy).ToArray();
        return pools with{Primary=MobilePanoFilterProjectSort.Time(ordinary),PrimaryApei=MobilePanoFilterProjectSort.Time(apei)};
    }
}
