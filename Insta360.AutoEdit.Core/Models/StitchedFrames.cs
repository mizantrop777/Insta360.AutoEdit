namespace Insta360.AutoEdit.Core.Models;

public sealed record SphericalView
{
    public static SphericalView Default { get; } = new();

    public double YawDegrees { get; init; }
    public double PitchDegrees { get; init; }
    public double RollDegrees { get; init; }
    public double FieldOfViewDegrees { get; init; } = 90;

    public SphericalView Normalize() => this with
    {
        YawDegrees = WrapDegrees(YawDegrees),
        PitchDegrees = Math.Clamp(PitchDegrees, -89, 89),
        RollDegrees = WrapDegrees(RollDegrees),
        FieldOfViewDegrees = Math.Clamp(FieldOfViewDegrees, 30, 150)
    };

    private static double WrapDegrees(double value)
    {
        double wrapped = value % 360;
        return wrapped switch
        {
            > 180 => wrapped - 360,
            < -180 => wrapped + 360,
            _ => wrapped
        };
    }
}

public sealed record RgbFrame(byte[] Pixels, int Width, int Height)
{
    public int RequiredByteCount => checked(Width * Height * 3);

    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Height);
        if (Pixels.Length != RequiredByteCount)
        {
            throw new ArgumentException("RGB frame size does not match its dimensions.", nameof(Pixels));
        }
    }
}

public sealed record StitchedPanoramaRequest(
    Insta360MediaBundle Bundle,
    TimeSpan Position,
    int Width,
    int Height,
    StitchCalibrationSelection Calibration);

public interface IStitchedPanoramaProvider : IDisposable
{
    bool IsAvailable { get; }

    bool SupportsCalibration(StitchCalibrationSelection selection);

    Task<RgbFrame> ReadAsync(
        StitchedPanoramaRequest request,
        CancellationToken cancellationToken = default);
}
