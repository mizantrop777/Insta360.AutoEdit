namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFovState(float Fov,IReadOnlyList<string> Types);
/// <summary>Original UniTransRunner ScaleFovs. Asteroid and fixed FOV states
/// are excluded from both range measurement and final scaling.</summary>
public static class MobileAutoFrameCameraFovScaling
{
    public static IReadOnlyList<float> Scale(IReadOnlyList<MobileAutoFrameFovState> states,float minimum=.3f,float maximum=.55f)
    {
        bool Exempt(MobileAutoFrameFovState s)=>s.Types.Any(t=>t is "asteroid" or "fix_fov");
        float low=10000,high=0;
        foreach(var s in states){if(Exempt(s))continue;if(s.Fov>high)high=s.Fov;if(s.Fov<low)low=s.Fov;}
        float multiplier=low<minimum?minimum/low:1;if(high>maximum)multiplier=maximum/high;
        return Array.AsReadOnly(states.Select(s=>Exempt(s)?s.Fov:Math.Clamp(multiplier*s.Fov,minimum,maximum)).ToArray());
    }
}
