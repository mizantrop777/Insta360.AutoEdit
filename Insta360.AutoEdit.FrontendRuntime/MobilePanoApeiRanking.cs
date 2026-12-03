using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoApeiRankedShots(IReadOnlyList<MobilePanoFilterShot> Primary,IReadOnlyList<MobilePanoFilterShot> Secondary);
/// <summary>ProcessAPEI descending GetAvgWeight(key8) sort and top-three split.
/// Key8 uses the scalar position Weight, not dictionary entry8. This does not
/// implement the preceding association predicates or subsequent deduplication.</summary>
public static class MobilePanoApeiRanking
{
    public static MobilePanoApeiRankedShots SplitTopThree(IReadOnlyList<MobilePanoFilterShot> shots)
    {
        var scores=shots.Select(shot=>(double)MobilePanoFilterDeduplicator.AverageScore(shot.Proposal)).ToArray();
        var order=MobileApeiNativeSort.DescendingIndices(scores);
        // Native shared_ptr buckets retain shot and proposal identity.
        return new(Array.AsReadOnly(order.Take(3).Select(i=>shots[i]).ToArray()),
            Array.AsReadOnly(order.Skip(3).Select(i=>shots[i]).ToArray()));
    }
}
