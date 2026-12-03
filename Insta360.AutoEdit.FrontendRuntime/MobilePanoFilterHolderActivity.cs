namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterHolderActivity(string HolderType,string Activity);
/// <summary>Original FindCamHolderType47e07d0. Scene is the detector scene;
/// Activity is the independently derived string consumed by category filters.</summary>
public static class MobilePanoFilterHolderActivityClassifier
{
    public static MobilePanoFilterHolderActivity Classify(string scene,IReadOnlyList<MobilePanoMainProposal> proposals,
        IReadOnlySet<int> holderIds,float ridingThreshold,float skiingThreshold)
    {
        if(scene=="underwater")return new("diver","diving");
        if(scene is "inthesky" or "snow" or "others")
        {
            int eligible=0,aquatic=0;
            foreach(var p in proposals)
            {
                var positions=p.Positions;
                if(p.Id<0||positions.Count<2||(float)unchecked(positions[^1].FrameIndex-positions[0].FrameIndex)/p.FramesPerSecond<2f)continue;
                eligible++;int count=positions.Count(v=>MobilePanoFilterGroups.AnyOf("aqua_animal_group",MobilePanoFilterClassNames.Parse(v)));
                if((float)count/positions.Count>.15f)aquatic++;
            }
            // 0/0 remains NaN in the original and does not select diving.
            if((double)((float)aquatic/eligible)-(double).1f>0.000001)return new("diver","diving");
        }
        int total=0,riding=0,skiing=0,sport=0;
        foreach(var p in proposals)
        {
            if(!holderIds.Contains(p.Id))continue;
            total=unchecked(total+p.Positions.Count);
            foreach(var position in p.Positions)
            {
                var labels=MobilePanoFilterClassNames.Parse(position);
                if(MobilePanoFilterBasicCategories.RidingLabels(labels))riding++;
                else if(MobilePanoFilterBasicCategories.SkiingPartners(labels))skiing++;
                else if(MobilePanoFilterBasicCategories.TravelPartners(labels)&&MobilePanoFilterGroups.AnyOf("sport_equipment_group",labels))sport++;
            }
        }
        float rideRatio=total>0?(float)riding/total:0,skiRatio=total>0?(float)skiing/total:0;
        if(rideRatio>ridingThreshold)return new("rider","riding");
        if(skiRatio>skiingThreshold)return new("skier","ski");
        if(total>0&&(double)((float)sport/total)>.1)return new("sporter","sport");
        return new("traveler","travel");
    }
}
