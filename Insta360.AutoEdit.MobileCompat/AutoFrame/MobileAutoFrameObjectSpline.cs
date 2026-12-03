using Insta360.AutoEdit.Core.Services;
using System.Numerics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.MobileCompat.AutoFrame;
public readonly record struct MobileObjectSplineSample(float PreRollRadians,float PitchRadians,float YawRadians,Quaternion Rotation);
/// <summary>Original JsonParse object curve route. This layer is composed after the camera layer.</summary>
public sealed class MobileAutoFrameObjectSpline
{
    private readonly MobileContinuousBezierSpline[] _curves;
    public MobileAutoFrameObjectSpline(MobileAutoFrameAnimation animation)
    {
        var states=animation.Raw.Required("objectStates").ArrayItems().ToArray();
        var transitions=animation.Raw.Required("objectTransitions").ArrayItems().ToArray();
        if(states.Length<2||transitions.Length!=states.Length-1)throw new InvalidDataException("Invalid object spline state/transition counts.");
        var segments=transitions.Select(t=>
        {
            var b=t.Required("bezierCubic");return new MobileSplineSegment(b.ArrayItem(0).SingleValue(),b.ArrayItem(1).SingleValue(),b.ArrayItem(2).SingleValue(),b.ArrayItem(3).SingleValue());
        }).ToArray();
        string[] fields=["yaw","pitch","roll"];_curves=new MobileContinuousBezierSpline[3];
        for(int axis=0;axis<3;axis++)
        {
            int k=axis;_curves[k]=new(states.Select(s=>new MobileSplinePoint(s.Required("timeRatio").SingleValue(),(float)((double)s.Required(fields[k]).SingleValue()/180*Math.PI))).ToArray(),segments);
        }
    }
    public MobileObjectSplineSample Evaluate(double ratio)
    {
        Span<float> a=stackalloc float[3];
        for(int k=0;k<3;k++)
        {
            if(!_curves[k].TryEvaluate(ratio,out double value))throw new ArgumentOutOfRangeException(nameof(ratio));a[k]=(float)value;
        }
        return new(a[2],a[1],a[0],MobileAutoFrameCameraSpline.QuatFromEulerYzx(a[0],0,a[1]));
    }
}
