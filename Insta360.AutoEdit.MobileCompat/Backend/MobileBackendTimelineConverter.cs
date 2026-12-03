using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.MobileCompat.Backend;

public sealed record MobileResolvedSection(
    string VideoName,
    MobileMaterialType Type,
    TimeSpan Start,
    TimeSpan End,
    float Score,
    IReadOnlyList<string> Tags,
    IReadOnlyList<MobileResolvedRange> AudioDuckSections,
    IReadOnlyList<MobileTimeScale> TimeScales,
    string? SpeedEffectType)
{
    public TimeSpan Duration => End - Start;
}

public readonly record struct MobileResolvedRange(TimeSpan Start, TimeSpan End);

/// <summary>
/// Reproduces AutoMemoryGenerator.convertBackendResult from the Android app.
/// Video ranges and ducking ranges are frame numbers divided by source FPS;
/// image duration is already expressed in seconds by the native backend.
/// </summary>
public static class MobileBackendTimelineConverter
{
    public static MobileResolvedSection Resolve(
        MobileFrontendSection section,
        Func<string, double> frameRateResolver)
    {
        ArgumentNullException.ThrowIfNull(section);
        ArgumentNullException.ThrowIfNull(frameRateResolver);

        if (section.Type == MobileMaterialType.Image)
        {
            if (!float.IsFinite(section.ImageDurationSeconds) || section.ImageDurationSeconds < 0)
            {
                throw new InvalidDataException("Image section has no valid image duration.");
            }

            return Build(
                section,
                TimeSpan.Zero,
                TimeSpan.FromSeconds(section.ImageDurationSeconds),
                []);
        }

        double frameRate = frameRateResolver(section.VideoName);
        if (!double.IsFinite(frameRate) || frameRate <= 0)
        {
            throw new InvalidDataException($"Invalid frame rate for '{section.VideoName}'.");
        }

        TimeSpan start = FrameToTime(section.Start, frameRate);
        TimeSpan end = FrameToTime(section.End, frameRate);
        if (end < start)
        {
            throw new InvalidDataException($"Section end precedes start for '{section.VideoName}'.");
        }

        MobileResolvedRange[] ducking = section.AudioDuckSections
            .Select(range => new MobileResolvedRange(
                FrameToTime(range.Start, frameRate),
                FrameToTime(range.End, frameRate)))
            .ToArray();

        return Build(section, start, end, ducking);
    }

    private static MobileResolvedSection Build(
        MobileFrontendSection section,
        TimeSpan start,
        TimeSpan end,
        IReadOnlyList<MobileResolvedRange> ducking) =>
        new(
            section.VideoName,
            section.Type,
            start,
            end,
            section.Score,
            section.Tags,
            ducking,
            section.TimeScales ?? [],
            section.SpeedEffectType);

    private static TimeSpan FrameToTime(int frame, double frameRate) =>
        TimeSpan.FromMilliseconds(frame * 1000d / frameRate);
}
