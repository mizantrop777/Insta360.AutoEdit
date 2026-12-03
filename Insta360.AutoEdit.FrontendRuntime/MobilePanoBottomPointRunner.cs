using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public readonly record struct MobilePanoBottomPoint(float X,float Y);
/// <summary>Original BottomPointRunner geometry and first-observation/hold
/// semantics. Matrix storage is Eigen column-major, not a guessed viewport.</summary>
public sealed class MobilePanoBottomPointRunner(int width,int height,int fps,string battery,bool normalized)
{
    private readonly Dictionary<int,MobilePanoBottomPoint> _points=[];
    private int _first=-1;
    public MobilePanoBottomPoint Get(ReadOnlySpan<double> m)
    {
        if(m.Length!=9)throw new ArgumentException("Expected column-major 3x3 matrix.");
        double F(double a,double b,double c)=>Math.FusedMultiplyAdd(a,b,c);
        double c21=F(m[3],m[7],-m[6]*m[4]),c17=F(m[4],m[8],-m[7]*m[5]),c19=F(m[5],m[6],-m[8]*m[3]);
        double inv=1/(c21*m[2]+(m[0]*c17+m[1]*c19));
        double c6=F(m[8],m[0],-m[2]*m[6]),c5=F(m[7],m[2],-m[1]*m[8]);
        double c25=F(m[6],m[1],-m[0]*m[7]),c23=F(m[2],m[3],-m[5]*m[0]);
        double c18=F(m[5],m[1],-m[4]*m[2]),c3=F(m[0],m[4],-m[3]*m[1]);
        double bx=battery=="VERTICAL"?-1:0,bz=battery=="VERTICAL"?0:-1;
        float x=(float)F(bz,c25*inv,F(c5*inv,0,bx*(c6*inv)));
        float z=(float)F(bz,c21*inv,F(c17*inv,0,bx*(c19*inv)));
        float y=(float)F(bz,c3*inv,F(c18*inv,0,bx*(c23*inv)));
        float length=MathF.Sqrt(MathF.FusedMultiplyAdd(y,y,MathF.FusedMultiplyAdd(z,z,x*x)));
        float latitude=(float)((double)(float)Math.Acos(y/length)/Math.PI);
        float longitude=(float)((Math.Tau-(float)(((double)(float)Math.Atan2(x/length,z/length)+Math.Tau)%Math.Tau))/Math.Tau);
        if(normalized)return new(longitude,latitude);
        float px=MobilePanoViewTransformer.OriginalRound(longitude*width),py=MobilePanoViewTransformer.OriginalRound(latitude*height);
        px=(float)((double)px%width);if(px<0)px+=width;
        return new(px,Math.Clamp(py,0,height));
    }
    public void Add(float time,ReadOnlySpan<double> matrix)
    {
        int frame=MobilePanoViewTransformer.OriginalRound(fps*time);
        if(_first<0)_first=frame;
        if(!_points.ContainsKey(frame))_points.Add(frame,Get(matrix));
    }
    public (int Code,MobilePanoBottomPoint[] Points) Complete(int count)
    {
        if(_first<0||!_points.TryGetValue(_first,out var point))return(372,[]);
        if(count<0)throw new ArgumentOutOfRangeException(nameof(count));
        var result=new MobilePanoBottomPoint[count];
        for(int i=0;i<count;i++){if(_points.TryGetValue(i,out var current))point=current;result[i]=point;}
        return(0,result);
    }
}
