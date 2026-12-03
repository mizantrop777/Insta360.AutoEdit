namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterMainRoleSettings(float CamholderFraction,float RidingFraction,float SkiingFraction,
    float ShortAcceptanceFraction,float Proximity,float LongDuration,float LongAcceptanceFraction);
public sealed record MobilePanoFilterMainRoleProposalResult(int ProposalId,bool Selected,IReadOnlyList<int> Flags,IReadOnlyList<int> Weights);
public sealed record MobilePanoFilterMainRoleRunResult(IReadOnlyList<MobilePanoFilterMainRoleProposalResult> Proposals,
    IReadOnlySet<int> PublicHolderIds,IReadOnlySet<int> AcceptedIds,IReadOnlySet<int> PartnerIds,IReadOnlySet<int> AcceptedHolderIds,
    string PublicHolderType,string PublicActivity);
/// <summary>First ordered category, using the real FilterRun lifecycle:
/// Reset -> scene -> HandleAllProposal -> positions -> GetResult. Public
/// role sets accumulate across proposals and update only on nonempty flags.</summary>
public static class MobilePanoFilterMainRoleLoop
{
    public static MobilePanoFilterMainRoleRunResult Run(IReadOnlyList<MobilePanoMainProposal> proposals,
        IReadOnlyList<string> globalSceneNames,IReadOnlyDictionary<int,IReadOnlyList<MobilePanoFilterPosItem>> frames,
        MobilePanoFilterMainRoleSettings settings,CancellationToken cancellationToken=default)
    {
        IReadOnlySet<int> holders=new HashSet<int>();string scene="",type="",activity="",publicType="",publicActivity="";
        var accepted=new HashSet<int>();var partners=new HashSet<int>();var acceptedHolders=new HashSet<int>();
        IReadOnlySet<int> publicHolders=new HashSet<int>();var results=new List<MobilePanoFilterMainRoleProposalResult>();
        foreach(var p in proposals)
        {
            cancellationToken.ThrowIfCancellationRequested();var positions=p.Positions;
            if(p.Id<0||positions.Count<2||!((float)unchecked(positions[^1].FrameIndex-positions[0].FrameIndex)/p.FramesPerSecond>=2f))continue;
            if(scene.Length==0)scene=MobilePanoFilterSceneSummarizer.Summarize(globalSceneNames).Scene;
            float duration=(float)unchecked(positions.Max(v=>v.FrameIndex)-positions.Min(v=>v.FrameIndex))/p.FramesPerSecond;
            if(holders.Count==0)holders=MobilePanoFilterHolderSelection.Select(proposals,frames,settings.CamholderFraction);
            if(type.Length==0)
            {
                var classified=MobilePanoFilterHolderActivityClassifier.Classify(scene,proposals,holders,settings.RidingFraction,settings.SkiingFraction);
                type=classified.HolderType;activity=classified.Activity;
            }
            var flags=new List<int>();var weights=new List<int>();
            foreach(var position in positions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var observation=MobilePanoFilterMainRolePosition.Process(new(p.Id,position),
                    frames.TryGetValue(position.FrameIndex,out var items)?items:Array.Empty<MobilePanoFilterPosItem>(),
                    p.SourceWidth,p.SourceHeight,duration,activity,type,holders,settings.Proximity);
                if(observation is null)continue;
                flags.Add(observation.Selected?1:0);if(observation.Weight is int w)weights.Add(w);
            }
            var decision=MobilePanoFilterMainRoleResult.Evaluate(holders.Contains(p.Id),duration,activity,flags,weights,
                settings.ShortAcceptanceFraction,settings.LongDuration,settings.LongAcceptanceFraction);
            if(decision.Selected)
            {
                accepted.Add(p.Id);if(decision.Holder)acceptedHolders.Add(p.Id);else partners.Add(p.Id);
            }
            if(decision.UpdatePublicState){publicHolders=holders.ToHashSet();publicType=type;publicActivity=activity;}
            results.Add(new(p.Id,decision.Selected,flags.AsReadOnly(),weights.AsReadOnly()));
        }
        return new(results.AsReadOnly(),publicHolders,accepted,partners,acceptedHolders,publicType,publicActivity);
    }
}
