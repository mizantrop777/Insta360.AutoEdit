using System.Collections.ObjectModel;
using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterPosItem(int ProposalId,MobilePanoMainPosition Position);
/// <summary>Original GetFramePosDict47f1278: eligible nonnegative objects only,
/// noninclusive two-second duration, deep position copies and native ascending
/// proposal-ID sort (including libc++ equal-key order).</summary>
public static class MobilePanoFilterFrameIndex
{
    public static IReadOnlyDictionary<int,IReadOnlyList<MobilePanoFilterPosItem>> Build(IReadOnlyList<MobilePanoMainProposal> proposals)
    {
        var frames=new Dictionary<int,List<MobilePanoFilterPosItem>>();
        foreach(var proposal in proposals)
        {
            var positions=proposal.Positions;
            if(proposal.Id<0||positions.Count<2)continue;
            // A NaN comparison in the original >=2 gate rejects zero/zero.
            if(!((float)unchecked(positions[^1].FrameIndex-positions[0].FrameIndex)/proposal.FramesPerSecond>=2f))continue;
            foreach(var p in positions)
            {
                if(!frames.TryGetValue(p.FrameIndex,out var list))frames.Add(p.FrameIndex,list=[]);
                var copy=p with{Weights=new ReadOnlyDictionary<int,float>(p.Weights.ToDictionary(w=>w.Key,w=>w.Value)),Histogram=Array.AsReadOnly(p.Histogram.ToArray()),AuxiliaryFeatures=Array.AsReadOnly(p.AuxiliaryFeatures.ToArray())};
                list.Add(new(proposal.Id,copy));
            }
        }
        return frames.ToDictionary(pair=>pair.Key,pair=>(IReadOnlyList<MobilePanoFilterPosItem>)Array.AsReadOnly(
            MobileApeiNativeSort.DescendingIndices(pair.Value.Select(p=>-(double)p.ProposalId).ToArray()).Select(i=>pair.Value[i]).ToArray()));
    }
}
