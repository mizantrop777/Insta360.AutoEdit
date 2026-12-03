using System.Security.Cryptography;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FineShots accelerated Forward insertion for the observed
/// default-scene, non-chest route. Raw proposal count determines the search window.</summary>
public static class MobileAutoFrameFineSpeedup
{
    private static int Round(float v)
    {float fraction=v-MathF.Floor(v);if(Math.Abs(.5-(double)fraction)<.000001){int integer=(int)v;return unchecked(integer+(integer&1));}return(int)MathF.Round(v,MidpointRounding.AwayFromZero);}
    private static bool Overlap(MobilePanoMainProposal a,MobilePanoMainProposal b,float threshold)
    {
        if(a.Positions.Count==0||b.Positions.Count==0)return false;
        int low=Math.Max(a.Positions[0].FrameIndex,b.Positions[0].FrameIndex),high=Math.Min(a.Positions[^1].FrameIndex,b.Positions[^1].FrameIndex);
        float span=unchecked(Math.Max(a.Positions[^1].FrameIndex,b.Positions[^1].FrameIndex)-Math.Min(a.Positions[0].FrameIndex,b.Positions[0].FrameIndex));
        return span*threshold<(float)unchecked(high-low);
    }
    public static IReadOnlyList<MobilePanoFilterShot> Insert(IReadOnlyList<MobilePanoFilterShot> shots,MobilePanoFilterShotCoreResult raw,
        IReadOnlyDictionary<int,MobilePanoMainProposal> rawProposals,bool firstCut,string activity,bool fixedChoices=false,Func<uint>? entropy=null,bool onChest=false)
    {
        var scene=MobileAutoFrameFineSceneConfiguration.CreateDefault(activity);
        if(!scene.InsertsForwardFragments)throw new InvalidOperationException("FineShots Plan does not call Forward insertion for this default scene.");
        var output=shots.Select(s=>s with{Proposal=s.Proposal.Copy()}).ToList();
        if(!raw.Primary.TryGetValue("forward_orient",out var sources)||sources.Count==0)return output.AsReadOnly();
        var source=sources[0];var forward=source.Proposal;
        if((!firstCut&&!source.Picked)||forward.Positions.Count==0)return output.AsReadOnly();
        if(!rawProposals.TryGetValue(forward.Id,out var full))throw new InvalidDataException($"Missing raw Forward proposal {forward.Id}.");
        int begin=Math.Max(Round(.3f*full.Positions.Count),forward.Positions[0].FrameIndex),end=Math.Min(Round(.8f*full.Positions.Count),forward.Positions[^1].FrameIndex);
        if(begin>=end)return output.AsReadOnly();
        begin-=forward.Positions[0].FrameIndex;end-=forward.Positions[0].FrameIndex;
        float Random(float low,float high)=>fixedChoices?low:MobileAutoFrameFineShuffle.Between(low,high,entropy);
        var candidates=new List<MobilePanoMainProposal>();
        while(begin<end)
        {
            int start=begin;float duration=scene.KeepsForwardSpeed?Random(5,8):Random(12,20);begin=Math.Min(end,unchecked(begin+Round(duration*forward.FramesPerSecond)));
            if(scene.KeepsForwardSpeed?(begin-start)/forward.FramesPerSecond<5:(float)(begin-start)/forward.FramesPerSecond<12f)break;
            var cut=MobileAutoFrameProposalCuts.CopyIndices(forward,start,begin).Proposal;
            float Ratio(int key)=>cut.Positions.Count==0?float.NaN:(float)cut.Positions.Count(p=>p.Weights.TryGetValue(key,out float value)&&Math.Abs((double)value)>.000001)/cut.Positions.Count;
            // Native FCMP accepts unordered ratios for empty output.
            if(Ratio(6)<(activity=="riding"?.5f:.3f)||Ratio(7)<.8f)continue;
            cut.RenderSpeed=scene.KeepsForwardSpeed?1:MobilePanoFilterShotCore.Duration(cut)/Random(5,8);candidates.Add(cut);
        }
        var free=candidates.Where(p=>!output.Any(s=>Overlap(p,s.Proposal,0))).ToArray();
        if(free.Length>=1)candidates=free.ToList();
        else
        {
            // Original appends the first overlapping candidate to the existing
            // complete pool; it does not replace that pool in this branch.
            var overlap=candidates.Where(p=>output.Any(s=>Overlap(p,s.Proposal,0))).Take(1).ToArray();
            candidates.AddRange(overlap);
        }
        int[] selected;
        if(fixedChoices)selected=Enumerable.Range(0,Math.Min(1,candidates.Count)).ToArray();
        else if(candidates.Count<=1)selected=MobileAutoFrameRandomSamples.Sample(candidates.Count,Math.Min(1,candidates.Count),0);
        else
        {
            uint seed;if(entropy is not null)seed=entropy();else {Span<byte> bytes=stackalloc byte[4];RandomNumberGenerator.Fill(bytes);seed=BitConverter.ToUInt32(bytes);}
            selected=MobileAutoFrameRandomSamples.Sample(candidates.Count,1,seed);
        }
        foreach(int index in selected)
        {
            var proposal=candidates[index];
            if(!onChest&&output.Any(s=>Overlap(s.Proposal,proposal,.3f)))continue;
            var inserted=new MobilePanoFilterShot(source.Id,proposal.Copy(),activity,"forward_orient",3,MobilePanoFilterShotCore.Duration(proposal))
                {ShotType=scene.KeepsForwardSpeed?0:3,IsStatic=source.IsStatic,AssociatedCategory=source.AssociatedCategory};
            int slot=output.FindIndex(s=>s.Proposal.Positions.Count>0&&s.Proposal.Positions[0].FrameIndex>proposal.Positions[0].FrameIndex);
            if(slot<0)output.Add(inserted);else output.Insert(slot,inserted);
        }
        return output.AsReadOnly();
    }
}
