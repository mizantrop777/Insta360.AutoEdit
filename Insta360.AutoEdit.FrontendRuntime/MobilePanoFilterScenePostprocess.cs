namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original ordered HandleScene47f16e8 including travel-only Hero
/// reclassification47f1918. Uses every first-Hero position, retaining decay
/// pruning, substring gates, mutually exclusive counters and strict epsilons.</summary>
public static class MobilePanoFilterScenePostprocess
{
    public static string ByHero(string activity,IReadOnlyList<MobilePanoFilterProposalInfo> heroes)
    {
        if(heroes.Count==0)return activity;
        var positions=heroes[0].Proposal.Positions;int riding=0,ski=0,sport=0;
        foreach(var position in positions)
        {
            var labels=MobilePanoFilterClassNames.Parse(position);
            if(MobilePanoFilterBasicCategories.RidingLabels(labels))riding++;
            else if(MobilePanoFilterBasicCategories.SkiingPartners(labels))ski++;
            else if(MobilePanoFilterBasicCategories.TravelPartners(labels)&&MobilePanoFilterGroups.AnyOf("sport_equipment_group",labels))sport++;
        }
        if(positions.Count==0)return activity;
        if((double)((float)riding/positions.Count)-.25>.000001)return "riding";
        if((double)((float)ski/positions.Count)-(double).3f>.000001)return "ski";
        if((double)((float)sport/positions.Count)-(double).1f>.000001)return "sport";
        return activity;
    }
    public static string Run(string activity,IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> categories)
    {
        if(activity=="travel")activity=ByHero(activity,categories["hero"]);
        if(activity=="sport")return activity;
        if(activity!="diving")activity=MobilePanoFilterSpecialScene.Rewrite(activity,"animal",categories["animal"]);
        return MobilePanoFilterSpecialScene.Rewrite(activity,"baby_kid",categories["baby_kid"]);
    }
}
