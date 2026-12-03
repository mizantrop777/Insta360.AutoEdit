using System.Globalization;
using Insta360.AutoEdit.MobileCompat.HybridProtobuf;
namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public readonly record struct MobileHybrid2347AspectRatio(int Width,int Height);
public sealed record MobileHybrid2347MotionKeyframe(string Id,string TargetId,float TimeRatio,
    float YawRadians,float PitchRadians,float RollRadians,float FovRadians,float Distance);
public sealed record MobileHybrid2347MotionTransition(string FromState,string ToState,IReadOnlyList<float> Bezier);
public sealed record MobileHybrid2347MotionAnimation(MobileHybrid2347AspectRatio Ratio,double StartMilliseconds,
    double EndMilliseconds,IReadOnlyList<MobileHybrid2347MotionKeyframe> Keyframes,
    IReadOnlyList<MobileHybrid2347MotionTransition> Transitions,MotionView BackendMotion);
public sealed record MobileHybrid2347MotionPlan(string PackageName,double OriginStartFraction,
    double OriginDurationFraction,IReadOnlyDictionary<int,MobileHybrid2347MotionAnimation> Animations);

/// <summary>Pure preparation portion of2.34.7 MotionViewConverter. Does not write
/// encrypted mobile .cam files, create editor resources or enable the Hybrid backend.
/// A caller must persist every animation successfully before committing an edit bean.</summary>
public static class MobileHybrid2347MotionPreparation
{
    public static MobileHybrid2347MotionPlan? Prepare(CorrectedMotion? correctedMotion,
        double adjustStartMilliseconds,double adjustEndMilliseconds)
    {
        if(correctedMotion is null||correctedMotion.Packages.Count==0)return null;
        // Original Kotlin CollectionsKt.L selects FIRST, not best/nonempty package.
        var package=correctedMotion.Packages.First();var aspects=package.Value.Aspects;
        if(aspects.Count==0)return null;
        double duration=adjustEndMilliseconds-adjustStartMilliseconds;
        if(duration<=0)return null;
        var first=aspects.First().Value;
        double start=Math.Clamp((first.StartTimeMs-adjustStartMilliseconds)/duration,0d,1d);
        double length=Math.Clamp((first.EndTimeMs-first.StartTimeMs)/duration,0d,1d);
        var animations=new Dictionary<int,MobileHybrid2347MotionAnimation>();
        foreach(var pair in aspects)
        {
            var motion=pair.Value;
            var keyframes=motion.CameraStatesTemplate.Select(s=>new MobileHybrid2347MotionKeyframe(s.Id,
                s.TargetId.ToString(CultureInfo.InvariantCulture),s.TimeRatioScope.Count==0?0:(float)s.TimeRatioScope[0],
                DegreesToRadians((float)s.Yaw),DegreesToRadians((float)s.Pitch),DegreesToRadians((float)s.Roll),
                DegreesToRadians((float)s.Fov),(float)s.Distance)).ToArray();
            var transitions=motion.CameraTransitions.Select(t=>new MobileHybrid2347MotionTransition(t.FromState,
                t.ToState,t.BezierCubic.Select(v=>(float)v).ToArray())).ToArray();
            // TimescaleConfigs are not copied into original KMP Animation. Preserve
            // the backend payload here; clip speed conversion is a separate stage.
            animations.Add(pair.Key,new(ToRatio(pair.Key),motion.StartTimeMs,motion.EndTimeMs,keyframes,
                transitions,motion.Clone()));
        }
        return new(package.Key,start,length,animations);
    }
    public static float DegreesToRadians(float value)=>(value*MathF.PI)/180f;
    public static MobileHybrid2347AspectRatio ToRatio(int aspect)=>aspect switch
    {
        1=>new(16,9),2=>new(4,3),4=>new(235,100),8=>new(9,16),16=>new(1,1),32=>new(3,4),_=>new(9,16)
    };
}
