using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Actual no-APEI SortByPriority36970bc and stable SortByShotTime3696ff8.
/// Category rank is independent of numeric ShotPriority; ties use descending
/// average Position.Weight. Time order is stable first-frame then last-frame.</summary>
public static class MobilePanoFilterProjectSort
{
    private static readonly IReadOnlyDictionary<string,int> Ranks=new Dictionary<string,int>(StringComparer.Ordinal)
    {{"doing_highlight",1},{"animal",2},{"baby_kid",3},{"animal_interaction",4},{"baby_kid_interaction",5},{"landscape",6},{"hero",7},{"forward_orient",7},{"",7},{"main_role_and_partners",8},{"cutted_forward",9},{"special_building",10},{"other",11}};
    public static IReadOnlyList<MobilePanoFilterShot> PriorityWithoutApei(IReadOnlyList<MobilePanoFilterShot> shots)
    {
        if(shots.Any(s=>s.Category.Contains("apei",StringComparison.Ordinal)))throw new InvalidDataException("APEI priority routing requires original associated category metadata.");
        return Priority(shots);
    }
    /// <summary>Original comparator0x36ab05c puts categories containing apei
    /// before ordinary ones, then ranks AssociatedCategory for APEI, original
    /// Category otherwise, and scalar average weight for ties.</summary>
    public static IReadOnlyList<MobilePanoFilterShot> Priority(IReadOnlyList<MobilePanoFilterShot> shots)
    {
        var keys=shots.Select(s=>
        {
            bool apei=s.Category.Contains("apei",StringComparison.Ordinal);
            string category=apei?s.AssociatedCategory:s.Category;
            return (Group:apei?0:1,Rank:Ranks.TryGetValue(category,out int rank)?rank:int.MaxValue,Score:-(double)MobilePanoFilterDeduplicator.AverageScore(s.Proposal));
        }).ToArray();
        var ranks=keys.Distinct().Order().Select((key,index)=>(key,index)).ToDictionary(v=>v.key,v=>v.index);
        return Array.AsReadOnly(MobileApeiNativeSort.DescendingIndices(keys.Select(k=>-(double)ranks[k]).ToArray()).Select(i=>shots[i]).ToArray());
    }
    public static IReadOnlyList<MobilePanoFilterShot> Time(IReadOnlyList<MobilePanoFilterShot> shots)
        =>Array.AsReadOnly(shots.OrderBy(s=>s.Proposal.Positions[0].FrameIndex).ThenBy(s=>s.Proposal.Positions[^1].FrameIndex).ToArray());
}
