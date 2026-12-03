namespace Insta360.AutoEdit.Core.Services;

/// <summary>
/// Packs the eight center-cropped RGB frames used by HighlightFullTsmPreprocess
/// into the model's [N,C,H,W] tensor, preserving native frame order.
/// </summary>
public static class MobileHighlightTensorPreprocessor
{
    public const int FrameCount = 8;
    public const int Width = 224;
    public const int Height = 224;

    public static float[] ToNchw(IReadOnlyList<byte[]> rgbFrames)
    {
        ArgumentNullException.ThrowIfNull(rgbFrames);
        if (rgbFrames.Count != FrameCount)
        {
            throw new ArgumentException(
                $"Highlight requires exactly {FrameCount} frames; received {rgbFrames.Count}.",
                nameof(rgbFrames));
        }

        int valuesPerFrame = checked(Width * Height * 3);
        var result = new float[checked(valuesPerFrame * FrameCount)];
        for (int frameIndex = 0; frameIndex < FrameCount; frameIndex++)
        {
            byte[] frame = rgbFrames[frameIndex] ??
                throw new ArgumentException($"Frame {frameIndex} is null.", nameof(rgbFrames));
            MobileRgbTensorPreprocessor.ToNchw(
                frame,
                Width,
                Height,
                result.AsSpan(frameIndex * valuesPerFrame, valuesPerFrame));
        }

        return result;
    }
}
