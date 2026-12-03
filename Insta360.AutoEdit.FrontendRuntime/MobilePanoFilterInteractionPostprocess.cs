namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterInteractionPostResult(IReadOnlyList<MobilePanoFilterProposalInfo> Animal,
    IReadOnlyList<MobilePanoFilterProposalInfo> BabyKid,IReadOnlyList<MobilePanoFilterProposalInfo> MainRole);
/// <summary>Original cumulative common-frame dedup and four ordered interaction
/// passes. Counters accumulate across B proposals, checked after each proposal.</summary>
public static class MobilePanoFilterInteractionPostprocess
{
    public static IReadOnlyList<MobilePanoFilterProposalInfo> DedupAByB(IReadOnlyList<MobilePanoFilterProposalInfo> a,IReadOnlyList<MobilePanoFilterProposalInfo> b)
    {
        var output=new List<MobilePanoFilterProposalInfo>();
        foreach(var source in a)
        {
            var frames=source.Proposal.Positions.GroupBy(p=>p.FrameIndex).ToDictionary(g=>g.Key,g=>g.First());
            int same=0,total=0;bool duplicate=false;int width=source.FrameWidth,height=source.FrameHeight;
            foreach(var other in b)
            {
                foreach(var p in other.Proposal.Positions)
                {
                    if(!frames.TryGetValue(p.FrameIndex,out var first))continue;
                    var x=first.Box;var y=p.Box;
                    float overlap=MobilePanoMainGeometry.Overlap(new(0,0,x.X*width,x.Y*height,x.Width*width,x.Height*height),new(0,0,y.X*width,y.Y*height,y.Width*width,y.Height*height),width,height);
                    if((double)MathF.Abs(overlap-.6f)<.000001||overlap>.6f)same++;total++;
                }
                if(total>0&&(float)same/total>.6f){duplicate=true;break;}
            }
            if(!duplicate)output.Add(source);
        }
        return output.AsReadOnly();
    }
    public static MobilePanoFilterInteractionPostResult Apply(IReadOnlyList<MobilePanoFilterProposalInfo> animal,
        IReadOnlyList<MobilePanoFilterProposalInfo> babyKid,IReadOnlyList<MobilePanoFilterProposalInfo> mainRole,
        IReadOnlyList<MobilePanoFilterProposalInfo> animalInteraction,IReadOnlyList<MobilePanoFilterProposalInfo> babyInteraction)
    {
        var animals=DedupAByB(animal,animalInteraction);var babies=DedupAByB(babyKid,babyInteraction);
        var main=DedupAByB(mainRole,babyInteraction);main=DedupAByB(main,babies);
        return new(animals,babies,main);
    }
}
/// <summary>Original HandleSpecialScene47f2bc8: four category entries override
/// immediately; otherwise the union of complete inclusive spans covers half the
/// VideoInfo frame count. Sparse observed positions still cover their gaps.</summary>
public static class MobilePanoFilterSpecialScene
{
    public static string Rewrite(string currentActivity,string category,IReadOnlyList<MobilePanoFilterProposalInfo> proposals)
    {
        if(proposals.Count==0)return currentActivity;if(proposals.Count>=4)return category;
        var spans=proposals.Select(i=>(Start:i.Proposal.Positions[0].FrameIndex,End:i.Proposal.Positions[^1].FrameIndex))
            .Where(r=>r.Start<=r.End).OrderBy(r=>r.Start).ToArray();
        long count=0;long? start=null;long end=0;
        foreach(var r in spans)
        {
            if(start is null){start=r.Start;end=r.End;}
            else if((long)r.Start>end+1){count+=end-start.Value+1;start=r.Start;end=r.End;}
            else end=Math.Max(end,r.End);
        }
        if(start is long s)count+=end-s+1;
        float fraction=(float)count/proposals[0].TotalFrameCount;
        return .5-(double)fraction<=.000001?category:currentActivity;
    }
}
