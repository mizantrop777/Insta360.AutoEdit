namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original Editor::CutShots / CutHeroAndForwardInEmptyInterval,
/// no-APEI normal defaults. Raw primary Hero/Forward remain available for gaps.</summary>
public static class MobileAutoFrameShotCutter
{
    private static readonly HashSet<string> FocusCategories=["hero","doing_highlight","baby_kid","baby_kid_interaction","animal","animal_interaction"];
    private static MobilePanoFilterShot Fragment(MobilePanoFilterShot source,MobilePanoMainProposal proposal)=>
        new(source.Id,proposal,source.Activity,source.Category,source.Priority,MobilePanoFilterShotCore.Duration(proposal)){IsStatic=source.IsStatic,AssociatedCategory=source.AssociatedCategory,NativeApeiFlags=source.NativeApeiFlags};
    public static IReadOnlyList<MobilePanoFilterShot> Cut(IReadOnlyList<MobilePanoFilterShot> shots,
        MobilePanoFilterShotCoreResult raw,string activity,bool firstCut,bool includeLandscapeInFocus=false)
    {
        var output=new List<MobilePanoFilterShot>();
        foreach(var shot in shots)
        {
            var proposal=shot.Proposal;
            if((shot.TransitionName.Length>0&&shot.TransitionName!="no_movement-normal")||MobilePanoFilterShotCore.Duration(proposal)<=6f||proposal.ClipType is 2 or 3)
            {output.Add(shot with{Proposal=proposal.Copy()});continue;}
            if(shot.Category.Contains("apei",StringComparison.Ordinal))
            {
                // Native separate APEI branch: max4 candidates, stable descending
                // scalar-weight order, then one Hero-associated or two others.
                var selected=MobileAutoFrameFragmentCutter.Cut(proposal,6,10,4,0,0).Proposals
                    .OrderByDescending(MobilePanoFilterDeduplicator.AverageScore).Take(shot.AssociatedCategory=="hero"?1:2).ToArray();
                if(selected.Length==0&&shot.Priority==5)output.Add(shot with{Proposal=proposal.Copy()});
                else foreach(var fragment in selected)output.Add(Fragment(shot,fragment));
                continue;
            }
            float minimum,maximum;int count;
            if(shot.Category=="hero"&&activity is "ski" or "riding"){minimum=4;maximum=6;count=12;}
            else if(shot.Category=="doing_highlight"){minimum=6;maximum=10;count=6;}
            else if(FocusCategories.Contains(shot.Category)||(includeLandscapeInFocus&&shot.Category=="landscape")){minimum=4;maximum=6;count=6;}
            else if(shot.Category is "special_building" or "landscape"){minimum=3;maximum=4;count=1;}
            else {minimum=3;maximum=6;count=6;}
            var fragments=MobileAutoFrameFragmentCutter.Cut(proposal,minimum,maximum,count,0,0).Proposals;
            if(fragments.Count==0&&shot.Priority==5)output.Add(shot with{Proposal=proposal.Copy()});
            else foreach(var fragment in fragments)output.Add(Fragment(shot,fragment));
        }
        return FillGaps(output,raw,firstCut);
    }
    // Native InScope means the ENTIRE source is inside the requested bounds.
    // It is not a source-covers-gap test; preserve its original comparison signs.
    private static bool InScope(MobilePanoMainProposal p,int start,int end)=>p.Positions.Count>0&&p.Positions[0].FrameIndex>=start&&p.Positions[^1].FrameIndex<=end;
    private static MobilePanoMainProposal CopyByFrame(MobilePanoMainProposal p,int start,int end)
    {
        int begin=0;for(int i=0;i<p.Positions.Count;i++)if(p.Positions[i].FrameIndex>=start){begin=i;break;}
        int finish=-1;if(end>start)for(int i=begin;i<p.Positions.Count;i++)if(p.Positions[i].FrameIndex>=end){finish=i;break;}
        return MobilePanoProposalSegmentation.CopyRange(p,begin,finish);
    }
    private static bool ForwardUsable(MobilePanoMainProposal p)
    {
        if(p.Positions.Count==0)return false;
        int valid=p.Positions.Count(v=>v.Weights.TryGetValue(7,out float score)&&Math.Abs((double)score)>.000001);
        return (float)valid/p.Positions.Count>=.8f;
    }
    public static IReadOnlyList<MobilePanoFilterShot> FillGaps(IReadOnlyList<MobilePanoFilterShot> input,MobilePanoFilterShotCoreResult raw,bool firstCut)
    {
        if(!firstCut||input.Count==0)return input;
        var output=MobilePanoFilterProjectSort.Time(input).ToList();int originalCount=output.Count,fps=output[0].Proposal.FramesPerSecond;
        MobilePanoFilterShot? First(string category)=>raw.Primary.TryGetValue(category,out var list)&&list.Count>0?list[0]:null;
        var hero=First("hero");var forward=First("forward_orient");
        for(int i=0;i<originalCount-1;i++)
        {
            int previous=output[i].Proposal.Positions[^1].FrameIndex,next=output[i+1].Proposal.Positions[0].FrameIndex;
            float seconds=(float)(next-previous)/fps;if(seconds<=8f)continue;
            foreach(var source in new[]{hero,forward})
            {
                if(source is null||source.Id==-1||!InScope(source.Proposal,previous+30,next-30))continue;
                var section=CopyByFrame(source.Proposal,previous+30,next-30);
                foreach(var fragment in MobileAutoFrameFragmentCutter.Cut(section,4,6,(int)(seconds/6f),0,0).Proposals)
                {
                    bool usable=ReferenceEquals(source,hero)?MobilePanoHeroUsability.IsUsable(fragment):ForwardUsable(fragment);
                    if(usable)output.Add(Fragment(source,fragment));
                }
            }
        }
        return MobilePanoFilterProjectSort.Time(output);
    }
}
