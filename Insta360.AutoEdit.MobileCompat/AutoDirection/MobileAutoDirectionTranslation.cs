namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

/// <summary>SolveTranLS parent (0x3f707a0): covariance of epipolar normals,
/// smallest right singular vector, then the original positive-depth sign vote.
/// SVD is an explicit numeric backend, not an assumed fixed direction.</summary>
public static class MobileAutoDirectionTranslation
{
    public static MobileAutoDirectionVector Solve(IReadOnlyList<MobileAutoDirectionVector> first,
        IReadOnlyList<MobileAutoDirectionVector> second, Func<double[],double[]> smallestRightSingularVector)
    {
        if(first.Count!=second.Count) throw new ArgumentException("Direction correspondence counts differ.");
        double[] matrix=new double[9];
        for(int i=0;i<first.Count;i++)
        {
            var a=first[i];var b=second[i];
            double x=-(a.Y*b.Z)+b.Y*a.Z, y=a.X*b.Z-b.X*a.Z, z=b.X*a.Y-a.X*b.Y;
            matrix[0]+=x*x;matrix[1]+=x*y;matrix[2]+=z*x;
            matrix[3]+=x*y;matrix[4]+=y*y;matrix[5]+=z*y;
            matrix[6]+=x*z;matrix[7]+=y*z;matrix[8]+=z*z;
        }
        double[] v=smallestRightSingularVector(matrix);
        if(v.Length!=3 || v.Any(x=>!double.IsFinite(x))) throw new InvalidOperationException("Invalid least-squares singular vector.");
        var t=new MobileAutoDirectionVector(v[0],v[1],v[2]);int positive=0;
        for(int i=0;i<first.Count;i++)
        {
            var a=first[i];var b=second[i];double aa,bb,ab,bt,at,den,pa,pb;
            // The native loop vectorizes complete groups of four; tail scalar
            // operations have different fusion. Preserve the two boundaries.
            if(i<first.Count/4*4)
            {
                aa=Fma(a.Z,a.Z,Fma(a.X,a.X,a.Y*a.Y));
                bb=Fma(b.Z,b.Z,Fma(b.X,b.X,b.Y*b.Y));
                ab=Fma(-b.Z,a.Z,Fma(-b.X,a.X,b.Y*-a.Y));
                bt=Fma(-t.Z,b.Z,Fma(-t.X,b.X,-t.Y*b.Y));
                at=Fma(t.Z,a.Z,Fma(t.X,a.X,-a.Y*-t.Y));
                den=Fma(bb,aa,ab*-ab);
                pa=Fma(bb,at,ab*-bt);pb=Fma(bt,aa,at*-ab);
                if(Math.Abs(den)<BitConverter.Int64BitsToDouble(0x3D71979980000000L))
                    den=BitConverter.Int64BitsToDouble(den>0 ? 0x3D71979980000000L:unchecked((long)0xBD719799812DEA11UL));
            }
            else
            {
                aa=a.Y*a.Y+a.X*a.X+a.Z*a.Z;bb=b.Y*b.Y+b.X*b.X+b.Z*b.Z;
                ab=-(a.Y*b.Y)-a.X*b.X-a.Z*b.Z;
                bt=-t.Y*b.Y+b.X*-t.X+b.Z*-t.Z;
                at=-(a.Y*-t.Y)-a.X*-t.X+a.Z*t.Z;
                den=aa*bb-ab*ab;pa=at*bb-bt*ab;pb=aa*bt-ab*at;
                if(Math.Abs(den)<9.99999996e-13d)
                    den=BitConverter.Int64BitsToDouble(den>0 ? 0x3D71979980000000L:unchecked((long)0xBD719799812DEA11UL));
            }
            if(pa/den>0 && pb/den>0) positive++;
        }
        return 2*positive>=first.Count ? t:new(-t.X,-t.Y,-t.Z);
    }
    private static double Fma(double a,double b,double c)=>Math.FusedMultiplyAdd(a,b,c);
}
