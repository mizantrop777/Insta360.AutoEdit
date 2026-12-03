namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original bva::ResizeRoiNe10 RGB path, fixed-point linear sampling.
/// Coordinates use double FMA then float origin addition; negative coordinates
/// follow the native truncation/sign correction and border replication.</summary>
public static class MobilePanoMainTrackerRoiResize
{
    public static byte[] NormalizedPatchRgb(ReadOnlySpan<byte> source,int width,int height,MobilePanoMainCropBox box,int side=128)
    {
        float ew=(float)(box.Width-1.0),eh=(float)(box.Height-1.0);
        float cx=(float)Math.FusedMultiplyAdd((double)ew,.5,box.X),cy=(float)Math.FusedMultiplyAdd((double)eh,.5,box.Y);
        int x1=checked((int)Math.Round(Math.FusedMultiplyAdd(ew,-.6,cx),MidpointRounding.ToEven));
        int x2=checked((int)Math.Round(Math.FusedMultiplyAdd(ew,.6,cx),MidpointRounding.ToEven));
        int y1=checked((int)Math.Round(Math.FusedMultiplyAdd(eh,-.6,cy),MidpointRounding.ToEven));
        int y2=checked((int)Math.Round(Math.FusedMultiplyAdd(eh,.6,cy),MidpointRounding.ToEven));
        return ResizeRgb(source,width,height,Math.Min(x1,x2),Math.Min(y1,y2),Math.Abs(x2-x1),Math.Abs(y2-y1),side,side);
    }

    public static byte[] ResizeRgb(ReadOnlySpan<byte> source,int width,int height,int roiX,int roiY,int roiWidth,int roiHeight,int targetWidth,int targetHeight)
    {
        if (width<1 || height<1 || roiWidth<1 || roiHeight<1 || targetWidth<1 || targetHeight<1 || source.Length!=checked(width*height*3))
            throw new ArgumentException("Invalid tracker ROI resize dimensions.");
        var xs=Axis(roiX,roiWidth,targetWidth,width,true);var ys=Axis(roiY,roiHeight,targetHeight,height,false);
        var output=new byte[checked(targetWidth*targetHeight*3)];
        for (int y=0;y<targetHeight;y++) for (int x=0;x<targetWidth;x++) for (int c=0;c<3;c++)
        {
            var a=xs[x];var b=ys[y];
            int top=source[(b.Low*width+a.Low)*3+c]*a.First+source[(b.Low*width+a.High)*3+c]*a.Second;
            int bottom=source[(b.High*width+a.Low)*3+c]*a.First+source[(b.High*width+a.High)*3+c]*a.Second;
            int value=(top*b.First+bottom*b.Second+(1<<21))>>22;
            output[(y*targetWidth+x)*3+c]=(byte)Math.Clamp(value,0,255);
        }
        return output;
    }
    private readonly record struct Sample(int Low,int High,int First,int Second);
    private static Sample[] Axis(int origin,int length,int count,int sourceSize,bool horizontal)
    {
        var result=new Sample[count];double scale=(double)length/count;
        for (int i=0;i<count;i++)
        {
            float value=(float)origin+(float)Math.FusedMultiplyAdd(i+.5,scale,-.5);
            int floor=(int)value-(value<0 ? 1:0);float fraction=value-floor;
            int low=Math.Clamp(floor,0,sourceSize-1),high=Math.Clamp(floor+1,0,sourceSize-1);
            if (horizontal && (floor<0 || floor+1>=sourceSize)) fraction=0;
            result[i]=new(low,high,(int)MathF.Round((1f-fraction)*2048f,MidpointRounding.ToEven),(int)MathF.Round(fraction*2048f,MidpointRounding.ToEven));
        }
        return result;
    }
}
