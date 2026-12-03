namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiVideoInfoFactory
{
    public const string AlgorithmRevision = "apei-video-info-inclusive-end-v1";

    /// <summary>Frontend Run: llround(actualFps*durationSeconds)+1, llround(actualFps),2.
    /// The declared inclusive frame count is distinct from readable decoder samples.</summary>
    public static MobileApeiVideoInfo FromSource(double durationSeconds, double framesPerSecond)
    {
        if (!double.IsFinite(durationSeconds) || durationSeconds < 0) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        if (!double.IsFinite(framesPerSecond) || framesPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        return new(checked((int)Math.Round(durationSeconds * framesPerSecond, MidpointRounding.AwayFromZero) + 1),
            checked((int)Math.Round(framesPerSecond, MidpointRounding.AwayFromZero)), 2);
    }
}
