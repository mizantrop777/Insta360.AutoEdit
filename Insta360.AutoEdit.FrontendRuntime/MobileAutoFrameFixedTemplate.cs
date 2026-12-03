namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFixedState(string Id,int TargetId,IReadOnlyList<string> Types,float RealPan,float PanOffset,float RealTilt,float TiltOffset,int PanDirection,int TiltDirection,float TimeRatio,float Roll,float RealFov,float FovScale,float Distance);
public sealed record MobileAutoFrameFixedTemplate(int Status,IReadOnlyList<MobileAutoFrameFixedState> States,IReadOnlyList<MobileAutoFrameTemplateTransition> Transitions,IReadOnlyList<MobileAutoFrameTemplateTimeScale> TimeScales);
/// <summary>Original GenFixedTemplate. Draws each scope in native order,
/// scales effect time into the source, inserts hold endpoints and scales playback.</summary>
public static class MobileAutoFrameFixedTemplateGenerator
{
    public static MobileAutoFrameFixedTemplate Generate(MobileAutoFrameCameraTemplate source,float sourceDuration,float maximumDuration,bool center=false,bool randomize=false,float renderFactor=1,Func<uint>? entropy=null)
    {
        float scale=1,offset=0;if(sourceDuration>maximumDuration){scale=maximumDuration/sourceDuration;if(center)offset=((sourceDuration-maximumDuration)*.5f)/sourceDuration;}
        var states=new List<MobileAutoFrameFixedState>();
        float Sample(IReadOnlyList<float> scope,bool sorted=false)
        {
            if(scope.Count==1||!randomize)return scope[0];float low=scope[0],high=scope[1];if(sorted&&low>=high)(low,high)=(high,low);
            return MobileAutoFrameFineShuffle.Between(low,high,entropy);
        }
        foreach(var s in source.States)
        {
            if(s.TimeScope.Count==0||s.RotateScope.Count==0||s.FovScope.Count==0||s.DistanceScope.Count==0)return new(365,states.AsReadOnly(),Array.Empty<MobileAutoFrameTemplateTransition>(),Array.Empty<MobileAutoFrameTemplateTimeScale>());
            float time=Sample(s.TimeScope),roll=Sample(s.RotateScope,true),fov=Sample(s.FovScope),distance=Sample(s.DistanceScope);
            states.Add(new(s.Id,s.TargetId,s.Types,s.RealPan,s.PanOffset,s.RealTilt,s.TiltOffset,s.PanDirection,s.TiltDirection,MathF.FusedMultiplyAdd(time,scale,offset),roll,s.RealFov,fov,distance));
        }
        if(states.Count==0)return new(365,states.AsReadOnly(),Array.Empty<MobileAutoFrameTemplateTransition>(),Array.Empty<MobileAutoFrameTemplateTimeScale>());
        var transitions=source.Transitions.ToList();var scales=source.TimeScales.Count==0?new List<MobileAutoFrameTemplateTimeScale>{new(0,1,1)}:source.TimeScales.ToList();
        if(scale<1)
        {
            if(center)
            {
                var first=states[0];states.Insert(0,first with{Id="id_add0",TimeRatio=0});
                transitions.Insert(0,new("id_add0",first.Id,Array.AsReadOnly(new[]{.5f,.5f,.5f,.5f})));
            }
            var last=states[^1];states.Add(last with{Id="id_add1",TimeRatio=1});transitions.Add(new(last.Id,"id_add1",Array.AsReadOnly(new[]{.5f,.5f,.5f,.5f})));
            for(int i=0;i<scales.Count;i++)scales[i]=scales[i] with{Start=Math.Clamp(MathF.FusedMultiplyAdd(scale,scales[i].Start,offset),0,1),End=Math.Clamp(MathF.FusedMultiplyAdd(scale,scales[i].End,offset),0,1)};
            if(center)scales.Insert(0,new(0,scales[0].Start,1));
            scales.Add(new(scales[^1].End,1,1));
        }
        for(int i=0;i<scales.Count;i++)scales[i]=scales[i] with{Factor=scales[i].Factor*renderFactor};
        return new(0,states.AsReadOnly(),transitions.AsReadOnly(),scales.AsReadOnly());
    }
}
