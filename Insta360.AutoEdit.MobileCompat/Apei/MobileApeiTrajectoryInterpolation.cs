namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current InterpolateFovQuat460d108. Retains the left view metadata, interpolates
/// geometry/ViewScore and sets intermediate frame indices. It does not pad the trajectory.</summary>
public static class MobileApeiTrajectoryInterpolation
{
    public static MobileApeiSmoothView[] Interpolate(MobileApeiSmoothView left,MobileApeiSmoothView right)
    {
        ArgumentNullException.ThrowIfNull(left);ArgumentNullException.ThrowIfNull(right);
        if(left.Sfovs.Length!=6 || right.Sfovs.Length!=6)throw new ArgumentException("Interpolation requires six geometry values.");
        int gap=checked(right.FrameIndex-left.FrameIndex);if(gap<=1)return [];
        var a=Normalize(Quaternion(left.Sfovs));var b=Normalize(Quaternion(right.Sfovs));
        double dot=(a[2]*b[2]+a[0]*b[0])+(a[3]*b[3]+a[1]*b[1]);
        if(dot<0)for(int i=0;i<4;i++)a[i]=-a[i];dot=Math.Abs(dot);
        var result=new MobileApeiSmoothView[gap-1];
        for(int i=1;i<gap;i++)
        {
            double t=(float)i/(float)gap,u=1.0-t;var q=new double[4];
            if(dot>(double).995f)for(int j=0;j<4;j++)q[j]=b[j]*t+a[j]*u;
            else
            {
                double angle=Math.Acos(dot),sine=Math.Sin(angle);
                if(sine<(double).000001f)Array.Copy(a,q,4);
                else
                {
                    double l=Math.Sin(u*angle)/sine,r=Math.Sin(angle*t)/sine;
                    for(int j=0;j<4;j++)q[j]=Math.FusedMultiplyAdd(a[j],l,b[j]*r);
                }
            }
            q=Normalize(q);double x=q[0],y=q[1],z=q[2],w=q[3];
            double roll=Math.Atan2(Math.FusedMultiplyAdd(2*x,y,(2*z)*w),Math.FusedMultiplyAdd(-z,2*z,Math.FusedMultiplyAdd(-2*y,y,1.0)))*180.0/Math.PI;
            double pitch=Math.Asin(-Math.FusedMultiplyAdd(2*x,z,(-2*y)*w))*180.0/Math.PI;
            double yaw=Math.Atan2(Math.FusedMultiplyAdd(2*y,z,(2*x)*w),Math.FusedMultiplyAdd(-2*y,y,Math.FusedMultiplyAdd(-x,2*x,1.0)))*180.0/Math.PI;
            var sfovs=new[]{yaw,pitch,Math.FusedMultiplyAdd(left.Sfovs[2],u,right.Sfovs[2]*t),Math.FusedMultiplyAdd(left.Sfovs[3],u,right.Sfovs[3]*t),Math.FusedMultiplyAdd(left.Sfovs[4],u,right.Sfovs[4]*t),roll};
            result[i-1]=left with { Sfovs=sfovs,AttributeIndices=(int[])left.AttributeIndices.Clone(),FrameIndex=checked(left.FrameIndex+i),ViewScore=Math.FusedMultiplyAdd(left.ViewScore,u,right.ViewScore*t) };
        }
        return result;
    }
    internal static double[] Quaternion(double[] sfovs)
    {
        double a=sfovs[0]*Math.PI/180.0*.5,b=sfovs[1]*Math.PI/180.0*.5,c=sfovs[5]*Math.PI/180.0*.5;
        double sx=Math.Sin(a),cx=Math.Cos(a),sy=Math.Sin(b),cy=Math.Cos(b),sz=Math.Sin(c),cz=Math.Cos(c);
        return Normalize([Math.FusedMultiplyAdd(sx*cy,cz,-(cx*sy)*sz),Math.FusedMultiplyAdd(cx*sy,cz,(sx*cy)*sz),Math.FusedMultiplyAdd(cx*cy,sz,-(sx*sy)*cz),Math.FusedMultiplyAdd(cx*cy,cz,(sx*sy)*sz)]);
    }
    private static double[] Normalize(double[] q)
    {
        double x=q[0],y=q[1],z=q[2],w=q[3],norm=Math.Sqrt((x*x+z*z)+(y*y+w*w));
        return norm>0?q.Select(v=>v/norm).ToArray():q;
    }
}

