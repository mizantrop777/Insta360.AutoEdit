namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public readonly record struct MobileSplinePoint(float X,float Y);
public readonly record struct MobileSplineSegment(float X1,float Y1,float X2,float Y2,bool Smooth=false);

/// <summary>Original FCP ContinuousBezierSpline Build/GetY route (407bc04/407d490).
/// This is the player curve, distinct from basic_trans two-state Slerp.</summary>
public sealed class MobileContinuousBezierSpline
{
    private readonly MobileSplinePoint[] _points;
    private readonly MobileSplinePoint[] _first,_second;
    public IReadOnlyList<MobileSplinePoint> FirstControls=>_first;
    public IReadOnlyList<MobileSplinePoint> SecondControls=>_second;
    public MobileContinuousBezierSpline(IReadOnlyList<MobileSplinePoint> points,IReadOnlyList<MobileSplineSegment> segments)
    {
        if(points.Count<2||segments.Count!=points.Count-1)throw new ArgumentException("Invalid spline point/segment counts.");
        _points=points.ToArray();_first=new MobileSplinePoint[segments.Count];_second=new MobileSplinePoint[segments.Count];
        for(int i=0;i<segments.Count;i++)
        {
            var p=_points[i];var q=_points[i+1];var s=segments[i];
            if(!float.IsFinite(p.X)||!float.IsFinite(p.Y)||!float.IsFinite(q.X)||!float.IsFinite(q.Y)||q.X<=p.X)
                throw new ArgumentException("Spline requires finite points with increasing time.");
            double dx=(double)q.X-p.X,dy=(double)q.Y-p.Y;
            _first[i]=new((float)(dx*s.X1+p.X),(float)(dy*s.Y1+p.Y));
            _second[i]=new((float)(dx*s.X2+p.X),(float)(dy*s.Y2+p.Y));
        }
        for(int i=1;i<_points.Length-1;i++)
        {
            var p=_points[i];float lx=_second[i-1].X-p.X,ly=_second[i-1].Y-p.Y;
            float rx=_first[i].X-p.X,ry=_first[i].Y-p.Y;
            float left=(float)Math.Atan2(ly,lx),right=(float)Math.Atan2(ry,rx),difference=MathF.Abs(left-right);
            if(difference>MathF.PI)difference=(2*MathF.PI)-difference;
            float lw=segments[i-1].Smooth?3:1,rw=segments[i].Smooth?3:1;
            float la=(MathF.PI-difference)*(rw/(lw+rw));
            float ra=(MathF.PI-difference)*(lw/(lw+rw));
            bool positive=(right<=left||right-left>=MathF.PI)&&(right>=left||left-right<=MathF.PI);
            float newLeft=positive?left+la:left-la,newRight=positive?right-ra:right+ra;
            float llen=MathF.Sqrt(MathF.FusedMultiplyAdd(lx,lx,ly*ly))*MathF.Abs(Cos(la));
            float rlen=MathF.Sqrt(MathF.FusedMultiplyAdd(rx,rx,ry*ry))*MathF.Abs(Cos(ra));
            float lc=Cos(newLeft),rc=Cos(newRight);
            if(lc!=0)llen=MathF.Min(llen,(p.X-_points[i-1].X)/MathF.Abs(lc));
            if(rc!=0)rlen=MathF.Min(rlen,(_points[i+1].X-p.X)/MathF.Abs(rc));
            _second[i-1]=new(p.X+lc*llen,p.Y+Sin(newLeft)*llen);
            _first[i]=new(p.X+rc*rlen,p.Y+Sin(newRight)*rlen);
        }
    }

    // Global FCPSolveCubic407adc0 uses double libm, tolerance and clamping;
    // basic_trans::FCPSolveCubic4063f88 is a different float-math solver.
    public static double SolveCubic(double a,double b,double c,double d)
    {
        static bool Unit(double x)=>x>=-.000001&&x<=1.000001;
        static double Clamp(double x)=>Math.Clamp(x,0,1);
        static double Cube(double x)=>x<0?-Math.Pow(-x,1.0/3):Math.Pow(x,1.0/3);
        if(Math.Abs(a)<=.000001)
        {
            double root=Math.Sqrt(Math.FusedMultiplyAdd(b*-4,d,c*c)),den=b+b;
            double first=(root-c)/den;if(first>=0&&first<=1)return first;
            double second=(-c-root)/den;return second>=0&&second<=1?second:-1;
        }
        if(Math.Abs(d)<=.000001)return 0;
        b/=a;c/=a;d/=a;
        double square=b*b;
        double p=Math.FusedMultiplyAdd(c,3,-square)/9;
        double q=Math.FusedMultiplyAdd(d,-27,b*Math.FusedMultiplyAdd(c,9,square*-2))/54;
        double offset=b/3,pp=p*p,discriminant=p*pp+q*q;
        if(discriminant>0)
        {
            double r=Math.Sqrt(discriminant),v=(Cube(q+r)-offset)+Cube(q-r);
            return Unit(v)?Clamp(v):-1;
        }
        if(discriminant==0)
        {
            double r=Cube(q),v=Math.FusedMultiplyAdd(r,2,-offset);
            if(Unit(v))return Clamp(v);
            double other=offset+r;return other<=.000001&&other>=-1.000001?Clamp(-other):-1;
        }
        double angle=Math.Acos(q/Math.Sqrt(-(p*pp))),amplitude=Math.Sqrt(-p)*2;
        double one=Math.FusedMultiplyAdd(amplitude,Math.Cos(angle/3),-offset);if(Unit(one))return Clamp(one);
        double two=Math.FusedMultiplyAdd(amplitude,Math.Cos((angle+Math.PI*2)/3),-offset);if(Unit(two))return Clamp(two);
        double three=Math.FusedMultiplyAdd(amplitude,Math.Cos((angle+Math.PI*4)/3),-offset);return Unit(three)?Clamp(three):-1;
    }
    private static float Cos(float x)=>(float)Math.Cos(x);
    private static float Sin(float x)=>(float)Math.Sin(x);
    public bool TryEvaluate(double time,out double value)
    {
        float x=(float)time;value=0;
        for(int i=0;i<_points.Length-1;i++)
        {
            var p=_points[i];var q=_points[i+1];
            if(!(x>p.X||Math.Abs((double)x-p.X)<=.000001)||!(x<q.X||Math.Abs((double)x-q.X)<=.000001))continue;
            var a=_first[i];var b=_second[i];double t;
            if(p.X>=x)t=0;else if(q.X<=x)t=1;
            else t=SolveCubic(
                q.X+MathF.FusedMultiplyAdd(b.X,-3f,MathF.FusedMultiplyAdd(a.X,3f,-p.X)),
                MathF.FusedMultiplyAdd(b.X,3f,MathF.FusedMultiplyAdd(p.X,3f,a.X*-6f)),
                MathF.FusedMultiplyAdd(p.X,-3f,a.X*3f),(double)p.X-x);
            if(t==-1){value=-1;return true;}
            double u=1-t;
            float ay=a.Y*3f,by=b.Y*3f;
            // Native vector lane order: second control, first control, last endpoint.
            value=(float)(t*(t*(t*q.Y))+((t*(by*t))*u+((u*(ay*t))*u+u*(u*(u*p.Y)))));
            return true;
        }
        return false;
    }
}
