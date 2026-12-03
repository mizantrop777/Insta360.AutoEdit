namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public readonly record struct MobileAutoDirectionQuaternion(double X,double Y,double Z,double W);

/// <summary>Original direction smoothing's axis-angle conversions and
/// in-place QuaternionBoxFilter. The input vector is an axis-angle vector.</summary>
public static class MobileAutoDirectionQuaternionMath
{
    public static MobileAutoDirectionVector Rotate(MobileAutoDirectionQuaternion q,MobileAutoDirectionVector v)
    {
        double x=2*Math.FusedMultiplyAdd(q.Y,v.Z,-q.Z*v.Y);
        double y=2*Math.FusedMultiplyAdd(q.Z,v.X,-q.X*v.Z);
        double z=2*Math.FusedMultiplyAdd(q.X,v.Y,-q.Y*v.X);
        double cx=Math.FusedMultiplyAdd(q.Y,z,-q.Z*y);
        double cy=Math.FusedMultiplyAdd(q.Z,x,-q.X*z);
        double cz=Math.FusedMultiplyAdd(q.X,y,-q.Y*x);
        return new((v.X+x*q.W)+cx,(v.Y+y*q.W)+cy,(v.Z+z*q.W)+cz);
    }
    public static MobileAutoDirectionQuaternion FromRotationVector(MobileAutoDirectionVector v)
    {
        double length=Math.Sqrt(v.Z*v.Z+(v.X*v.X+v.Y*v.Y));
        if(length>=0)
        {
            double sine=Math.Sin(length*.5),cosine=Math.Cos(length*.5);
            // Zero length intentionally follows the original division branch;
            // it produces NaN xyz. No silent zero->identity correction here.
            return new(v.X/length*sine,v.Y/length*sine,v.Z/length*sine,cosine);
        }
        return new(0,0,0,1);
    }
    public static MobileAutoDirectionVector ToRotationVector(MobileAutoDirectionQuaternion q)
    {
        double half=Math.Acos(q.W),sine=Math.Sin(half);
        if(sine<=0) return default;
        double angle=half+half;if(angle>Math.PI) angle-=Math.Tau;
        return new(q.X*angle/sine,q.Y*angle/sine,angle*q.Z/sine);
    }
    public static MobileAutoDirectionQuaternion[] BoxFilter(IReadOnlyList<MobileAutoDirectionQuaternion> input,int window)
    {
        var source=input.ToArray();var result=input.ToArray();int count=source.Length;
        int half=Math.Min(count/2-1,window/2);
        if(half<2 || 2*half+2>=count) return result;
        double[] covariance=new double[16];
        void Accumulate(MobileAutoDirectionQuaternion q,bool add)
        {
            double[] v=[q.X,q.Y,q.Z,q.W];
            for(int col=0;col<4;col++) for(int row=0;row<4;row++)
            {
                double product=v[row]*v[col];int index=col*4+row;
                covariance[index]=add ? covariance[index]+product:covariance[index]-product;
            }
        }
        void Write(int index)
        {
            var v=MobileAutoDirectionJacobiSvd.DominantLeftSingularVector4x4(covariance);
            result[index]=new(v[0],v[1],v[2],v[3]);
        }
        for(int i=0;i<=2*half;i++)
        {Accumulate(source[i],true);if((i&1)==0) Write(i/2);}
        for(int i=0;i<count-(2*half+1);i++)
        {Accumulate(source[2*half+1+i],true);Accumulate(source[i],false);Write(half+1+i);}
        for(int i=0;i<=2*half;i++)
        {
            Accumulate(source[count-2*half-1+i],false);
            int remaining=2*half-i;
            if((remaining&1)==1) Write(count-1-remaining/2);
        }
        return result;
    }
}
