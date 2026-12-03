using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original CamMover::GetOffsetPoint, including arc-dependent seam
/// midpoint, directed perpendicular offset and FLOAT wrap/clamp boundaries.</summary>
public static class MobileAutoFrameMoveGeometry
{
    private static float Wrap(float value,int width)
    {
        float wrapped=(float)((double)value%width);
        return wrapped+(wrapped<0?width:BitConverter.Int32BitsToSingle(unchecked((int)0x80000000)));
    }
    public static MobilePanoTargetPoint OffsetPoint(MobilePanoTargetPoint first,MobilePanoTargetPoint second,
        int width,int height,float angleDegrees,int arc,int direction)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        float adjustedX=first.X;
        bool near=MathF.Abs(first.X-second.X)<=width*.5f;
        if(arc!=0?!near:near)adjustedX+=width;
        float middleX=Wrap(MathF.FusedMultiplyAdd(second.X-adjustedX,.5f,adjustedX),width);
        float middleY=MathF.FusedMultiplyAdd(second.Y-first.Y,.5f,first.Y);
        float x=second.Y-first.Y,y=-(second.X-first.X);
        float norm=(float)(Math.Sqrt((double)x*x+(double)y*y)+.000001);
        x/=norm;y/=norm;
        if(direction==0&&y>0){x=-x;y=-y;}
        else if(direction==1&&y<0){x=-x;y=-y;}
        float fraction=angleDegrees/360f;
        float outputX=Wrap(MathF.FusedMultiplyAdd(fraction*x,width,middleX),width);
        float outputY=MathF.FusedMultiplyAdd(fraction*y,height,middleY);
        outputY=outputY<0?0:outputY>=height?height:outputY;
        return new(outputX,outputY);
    }
    public static MobilePanoTargetPoint PlaneToSphere(MobilePanoTargetPoint point,int width,int height)
    {
        float longitude=(point.X/width-.5f)*-2f;
        float latitude=point.Y/height;
        return new((float)(longitude*Math.PI),(float)Math.FusedMultiplyAdd(-(double)latitude,Math.PI,Math.PI/2));
    }
    public static float AngleDegrees(MobilePanoTargetPoint first,MobilePanoTargetPoint second)
    {
        float sinA=(float)Math.Sin(first.Y),cosA=(float)Math.Cos(first.Y);
        float sinB=(float)Math.Sin(second.Y),cosB=(float)Math.Cos(second.Y);
        float longitudinal=(float)Math.Cos(first.X-second.X);
        float dot=MathF.FusedMultiplyAdd(sinA,sinB,(cosA*cosB)*longitudinal);
        float distance=(float)Math.Acos(dot);
        return (float)(Math.Abs((double)(float)(distance/6.2832))*360d);
    }
    public static MobilePanoMainCropBox ZoomBox(MobilePanoMainCropBox box,float scale)
    {
        float width=(float)(box.Width*scale),height=(float)(box.Height*scale);
        float halfWidth=width*.5f,halfHeight=height*.5f;
        return new((float)((box.Width*.5+box.X)-halfWidth),(float)((box.Height*.5+box.Y)-halfHeight),width,height);
    }
}
