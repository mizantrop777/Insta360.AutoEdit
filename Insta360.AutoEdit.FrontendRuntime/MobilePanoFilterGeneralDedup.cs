using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original HandleDedup47f42ec and OtherDedup47f311c for the fixed
/// current2.34.7 nineteen-category lifecycle. Native map iteration is captured
/// for that exact insertion sequence. Every category is sorted by proposal ID,
/// including excluded categories; these sorts are not chronological sorts.</summary>
public static class MobilePanoFilterGeneralDedup
{
    public static IReadOnlyList<string> NativeCategoryOrder {get;}=Array.AsReadOnly(new[]{"hero","other","special_building","cutted_forward","travel_partners","skiing_partners","diving_partners","sport_partners","imu_highlight","landscape","riding_partners","baby_kid","doing_highlight","animal","main_role_and_partners","baby_kid_interaction","forward_orient","highlight","animal_interaction"});
    private static T[] SortIds<T>(IReadOnlyList<T> values,Func<T,int> id)
        =>MobileApeiNativeSort.DescendingIndices(values.Select(v=>-(double)id(v)).ToArray()).Select(i=>values[i]).ToArray();
    private static MobilePanoMainProposal[] Prepare(IReadOnlyList<MobilePanoFilterProposalInfo> infos)
    {
        return SortIds(infos.Select(i=>
        {
            var copy=i.Proposal.Copy();MobilePanoPreRenderCompletion.Complete(copy);MobilePanoProposalSmoothing.Smooth(copy,i.SmoothingWindowSize,2);return copy;
        }).ToArray(),p=>p.Id);
    }
    private static IReadOnlyList<int> Best(IReadOnlyList<int> indices,IReadOnlyList<MobilePanoMainProposal> prepared,int budget)
        =>MobileApeiNativeSort.DescendingIndices(indices.Select(i=>(double)MobilePanoFilterDeduplicator.AverageScore(prepared[i])).ToArray()).Take(budget).Select(i=>indices[i]).ToArray();
    public static IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> Run(
        IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> input,int totalFrames,int fps,CancellationToken cancellationToken=default)
    {
        if(input.Count!=NativeCategoryOrder.Count||NativeCategoryOrder.Any(k=>!input.ContainsKey(k)))throw new InvalidDataException("General dedup requires the original19 category keys.");
        int budget=Math.Max(5,(int)MathF.Round(((float)totalFrames/fps)/120f,MidpointRounding.AwayFromZero));
        var output=input.ToDictionary(p=>p.Key,p=>p.Value,StringComparer.Ordinal);
        var seen=new HashSet<int>();var pool=new List<MobilePanoFilterProposalInfo>();
        foreach(string name in NativeCategoryOrder)
        {
            if(name is "hero" or "forward_orient")continue;
            foreach(var info in output[name])if((info.StartFrame<1||info.EndFrame<=0)&&seen.Add(info.Proposal.Id))pool.Add(info);
        }
        var pooled=SortIds(pool,i=>i.Proposal.Id);var preparedPool=Prepare(pooled);
        var groups=MobilePanoFilterDeduplicator.Run(preparedPool,64,false).Groups;
        var otherIds=output["other"].Select(i=>i.Proposal.Id).ToHashSet();
        IReadOnlyList<int> other=groups.Where(g=>otherIds.Contains(pooled[g.Representative].Proposal.Id)&&g.Members.All(i=>otherIds.Contains(pooled[i].Proposal.Id))).Select(g=>g.Representative).ToArray();
        if(other.Count>budget)other=Best(other,preparedPool,budget);
        output["other"]=Array.AsReadOnly(other.Order().Select(i=>pooled[i]).ToArray());
        foreach(string name in NativeCategoryOrder)
        {
            cancellationToken.ThrowIfCancellationRequested();var infos=SortIds(output[name],i=>i.Proposal.Id);output[name]=Array.AsReadOnly(infos);
            if(name is "hero" or "forward_orient" or "cutted_forward" or "other")continue;
            bool naive=name is "landscape" or "special_building";
            if(infos.Length<=budget&&!naive)continue;
            var prepared=Prepare(infos);var grouped=MobilePanoFilterDeduplicator.Run(prepared,64,false).Groups;
            var chosen=grouped.Select(g=>g.Representative).ToList();
            if(grouped.Count>=budget)chosen=Best(chosen,prepared,budget).ToList();
            else if(!naive)
            {
                int level=0;
                while(chosen.Count<budget)
                {
                    int before=chosen.Count;
                    foreach(var group in grouped)
                    {
                        if(level>=group.Members.Count)continue;
                        chosen.Add(group.Members[level]);if(chosen.Count>=budget)break;
                    }
                    if(chosen.Count==before)break;level++;
                }
            }
            output[name]=Array.AsReadOnly(SortIds(chosen.Select(i=>infos[i]).ToArray(),i=>i.Proposal.Id));
        }
        return new System.Collections.ObjectModel.ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>>(output);
    }
}
