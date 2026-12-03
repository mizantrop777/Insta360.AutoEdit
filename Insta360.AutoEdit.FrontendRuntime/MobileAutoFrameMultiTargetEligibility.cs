namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original MultiTargetsRunner::IsShotUsabelForMultiTarget.
/// Bounds deliberately use the count of Movie's raw Forward positions.</summary>
public static class MobileAutoFrameMultiTargetEligibility
{
    public static bool IsUsable(MobilePanoFilterShot shot,MobilePanoMainProposal forward,bool requireForward)
    {
        if(shot.Picked||shot.Category is "doing_highlight" or "baby_kid_interaction" or "animal_interaction")return false;
        if(requireForward&&forward.Positions.Count==0)return false;
        if(shot.Proposal.Positions.Count==0)throw new ArgumentException("Multi-target candidate must have positions.",nameof(shot));
        float count=forward.Positions.Count;
        return .3f*count<=shot.Proposal.Positions[0].FrameIndex&&.8f*count>=shot.Proposal.Positions[^1].FrameIndex;
    }
}
