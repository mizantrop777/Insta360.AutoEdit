using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public sealed class FrameMetrics
{
    private byte[]? _previousLuma;
    private double _previousMotion;

    public AnalysisSample Calculate(ReadOnlySpan<byte> rgb, int width, int height, TimeSpan position)
    {
        var pixelCount = checked(width * height);
        if (rgb.Length != pixelCount * 3)
        {
            throw new ArgumentException("Размер RGB-буфера не соответствует размеру кадра.", nameof(rgb));
        }

        var luma = new byte[pixelCount];
        double sum = 0;
        double sumSquares = 0;
        double redGreenSum = 0;
        double redGreenSquares = 0;
        double yellowBlueSum = 0;
        double yellowBlueSquares = 0;
        var clipped = 0;

        for (var pixel = 0; pixel < pixelCount; pixel++)
        {
            var index = pixel * 3;
            var red = rgb[index];
            var green = rgb[index + 1];
            var blue = rgb[index + 2];
            var value = (byte)((77 * red + 150 * green + 29 * blue) >> 8);
            luma[pixel] = value;
            sum += value;
            sumSquares += value * value;
            clipped += value is < 8 or > 247 ? 1 : 0;

            var redGreen = red - green;
            var yellowBlue = ((red + green) / 2.0) - blue;
            redGreenSum += redGreen;
            redGreenSquares += redGreen * redGreen;
            yellowBlueSum += yellowBlue;
            yellowBlueSquares += yellowBlue * yellowBlue;
        }

        var mean = sum / pixelCount;
        var variance = Math.Max(0, (sumSquares / pixelCount) - (mean * mean));
        var clippingRatio = clipped / (double)pixelCount;
        var centeredExposure = 1 - Math.Min(1, Math.Abs(mean - 127.5) / 127.5);
        var exposure = Clamp01(centeredExposure * (1 - clippingRatio));
        var contrast = Clamp01(Math.Sqrt(variance) / 72.0);
        var sharpness = CalculateSharpness(luma, width, height);
        var colorfulness = CalculateColorfulness(
            redGreenSum,
            redGreenSquares,
            yellowBlueSum,
            yellowBlueSquares,
            pixelCount);
        var motion = CalculateMotion(luma);
        var jitter = Math.Abs(motion - _previousMotion);
        var stability = Clamp01(1 - (jitter * 2.2) - Math.Max(0, motion - 0.72));

        _previousLuma = luma;
        _previousMotion = motion;
        return new AnalysisSample(position, sharpness, exposure, contrast, colorfulness, motion, stability, 0);
    }

    private static double CalculateSharpness(ReadOnlySpan<byte> luma, int width, int height)
    {
        if (width < 3 || height < 3)
        {
            return 0;
        }

        double sum = 0;
        double sumSquares = 0;
        var count = 0;
        for (var y = 1; y < height - 1; y++)
        {
            for (var x = 1; x < width - 1; x++)
            {
                var center = luma[(y * width) + x] * 4;
                var laplacian = center
                    - luma[(y * width) + x - 1]
                    - luma[(y * width) + x + 1]
                    - luma[((y - 1) * width) + x]
                    - luma[((y + 1) * width) + x];
                sum += laplacian;
                sumSquares += laplacian * laplacian;
                count++;
            }
        }

        var mean = sum / count;
        var variance = Math.Max(0, (sumSquares / count) - (mean * mean));
        return Clamp01(Math.Log10(1 + variance) / 4.0);
    }

    private static double CalculateColorfulness(
        double redGreenSum,
        double redGreenSquares,
        double yellowBlueSum,
        double yellowBlueSquares,
        int count)
    {
        var redGreenMean = redGreenSum / count;
        var yellowBlueMean = yellowBlueSum / count;
        var redGreenDeviation = Math.Sqrt(Math.Max(0, (redGreenSquares / count) - (redGreenMean * redGreenMean)));
        var yellowBlueDeviation = Math.Sqrt(Math.Max(0, (yellowBlueSquares / count) - (yellowBlueMean * yellowBlueMean)));
        var deviation = Math.Sqrt((redGreenDeviation * redGreenDeviation) + (yellowBlueDeviation * yellowBlueDeviation));
        var mean = Math.Sqrt((redGreenMean * redGreenMean) + (yellowBlueMean * yellowBlueMean));
        return Clamp01((deviation + (0.3 * mean)) / 110.0);
    }

    private double CalculateMotion(ReadOnlySpan<byte> current)
    {
        if (_previousLuma is null || _previousLuma.Length != current.Length)
        {
            return 0;
        }

        long difference = 0;
        for (var index = 0; index < current.Length; index++)
        {
            difference += Math.Abs(current[index] - _previousLuma[index]);
        }

        return Clamp01(difference / (current.Length * 52.0));
    }

    private static double Clamp01(double value) => Math.Clamp(value, 0, 1);
}

