namespace Insta360.AutoEdit.FrontendRuntime;

public readonly record struct MobilePanoMainCropBox(double X,double Y,double Width,double Height);
public readonly record struct MobilePanoMainCropRange(int Left,int Top,int Right,int Bottom);
public sealed record MobilePanoMainCrop(int Width,int Height,byte[] Rgb24,IReadOnlyList<MobilePanoMainCropRange> Ranges);

/// <summary>Original ResizeBbox0x36bd534 and LoopCrop0x3b86138. Object crops
/// wrap horizontally, clip vertically and preserve native float intermediates.</summary>
public static class MobilePanoMainObjectCrop
{
    public static MobilePanoMainCropBox ResizeBox(MobilePanoMainCropBox box,float scale,bool square)
    {
        float w=(float)(box.Width*(double)scale),h=(float)(box.Height*(double)scale);
        float side=(float)Math.Max(box.Width,box.Height)*scale;
        if (square) w=h=side;
        float cx=(float)(box.X+box.Width*.5),cy=(float)(box.Y+box.Height*.5);
        return new(cx-w*.5f,cy-h*.5f,w,h);
    }

    public static MobilePanoMainCropBox MoveBoxIntoFrame(MobilePanoMainCropBox box,int width,int height)
    {
        float cx=(float)Math.FusedMultiplyAdd(box.Width,.5,box.X);
        float cy=(float)Math.FusedMultiplyAdd(box.Height,.5,box.Y);
        float wrapped=(float)((double)cx%width);
        wrapped=(wrapped<0 ? (float)width : -0f)+wrapped;
        float clipped=(float)height<=cy ? height : cy;
        if (cy<0) clipped=0;
        float w=(float)box.Width,h=(float)box.Height;
        return new(wrapped-w*.5f,clipped-h*.5f,Math.Min((double)w,width),Math.Min((double)h,height));
    }

    /// <summary>Null corresponds to native355 (empty/invalid crop). Input is
    /// already RGB24; ROI/concat copies do not reorder color channels.</summary>
    public static MobilePanoMainCrop? LoopCrop(ReadOnlySpan<byte> rgb,int width,int height,MobilePanoMainCropBox box)
    {
        if (width<=0 || height<=0 || rgb.Length!=checked(width*height*3)) throw new ArgumentException("Incomplete RGB24 source.");
        if (!double.IsFinite(box.X) || !double.IsFinite(box.Y) || !double.IsFinite(box.Width) || !double.IsFinite(box.Height))
            throw new ArgumentException("Non-finite crop box.",nameof(box));
        var moved=MoveBoxIntoFrame(box,width,height);
        if (moved.Width==0 || moved.Height==0) return null;
        double endX=moved.X+moved.Width;
        double startX=Math.Floor(moved.X>=0 ? moved.X : moved.X+width);
        if (moved.X>=0 && endX>(float)width) endX-=width;
        double endY=moved.Y+moved.Height;
        int top=moved.Y>=0 ? (int)Math.Floor(moved.Y) : 0;
        int bottom=moved.Y>=0 && endY>(float)height ? height : (int)Math.Ceiling(endY);
        int left=(int)startX,right=(int)Math.Ceiling(endX);
        if (top<0 || bottom>height || top>=bottom || left<0 || right>width) return null;
        MobilePanoMainCropRange[] ranges;
        if (left<right) ranges=[new(left,top,right,bottom)];
        else if (left<width && right>=1) ranges=[new(left,top,width,bottom),new(0,top,right,bottom)];
        else return null;
        int outputWidth=ranges.Sum(r=>r.Right-r.Left),outputHeight=bottom-top;
        byte[] output=new byte[checked(outputWidth*outputHeight*3)];
        for (int y=0;y<outputHeight;y++)
        {
            int destination=y*outputWidth*3;
            foreach (var range in ranges)
            {
                int count=(range.Right-range.Left)*3;
                rgb.Slice(((y+top)*width+range.Left)*3,count).CopyTo(output.AsSpan(destination,count));
                destination+=count;
            }
        }
        return new(outputWidth,outputHeight,output,ranges);
    }
}
