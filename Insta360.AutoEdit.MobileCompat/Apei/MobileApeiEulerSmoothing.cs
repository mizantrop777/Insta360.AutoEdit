namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current SmoothForEuler4614c80 mean/bilateral quaternion path.
/// Native windows use repeated endpoints and length2*(window/2)+1.</summary>
public static class MobileApeiEulerSmoothing
{
    public static double[][] Smooth(IReadOnlyList<double[]> values,int window,int sigma1,int sigma2,
        string method,string rotationMode="quat")
    {
        ArgumentNullException.ThrowIfNull(values);ArgumentNullException.ThrowIfNull(method);ArgumentNullException.ThrowIfNull(rotationMode);
        if(rotationMode is "rts" or "savgol" or "rotation")return [];
        if(method is not ("mean" or "bilateral"))throw new NotSupportedException($"Original Euler method '{method}' has not been restored.");
        if(window<1)throw new ArgumentOutOfRangeException(nameof(window));
        if(values.Count==0)return [];
        if(values.Any(v=>v.Length!=3))throw new ArgumentException("Euler input requires three angles.",nameof(values));
        var quaternions=values.Select(v=>ConvertQuaternion(v)).ToArray();
        int half=window/2;var result=new double[values.Count][];
        for(int frame=0;frame<result.Length;frame++)
        {
            var region=new double[checked(2*half+1)][];
            for(int j=0;j<region.Length;j++)region[j]=quaternions[Math.Clamp(frame-half+j,0,quaternions.Length-1)];
            var weights=method=="bilateral"?MobileApeiQuaternionMetrics.BilateralWeights(region,sigma1,sigma2):null;
            result[frame]=ToEuler(MobileApeiQuaternionAverage.Average(region,weights));
        }
        return result;
    }
    /// <summary>ConvertEulerToQuat460af08 TBB worker460fe30: input degrees flag,
    /// one radians multiplication, and no quaternion normalization. This is a
    /// separate native path from the normalized EulerToQuaternion460b14c.</summary>
    public static double[] ConvertQuaternion(IReadOnlyList<double> angles,bool degrees=true)
    {
        if(angles.Count!=3)throw new ArgumentException("Euler conversion requires three angles.",nameof(angles));
        const double radians=0.017453292519943295;
        double a=angles[0],b=angles[1],c=angles[2];
        if(degrees){a*=radians;b*=radians;c*=radians;}
        a*=.5;b*=.5;c*=.5;
        double sx=Math.Sin(a),cx=Math.Cos(a),sy=Math.Sin(b),cy=Math.Cos(b),sz=Math.Sin(c),cz=Math.Cos(c);
        double yx=sy*cx,xy=cy*sx,yy=sy*sx,xx=cy*cx;
        return [Math.FusedMultiplyAdd(xy,cz,-yx*sz),Math.FusedMultiplyAdd(yx,cz,sz*xy),
            Math.FusedMultiplyAdd(xx,sz,-yy*cz),Math.FusedMultiplyAdd(xx,cz,sz*yy)];
    }
    public static double[] ToEuler(IReadOnlyList<double> q)
    {
        if(q.Count!=4)throw new ArgumentException("Euler conversion requires four quaternion components.",nameof(q));
        double x=q[0],y=q[1],z=q[2],w=q[3];
        double roll=Math.Atan2(Math.FusedMultiplyAdd(2*x,y,(2*z)*w),Math.FusedMultiplyAdd(-z,2*z,Math.FusedMultiplyAdd(-2*y,y,1.0)))*180.0/Math.PI;
        double pitch=Math.Asin(-Math.FusedMultiplyAdd(2*x,z,(-2*y)*w))*180.0/Math.PI;
        double yaw=Math.Atan2(Math.FusedMultiplyAdd(2*y,z,(2*x)*w),Math.FusedMultiplyAdd(-2*y,y,Math.FusedMultiplyAdd(-x,2*x,1.0)))*180.0/Math.PI;
        return [yaw,pitch,roll];
    }
}
