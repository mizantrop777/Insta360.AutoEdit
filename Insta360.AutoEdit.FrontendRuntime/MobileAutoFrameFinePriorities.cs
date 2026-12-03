namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFinePrioritySplit(IReadOnlyList<MobilePanoFilterShot> Selected,IReadOnlyList<MobilePanoFilterShot> Deferred);
/// <summary>Original ShiftPickPrior temporal overlap/replacement with Hero
/// alternatives. Comparisons deliberately use frame IDs, independently of names.</summary>
public static class MobileAutoFrameFinePriorities
{
    private static bool Overlap(MobilePanoFilterShot a,MobilePanoFilterShot b,int margin)=>
        Math.Max(unchecked(a.Proposal.Positions[0].FrameIndex-margin),b.Proposal.Positions[0].FrameIndex)<
        Math.Min(unchecked(a.Proposal.Positions[^1].FrameIndex+margin),b.Proposal.Positions[^1].FrameIndex);
    public static MobileAutoFrameFinePrioritySplit Shift(IReadOnlyList<MobilePanoFilterShot> input,int margin=30)
    {
        var selected=new List<MobilePanoFilterShot>();var deferred=new List<MobilePanoFilterShot>();
        foreach(var shot in MobilePanoFilterProjectSort.Time(input))
        {
            if(shot.Priority==5)
            {selected.RemoveAll(s=>s.Priority!=5&&Overlap(shot,s,margin));selected.Add(shot);continue;}
            var remove=new List<int>();bool rejected=false;
            for(int i=0;i<selected.Count;i++)
            {
                var previous=selected[i];if(!Overlap(shot,previous,margin))continue;
                if(shot.Priority>previous.Priority)
                {remove.Add(i);if(previous.Category=="hero"&&shot.Category!="hero")deferred.Add(previous);}
                else
                {if(shot.Category=="hero"&&previous.Category!="hero")deferred.Add(shot);rejected=true;break;}
            }
            if(rejected)continue;
            foreach(int index in remove)selected.RemoveAt(index);
            selected.Add(shot);
        }
        var remaining=new List<MobilePanoFilterShot>();var skipped=new HashSet<int>();
        for(int i=0;i<deferred.Count;i++)
        {
            if(skipped.Contains(i))continue;
            for(int j=i+1;j<deferred.Count;j++){if(!Overlap(deferred[i],deferred[j],margin))break;skipped.Add(j);}
            remaining.Add(deferred[i] with{Proposal=deferred[i].Proposal.Copy()});
        }
        return new(MobilePanoFilterProjectSort.Time(selected.Select(s=>s with{Proposal=s.Proposal.Copy()}).ToArray()),remaining.AsReadOnly());
    }
}
