using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>LongTermLightMbTracker::NormMatCorr: retain bins above the native
/// joint-count threshold, then OpenCV correlation (Pearson with zero variance=1).
/// Histograms include the two appended dark/low-saturation counts.</summary>
public static class MobilePanoMainTrackerHistogram
{
    public static float[] FromRgb(ReadOnlySpan<byte> rgb,int width,int height,MobilePanoMainCropBox box,SdkOpenCvRgbResizer resize,int normalPatchSide=128)
    {
        if (width<1 || height<1 || rgb.Length!=checked(width*height*3) || normalPatchSide<1) throw new ArgumentException("Invalid histogram source.");
        double x=Math.Max(0,box.X),y=Math.Max(0,box.Y);
        double w=Math.Min(box.X+box.Width,width)-x,h=Math.Min(box.Y+box.Height,height)-y;
        if (w<=0 || h<=0) throw new ArgumentException("Empty native histogram crop.",nameof(box));
        int ix=checked((int)Math.Round(x,MidpointRounding.ToEven)),iy=checked((int)Math.Round(y,MidpointRounding.ToEven));
        int iw=checked((int)Math.Round(w,MidpointRounding.ToEven)),ih=checked((int)Math.Round(h,MidpointRounding.ToEven));
        if (iw<1 || ih<1 || ix+iw>width || iy+ih>height) throw new ArgumentException("Invalid rounded histogram crop.");
        var crop=new byte[checked(iw*ih*3)];
        for (int row=0;row<ih;row++) rgb.Slice(((iy+row)*width+ix)*3,iw*3).CopyTo(crop.AsSpan(row*iw*3));
        float ratio=MathF.Max((float)iw/normalPatchSide,(float)ih/normalPatchSide);
        var scaled=resize.ResizeByFactors(crop,iw,ih,1.0/ratio,1.0/ratio);
        byte[] hsv=resize.RgbToHsv(scaled.Pixels,scaled.Width,scaled.Height);var hist=new float[37];
        for (int i=0;i<hsv.Length;i+=3)
        {
            int hue=hsv[i],saturation=hsv[i+1],value=hsv[i+2];
            if (value<45) { hist[35]++;continue; }
            if (saturation<30) { hist[36]++;continue; }
            if (hue<180 && saturation>=1) hist[(hue*7/180)*5+(saturation-1)*5/255]++;
        }
        return hist;
    }

    public static float Correlation(ReadOnlySpan<float> left,ReadOnlySpan<float> right,int normalPatchSide=128)
    {
        if (left.Length!=right.Length || normalPatchSide<1) throw new ArgumentException("Invalid tracker histograms.");
        if (left.IsEmpty) return 0;
        float side=normalPatchSide,threshold=(side*side)/left.Length;
        double a=0,b=0,aa=0,bb=0,ab=0;int count=0;
        for (int i=0;i<left.Length;i++)
        {
            float x=left[i],y=right[i];
            if (!(x+y>threshold)) continue;
            a+=x;b+=y;aa+=(double)x*x;bb+=(double)y*y;ab+=(double)x*y;count++;
        }
        if (count==0) return 0;
        double scale=1.0/count;
        double numerator=ab-a*b*scale,denominator=(aa-a*a*scale)*(bb-b*b*scale);
        return (float)(Math.Abs(denominator)>2.2204460492503131e-16 ? numerator/Math.Sqrt(denominator):1.0);
    }
}
