using System.Numerics;
namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public readonly record struct MobileCameraSplineSample(float FovRadians,float Distance,float PreRollRadians,float PitchRadians,float YawRadians,Quaternion Rotation);

/// <summary>JsonParse camera spline route with useBezier=true and null Panini.
/// Object/target composition is a subsequent operation and is not included here.</summary>
public sealed class MobileAutoFrameCameraSpline
{
    private readonly MobileContinuousBezierSpline[] _curves;
    public MobileAutoFrameCameraSpline(MobileAutoFrameAnimation animation)
    {
        if(animation.CameraStates.Count<2||animation.CameraTransitions.Count!=animation.CameraStates.Count-1)
            throw new InvalidDataException("Camera spline requires adjacent states and transitions.");
        var segments=animation.CameraTransitions.Select(t=>new MobileSplineSegment((float)t.Curve.X1,(float)t.Curve.Y1,(float)t.Curve.X2,(float)t.Curve.Y2)).ToArray();
        _curves=new MobileContinuousBezierSpline[5];
        for(int axis=0;axis<5;axis++)
        {
            int k=axis;
            var points=animation.CameraStates.Select(s=>
            {
                var v=s.Info;float component=k switch{0=>v.PanDegrees,1=>v.TiltDegrees,2=>v.RotateDegrees,3=>v.FovDegrees,_=>v.DistanceUnits};
                return new MobileSplinePoint(v.TimeRatio,k==4?component:(float)((double)component/180*Math.PI));
            }).ToArray();
            _curves[axis]=new(points,segments);
        }
    }
    public MobileCameraSplineSample Evaluate(double ratio)
    {
        Span<float> values=stackalloc float[5];
        for(int i=0;i<5;i++)
        {
            if(!_curves[i].TryEvaluate(ratio,out double v))throw new ArgumentOutOfRangeException(nameof(ratio),"Time is outside the camera spline.");
            values[i]=(float)v;
        }
        return new(values[3],values[4],values[2],values[1],values[0],QuatFromEulerYzx(values[0],0,values[1]));
    }
    // Native HFA return is quaternion x,y,z,w. Three sincos(double) calls,
    // narrowed to float before the original fused products (455b4a4).
    public static Quaternion QuatFromEulerYzx(float yaw,float roll,float pitch)
    {
        float sr=(float)Math.Sin((double)roll*.5),cr=(float)Math.Cos((double)roll*.5);
        float sy=(float)Math.Sin((double)yaw*.5),cy=(float)Math.Cos((double)yaw*.5);
        float sp=(float)Math.Sin((double)pitch*.5),cp=(float)Math.Cos((double)pitch*.5);
        float a=cy*sp,b=sy*cp,c=sy*sp,d=cy*cp;
        return new(MathF.FusedMultiplyAdd(a,cr,-(b*sr)),MathF.FusedMultiplyAdd(b,cr,a*sr),
            MathF.FusedMultiplyAdd(d,sr,-(c*cr)),MathF.FusedMultiplyAdd(d,cr,c*sr));
    }
}
