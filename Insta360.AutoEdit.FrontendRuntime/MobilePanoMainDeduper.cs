using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original observer PanoDeduper HSV map and normalized 8x8x4 feature.
/// This is distinct from the LongTerm tracker's 37-bin recovery histogram.</summary>
public sealed class MobilePanoMainDeduper
{
    private readonly byte[] _hsv;
    public int SourceWidth { get; }
    public int SourceHeight { get; }
    public int MapWidth { get; }
    public int MapHeight { get; }
    public float Scale { get; }
    public ReadOnlyMemory<byte> HsvMap => _hsv;

    public MobilePanoMainDeduper(ReadOnlySpan<byte> rgb,int width,int height,SdkOpenCvRgbResizer resize)
    {
        if (width<1 || height<1 || rgb.Length!=checked(width*height*3)) throw new ArgumentException("Incomplete deduper source.");
        SourceWidth=width;SourceHeight=height;Scale=320f/Math.Max(width,height);
        MapWidth=(int)(Scale*width);MapHeight=(int)(Scale*height);
        _hsv=resize.RgbToHsv(resize.Resize(rgb,width,height,MapWidth,MapHeight),MapWidth,MapHeight);
    }

    public float[] Feature(MobilePanoMainCropBox box)
    {
        var center=MobilePanoTargetGeometry.BoundingBoxCenter(box.X,box.Y,box.Width,box.Height,SourceWidth,SourceHeight,true);
        float cx=center.X*Scale,cy=center.Y*Scale;
        float enlargedScale=(float)(Scale*1.2d);
        var resized=MobilePanoMainObjectCrop.ResizeBox(box,enlargedScale,false);
        // MoveBbox returns four DOUBLE components, unlike MoveBboxInFrame.
        var moved=new MobilePanoMainCropBox((double)cx-resized.Width*.5,(double)cy-resized.Height*.5,resized.Width,resized.Height);
        var crop=MobilePanoMainObjectCrop.LoopCrop(_hsv,MapWidth,MapHeight,moved)
            ?? throw new InvalidDataException("Original deduper LoopCrop returned an empty crop.");
        var hist=new float[256];
        for (int i=0;i<crop.Rgb24.Length;i+=3)
        {
            int h=crop.Rgb24[i],s=crop.Rgb24[i+1],v=crop.Rgb24[i+2];
            if (h<180) hist[(h*8/180)*32+(s/32)*4+v/64]++;
        }
        float sum=0;foreach (float count in hist) sum+=count;
        float alpha=(float)(1d/sum);
        for (int i=0;i<hist.Length;i++) hist[i]*=alpha;
        return hist;
    }
}
