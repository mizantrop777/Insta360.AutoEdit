namespace Insta360.AutoEdit.Core.Services;

/// <summary>
/// Converts interleaved RGB24 pixels to the normalized NCHW tensor used by
/// Insta360 mobile classification models. Spatial resize/crop is intentionally
/// kept outside this type because it is a separate native pipeline stage.
/// </summary>
public static class MobileRgbTensorPreprocessor
{
    public const float Scale = 1.0f / 255.0f;

    public static ReadOnlySpan<float> Mean => [0.4850000143f, 0.4560000002f, 0.4059999883f];

    public static ReadOnlySpan<float> InverseStandardDeviation =>
        [4.366812229f, 4.464285374f, 4.444444656f];

    public static float[] ToNchw(ReadOnlySpan<byte> rgb24, int width, int height)
    {
        int pixelCount = GetPixelCount(width, height);
        var result = new float[checked(pixelCount * 3)];
        ToNchw(rgb24, width, height, result);
        return result;
    }

    public static void ToNchw(
        ReadOnlySpan<byte> rgb24,
        int width,
        int height,
        Span<float> destination)
    {
        int pixelCount = GetPixelCount(width, height);
        int requiredByteCount = checked(pixelCount * 3);
        if (rgb24.Length != requiredByteCount)
        {
            throw new ArgumentException(
                $"Expected {requiredByteCount} RGB24 bytes, received {rgb24.Length}.",
                nameof(rgb24));
        }

        if (destination.Length < requiredByteCount)
        {
            throw new ArgumentException(
                $"Destination must contain at least {requiredByteCount} floats.",
                nameof(destination));
        }

        ReadOnlySpan<float> mean = Mean;
        ReadOnlySpan<float> inverseStdDev = InverseStandardDeviation;
        for (int pixel = 0; pixel < pixelCount; pixel++)
        {
            int sourceOffset = pixel * 3;
            destination[pixel] = Normalize(rgb24[sourceOffset], mean[0], inverseStdDev[0]);
            destination[pixelCount + pixel] = Normalize(rgb24[sourceOffset + 1], mean[1], inverseStdDev[1]);
            destination[(pixelCount * 2) + pixel] = Normalize(rgb24[sourceOffset + 2], mean[2], inverseStdDev[2]);
        }
    }

    private static int GetPixelCount(int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        return checked(width * height);
    }

    private static float Normalize(byte value, float mean, float inverseStdDev) =>
        ((value * Scale) - mean) * inverseStdDev;
}
