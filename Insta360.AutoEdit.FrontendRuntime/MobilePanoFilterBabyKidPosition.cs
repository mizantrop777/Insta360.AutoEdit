namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterBabyKidObservation(bool Kid,bool NearMainRole,bool? NoOtherKid);
/// <summary>Original BabyKidFilter::HandlePosItem47e32fc. The original passes
/// height,width to the common proximity helper; preserve that actual order.</summary>
public static class MobilePanoFilterBabyKidPosition
{
    private static bool IsKid(MobilePanoMainPosition p)=>MobilePanoFilterGroups.AnyOf("baby_kid_group",MobilePanoFilterClassNames.Parse(p));
    public static MobilePanoFilterBabyKidObservation Process(MobilePanoFilterPosItem source,
        IReadOnlyList<MobilePanoFilterPosItem> frame,int width,int height,IReadOnlySet<int> mainRoleIds,float proximityThreshold)
    {
        bool kid=IsKid(source.Position);
        if(mainRoleIds.Contains(source.ProposalId))return new(kid,true,null);
        var holders=frame.Where(p=>mainRoleIds.Contains(p.ProposalId)).ToArray();
        bool noOtherKid=!frame.Any(p=>p.ProposalId!=source.ProposalId&&IsKid(p.Position));
        bool near=MobilePanoFilterRoleProximity.Any(source,holders,height,width,proximityThreshold);
        return new(kid,near,noOtherKid);
    }
}
