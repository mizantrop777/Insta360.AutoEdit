namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current OneShot EulerAnglesToMatrix (ZYX) and So3RelativeAngle.
/// Matrices use Eigen column-major order; angles are radians.</summary>
public static class MobileApeiViewGraphRotation
{
    public static double[] FromEuler(double z,double y,double x)
    {
        var (sz,cz)=Math.SinCos(z);var (sy,cy)=Math.SinCos(y);var (sx,cx)=Math.SinCos(x);
        double[] rz=[cz,sz,0,-sz,cz,0,0,0,1],ry=[cy,0,-sy,0,1,0,sy,0,cy],rx=[1,0,0,0,cx,sx,0,-sx,cx];
        return Multiply(Multiply(rz,ry,true),rx,false);
    }

    public static double[] FromView(IReadOnlyList<double> sfovs)
    {
        ArgumentNullException.ThrowIfNull(sfovs);
        if(sfovs.Count<6)throw new ArgumentException("OneShot view needs six SFOV values.",nameof(sfovs));
        // HexRays renders this as 3.14159265; captured caller inputs prove the full Math.PI bits.
        return FromEuler(sfovs[0]*Math.PI/180.0,sfovs[1]*Math.PI/180.0,sfovs[5]*Math.PI/180.0);
    }

    public static double RelativeAngle(IReadOnlyList<double> a,IReadOnlyList<double> b,
        double epsilon=.0001,bool returnCosine=false)
    {
        ArgumentNullException.ThrowIfNull(a);ArgumentNullException.ThrowIfNull(b);
        if(a.Count!=9 || b.Count!=9)throw new ArgumentException("Rotation matrices must contain nine values.");
        double trace=Math.FusedMultiplyAdd(a[6],b[6],Math.FusedMultiplyAdd(a[3],b[3],a[0]*b[0]))
            +Math.FusedMultiplyAdd(a[7],b[7],Math.FusedMultiplyAdd(a[4],b[4],a[1]*b[1]));
        // 460cd10/18 form row2 as a2*b2+(a5*b5+a8*b8), then 460cd20 adds it to rows0/1.
        // HexRays flattens these additions; reassociation changes strict angle decisions.
        trace=trace+(a[2]*b[2]+(a[5]*b[5]+a[8]*b[8]));
        double cosine=(trace-1.0)*.5;
        if(returnCosine)return cosine;
        if(epsilon<=0)return Math.Acos(cosine);
        if(epsilon>=1)throw new ArgumentOutOfRangeException(nameof(epsilon));
        double lower=-(1.0-epsilon),upper=1.0-epsilon;
        if(cosine>=upper)return Math.Acos(upper)+(cosine-upper)*(-1.0/Math.Sqrt(1.0-upper*upper));
        if(cosine<=lower)return Math.Acos(lower)+(cosine-lower)*(-1.0/Math.Sqrt(1.0-lower*lower));
        return Math.Acos(cosine);
    }

    private static double[] Multiply(double[] a,double[] b,bool firstProduct)
    {
        var result=new double[9];
        for(int column=0;column<3;column++)
        {
            int j=column*3;
            for(int row=0;row<2;row++)
                result[j+row]=Math.FusedMultiplyAdd(a[6+row],b[j+2],Math.FusedMultiplyAdd(a[3+row],b[j+1],a[row]*b[j]));
            result[j+2]=firstProduct?a[2]*b[j]+(a[5]*b[j+1]+a[8]*b[j+2]):(a[2]*b[j]+a[5]*b[j+1])+a[8]*b[j+2];
        }
        return result;
    }
}
