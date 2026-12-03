using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameTemplateState(string Id,int TargetId,IReadOnlyList<string> Types,float RealPan,float PanOffset,float RealTilt,float TiltOffset,float RealFov,
    int PanDirection,int TiltDirection,IReadOnlyList<float> TimeScope,IReadOnlyList<float> RotateScope,IReadOnlyList<float> FovScope,IReadOnlyList<float> DistanceScope);
public sealed record MobileAutoFrameTemplateTransition(string FromState,string ToState,IReadOnlyList<float> Bezier);
public sealed record MobileAutoFrameTemplateTimeScale(float Start,float End,float Factor);
public sealed record MobileAutoFrameCameraTemplate(IReadOnlyList<MobileAutoFrameTemplateState> States,IReadOnlyList<MobileAutoFrameTemplateTransition> Transitions,IReadOnlyList<MobileAutoFrameTemplateTimeScale> TimeScales);
/// <summary>Original UniTransTemplateGenerator::ParserTemplateJson, including
/// relative offsets, half-turn counts and FOV scopes normalized by real FOV.</summary>
public static class MobileAutoFrameCameraTemplateParser
{
    private static bool PanFixed(IReadOnlyList<string> types)=>types.Any(t=>t is "fix_pan" or "same_pan");
    private static bool TiltFixed(IReadOnlyList<string> types)=>types.Any(t=>t is "fix_tilt" or "same_tilt");
    public static MobileAutoFrameCameraTemplate Parse(JToken json)
    {
        IReadOnlyList<float> Values(JToken element,string key)=>Array.AsReadOnly(element.Required(key).ArrayItems().Select(v=>v.SingleValue()).ToArray());
        var states=new List<MobileAutoFrameTemplateState>();
        foreach(var row in json.Required("cameraStatesTemplate").ArrayItems())
        {
            var types=Array.AsReadOnly(row.Required("type").ArrayItems().Select(v=>v.StringValue()!).ToArray());
            float pan=row.Required("realPan").SingleValue(),tilt=row.Required("realTilt").SingleValue(),fov=row.Required("realFov").SingleValue();
            int panDirection=0,tiltDirection=0;
            if(states.Count>0)
            {
                var previous=states[^1];
                if(!PanFixed(types)&&!PanFixed(previous.Types))panDirection=(int)((pan-previous.RealPan)/180f);
                if(!TiltFixed(types)&&!TiltFixed(previous.Types))tiltDirection=(int)((tilt-previous.RealTilt)/90f);
            }
            states.Add(new(row.Required("id").StringValue()!,row.Required("targetId").Int32Value(),types,pan,row.Required("pan").SingleValue()-pan,tilt,row.Required("tilt").SingleValue()-tilt,fov,
                panDirection,tiltDirection,Values(row,"timeRatioScope"),Values(row,"rotateScope"),Array.AsReadOnly(Values(row,"fovScope").Select(v=>v/fov).ToArray()),Values(row,"distanceScope")));
        }
        var transitions=json.Required("cameraTransitions").ArrayItems().Select(r=>new MobileAutoFrameTemplateTransition(r.Required("fromState").StringValue()!,r.Required("toState").StringValue()!,Values(r,"bezierCubic"))).ToArray();
        var scales=json.TryProperty("timescaleConfigs",out var scaleRows)&&scaleRows.Type==JTokenType.Array?scaleRows.ArrayItems().Select(r=>new MobileAutoFrameTemplateTimeScale(r.Required("startTimeRatio").SingleValue(),r.Required("endTimeRatio").SingleValue(),r.Required("factor").SingleValue())).ToArray():Array.Empty<MobileAutoFrameTemplateTimeScale>();
        if(scales.Length==0)scales=[new(0,1,1)];
        return new(states.AsReadOnly(),Array.AsReadOnly(transitions),Array.AsReadOnly(scales));
    }
}
