namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original SpecialTransProcessor behavior for the general group.
/// Freeze-normal replaces the time map; other preset suffixes keep their map.</summary>
public static class MobileAutoFrameGeneralEffects
{
    public static IReadOnlyList<MobileAutoFrameTemplateTimeScale> Apply(string transition,IReadOnlyList<MobileAutoFrameTemplateTimeScale> scales)
        =>transition=="freeze-normal"?Array.AsReadOnly(new[]{new MobileAutoFrameTemplateTimeScale(0,.375f,1),new(.375f,.625f,2.5f),new(.625f,1,1)}):Array.AsReadOnly(scales.ToArray());
}
