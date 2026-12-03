using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public readonly record struct MobileAutoFrameTimeScale(float StartRatio, float EndRatio, float DurationFactor);

/// <summary>Original 2.34.7 UniTransResult::CalcRenderDurationMs (0x366e184)
/// followed by Shot::GetRenderDuration (0x368fd14). All arithmetic is float32,
/// with separate multiply/add instructions, including the sequential SIMD lane sum.</summary>
public static class MobileAutoFrameTiming
{
    public static float CalculateDurationSeconds(float sourceStartMilliseconds, float sourceEndMilliseconds,
        IReadOnlyList<MobileAutoFrameTimeScale> scales)
    {
        float sourceDuration = sourceEndMilliseconds - sourceStartMilliseconds;
        float milliseconds = 0;
        foreach (MobileAutoFrameTimeScale scale in scales)
        {
            float width = scale.EndRatio - scale.StartRatio;
            float sourcePart = sourceDuration * width;
            float mediaPart = scale.DurationFactor * sourcePart;
            milliseconds += mediaPart;
        }
        return milliseconds / 1000f;
    }

    public static IReadOnlyList<MobileAutoFrameTimeScale> ReadTimeScales(MobileAutoFrameShot shot)
    {
        JToken configs = shot.Animation.Required("timescaleConfigs");
        var result = new List<MobileAutoFrameTimeScale>(configs.ArrayCount());
        float previousEnd = 0;
        foreach (JToken config in configs.ArrayItems())
        {
            float start = config.Required("startTimeRatio").SingleValue();
            float end = config.Required("endTimeRatio").SingleValue();
            float factor = config.Required("factor").SingleValue();
            // Partial/reversed/overlapping speed maps must not silently become a
            // constant-speed clip in the renderer. Preserve the raw animation too.
            if (!float.IsFinite(start) || !float.IsFinite(end) || !float.IsFinite(factor) ||
                start != previousEnd || end <= start || end > 1 || factor <= 0)
                throw new InvalidDataException("Некорректная карта скорости AutoFrame.");
            result.Add(new(start, end, factor));
            previousEnd = end;
        }
        if (result.Count == 0 || previousEnd != 1)
            throw new InvalidDataException("Карта скорости AutoFrame не покрывает весь клип.");
        return result.AsReadOnly();
    }

    public static float CalculateDurationSeconds(MobileAutoFrameShot shot) => CalculateDurationSeconds(
        (float)shot.SourceStartMilliseconds, (float)shot.SourceEndMilliseconds, ReadTimeScales(shot));
}

public sealed record MobileAutoFrameTimelineClip(int Index, double TimelineStartSeconds,
    double DurationSeconds, MobileAutoFrameShot Shot, IReadOnlyList<MobileAutoFrameTimeScale> TimeScales, MobileAutoFrameAnimation Animation)
{
    public double TimelineEndSeconds => TimelineStartSeconds + DurationSeconds;
    public MobileSmartTrackBaseStatePoint EvaluateSourceCameraAndObject(double sourceMilliseconds)
    {
        double begin=Shot.SourceStartMilliseconds,end=Shot.SourceEndMilliseconds;
        double ratio=MobileAutoFrameCameraSourceTime.GetRatio(begin,end,sourceMilliseconds);
        var sample=EvaluateCameraAndObject(ratio);
        return new(Math.FusedMultiplyAdd(ratio,end-begin,begin),sample.PitchRadians,sample.YawRadians,sample.PreRollRadians,sample.Distance,sample.FovRadians);
    }
    private MobileAutoFrameCameraSpline? _cameraSpline;
    [Newtonsoft.Json.JsonIgnore]
    public MobileAutoFrameCameraSpline CameraSpline => _cameraSpline ??= new(Animation);
    private MobileAutoFrameObjectSpline? _objectSpline;
    [Newtonsoft.Json.JsonIgnore]
    public MobileAutoFrameObjectSpline ObjectSpline => _objectSpline ??= new(Animation);
    public MobileCameraSplineSample EvaluateCameraAndObject(double ratio) =>
        MobileAutoFrameCameraComposition.Compose(CameraSpline.Evaluate(ratio),ObjectSpline.Evaluate(ratio));
}

/// <summary>Final, music-edited montage. Keeps full camera/object/alpha data;
/// deliberately does not flatten it to the generic constant-camera EditPlan.</summary>
public sealed class MobileAutoFrameTimeline
{
    public MobileAutoFrameMovie Movie { get; }
    public IReadOnlyList<MobileAutoFrameTimelineClip> Clips { get; }
    public double DurationSeconds { get; }

    private MobileAutoFrameTimeline(MobileAutoFrameMovie movie,
        IReadOnlyList<MobileAutoFrameTimelineClip> clips, double duration) =>
        (Movie, Clips, DurationSeconds) = (movie, clips, duration);

    public static MobileAutoFrameTimeline CreateFinal(MobileAutoFrameMovie movie)
    {
        if (!movie.HasMusicEdit || movie.Shots.Count == 0)
            throw new InvalidDataException("Сначала требуется обработка монтажа музыкой; промежуточный кэш не является готовым проектом.");
        var clips = new List<MobileAutoFrameTimelineClip>(movie.Shots.Count);
        double cursor = 0;
        foreach (MobileAutoFrameShot shot in movie.Shots)
        {
            if (!double.IsFinite(shot.SourceStartMilliseconds) || !double.IsFinite(shot.SourceEndMilliseconds) ||
                shot.SourceStartMilliseconds < 0 || shot.SourceEndMilliseconds <= shot.SourceStartMilliseconds)
                throw new InvalidDataException("Некорректный исходный интервал AutoFrame.");
            IReadOnlyList<MobileAutoFrameTimeScale> scales = MobileAutoFrameTiming.ReadTimeScales(shot);
            float duration = MobileAutoFrameTiming.CalculateDurationSeconds((float)shot.SourceStartMilliseconds,
                (float)shot.SourceEndMilliseconds, scales);
            if (!float.IsFinite(duration) || duration <= 0 || duration != shot.RenderDurationSeconds)
                throw new InvalidDataException($"Длительность сцены {shot.FineShotId} не соответствует её карте скорости.");
            clips.Add(new(clips.Count, cursor, duration, shot, scales, MobileAutoFrameAnimation.Read(shot)));
            cursor += duration;
        }
        return new(movie, clips.AsReadOnly(), cursor);
    }

    /// <summary>Half-open timeline intervals: a cut belongs to the following shot.
    /// This lookup policy is explicit; it is not a claim about phone frame rounding.</summary>
    public MobileAutoFrameTimelineClip? FindClip(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0 || seconds >= DurationSeconds) return null;
        return Clips.FirstOrDefault(clip => seconds < clip.TimelineEndSeconds);
    }
}
