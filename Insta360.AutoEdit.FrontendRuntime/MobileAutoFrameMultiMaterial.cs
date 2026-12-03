namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameMultiMaterialResult(int Status,IReadOnlyList<MobilePanoMainProposal> Materials);
/// <summary>Original additional-target preparation. Region watching retains all
/// extra materials then the major; highlight switching selects the first extra
/// classified as a person, then appends the major. Target IDs index this order.</summary>
public static class MobileAutoFrameMultiMaterial
{
    private static readonly string[] Person=["Person","Rider","Baby","Kids","Camholder"];
    public static bool InClass(MobilePanoMainProposal proposal,string name)
    {
        int count=proposal.Positions.Count;if(count==0)return false;int samples=Math.Min(count,10),step=count/samples,matches=0;
        for(int i=0;i<samples;i++)if(proposal.Positions[i*step].DisplayName.Contains(name,StringComparison.Ordinal))matches++;
        return (float)matches/samples>=.4; // original FLOAT ratio compared with DOUBLE .4
    }
    public static MobileAutoFrameMultiMaterialResult Prepare(string group,MobileAutoFrameFixedTemplate template,string category,MobilePanoMainProposal major,IReadOnlyList<MobilePanoMainProposal> additional)
    {
        if(group is not ("region_watching" or "change_target_during_highlight"))return new(0,Array.Empty<MobilePanoMainProposal>());
        if(template.States.Select(s=>s.TargetId).Distinct().Count()>additional.Count+1)return new(368,Array.Empty<MobilePanoMainProposal>());
        if(group=="region_watching")return new(0,Array.AsReadOnly(additional.Append(major).Select(p=>p.Copy()).ToArray()));
        if(category!="highlight")return new(368,Array.Empty<MobilePanoMainProposal>());
        var selected=additional.FirstOrDefault(p=>Person.Any(c=>InClass(p,c)));
        return selected is null?new(368,Array.Empty<MobilePanoMainProposal>()):new(0,Array.AsReadOnly(new[]{selected.Copy(),major.Copy()}));
    }
}
