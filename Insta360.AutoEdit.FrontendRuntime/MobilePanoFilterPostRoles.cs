namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FilterController role postprocess primitives, kept separate
/// so the caller applies them at their actual positions in the ordered pipeline.</summary>
public static class MobilePanoFilterPostRoles
{
    public static IReadOnlyList<MobilePanoFilterProposalInfo> MainRole(IReadOnlyList<MobilePanoFilterProposalInfo> source,IReadOnlySet<int> rawHolderIds)
        =>Array.AsReadOnly(source.Where(i=>!rawHolderIds.Contains(i.Proposal.Id)).ToArray());
    public static IReadOnlyList<MobilePanoFilterProposalInfo> MainRole3(IReadOnlyList<MobilePanoFilterProposalInfo> source,IReadOnlyList<MobilePanoFilterProposalInfo> doing)
        =>Array.AsReadOnly(source.Where(info=>
        {
            var p=info.Proposal;var positions=p.Positions;
            float length=unchecked(positions[^1].FrameIndex-positions[0].FrameIndex+1);
            return !doing.Any(d=>d.Proposal.Id==p.Id&&(float)unchecked(d.EndFrame-d.StartFrame+1)/length>=.3f);
        }).ToArray());
    public static IReadOnlyList<MobilePanoFilterProposalInfo> RemoveHero(IReadOnlyList<MobilePanoFilterProposalInfo> source,IReadOnlyList<MobilePanoFilterProposalInfo> heroes)
    {
        if(heroes.Count==0)return Array.AsReadOnly(source.ToArray());
        // Original reads the first hero proposal only, ignoring its range fields.
        var hero=heroes[0].Proposal;var output=new List<MobilePanoFilterProposalInfo>();
        foreach(var info in source)
        {
            var p=info.Proposal;var frames=p.Positions.GroupBy(v=>v.FrameIndex).ToDictionary(g=>g.Key,g=>g.Last());int same=0;
            foreach(var h in hero.Positions)
            {
                if(!frames.TryGetValue(h.FrameIndex,out var v))continue;
                var a=v.Box;var b=h.Box;int w=hero.SourceWidth,height=hero.SourceHeight;
                float overlap=MobilePanoMainGeometry.Overlap(new(0,0,a.X*w,a.Y*height,a.Width*w,a.Height*height),
                    new(0,0,b.X*w,b.Y*height,b.Width*w,b.Height*height),w,height);
                if((double).6f-overlap<=.000001)same=(int)((float)same+1f);
            }
            float fraction=(float)same/p.Positions.Count;
            if((double).6f-fraction>.000001)output.Add(info);
        }
        return output.AsReadOnly();
    }
}
