using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>GetSearchPatch pixel assembly for accepted RGB frames. Native ROI
/// coordinates and constant borders precede the SDK OpenCV linear resize.
/// Border color is supplied from the track's initialization frame, not updated
/// from every search frame. Padded panorama/LongTerm wrappers are separate.</summary>
public static class MobilePanoMainTrackerPatchPreparation
{
    public static byte[] MeanBorderRgb(ReadOnlySpan<byte> rgb,int width,int height)
    {
        int pixels=checked(width*height);
        if (width<1 || height<1 || rgb.Length!=checked(pixels*3)) throw new ArgumentException("Incomplete tracker source frame.");
        Span<long> sums=stackalloc long[3];
        for (int i=0;i<rgb.Length;i++) sums[i%3]+=rgb[i];
        double reciprocal=1.0/pixels;
        return [Byte(sums[0]*reciprocal),Byte(sums[1]*reciprocal),Byte(sums[2]*reciprocal)];
        static byte Byte(double value)=>(byte)Math.Clamp(Math.Round(value,MidpointRounding.ToEven),0,255);
    }
    public static float[] Prepare(ReadOnlySpan<byte> rgb,int width,int height,MobilePanoMainCropBox box,
        int cropSize,int targetSize,ReadOnlySpan<byte> borderRgb,SdkOpenCvRgbResizer resize)
    {
        if (width<1 || height<1 || rgb.Length!=checked(width*height*3) || borderRgb.Length!=3) throw new ArgumentException("Incomplete tracker source/border.");
        if (cropSize<1 || cropSize>16384 || targetSize is not (127 or 255)) throw new ArgumentOutOfRangeException(nameof(cropSize));
        var p=MobilePanoMainTrackerGeometry.SearchPatch(box,width,height,cropSize);
        var crop=new byte[checked(cropSize*cropSize*3)];
        for (int y=0;y<cropSize;y++)
        {
            int sourceY=checked(p.Y+y);
            for (int x=0;x<cropSize;x++)
            {
                int sourceX=checked(p.X+x),offset=(y*cropSize+x)*3;
                if ((uint)sourceX<(uint)width && (uint)sourceY<(uint)height)
                    rgb.Slice((sourceY*width+sourceX)*3,3).CopyTo(crop.AsSpan(offset,3));
                else borderRgb.CopyTo(crop.AsSpan(offset,3));
            }
        }
        byte[] scaled=resize.Resize(crop,cropSize,cropSize,targetSize,targetSize);
        return MobilePanoMainTensorPreprocessor.FromRgb24(scaled,targetSize,targetSize);
    }
}
