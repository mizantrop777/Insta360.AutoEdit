namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original2.34.7 GeneralModelPreprocess0x3b6bccc, shared MAIN detector
/// buffer. RGB24 here is AFTER DataProcess's BGR2RGB conversion. The accepted
/// panorama provider already returns RGB; swapping it again would be wrong.
/// This stage neither resizes nor chooses a frame; detector input is1280x640.</summary>
public static class MobilePanoMainTensorPreprocessor
{
    public static ReadOnlySpan<float> Mean => [123.67500305175781f,116.27999877929688f,103.52999877929688f];
    public static ReadOnlySpan<float> Norm => [0.017124753445386887f,0.017507003620266914f,0.01742919348180294f];

    public static float[] FromRgb24(ReadOnlySpan<byte> rgb24, int width, int height)
        => FromRgb24(rgb24,width,height,1f,Mean,Norm);

    internal static float[] FromRgb24(ReadOnlySpan<byte> rgb24,int width,int height,float scale,
        ReadOnlySpan<float> mean,ReadOnlySpan<float> norm)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        int pixels = checked(width * height);
        if (rgb24.Length != checked(pixels * 3)) throw new ArgumentException("Incomplete RGB24 frame.", nameof(rgb24));
        var result = new float[rgb24.Length];
        for (int channel = 0; channel < 3; channel++)
        {
            // Original SIMD uses separate FMUL/FSUB; its scalar tail uses FNMSUB.
            // Do not rewrite as (pixel - mean) * norm or RGB/255 normalization.
            float multiplier = norm[channel] * scale;
            float offset = mean[channel] * norm[channel];
            for (int pixel = 0; pixel < pixels; pixel++)
            {
                float value = rgb24[pixel * 3 + channel];
                if (pixel >= (pixels & ~15)) result[channel * pixels + pixel] = MathF.FusedMultiplyAdd(value, multiplier, -offset);
                else
                {
                    float scaled = value * multiplier;
                    result[channel * pixels + pixel] = scaled - offset;
                }
            }
        }
        return result;
    }
}
