using System.Numerics;
namespace Insta360.AutoEdit.MobileCompat.AutoFrame;
/// <summary>Original ProjectionUtil5431da8 sphere intersection, preserving the
/// off-centre eye position (camera distance). Matrix input is GL column-major.</summary>
public sealed class MobileAutoFrameSphereProjection
{
    private readonly float[] _matrix;private readonly float _depth,_aspect;
    public MobileAutoFrameSphereProjection(IReadOnlyList<float> transform,float verticalFovRadians,float aspect)
    {
        if(transform.Count!=16||!float.IsFinite(verticalFovRadians)||verticalFovRadians<=0||verticalFovRadians>=MathF.PI||!float.IsFinite(aspect)||aspect<=0)throw new ArgumentException("Invalid sphere projection.");
        _matrix=transform.ToArray();if(_matrix.Any(v=>!float.IsFinite(v)))throw new ArgumentException("Nonfinite camera matrix.");
        _depth=-.5f/(float)Math.Tan(verticalFovRadians*.5f);_aspect=aspect;
    }
    public bool TryScreenToSphere(float x,float y,out Vector3 point)
    {
        float u=(x+-.5f)*_aspect,v=.5f-y;var m=_matrix;
        float cx=m[12],cy=m[13],cz=m[14];
        float px=(m[0]*u+m[4]*v)+(m[8]*_depth+cx);
        float py=(m[1]*u+m[5]*v)+(m[9]*_depth+cy);
        float pz=(m[2]*u+m[6]*v)+(m[10]*_depth+cz);
        float dx=px-cx,dy=py-cy,dz=pz-cz;
        float inverse=1f/MathF.Sqrt((dx*dx+dy*dy)+dz*dz);dx*=inverse;dy*=inverse;dz*=inverse;
        float dot=(0f-cz)*dz+((0f-cx)*dx+(0f-cy)*dy);
        float length;
        if(dot>=0)
        {
            float t=dot/(dz*dz+(dx*dx+dy*dy));float qx=cx+dx*t,qy=cy+dy*t,qz=cz+dz*t;
            float perpendicular=Length(qx,qy,qz);
            if(perpendicular>1){point=default;return false;}
            length=Length(cx-qx,cy-qy,cz-qz)+MathF.Sqrt(1f-perpendicular*perpendicular);
        }
        else
        {
            float originLength=Length(cx,cy,cz);if(originLength>1){point=default;return false;}
            if(originLength==1){point=new(cx,cy,cz);return true;}
            float t=dot/(dz*dz+(dx*dx+dy*dy));float qx=cx+dx*t,qy=cy+dy*t,qz=cz+dz*t;
            float perpendicular=Length(qx,qy,qz);
            length=MathF.Sqrt(1f-perpendicular*perpendicular)-Length(cx-qx,cy-qy,cz-qz);
        }
        point=new(cx+dx*length,cy+dy*length,cz+dz*length);return true;
    }
    private static float Length(float x,float y,float z)=>MathF.Sqrt(z*z+(x*x+y*y));

    public static float[] DefaultControllerTransform(float yaw,float pitch,float roll,float distance)
    {
        var q=DefaultControllerRotation(yaw,pitch,roll);float x=q.X,y=q.Y,z=q.Z,w=q.W;
        float xy=x*y,xz=x*z,yw=y*w,yz=y*z,xw=x*w,zw=z*w;
        float[] m=new float[16];
        m[0]=MathF.FusedMultiplyAdd(y*y+z*z,-2,1);m[1]=(xy+zw)+(xy+zw);m[2]=(xz-yw)+(xz-yw);
        m[4]=(xy-zw)+(xy-zw);m[5]=MathF.FusedMultiplyAdd(x*x+z*z,-2,1);m[6]=(yz+xw)+(yz+xw);
        m[8]=(xz+yw)+(xz+yw);m[9]=(yz-xw)+(yz-xw);m[10]=MathF.FusedMultiplyAdd(x*x+y*y,-2,1);
        m[12]=m[8]*distance;m[13]=m[9]*distance;m[14]=m[10]*distance;m[15]=1;
        return m;
    }
    public static Quaternion DefaultControllerRotation(float yaw,float pitch,float roll)
    {
        double sy=Math.Sin((double)yaw*.5),cy=Math.Cos((double)yaw*.5),sp=Math.Sin((double)pitch*.5),cp=Math.Cos((double)pitch*.5);
        float x=(float)(cy*sp),y=(float)(sy*cp),z=(float)(-sy*sp),w=(float)(cy*cp);
        float sr=(float)Math.Sin(roll*.5f),cr=(float)Math.Cos(roll*.5f);
        return new(MathF.FusedMultiplyAdd(y,sr,cr*x),MathF.FusedMultiplyAdd(-x,sr,cr*y),MathF.FusedMultiplyAdd(w,sr,cr*z),MathF.FusedMultiplyAdd(-z,sr,cr*w));
    }
}
