namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterHeroForwardResult(IReadOnlyList<MobilePanoFilterProposalInfo> Hero,
    IReadOnlyList<MobilePanoFilterProposalInfo> Forward,IReadOnlyList<MobilePanoFilterProposalInfo> CuttedForward,
    IReadOnlyDictionary<int,MobilePanoMainProposal> Proposals);
/// <summary>Original HandleHeroAndForwardOrient, full-recording trim0/-1.
/// The original ignores unsuccessful Hero/Forward generation and leaves the
/// corresponding category empty; successful results use first input's metadata.</summary>
public static class MobilePanoFilterHeroForward
{
    public static MobilePanoFilterHeroForwardResult Generate(IReadOnlyList<MobilePanoFilterProposalInfo> inputs,
        IReadOnlyList<MobilePanoBottomPoint> bottoms,CancellationToken cancellationToken=default)
    {
        if(inputs.Count==0)throw new ArgumentException("Filter requires a first ProposalInfo.",nameof(inputs));
        var first=inputs[0];int count=first.TotalFrameCount;var map=inputs.GroupBy(i=>i.Proposal.Id).ToDictionary(g=>g.Key,g=>g.Last().Proposal);
        var order=MobilePanoNativeIntMapOrder.ForInsertions(inputs.Select(i=>i.Proposal.Id));
        var h=MobilePanoHeroGenerator.Generate(order.Select(id=>map[id]).ToArray(),bottoms,count,cancellationToken);
        IReadOnlyList<MobilePanoFilterProposalInfo> hero=Array.Empty<MobilePanoFilterProposalInfo>(),forward=Array.Empty<MobilePanoFilterProposalInfo>(),cuts=Array.Empty<MobilePanoFilterProposalInfo>();
        if(h.Proposal is {Positions.Count:>0} hp){map[-6]=hp;hero=Array.AsReadOnly(new[]{first with{Proposal=hp}});}
        if(map.TryGetValue(-3,out var raw))
        {
            var f=MobilePanoForwardOrientGenerator.Generate(raw,count);
            if(f.Proposal is {Positions.Count:>0} fp)
            {
                map[-3]=fp;forward=Array.AsReadOnly(new[]{first with{Proposal=fp}});
                var cut=MobilePanoForwardCutter.Cut(fp);var results=cut.Proposals.ToList();
                if(map.TryGetValue(-5,out var scene)&&scene.OnChest&&results.Count<=8)results.AddRange(MobilePanoForwardCutter.Uniform(fp,8-results.Count));
                cuts=Array.AsReadOnly(results.Select(p=>first with{Proposal=p.Copy()}).ToArray());
            }
        }
        return new(hero,forward,cuts,new System.Collections.ObjectModel.ReadOnlyDictionary<int,MobilePanoMainProposal>(map));
    }
}
