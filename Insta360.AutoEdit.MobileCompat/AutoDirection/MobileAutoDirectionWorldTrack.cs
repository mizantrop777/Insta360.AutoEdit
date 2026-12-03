namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
public readonly record struct MobileAutoDirectionVector(double X,double Y,double Z);

/// <summary>Original System::getDirectionInWorldSystem and ins::slerp.
/// Direction vectors are interpolated on the sphere; these are not Euler angles
/// or the camera-animation scalar interpolation used later by AutoFrame.</summary>
public sealed class MobileAutoDirectionWorldTrack
{
    private readonly double[] _times;
    private readonly MobileAutoDirectionVector[] _directions;
    public MobileAutoDirectionWorldTrack(IReadOnlyList<double> times,IReadOnlyList<MobileAutoDirectionVector> directions)
    {
        if(times.Count<2 || times.Count!=directions.Count) throw new ArgumentException("World-direction track requires at least two matching samples.");
        _times=times.ToArray();_directions=directions.ToArray();
        for(int i=0;i<_times.Length;i++) if(!double.IsFinite(_times[i]) || (i>0 && _times[i]<_times[i-1])) throw new ArgumentException("Unordered world-direction timestamps.");
    }
    public MobileAutoDirectionVector At(double timestamp,bool zeroZ=false)
    {
        int low=0,high=_times.Length-1;
        while(low+1<high)
        {int middle=(low+high)/2;if(_times[middle]>timestamp) high=middle;else low=middle;}
        if(_times[low+1]<=timestamp) low++;
        // The original extrapolates before the first timestamp. It clamps only
        // after the last sample; do not introduce a symmetric clamp.
        var value=low+1>=_times.Length ? _directions[^1]:Slerp(_directions[low],_directions[low+1],(timestamp-_times[low])/(_times[low+1]-_times[low]));
        return zeroZ ? value with {Z=0}:value;
    }
    public static MobileAutoDirectionVector Slerp(MobileAutoDirectionVector a,MobileAutoDirectionVector b,double ratio)
    {
        double dot=a.Z*b.Z+(a.X*b.X+a.Y*b.Y),left=1-ratio,right=ratio;
        if(dot<=.9995d)
        {
            double sine=Math.Sqrt(Math.FusedMultiplyAdd(-dot,dot,1d));
            double angle=Math.Atan2(sine,dot);
            left=Math.Sin((1-ratio)*angle)/sine;right=Math.Sin(angle*ratio)/sine;
        }
        return new(a.X*left+b.X*right,a.Y*left+b.Y*right,left*a.Z+right*b.Z);
    }
}
