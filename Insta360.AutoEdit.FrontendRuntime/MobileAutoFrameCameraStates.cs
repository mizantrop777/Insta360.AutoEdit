using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameCameraInput(MobileAutoFrameFixedState Template,MobilePanoMainCropBox Box,float VerticalBias,float Distance);
public sealed record MobileAutoFrameGeneratedCameraState(string Id,float TimeRatio,float Pitch,float Yaw,float Roll,float Fov,float Distance);
/// <summary>Original UniTrans camera state composition after pose selection,
/// before SpecialTransProcessor. Source box selection remains explicit input.</summary>
public static class MobileAutoFrameCameraStates
{
    public static IReadOnlyList<MobileAutoFrameGeneratedCameraState> Compose(IReadOnlyList<MobileAutoFrameCameraInput> inputs,int width,int height,bool onChest=false)
    {
        var view=MobilePanoViewTransformer.ForAutoFrame(width,height,onChest);var states=new List<MobileAutoFrameGeneratedCameraState>();var fovs=new List<MobileAutoFrameFovState>();
        float previousYaw=0,previousPitch=0,previousFov=0,previousRoll=0,previousDistance=0;
        foreach(var input in inputs)
        {
            var s=input.Template;var box=input.Box;bool Has(string name)=>s.Types.Contains(name,StringComparer.Ordinal);
            var center=MobilePanoTargetGeometry.BoundingBoxCenter(box.X,box.Y,box.Width,box.Height,width,height,true,input.VerticalBias);
            float yaw=-((center.X/width)-.5f)*360f,pitch=-((center.Y/height)-.5f)*180f;
            if(states.Count>0)
            {
                if(Math.Abs(yaw-previousYaw)>180f)yaw=MathF.FusedMultiplyAdd(yaw-previousYaw>0?-1f:1f,360f,yaw);
                if(Math.Abs(pitch-previousPitch)>90f)pitch=MathF.FusedMultiplyAdd(pitch-previousPitch>0?-1f:1f,180f,pitch);
            }
            previousYaw=yaw;previousPitch=pitch;
            var transformed=view.Transform(box.X,box.Y,box.Width,box.Height,true);float fov=transformed.HorizontalFovHalfTurnFraction*s.FovScale,distance=input.Distance,roll=s.Roll;
            if(states.Count>0){if(Has("same_fov"))fov=previousFov;if(Has("same_distance"))distance=previousDistance;if(Has("same_roll"))roll=previousRoll;}
            previousFov=fov;previousDistance=Math.Clamp(distance,0,1);previousRoll=roll;
            float outputYaw=Has("fix_pan")?s.RealPan:(yaw+s.PanOffset)+((360f*s.PanDirection)*.5f);
            float outputPitch=Has("fix_tilt")?s.RealTilt:(pitch+s.TiltOffset)+((180f*s.TiltDirection)*.5f);
            if(Has("fix_fov")||Has("asteroid"))fov=s.RealFov;
            if(Has("fix_distance")||Has("asteroid"))distance=s.Distance;else distance=previousDistance;
            distance=Math.Clamp(distance,0,1);fovs.Add(new(fov,s.Types));states.Add(new(s.Id,s.TimeRatio,outputPitch,outputYaw,roll,0,distance));
        }
        var scaled=MobileAutoFrameCameraFovScaling.Scale(fovs,minimum:onChest?.25f:.3f);
        for(int i=0;i<states.Count;i++){bool absolute=fovs[i].Types.Any(t=>t is "asteroid" or "fix_fov");states[i]=states[i] with{Fov=absolute?scaled[i]:scaled[i]*180f};}
        return states.AsReadOnly();
    }
}
