namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameTransitionConfiguration(int EffectBudget,IReadOnlyList<string> Opening,IReadOnlyList<string> Ending,IReadOnlySet<string> Excluded);
/// <summary>Original UniTrans Plan prefix before ApplyStoryTrans. Source IDs,
/// merged-source count and speedup type all affect its initial configuration.</summary>
public static class MobileAutoFrameTransitionSetup
{
    public const string Protagonist="protagonist_from_north_pole-normal";
    public const string Push="slow_push-normal",Pull="slow_pull-normal",Follow="look_follow_the_trend-normal",Against="look_against_the_trend-normal";
    public static MobileAutoFrameTransitionConfiguration ForMovie(IReadOnlyList<MobilePanoFilterShot> shots,string activity,bool onChest=false)
    {
        if(shots.Count==0)return new(-1,Array.AsReadOnly(new[]{Protagonist,Follow,Against,Push}),Array.AsReadOnly(new[]{Follow,Against,Pull}),new HashSet<string>(StringComparer.Ordinal));
        int budget=(int)(shots.Count*.3);
        foreach(var shot in shots){if(shot.MergedFilterIds.Count>=2)budget--;if(shot.ShotType==3)budget--;}
        var excluded=new HashSet<string>(StringComparer.Ordinal);if(activity is "riding" or "baby_kid"||onChest)excluded.Add(Protagonist);
        return new(Math.Max(0,budget),Array.AsReadOnly(shots[0].Id==0?new[]{Protagonist,Push,Follow}:new[]{Push}),Array.AsReadOnly(shots[^1].Id==0?new[]{Pull,Follow}:new[]{Pull}),excluded);
    }
}
