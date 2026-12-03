using System.Numerics;
namespace Insta360.AutoEdit.MobileCompat.AutoFrame;
/// <summary>Original nativeCalCompositeModelState numeric camera*object rotation,
/// distance clamp and preroll sum. Target/SmartTrack composition remains separate.</summary>
public static class MobileAutoFrameCameraComposition
{
    public static MobileCameraSplineSample Compose(MobileCameraSplineSample camera,MobileObjectSplineSample obj)
    {
        var rotation=Multiply(camera.Rotation,obj.Rotation);var angles=EulerYzx(rotation);
        return new(camera.FovRadians,MathF.Min(camera.Distance,.999f),camera.PreRollRadians+obj.PreRollRadians,angles.Z,angles.X,rotation);
    }
    public static Quaternion Multiply(Quaternion c,Quaternion o)
    {
        float x=MathF.FusedMultiplyAdd(o.W,c.X,c.W*o.X);
        x=MathF.FusedMultiplyAdd(o.Y,c.Z,x);x=MathF.FusedMultiplyAdd(-o.Z,c.Y,x);
        float y=MathF.FusedMultiplyAdd(o.W,c.Y,c.W*o.Y);
        y=MathF.FusedMultiplyAdd(o.Z,c.X,y);y=MathF.FusedMultiplyAdd(-o.X,c.Z,y);
        float z=MathF.FusedMultiplyAdd(o.W,c.Z,c.W*o.Z);
        z=MathF.FusedMultiplyAdd(o.X,c.Y,z);z=MathF.FusedMultiplyAdd(-o.Y,c.X,z);
        float w=MathF.FusedMultiplyAdd(c.W,o.W,-(o.X*c.X));
        w=MathF.FusedMultiplyAdd(-o.Y,c.Y,w);w=MathF.FusedMultiplyAdd(-o.Z,c.Z,w);
        return new(x,y,z,w);
    }
    public static Vector3 EulerYzx(Quaternion q)
    {
        float t=MathF.FusedMultiplyAdd(q.X,q.Y,q.Z*q.W);
        if(t>.499f)return new(2*Atan(q.X,q.W),2*MathF.PI,0);
        if(t<-.499f)return new(-2*Atan(q.X,q.W),-2*MathF.PI,0);
        float zz=q.Z*q.Z;
        float yaw=Atan(MathF.FusedMultiplyAdd(q.Y+q.Y,q.W,(q.X*-2f)*q.Z),MathF.FusedMultiplyAdd(zz,-2f,MathF.FusedMultiplyAdd(q.Y*q.Y,-2f,1f)));
        float roll=(float)Math.Asin(t+t);
        float pitch=Atan(MathF.FusedMultiplyAdd(q.X+q.X,q.W,(q.Y*-2f)*q.Z),MathF.FusedMultiplyAdd(zz,-2f,MathF.FusedMultiplyAdd(q.X*q.X,-2f,1f)));
        return new(yaw,roll,pitch);
    }
    private static float Atan(float y,float x)=>(float)Math.Atan2(y,x);
}
