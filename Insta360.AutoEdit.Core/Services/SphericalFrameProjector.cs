using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public sealed class SphericalFrameProjector
{
    public RgbFrame Project(
        RgbFrame panorama,
        int outputWidth,
        int outputHeight,
        SphericalView view)
    {
        panorama.Validate();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputHeight);

        SphericalView normalized = view.Normalize();
        double horizontalFov = DegreesToRadians(normalized.FieldOfViewDegrees);
        double focalLength = (outputWidth * 0.5) / Math.Tan(horizontalFov * 0.5);
        double yaw = DegreesToRadians(normalized.YawDegrees);
        double pitch = DegreesToRadians(normalized.PitchDegrees);
        double roll = DegreesToRadians(normalized.RollDegrees);
        var output = new byte[checked(outputWidth * outputHeight * 3)];

        for (int y = 0; y < outputHeight; y++)
        {
            double cameraY = ((outputHeight - 1) * 0.5 - y) / focalLength;
            for (int x = 0; x < outputWidth; x++)
            {
                double cameraX = (x - ((outputWidth - 1) * 0.5)) / focalLength;
                (double worldX, double worldY, double worldZ) = Rotate(
                    cameraX,
                    cameraY,
                    1,
                    yaw,
                    pitch,
                    roll);
                double inverseLength = 1 / Math.Sqrt(
                    (worldX * worldX) + (worldY * worldY) + (worldZ * worldZ));
                worldX *= inverseLength;
                worldY *= inverseLength;
                worldZ *= inverseLength;

                double longitude = Math.Atan2(worldX, worldZ);
                double latitude = Math.Asin(Math.Clamp(worldY, -1, 1));
                double sourceX = ((longitude / (Math.PI * 2)) + 0.5) * panorama.Width;
                double sourceY = (0.5 - (latitude / Math.PI)) * panorama.Height;
                SampleBilinear(panorama, sourceX, sourceY, output, (y * outputWidth + x) * 3);
            }
        }

        return new RgbFrame(output, outputWidth, outputHeight);
    }

    private static (double X, double Y, double Z) Rotate(
        double x,
        double y,
        double z,
        double yaw,
        double pitch,
        double roll)
    {
        // Camera roll, then pitch, then yaw. Positive pitch looks upward;
        // positive yaw turns to the right in the equirectangular panorama.
        double cos = Math.Cos(roll);
        double sin = Math.Sin(roll);
        (x, y) = ((x * cos) - (y * sin), (x * sin) + (y * cos));

        cos = Math.Cos(pitch);
        sin = Math.Sin(pitch);
        (y, z) = ((y * cos) + (z * sin), (-y * sin) + (z * cos));

        cos = Math.Cos(yaw);
        sin = Math.Sin(yaw);
        (x, z) = ((x * cos) + (z * sin), (-x * sin) + (z * cos));
        return (x, y, z);
    }

    private static void SampleBilinear(
        RgbFrame source,
        double x,
        double y,
        byte[] output,
        int outputOffset)
    {
        double wrappedX = x % source.Width;
        if (wrappedX < 0)
        {
            wrappedX += source.Width;
        }

        double clampedY = Math.Clamp(y, 0, source.Height - 1.000001);
        int x0 = (int)Math.Floor(wrappedX);
        int y0 = (int)Math.Floor(clampedY);
        int x1 = (x0 + 1) % source.Width;
        int y1 = Math.Min(y0 + 1, source.Height - 1);
        double tx = wrappedX - x0;
        double ty = clampedY - y0;

        int topLeft = ((y0 * source.Width) + x0) * 3;
        int topRight = ((y0 * source.Width) + x1) * 3;
        int bottomLeft = ((y1 * source.Width) + x0) * 3;
        int bottomRight = ((y1 * source.Width) + x1) * 3;
        for (int channel = 0; channel < 3; channel++)
        {
            double top = Lerp(source.Pixels[topLeft + channel], source.Pixels[topRight + channel], tx);
            double bottom = Lerp(source.Pixels[bottomLeft + channel], source.Pixels[bottomRight + channel], tx);
            output[outputOffset + channel] = (byte)Math.Clamp(
                (int)Math.Round(Lerp(top, bottom, ty)),
                byte.MinValue,
                byte.MaxValue);
        }
    }

    private static double Lerp(double from, double to, double amount) => from + ((to - from) * amount);

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}
