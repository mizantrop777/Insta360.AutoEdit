namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFineCandidates(MobileAutoFrameSourcePools Pools,IReadOnlyList<MobilePanoFilterShot> Forward);
/// <summary>Original FineShots Plan prefix: four margin cuts, four Forward
/// detach calls, sort Forward, five ProcessShiftPickPrior calls. Final selection,
/// story/opening/ending and duration planning follow this boundary.</summary>
public static class MobileAutoFrameFinePreparation
{
    public static MobileAutoFrameFineCandidates Prepare(MobileAutoFrameSourcePools pools,MobilePanoFilterShotCoreResult raw,
        IReadOnlyDictionary<int,MobilePanoMainProposal> originalProposals,string activity,bool onChest,CancellationToken cancellationToken=default)
    {
        originalProposals.TryGetValue(-3,out var forward);
        var margins=MobileAutoFrameFineMargins.CutPools(pools,forward);
        cancellationToken.ThrowIfCancellationRequested();
        var split=MobileAutoFrameFineForward.DetachPools(margins,raw,activity,onChest);
        IReadOnlyList<MobilePanoFilterShot> Shift(IReadOnlyList<MobilePanoFilterShot> source)
        {cancellationToken.ThrowIfCancellationRequested();return MobileAutoFrameFinePriorities.Shift(source,30).Selected;}
        return new(new(Shift(split.Pools.Primary),Shift(split.Pools.PrimaryApei),Shift(split.Pools.Secondary),Shift(split.Pools.SecondaryApei)),Shift(split.Forward));
    }
}
