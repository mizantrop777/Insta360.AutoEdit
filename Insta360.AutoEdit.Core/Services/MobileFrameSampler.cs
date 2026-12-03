namespace Insta360.AutoEdit.Core.Services;

/// <summary>
/// Reproduces the frame-index loop in fcp::AutoClipV3::Init/Reset.
/// </summary>
public static class MobileFrameSampler
{
    public const double DefaultSamplesPerSecond = Models.MobileSamplingProfile.InputSamplesPerSecond;

    public static int[] BuildFrameIndices(int frameCount, double framesPerSecond) =>
        BuildFrameIndices(frameCount, framesPerSecond, DefaultSamplesPerSecond);

    public static int[] BuildFrameIndices(int frameCount, double framesPerSecond, double samplesPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frameCount);

        if (!double.IsFinite(framesPerSecond) || framesPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(framesPerSecond));
        }

        if (!double.IsFinite(samplesPerSecond) || samplesPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(samplesPerSecond));
        }

        var frameStep = Math.Max(
            1,
            checked((int)Math.Round(framesPerSecond / samplesPerSecond, MidpointRounding.AwayFromZero)));

        if (frameCount == 0)
        {
            return [];
        }

        var count = ((frameCount - 1) / frameStep) + 1;
        var result = new int[count];
        var frameIndex = 0;

        for (var index = 0; index < count; index++)
        {
            result[index] = frameIndex;
            frameIndex += frameStep;
        }

        return result;
    }
}
