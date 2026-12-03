namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original story opening/ending insertion and expansion. Raw sources
/// come from category shots for insertion and from the Shot.Id map for expansion.</summary>
public static class MobileAutoFrameFineStory
{
    private static int Round(float value)
    {float fraction=value-MathF.Floor(value);if(Math.Abs(.5-(double)fraction)<.000001){int integer=(int)value;return unchecked(integer+(integer&1));}return(int)MathF.Round(value,MidpointRounding.AwayFromZero);}
    private static bool Overlap(MobilePanoMainProposal a,MobilePanoMainProposal b,float threshold)
    {
        if(a.Positions.Count==0||b.Positions.Count==0)return false;
        int startA=a.Positions[0].FrameIndex,startB=b.Positions[0].FrameIndex,endA=a.Positions[^1].FrameIndex,endB=b.Positions[^1].FrameIndex;
        float span=unchecked(Math.Max(endA,endB)-Math.Min(startA,startB));
        return span*threshold<(float)unchecked(Math.Min(endA,endB)-Math.Max(startA,startB));
    }
    private static MobilePanoMainProposal Range(MobilePanoMainProposal source,int first,int last)
    {
        int begin=0;for(int i=0;i<source.Positions.Count;i++)if(source.Positions[i].FrameIndex>=first){begin=i;break;}
        int end=-1;if(last>first)for(int i=begin;i<source.Positions.Count;i++)if(source.Positions[i].FrameIndex>=last){end=i;break;}
        return MobileAutoFrameProposalCuts.CopyIndices(source,begin,end).Proposal;
    }
    private static bool ForwardUsable(MobilePanoMainProposal p,bool riding)
    {
        if(p.Positions.Count==0)return true;
        float Ratio(int key)=>(float)p.Positions.Count(v=>v.Weights.TryGetValue(key,out float score)&&Math.Abs((double)score)>.000001)/p.Positions.Count;
        return Ratio(6)>=(riding?.5f:.3f)&&Ratio(7)>=.8f;
    }
    public static IReadOnlyList<MobilePanoFilterShot> Insert(IReadOnlyList<MobilePanoFilterShot> shots,MobilePanoFilterShotCoreResult raw,bool firstCut,string activity)
    {
        var output=shots.Select(s=>s with{Proposal=s.Proposal.Copy()}).ToList();if(output.Count<=2)return output.AsReadOnly();
        void Part(string category,bool ending)
        {
            if(!raw.Primary.TryGetValue(category,out var values)||values.Count==0)return;
            var source=values[0];var p=source.Proposal;
            if((!firstCut&&!source.Picked)||p.Positions.Count==0)return;
            int margin=Round(4f*p.FramesPerSecond),length=Round(6f*p.FramesPerSecond);
            int first=ending?p.Positions[^1].FrameIndex-margin-length:p.Positions[0].FrameIndex+margin,last=first+length;
            if(p.Positions[0].FrameIndex>first||p.Positions[^1].FrameIndex<last)return;
            var cut=Range(p,first,last);
            if(output.Any(s=>Overlap(cut,s.Proposal,.1f)))return;
            bool usable=ending?ForwardUsable(cut,activity=="riding"):MobilePanoHeroUsability.IsUsable(cut);
            if(!usable||MobilePanoFilterShotCore.Duration(cut)<5f)return;
            var inserted=new MobilePanoFilterShot(source.Id,cut,source.Activity,source.Category,source.Priority,MobilePanoFilterShotCore.Duration(cut))
                {IsStatic=source.IsStatic,AssociatedCategory=source.AssociatedCategory,ShotType=ending?2:1};
            if(ending)output.Add(inserted);else output.Insert(0,inserted);
        }
        Part("hero",false);Part("forward_orient",true);return output.AsReadOnly();
    }
    public static IReadOnlyList<MobilePanoFilterShot> Expand(IReadOnlyList<MobilePanoFilterShot> shots,IReadOnlyDictionary<int,MobilePanoFilterShot> rawShots,
        bool fixedChoices=false,Func<uint>? entropy=null)
    {
        var output=shots.Select(s=>s with{Proposal=s.Proposal.Copy()}).ToArray();if(output.Length<=2)return Array.AsReadOnly(output);
        float Duration()=>fixedChoices?7f:MobileAutoFrameFineShuffle.Between(6,8,entropy);
        var first=output[0];
        if(first.Category=="hero"&&!first.IsEdited&&first.Proposal.ClipType is not(2 or 3))
        {
            var expanded=MobileAutoFrameFineExpansion.Expand(first,rawShots,Duration(),2);
            if(!Overlap(output[1].Proposal,expanded.Proposal,0))first=expanded;
            output[0]=first with{ShotType=1,Priority=Math.Max(3,first.Priority)};
        }
        var last=output[^1];
        if(!last.IsEdited&&last.Proposal.ClipType is not(2 or 3)&&!last.Category.Contains("apei",StringComparison.Ordinal))
        {
            var expanded=MobileAutoFrameFineExpansion.Expand(last,rawShots,Duration(),1);
            if(!Overlap(output[^2].Proposal,expanded.Proposal,0))last=expanded;
            output[^1]=last with{ShotType=2,Priority=Math.Max(3,last.Priority)};
        }
        return Array.AsReadOnly(output);
    }
}
