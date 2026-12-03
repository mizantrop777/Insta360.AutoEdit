namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original UniTransPlanner transition availability and boring-shot gates.</summary>
public static class MobileAutoFrameTransitionSelection
{
    public const string NoMovement="no_movement-normal";
    public static string PickAvailable(IReadOnlyList<string> candidates,IReadOnlySet<string> used,bool fixedChoices=false,Func<uint>? entropy=null)
    {
        IEnumerable<int> order=fixedChoices?Enumerable.Range(0,candidates.Count):MobileAutoFrameFineShuffle.Indices(candidates.Count,false,entropy);
        foreach(int index in order)if(!used.Contains(candidates[index]))return candidates[index];return string.Empty;
    }
    public static bool IsBoring(MobilePanoFilterShot shot,float firstTimeScaleFactor=1)
    {
        if(shot.Proposal.ClipType is 2 or 3||shot.Proposal.Id==-3||shot.Category is "apei_focus" or "apei_landscape")return false;
        if(shot.TransitionName.Length==0)return true;
        return shot.TransitionName==NoMovement&&Math.Abs((double)(firstTimeScaleFactor-1f))<.000001;
    }
}
