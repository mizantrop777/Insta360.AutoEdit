using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original MultiTargetsRunner merge stage. Generated proposals are
/// retained in movie state even when the final one-candidate limit drops a merge.</summary>
public sealed class MobileAutoFrameMultiTargets(MobilePanoMainProposal forward,bool fixedChoices=false,Func<uint>? entropy=null)
{
    private readonly Dictionary<int,MobilePanoMainProposal> _generated=[];
    public IReadOnlyDictionary<int,MobilePanoMainProposal> Generated=>new ReadOnlyDictionary<int,MobilePanoMainProposal>(_generated);
    public int NextProposalId {get;private set;}=-10;
    private int[] Sample(int population,int count)=>entropy is null?MobileAutoFrameRandomSamples.Sample(population,count):
        MobileAutoFrameRandomSamples.Sample(population,count,population>count?entropy():0);
    private void Add(MobilePanoMainProposal proposal)
    {
        proposal.SetId(NextProposalId--);_generated[proposal.Id]=proposal.Copy();
    }
    public IReadOnlyList<MobilePanoFilterShot> SetForwardToTarget(IReadOnlyList<MobilePanoFilterShot> shots,MobilePanoFilterShotCoreResult raw)
    {
        if(!raw.Primary.TryGetValue("forward_orient",out var source)||source.Count==0||forward.Positions.Count==0)return shots;
        // Native SetForward2Target copies the first eligible index (limit=1).
        // It does not call RandomSamples here, even when the runner is random.
        var output=shots.Select(s=>s with{Proposal=s.Proposal.Copy()}).ToArray();
        int index=Array.FindIndex(output,s=>MobileAutoFrameMultiTargetEligibility.IsUsable(s,forward,true));
        if(index>=0)
        {
            var background=MobileAutoFrameProposalCuts.CopyIndices(forward,0,-1);
            if(background.Code!=0)throw new InvalidDataException("ForwardToTarget background copy failed.");
            var moved=MobileAutoFrameForwardToTargetMover.Move(background.Proposal,output[index].Proposal);
            if(moved.Code!=1)throw new InvalidDataException("Unexpected native ForwardToTarget success requires a verified route.");
        }
        return MobilePanoFilterProjectSort.Time(output);
    }
    public IReadOnlyList<MobilePanoFilterShot> Merge(IReadOnlyList<MobilePanoFilterShot> shots,Action<int,int>? progress=null,CancellationToken cancellationToken=default)
    {
        if(shots.Count==0)return Array.Empty<MobilePanoFilterShot>();
        if(shots.Any(s=>s.Category.Contains("apei",StringComparison.Ordinal)))throw new InvalidDataException("APEI multi-target associations require their native route.");
        int gapLimit=checked(6*shots[0].Proposal.FramesPerSecond);
        var used=new HashSet<int>();var merged=new List<MobilePanoFilterShot>();
        for(int i=0;i+1<shots.Count;i++)
        {
            cancellationToken.ThrowIfCancellationRequested();progress?.Invoke(i,Math.Max(0,shots.Count-1));
            var first=shots[i];if(used.Contains(i)||!MobileAutoFrameMultiTargetEligibility.IsUsable(first,forward,false))continue;
            for(int j=i+1;j<shots.Count;j++)
            {
                var second=shots[j];
                if(second.Proposal.Positions[0].FrameIndex-first.Proposal.Positions[^1].FrameIndex>=gapLimit)break;
                if(!MobileAutoFrameMultiTargetEligibility.IsUsable(second,forward,false)||first.Priority>second.Priority)continue;
                var moved=MobileAutoFrameTargetToTargetMover.MoveNormal(first.Proposal,second.Proposal,fixedChoices,entropy);
                if(moved.Code==1)continue;
                var proposal=moved.Proposal??throw new InvalidDataException("Successful target mover did not return a proposal.");
                if(first.Category is "cutted_forward" or "forward_orient"||second.Category is "cutted_forward" or "forward_orient")
                {proposal.ClipType=3;proposal.CamMoverType=5;}
                Add(proposal);
                merged.Add(new(first.Id,proposal,first.Activity,first.Category,first.Priority,MobilePanoFilterShotCore.Duration(proposal))
                {IsStatic=first.IsStatic,MergedFilterIds=Array.AsReadOnly(new[]{first.Id,second.Id}),TargetToTargetIndices=Array.AsReadOnly(new[]{i,j})});
                used.Add(i);used.Add(j);break;
            }
        }
        progress?.Invoke(Math.Max(0,shots.Count-1),Math.Max(0,shots.Count-1));
        var selected=fixedChoices?merged.Take(1).ToArray():Sample(merged.Count,Math.Min(1,merged.Count)).Select(i=>merged[i]).ToArray();
        var selectedIndices=new HashSet<int>();
        foreach(var shot in selected)
        {
            if(shot.Priority<3)shot.Priority=3;
            foreach(int index in shot.TargetToTargetIndices)selectedIndices.Add(index);
        }
        var output=selected.Concat(shots.Where((_,index)=>!selectedIndices.Contains(index)).Select(s=>s with{Proposal=s.Proposal.Copy()})).ToArray();
        return MobilePanoFilterProjectSort.Time(output);
    }
}
