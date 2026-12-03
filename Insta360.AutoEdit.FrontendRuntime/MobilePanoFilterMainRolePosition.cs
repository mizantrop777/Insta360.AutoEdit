namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterRoleObservation(bool Selected,int? Weight);
/// <summary>Original MainRoleAndPartnersFilter::HandlePosItem47d9d9c.
/// Holder IDs/type/activity are preceding native filter state, not inferred here.
/// Null means native appends no observation, distinct from an appended false.</summary>
public static class MobilePanoFilterMainRolePosition
{
    public static MobilePanoFilterRoleObservation? Process(MobilePanoFilterPosItem source,
        IReadOnlyList<MobilePanoFilterPosItem> frame,int width,int height,float proposalDuration,
        string activity,string holderType,IReadOnlySet<int> holderIds,float proximityThreshold)
    {
        var labels=MobilePanoFilterClassNames.Parse(source.Position);
        if(!MobilePanoFilterGroups.AnyOf(activity=="diving"?"person_animal_group":"person_group",labels)
            ||proposalDuration<=1f)return null;
        if(holderIds.Contains(source.ProposalId))return new(true,null);
        var holders=frame.Where(p=>holderIds.Contains(p.ProposalId)).ToArray();
        bool candidate=MobilePanoFilterGroups.AnyOf("sport_equipment_group",labels)||activity=="diving";
        if(!candidate)candidate=holderType switch
        {
            "rider"=>MobilePanoFilterBasicCategories.RidingLabels(labels),
            "skier"=>MobilePanoFilterBasicCategories.SkiingPartners(labels),
            _=>MobilePanoFilterRoleProximity.Any(source,holders,width,height,proximityThreshold)
        };
        // Native map::at deliberately fails if MAIN's key5 weight is absent.
        int weight=(int)source.Position.Weights[5];
        if(holders.Length>0)
        {
            var box=holders[^1].Position.Box;
            double area=box.Width*width*box.Height*height;
            var b=source.Position.Box;
            candidate=area>0.000001&&candidate
                &&b.Height*(b.Width*width)*height/area-(double)0.2f>0.000001;
        }
        return new(candidate,weight);
    }
}
