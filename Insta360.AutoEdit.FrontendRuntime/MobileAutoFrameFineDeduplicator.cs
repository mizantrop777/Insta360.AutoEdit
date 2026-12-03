using System.Collections.ObjectModel;
using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFineDedupResult(IReadOnlyList<MobilePanoFilterShot> Selected,IReadOnlyDictionary<int,IReadOnlyList<int>> Groups);
/// <summary>Original PriorDeduplicator::DedupPrior. Groups use input indices;
/// priority5 bypasses suppression even if an earlier group already contains it.</summary>
public static class MobileAutoFrameFineDeduplicator
{
    public static IReadOnlyList<MobilePanoFilterShot> PickAlternatives(IReadOnlyList<MobilePanoFilterShot> shots,MobileAutoFrameFineDedupResult deduplicated,float budgetSeconds)
    {
        var order=MobilePanoNativeIntMapOrder.ForInsertions(deduplicated.Groups.Keys);var cursors=order.ToDictionary(i=>i,_=>0);var output=new List<MobilePanoFilterShot>();
        while(budgetSeconds>0)
        {
            bool added=false;
            foreach(int representative in order)
            {
                var members=deduplicated.Groups[representative];int cursor=cursors[representative];if(cursor>=members.Count)continue;
                var shot=shots[members[cursor]];cursors[representative]=cursor+1;output.Add(shot with{Proposal=shot.Proposal.Copy()});budgetSeconds-=MobilePanoFilterShotCore.Duration(shot.Proposal);added=true;
            }
            if(!added)break;
        }
        return output.AsReadOnly();
    }
    public static MobileAutoFrameFineDedupResult Run(IReadOnlyList<MobilePanoFilterShot> shots,float threshold,int missingDimension=64)
    {
        var features=shots.Select(s=>MobilePanoFilterDeduplicator.MeanHistogram(s.Proposal,missingDimension)).ToArray();
        var scores=shots.Select(s=>MobilePanoFilterDeduplicator.AverageScore(s.Proposal)).ToArray();
        var order=Enumerable.Range(0,shots.Count).OrderByDescending(i=>scores[i]).ToArray();
        var used=new HashSet<int>();var groups=new Dictionary<int,IReadOnlyList<int>>();
        for(int i=0;i<order.Length;i++)
        {
            int representative=order[i];if(shots[representative].Priority!=5&&used.Contains(representative))continue;
            var members=new List<int>();
            for(int j=i+1;j<order.Length;j++)
            {
                int candidate=order[j];if(shots[candidate].Priority>shots[representative].Priority||used.Contains(candidate))continue;
                if(MobilePanoFilterDeduplicator.Similarity(features[representative],features[candidate])>=threshold)
                {members.Add(candidate);used.Add(candidate);}
            }
            groups[representative]=Array.AsReadOnly(MobileApeiNativeSort.DescendingIndices(members.Select(k=>(double)scores[k]).ToArray()).Select(k=>members[k]).ToArray());
        }
        var selected=MobilePanoNativeIntMapOrder.ForInsertions(groups.Keys).Select(i=>shots[i] with{Proposal=shots[i].Proposal.Copy()}).ToArray();
        return new(MobilePanoFilterProjectSort.Time(selected),new ReadOnlyDictionary<int,IReadOnlyList<int>>(groups));
    }
}
