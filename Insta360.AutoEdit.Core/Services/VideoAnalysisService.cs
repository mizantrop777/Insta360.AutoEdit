using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;

namespace Insta360.AutoEdit.Core.Services;

/// <summary>
/// Temporary image-metric analysis stage. Frame acquisition already uses the
/// in-process media runtime; model-backed Auto Edit will replace these metrics.
/// </summary>
public sealed class VideoAnalysisService
{
    private const int FlatAnalysisWidth = 160;
    private const int FlatAnalysisHeight = 90;
    private const int PanoramaAnalysisWidth = 320;
    private const int PanoramaAnalysisHeight = 160;
    private const int MaximumSamplesPerVideo = 1_200;
    private readonly IStitchedPanoramaProvider? _panoramaProvider;

    public VideoAnalysisService(IStitchedPanoramaProvider? panoramaProvider = null)
    {
        _panoramaProvider = panoramaProvider;
    }

    public Task<IReadOnlyList<AnalysisSample>> AnalyzeAsync(
        MediaSource media,
        IProgress<AutoEditProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<AnalysisSample>>(
            () => AnalyzeFlat(media, progress, cancellationToken),
            cancellationToken);

    public Task<IReadOnlyList<AnalysisSample>> AnalyzeAsync(
        MediaSource media,
        Insta360MediaBundle? bundle,
        StitchCalibrationSelection calibration,
        IProgress<AutoEditProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        bundle is null
            ? AnalyzeAsync(media, progress, cancellationToken)
            : Analyze360Async(media, bundle, calibration, progress, cancellationToken);

    public static AnalysisFrameSourceKind Resolve360Source(Insta360MediaBundle bundle)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        if (bundle.HasProxy)
        {
            return AnalysisFrameSourceKind.EquirectangularProxy;
        }

        return bundle.HasCompleteDualLensOriginal
            ? AnalysisFrameSourceKind.StitchedOriginals
            : AnalysisFrameSourceKind.Unavailable;
    }

    public static double CalculateSampleInterval(TimeSpan duration)
    {
        double adaptive = duration.TotalSeconds / MaximumSamplesPerVideo;
        return Math.Max(adaptive, 0.5);
    }

    private static IReadOnlyList<AnalysisSample> AnalyzeFlat(
        MediaSource media,
        IProgress<AutoEditProgress>? progress,
        CancellationToken cancellationToken)
    {
        double interval = CalculateSampleInterval(media.Duration);
        int expectedFrames = Math.Max(1, (int)Math.Ceiling(media.Duration.TotalSeconds / interval));
        var samples = new List<AnalysisSample>(expectedFrames);
        var metrics = new FrameMetrics();

        using NativeMediaFile source = NativeMediaFile.Open(media.Path);
        for (int index = 0; index < expectedFrames; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TimeSpan position = TimeSpan.FromSeconds(Math.Min(
                media.Duration.TotalSeconds,
                index * interval));
            byte[] frame = source.ReadRgb24(position, FlatAnalysisWidth, FlatAnalysisHeight);
            samples.Add(metrics.Calculate(frame, FlatAnalysisWidth, FlatAnalysisHeight, position));
            progress?.Report(new AutoEditProgress(
                "Анализ",
                (index + 1) / (double)expectedFrames,
                $"{media.FileName}: кадр {index + 1} из {expectedFrames}"));
        }

        return Smooth(samples);
    }

    private Task<IReadOnlyList<AnalysisSample>> Analyze360Async(
        MediaSource media,
        Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,
        IProgress<AutoEditProgress>? progress,
        CancellationToken cancellationToken)
    {
        AnalysisFrameSourceKind sourceKind = Resolve360Source(bundle);
        if (sourceKind == AnalysisFrameSourceKind.EquirectangularProxy)
        {
            return Task.Run<IReadOnlyList<AnalysisSample>>(
                () => AnalyzeEquirectangularProxy(media, bundle, progress, cancellationToken),
                cancellationToken);
        }

        if (sourceKind == AnalysisFrameSourceKind.Unavailable)
        {
            throw new InvalidOperationException(
                $"Для анализа 360° клипа {bundle.ClipId} нужен LRV либо оба оригинала VID_00 и VID_10.");
        }

        if (_panoramaProvider is null || !_panoramaProvider.IsAvailable)
        {
            throw new InvalidOperationException(
                "Сшивка кадров для 360° анализа недоступна. Проверьте комплект DLL и MediaSDK в папке приложения.");
        }

        if (!_panoramaProvider.SupportsCalibration(calibration))
        {
            throw new NotSupportedException(
                "Выбранный вручную профиль защитных линз пока нельзя применить без MediaSDK. " +
                "Верните калибровку в режим «Авто» или подключите официальный SDK.");
        }

        return AnalyzeStitchedOriginalsAsync(
            media,
            bundle,
            calibration,
            progress,
            cancellationToken);
    }

    private static IReadOnlyList<AnalysisSample> AnalyzeEquirectangularProxy(
        MediaSource media,
        Insta360MediaBundle bundle,
        IProgress<AutoEditProgress>? progress,
        CancellationToken cancellationToken)
    {
        string proxyPath = bundle.ProxyPath
            ?? throw new InvalidOperationException("The selected 360° bundle has no proxy path.");
        double interval = CalculateSampleInterval(media.Duration);
        int expectedFrames = Math.Max(1, (int)Math.Ceiling(media.Duration.TotalSeconds / interval));
        var samples = new List<AnalysisSample>(expectedFrames);
        var metrics = new FrameMetrics();

        using NativeMediaFile source = NativeMediaFile.Open(proxyPath);
        for (int index = 0; index < expectedFrames; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TimeSpan position = TimeSpan.FromSeconds(Math.Min(
                media.Duration.TotalSeconds,
                index * interval));
            byte[] panorama = source.ReadRgb24(
                position,
                PanoramaAnalysisWidth,
                PanoramaAnalysisHeight);
            samples.Add(metrics.Calculate(
                panorama,
                PanoramaAnalysisWidth,
                PanoramaAnalysisHeight,
                position));
            progress?.Report(new AutoEditProgress(
                "Панорамный анализ",
                (index + 1) / (double)expectedFrames,
                $"{bundle.ClipId}: LRV-кадр {index + 1} из {expectedFrames}"));
        }

        return Smooth(samples);
    }

    private async Task<IReadOnlyList<AnalysisSample>> AnalyzeStitchedOriginalsAsync(
        MediaSource media,
        Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,
        IProgress<AutoEditProgress>? progress,
        CancellationToken cancellationToken)
    {
        IStitchedPanoramaProvider panoramaProvider = _panoramaProvider
            ?? throw new InvalidOperationException("Stitched panorama provider is unavailable.");
        double interval = CalculateSampleInterval(media.Duration);
        int expectedFrames = Math.Max(1, (int)Math.Ceiling(media.Duration.TotalSeconds / interval));
        var samples = new List<AnalysisSample>(expectedFrames);
        var metrics = new FrameMetrics();

        for (int index = 0; index < expectedFrames; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TimeSpan position = TimeSpan.FromSeconds(Math.Min(
                media.Duration.TotalSeconds,
                index * interval));
            RgbFrame panorama = await panoramaProvider.ReadAsync(
                new StitchedPanoramaRequest(
                    bundle,
                    position,
                    PanoramaAnalysisWidth,
                    PanoramaAnalysisHeight,
                    calibration),
                cancellationToken).ConfigureAwait(false);
            panorama.Validate();
            samples.Add(metrics.Calculate(
                panorama.Pixels,
                panorama.Width,
                panorama.Height,
                position));
            progress?.Report(new AutoEditProgress(
                "Сшивка и анализ",
                (index + 1) / (double)expectedFrames,
                $"{bundle.ClipId}: панорама {index + 1} из {expectedFrames}"));
        }

        return Smooth(samples);
    }

    private static IReadOnlyList<AnalysisSample> Smooth(IReadOnlyList<AnalysisSample> source)
    {
        if (source.Count < 3)
        {
            return source;
        }

        var result = new AnalysisSample[source.Count];
        for (int index = 0; index < source.Count; index++)
        {
            int from = Math.Max(0, index - 1);
            int to = Math.Min(source.Count - 1, index + 1);
            int count = to - from + 1;
            result[index] = source[index] with
            {
                Sharpness = Enumerable.Range(from, count).Average(i => source[i].Sharpness),
                Exposure = Enumerable.Range(from, count).Average(i => source[i].Exposure),
                Contrast = Enumerable.Range(from, count).Average(i => source[i].Contrast),
                Colorfulness = Enumerable.Range(from, count).Average(i => source[i].Colorfulness),
                Motion = Enumerable.Range(from, count).Average(i => source[i].Motion),
                Stability = Enumerable.Range(from, count).Average(i => source[i].Stability)
            };
        }

        return result;
    }
}

public enum AnalysisFrameSourceKind
{
    Unavailable,
    EquirectangularProxy,
    StitchedOriginals
}
