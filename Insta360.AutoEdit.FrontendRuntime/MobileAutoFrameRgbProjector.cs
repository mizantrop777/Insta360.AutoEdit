using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Desktop RGB sampling adapter around the verified original sphere geometry.
/// Uses GL-style pixel-centre bilinear ERP sampling; not a claim of phone rasterizer identity.</summary>
public static class MobileAutoFrameRgbProjector
{
    public static RgbFrame Project(RgbFrame panorama,MobileSmartTrackBaseStatePoint camera,int width,int height,CancellationToken cancellationToken=default)
    {
        panorama.Validate();ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var matrix=MobileAutoFrameSphereProjection.DefaultControllerTransform(camera.YawRadians,camera.PitchRadians,camera.PreRollRadians,camera.Distance);
        var projection=new MobileAutoFrameSphereProjection(matrix,camera.FovRadians,width/(float)height);
        byte[] result=new byte[checked(width*height*3)];
        Parallel.For(0,height,new ParallelOptions{CancellationToken=cancellationToken},y=>
        {
            for(int x=0;x<width;x++)
            {
                if(!projection.TryScreenToSphere((x+.5f)/width,(y+.5f)/height,out var p))continue;
                float longitude=(float)Math.Atan2(-p.X,p.Z);if(longitude<0)longitude+=2*MathF.PI;
                float polar=(float)Math.Atan2(MathF.Sqrt(p.Z*p.Z+p.X*p.X),p.Y);
                Sample(panorama,longitude/(2*MathF.PI)*panorama.Width-.5f,polar/MathF.PI*panorama.Height-.5f,result,(y*width+x)*3);
            }
        });
        return new(result,width,height);
    }
    private static void Sample(RgbFrame frame,float x,float y,byte[] output,int offset)
    {
        x%=frame.Width;if(x<0)x+=frame.Width;y=Math.Clamp(y,0,frame.Height-1);
        int x0=(int)MathF.Floor(x),y0=(int)MathF.Floor(y),x1=(x0+1)%frame.Width,y1=Math.Min(y0+1,frame.Height-1);
        float tx=x-x0,ty=y-y0;int a=(y0*frame.Width+x0)*3,b=(y0*frame.Width+x1)*3,c=(y1*frame.Width+x0)*3,d=(y1*frame.Width+x1)*3;
        for(int k=0;k<3;k++)
        {
            float top=frame.Pixels[a+k]+(frame.Pixels[b+k]-frame.Pixels[a+k])*tx,bottom=frame.Pixels[c+k]+(frame.Pixels[d+k]-frame.Pixels[c+k])*tx;
            output[offset+k]=(byte)Math.Clamp((int)MathF.Round(top+(bottom-top)*ty),0,255);
        }
    }
}
