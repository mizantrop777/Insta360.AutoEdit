using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original MapSort47f97c4: highlight substring selects range-first
/// lexicographic order; other categories compare first/last observed frames.
/// Equal-key ordering follows the original non-arithmetic libc++ introsort.</summary>
public static class MobilePanoFilterShotMapSort
{
    public static IReadOnlyList<MobilePanoFilterProposalInfo> Sort(string category,IReadOnlyList<MobilePanoFilterProposalInfo> values)
    {
        bool ranges=category.Contains("highlight",StringComparison.Ordinal);
        var keys=values.Select(i=>(Start:ranges?i.StartFrame:0,End:ranges?i.EndFrame:0,
            First:i.Proposal.Positions[0].FrameIndex,Last:i.Proposal.Positions[^1].FrameIndex)).ToArray();
        var ranks=keys.Distinct().Order().Select((key,index)=>(key,index)).ToDictionary(v=>v.key,v=>v.index);
        return Array.AsReadOnly(MobileApeiNativeSort.DescendingIndices(keys.Select(k=>-(double)ranks[k]).ToArray()).Select(i=>values[i]).ToArray());
    }
}
