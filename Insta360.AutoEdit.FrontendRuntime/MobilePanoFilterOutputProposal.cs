using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original GetOutputProposal47fb558. Inclusive frame range followed
/// by native frame-index sorting. If selection is empty, SetPosList returns348
/// and leaves the original copy intact; do not replace it with an empty track.</summary>
public static class MobilePanoFilterOutputProposal
{
    public static MobilePanoFilterProposalInfo Create(MobilePanoFilterProposalInfo source)
    {
        var positions=source.Proposal.Positions;
        var selected=(source.StartFrame<0||source.EndFrame<0?positions:positions.Where(p=>source.StartFrame<=p.FrameIndex&&p.FrameIndex<=source.EndFrame)).ToArray();
        var copy=source.Proposal.Copy();
        if(selected.Length>0)
        {
            var order=MobileApeiNativeSort.DescendingIndices(selected.Select(p=>-(double)p.FrameIndex).ToArray());
            copy.ReplacePositions(order.Select(i=>selected[i]));
        }
        return source with{Proposal=copy};
    }
}
