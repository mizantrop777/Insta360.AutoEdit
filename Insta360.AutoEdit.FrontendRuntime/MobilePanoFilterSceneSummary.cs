using System.Collections.ObjectModel;
using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterSceneSummary(string Scene,IReadOnlyDictionary<string,int> Counts,IReadOnlyList<string> RankedNames);
/// <summary>Original MainRole HandleSpecialProposal47dae54. Votes exact raw
/// scene labels, and reproduces the actual unordered-map iteration before
/// native sorting (including tied counts). Inthesky has a fallback rule.</summary>
public static class MobilePanoFilterSceneSummarizer
{
    private static readonly string[] NativeMapOrder=["waterside","onroad","underwater","inthesky","others","snow"];
    public static MobilePanoFilterSceneSummary Summarize(IReadOnlyList<string> rawSceneNames)
    {
        var counts=NativeMapOrder.ToDictionary(n=>n,_=>0,StringComparer.Ordinal);
        foreach(string name in rawSceneNames){string key=counts.ContainsKey(name)?name:"others";counts[key]=unchecked(counts[key]+1);}
        var order=MobileApeiNativeSort.DescendingIndices(NativeMapOrder.Select(n=>(double)counts[n]).ToArray()).Select(i=>NativeMapOrder[i]).ToArray();
        string scene=order[0];
        if(scene=="inthesky")
        {
            scene="others";
            for(int i=1;i<order.Length;i++)
                if((double)((float)counts[order[i]]/rawSceneNames.Count)-(double).05f>0.000001){scene=order[i];break;}
        }
        return new(scene,new ReadOnlyDictionary<string,int>(counts),Array.AsReadOnly(order));
    }
}
