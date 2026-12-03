namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameTargetPlanningResult(MobileAutoFrameSourcePools Pools,IReadOnlyDictionary<int,MobilePanoMainProposal> Generated);
public static class MobileAutoFrameTargetPlanning
{
    public static MobileAutoFrameTargetPlanningResult Run(MobileAutoFrameSourcePools pools,MobilePanoFilterShotCoreResult raw,
        bool fixedChoices=false,Func<uint>? entropy=null,Action<int,int>? progress=null,CancellationToken cancellationToken=default)
    {
        // Original Montage invokes MultiTargets only for ordinary primary;
        // the separate APEI vectors pass through this stage unchanged.
        var forward=raw.Primary.TryGetValue("forward_orient",out var shots)&&shots.Count>0?shots[0].Proposal:
            new MobilePanoMainProposal(-3,1280,640,30);
        var runner=new MobileAutoFrameMultiTargets(forward,fixedChoices,entropy);
        var merged=runner.Merge(pools.Primary,progress,cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var primary=runner.SetForwardToTarget(merged,raw);
        return new(new(MobilePanoFilterProjectSort.Time(primary),MobilePanoFilterProjectSort.Time(pools.PrimaryApei),
            MobilePanoFilterProjectSort.Time(pools.Secondary),MobilePanoFilterProjectSort.Time(pools.SecondaryApei)),runner.Generated);
    }
}
