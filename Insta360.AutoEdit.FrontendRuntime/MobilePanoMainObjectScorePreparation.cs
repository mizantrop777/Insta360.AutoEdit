namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>MAIN object score inputs after FrameCache has cropped/resized them.
/// Highlight8x224 uses original GeneralModelPreprocess reverse-BGR path, with
/// equivalent accepted RGB at this boundary. Doing10x112 uses the separate
/// VideoActionFramePreprocess0x37fd484 with native four-pixel SIMD blocks and separate scalar-tail operations.</summary>
public static class MobilePanoMainObjectScorePreparation
{
    public static float[] Highlight(IReadOnlyList<byte[]> rgbFrames)
    {
        if (rgbFrames.Count!=8) throw new ArgumentException("Highlight requires8frames.",nameof(rgbFrames));
        return Pack(rgbFrames,224,224,false);
    }
    public static float[] Doing(IReadOnlyList<byte[]> rgbFrames)
    {
        if (rgbFrames.Count!=10) throw new ArgumentException("Doing requires10frames.",nameof(rgbFrames));
        return Pack(rgbFrames,112,112,true);
    }
    public static float[] Orient(ReadOnlySpan<byte> rgb24)=>MobilePanoMainClassifierPreparation.ToClassifierTensor(rgb24,224,224);
    private static float[] Pack(IReadOnlyList<byte[]> frames,int width,int height,bool action)
    {
        int count=width*height*3;float[] result=new float[checked(count*frames.Count)];
        for (int i=0;i<frames.Count;i++)
        {
            var frame=frames[i] ?? throw new ArgumentException("Missing object crop.",nameof(frames));
            float[] values=action ? ActionFrame(frame,width,height) : MobilePanoMainClassifierPreparation.ToClassifierTensor(frame,width,height);
            values.CopyTo(result,i*count);
        }
        return result;
    }
    public static float[] ActionFrame(ReadOnlySpan<byte> rgb24,int width,int height)
    {
        if (width<=0 || height<=0 || rgb24.Length!=checked(width*height*3)) throw new ArgumentException("Incomplete action RGB24 frame.");
        int pixels=width*height;float[] result=new float[pixels*3];
        float[] mean=[123.67500305175781f,116.27999877929688f,103.52999877929688f];
        float[] multiplier=[BitConverter.UInt32BitsToSingle(0x3c8c4936),BitConverter.UInt32BitsToSingle(0x3c8f6ad9),BitConverter.UInt32BitsToSingle(0x3c8ec7ab)];
        float[] additive=[BitConverter.UInt32BitsToSingle(0xc0078bbd),BitConverter.UInt32BitsToSingle(0xc0024925),BitConverter.UInt32BitsToSingle(0xbfe6f809)];
        for (int c=0;c<3;c++)
            for (int p=0;p<pixels;p++)
                result[c*pixels+p]=p%width<width/4*4
                    ? MathF.FusedMultiplyAdd(rgb24[p*3+c],multiplier[c],additive[c])
                    : (rgb24[p*3+c]-mean[c])*multiplier[c];
        return result;
    }
}
