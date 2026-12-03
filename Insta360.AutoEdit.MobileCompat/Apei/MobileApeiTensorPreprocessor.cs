namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiTensorPreprocessor
{
    private const float PixelScale = 1f / 255f;

    private static readonly float[] Mean = [0.485f, 0.456f, 0.406f];
    private static readonly float[] Normal = [
        4.366812f,
        4.4642854f,
        4.4444447f
    ];

    public static float[] ToNchwRgb24(ReadOnlySpan<byte> rgb24)
    {
        int planeSize = MobileApeiModelProfile.InputWidth * MobileApeiModelProfile.InputHeight;
        int expectedBytes = planeSize * MobileApeiModelProfile.InputChannels;
        if (rgb24.Length != expectedBytes)
        {
            throw new ArgumentException(
                $"APEI expects an {MobileApeiModelProfile.InputWidth}x{MobileApeiModelProfile.InputHeight} RGB24 frame.",
                nameof(rgb24));
        }

        var output = new float[expectedBytes];
        float redScale = Normal[0] * PixelScale;
        float greenScale = Normal[1] * PixelScale;
        float blueScale = Normal[2] * PixelScale;
        float redBias = Mean[0] * Normal[0];
        float greenBias = Mean[1] * Normal[1];
        float blueBias = Mean[2] * Normal[2];

        for (int pixel = 0, source = 0; pixel < planeSize; pixel++, source += 3)
        {
            output[pixel] = (rgb24[source] * redScale) - redBias;
            output[planeSize + pixel] = (rgb24[source + 1] * greenScale) - greenBias;
            output[(2 * planeSize) + pixel] = (rgb24[source + 2] * blueScale) - blueBias;
        }

        return output;
    }
}
