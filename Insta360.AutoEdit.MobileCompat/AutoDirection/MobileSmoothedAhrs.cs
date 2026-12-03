namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
public readonly record struct MobileSmoothedAhrsResult(int Code,MobileAutoDirectionQuaternion Quaternion);
/// <summary>Original GyroProcessImpl::getSmoothedQuaternion0x6edd8f0.
/// Uses supplied AHRS data without applying the separately stored mean quaternion.</summary>
public sealed class MobileSmoothedAhrs
{
    private readonly double[] _times;
    private readonly MobileAutoDirectionQuaternion[] _quaternions;
    public int Count=>_times.Length;
    public MobileSmoothedAhrs(IReadOnlyList<double> times,IReadOnlyList<MobileAutoDirectionQuaternion> quaternions)
    {
        if(times.Count!=quaternions.Count)throw new ArgumentException("Mismatched AHRS arrays.");
        _times=times.ToArray();_quaternions=quaternions.ToArray();
        for(int i=0;i<_times.Length;i++)if(!double.IsFinite(_times[i])||(i>0&&_times[i]<_times[i-1]))throw new ArgumentException("Unordered AHRS timeline.");
    }
    public MobileSmoothedAhrsResult At(double time)
    {
        if(!double.IsFinite(time))throw new ArgumentOutOfRangeException(nameof(time));
        if(_times.Length<2)return new(2,_times.Length==0?new(0,0,0,1):_quaternions[0]);
        int low=0,high=_times.Length-1;
        while(low+1<high){int middle=(low+high)/2;if(_times[middle]>time)high=middle;else low=middle;}
        if(_times[low+1]<=time)low++;
        if(low>=_quaternions.Length-1)return new(3,_quaternions[^1]);
        double interval=_times[low+1]-_times[low];if(interval<=0)interval+=2.2250738585072014e-308;
        double ratio=(time-_times[low])/interval;
        ratio=ratio<0?0:ratio>1.000001?1:ratio;
        var a=_quaternions[low];var b=_quaternions[low+1];
        double dot=(a.X*b.X+a.Z*b.Z)+(a.Y*b.Y+a.W*b.W),left=1-ratio,right=ratio;
        double absolute=Math.Abs(dot);
        if(absolute<1){double angle=Math.Acos(absolute),sine=Math.Sin(angle);left=Math.Sin((1-ratio)*angle)/sine;right=Math.Sin(ratio*angle)/sine;}
        if(dot<0)right=-right;
        var result=new MobileAutoDirectionQuaternion(a.X*left+b.X*right,a.Y*left+b.Y*right,a.Z*left+b.Z*right,a.W*left+b.W*right);
        double norm=(result.X*result.X+result.Z*result.Z)+(result.Y*result.Y+result.W*result.W);
        if(norm>0){double length=Math.Sqrt(norm);result=new(result.X/length,result.Y/length,result.Z/length,result.W/length);}
        return new(0,result);
    }
    /// <summary>Original getSmoothedMatrix6edd550 including gyro-type3 yaw correction.</summary>
    public (int Code,double[] ColumnMajor) MatrixAt(double time,int gyroType)
    {
        var value=At(time);var q=value.Quaternion;double x=q.X,y=q.Y,z=q.Z,w=q.W;
        double xx=x*(x+x),yy=y*(y+y),zz=z*(z+z),wz=w*(z+z),wy=w*(y+y),wx=(x+x)*w;
        double xz=x*(z+z),yz=y*(z+z);
        double[] m=[1-(yy+zz),Math.FusedMultiplyAdd(x,y+y,wz),xz-wy,
            Math.FusedMultiplyAdd(x,y+y,-wz),1-(xx+zz),yz+wx,xz+wy,yz-wx,1-(xx+yy)];
        if(gyroType==3)
        {
            double angle=-30*(Math.PI/180),c=Math.Cos(angle),sine=Math.Sin(angle);
            for(int row=0;row<3;row++)
            {
                double a=m[row],b=m[3+row];
                m[row]=Math.FusedMultiplyAdd(b,sine,a*c);
                m[3+row]=Math.FusedMultiplyAdd(b,c,-a*sine);
            }
        }
        return(value.Code,m);
    }

}
