namespace Insta360.AutoEdit.FrontendRuntime;

public readonly record struct MobilePanoMainTrackerContext(float ContextSize,int SearchCropSize,float Scale);

/// <summary>LightTrackerImpl::UpdateCtxSize and PanoTrackerPadded::MoveBoxToCenter,
/// original Android 2.34.7. These calculations do not replace tracker inference.</summary>
public static class MobilePanoMainTrackerGeometry
{
    public static float[] HannWindow()
    {
        var row=new float[16];var result=new float[256];
        for (int i=0;i<16;i++) row[i]=(float)((1.0-Math.Cos(i*(2.0*Math.PI)/15.0))*.5);
        for (int y=0;y<16;y++) for (int x=0;x<16;x++) result[y*16+x]=row[y]*row[x];
        return result;
    }

    public static MobilePanoMainTrackerContext Context(float width,float height,float context,int templateSize,int searchSize)
    {
        float border=context*(width+height);
        float size=MathF.Sqrt((width+border)*(height+border));
        float scale=templateSize/size;
        float halfDifference=(float)((searchSize-templateSize)*.5);
        float crop=size+(halfDifference/scale)*2f;
        return new(size,checked((int)MathF.Round(crop,MidpointRounding.AwayFromZero)),scale);
    }

    public static int TemplateCropSize(MobilePanoMainCropBox box)
    {
        int width=(int)(float)box.Width,height=(int)(float)box.Height;
        float border=.465f*unchecked(width+height);
        return checked((int)MathF.Round(MathF.Sqrt((width+border)*(height+border)),MidpointRounding.AwayFromZero));
    }

    public static MobilePanoMainSearchPatch SearchPatch(MobilePanoMainCropBox box,int width,int height,int cropSize)
    {
        float half=(float)(unchecked(cropSize+1)*.5);
        int x=Origin((float)Math.FusedMultiplyAdd(box.Width,.5,box.X)-half);
        int y=Origin((float)Math.FusedMultiplyAdd(box.Height,.5,box.Y)-half);
        int left=Math.Max(0,-x),top=Math.Max(0,-y);
        int right=Math.Max(0,unchecked(cropSize+x-width));
        int bottom=Math.Max(0,unchecked(cropSize+y-height));
        return new(x,y,cropSize,left,top,right,bottom);
        static int Origin(float value)
        {
            // Preserve the original near-half branch, including its asymmetric
            // negative half handling. Math.Round(ToEven) is not equivalent.
            if (Math.Abs(.5-(value-MathF.Floor(value)))<.00001)
            {
                int truncated=(int)value;return unchecked(truncated+(truncated&1));
            }
            return checked((int)MathF.Round(value,MidpointRounding.AwayFromZero));
        }
    }

    public static double MoveXToPaddedCenter(MobilePanoMainCropBox box,int sourceWidth,int padding)
    {
        // Native considers original, +width, then -width, retaining the first tie.
        Span<double> candidates=stackalloc double[3];int count=1;candidates[0]=box.X;
        if (box.X<padding) candidates[count++]=box.X+sourceWidth;
        if (box.X+box.Width>=unchecked(padding+sourceWidth)) candidates[count++]=box.X-sourceWidth;
        double center=unchecked(padding+sourceWidth/2);
        double best=candidates[0],distance=Math.Abs(best+box.Width*.5-center);
        for (int i=1;i<count;i++)
        {
            double d=Math.Abs(candidates[i]+box.Width*.5-center);
            if (d<distance) { best=candidates[i];distance=d; }
        }
        return best;
    }
}

public readonly record struct MobilePanoMainSearchPatch(int X,int Y,int Size,int Left,int Top,int Right,int Bottom);
