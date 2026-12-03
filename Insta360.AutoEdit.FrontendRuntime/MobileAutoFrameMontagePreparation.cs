namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameMontageCandidates(MobileAutoFrameSourcePools Sources,MobileAutoFrameSourcePools Cut)
{
    public int Status {get;init;}
}
/// <summary>Java pick/unpick policy then native Montage source pools, time order,
/// priority promotion and CutShots. Stops before motion/transition/music planning.</summary>
public static class MobileAutoFrameMontagePreparation
{
    private static readonly HashSet<string> Special=["hero","doing_highlight","baby_kid","baby_kid_interaction","animal","animal_interaction","special_building","landscape"];
    public static void UpgradePriorities(IReadOnlyList<MobilePanoFilterShot> shots,string activity)
    {
        foreach(var shot in shots)
        {
            string category=shot.Category.Contains("apei",StringComparison.Ordinal)?shot.AssociatedCategory:shot.Category;
            if(!Special.Contains(category)||shot.Priority>=2)continue;
            if(category=="hero"&&activity is "animal" or "diving" or "travel")continue;
            shot.Priority=category=="doing_highlight"&&activity is not ("animal" or "diving" or "travel")?3:2;
        }
    }
    public static MobileAutoFrameMontageCandidates Prepare(MobilePanoFilterShotCoreResult raw,string activity,
        IReadOnlySet<int> selectedIds,bool firstCut,bool onChest,CancellationToken cancellationToken=default)
    {
        foreach(var shot in raw.Secondary.Values.SelectMany(s=>s))shot.UnPick();
        foreach(var shot in raw.Primary.Values.SelectMany(s=>s))
        {if(selectedIds.Contains(shot.Id))shot.Pick();else shot.UnPick();}
        var source=MobileAutoFrameSourceSelector.Select(raw,firstCut,onChest);
        // Original Montage returns357 immediately when all four source vectors
        // are empty, before upgrading/cutting/motion/FineShots.
        if(source.Primary.Count+source.PrimaryApei.Count+source.Secondary.Count+source.SecondaryApei.Count==0)
            return new(source,source){Status=357};
        IReadOnlyList<MobilePanoFilterShot> SortAndUpgrade(IReadOnlyList<MobilePanoFilterShot> pool)
        {
            var ordered=MobilePanoFilterProjectSort.Time(pool);UpgradePriorities(ordered,activity);return ordered;
        }
        source=new(SortAndUpgrade(source.Primary),SortAndUpgrade(source.PrimaryApei),SortAndUpgrade(source.Secondary),SortAndUpgrade(source.SecondaryApei));
        IReadOnlyList<MobilePanoFilterShot> Cut(IReadOnlyList<MobilePanoFilterShot> pool)
        {cancellationToken.ThrowIfCancellationRequested();return MobileAutoFrameShotCutter.Cut(pool,raw,activity,firstCut,activity=="riding");}
        var cut=new MobileAutoFrameSourcePools(Cut(source.Primary),Cut(source.PrimaryApei),Cut(source.Secondary),Cut(source.SecondaryApei));
        return new(source,cut);
    }
}
