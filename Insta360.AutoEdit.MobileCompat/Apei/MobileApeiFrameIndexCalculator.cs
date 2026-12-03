namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiTrimRange(double StartMilliseconds, double EndMilliseconds);

public static class MobileApeiFrameIndexCalculator
{
    public const string AlgorithmRevision = "apei-frame-index-round-fps-before-half-v2";

    /// <summary>Android 2.34.6 rounds FPS before multiplying by 0.5.
    /// An odd rounded FPS retains a half-integer interval; Build truncates only
    /// the loop increment, matching calculateFrameIndices.</summary>
    public static double GetDefaultSampleInterval(double framesPerSecond)
    {
        if (!double.IsFinite(framesPerSecond) || framesPerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        return Math.Round(framesPerSecond, MidpointRounding.AwayFromZero) * 0.5d;
    }

    public static int[] BuildDefault(double framesPerSecond, IReadOnlyList<MobileApeiTrimRange> trimRanges)
    {
        ArgumentNullException.ThrowIfNull(trimRanges);
        double interval = GetDefaultSampleInterval(framesPerSecond);
        return interval < 1 ? [] : Build(framesPerSecond, interval, trimRanges);
    }

    public static int[] Build(
        double framesPerSecond,
        double interval,
        IReadOnlyList<MobileApeiTrimRange> trimRanges)
    {
        if (!double.IsFinite(framesPerSecond) || framesPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        }

        if (!double.IsFinite(interval) || interval < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(interval));
        }

        ArgumentNullException.ThrowIfNull(trimRanges);

        int step = checked((int)interval);
        var result = new List<int>();
        foreach (MobileApeiTrimRange range in trimRanges)
        {
            ValidateRange(range);

            int startFrame = AlignStart(
                MillisecondsToNearestFrame(range.StartMilliseconds, framesPerSecond),
                interval);
            int endFrame = AlignEnd(
                MillisecondsToNearestFrame(range.EndMilliseconds, framesPerSecond),
                interval);

            for (int frame = startFrame; frame <= endFrame; frame = checked(frame + step))
            {
                result.Add(frame);
            }
        }

        return [.. result];
    }

    private static int MillisecondsToNearestFrame(double milliseconds, double framesPerSecond) =>
        checked((int)Math.Round(
            framesPerSecond * (milliseconds / 1000d),
            MidpointRounding.AwayFromZero));

    private static int AlignStart(int frame, double interval) => checked((int)Math.Round(
        interval * Math.Floor(frame / interval),
        MidpointRounding.AwayFromZero));

    private static int AlignEnd(int frame, double interval) => checked((int)Math.Round(
        interval * Math.Ceiling(frame / interval),
        MidpointRounding.AwayFromZero));

    private static void ValidateRange(MobileApeiTrimRange range)
    {
        if (!double.IsFinite(range.StartMilliseconds) ||
            !double.IsFinite(range.EndMilliseconds) ||
            range.StartMilliseconds < 0 ||
            range.EndMilliseconds < range.StartMilliseconds)
        {
            throw new ArgumentOutOfRangeException(nameof(range));
        }
    }
}
