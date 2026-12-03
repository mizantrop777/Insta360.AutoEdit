using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.FrontendRuntime;

public interface IMobileApeiPanoramaSource : IDisposable
{
    string Name { get; }

    TimeSpan Duration { get; }

    double FramesPerSecond { get; }

    ValueTask<RgbFrame> ReadAsync(
        TimeSpan position,
        int width,
        int height,
        CancellationToken cancellationToken = default);
}

public interface IMobileApeiPreparedPanoramaSource : IMobileApeiPanoramaSource
{
    void Prepare(IReadOnlyList<int> sourceFrameIndices);
}

public sealed class NativeMediaApeiPanoramaSource : IMobileApeiPanoramaSource
{
    private readonly NativeMediaFile _media;

    public NativeMediaApeiPanoramaSource(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _media = NativeMediaFile.Open(path);
        NativeMediaInfo info = _media.Info;
        Name = Path.GetFileName(path);
        Duration = info.Duration;
        FramesPerSecond = info.FrameRate;
        if (info.Width != info.Height * 2)
        {
            _media.Dispose();
            throw new InvalidDataException(
                $"APEI expects an equirectangular 2:1 source, but {Name} is {info.Width}x{info.Height}.");
        }
    }

    public string Name { get; }

    public TimeSpan Duration { get; }

    public double FramesPerSecond { get; }

    public ValueTask<RgbFrame> ReadAsync(
        TimeSpan position,
        int width,
        int height,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new RgbFrame(
            _media.ReadRgb24(position, width, height),
            width,
            height));
    }

    public void Dispose() => _media.Dispose();
}

public sealed record MobileApeiFrontendProgress(
    int ProcessedFrameCount,
    int TotalFrameCount,
    int SourceFrameIndex)
{
    public double Fraction => TotalFrameCount == 0
        ? 1
        : ProcessedFrameCount / (double)TotalFrameCount;
}

/// <summary>
/// Reproduces the local APEI frontend input path used by the mobile editor:
/// a stitched 2:1 panorama sampled at two frames per second and encoded as apei.pb.
/// </summary>
public sealed class MobileApeiFrontendAnalyzer(IMobileApeiInferenceRunner runner)
{
    public const int InputWidth = MobileApeiModelProfile.InputWidth;
    public const int InputHeight = MobileApeiModelProfile.InputHeight;
    // Standard model cache captured from the Android app samples frames 0, 15,
    // 30... for a 30 fps source and stores sample_fps=2 in apei.pb.
    public const int SampleFramesPerSecond = 2;

    public Task<ApeiFrontEndResult> AnalyzeAsync(
        IMobileApeiPanoramaSource source,
        string modelVersion,
        IProgress<MobileApeiFrontendProgress>? progress = null,
        CancellationToken cancellationToken = default,
        MobileApeiFrontendRoute route = MobileApeiFrontendRoute.Standalone2346)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelVersion);
        return Task.Run(
            async () => await AnalyzeCoreAsync(
                source,
                modelVersion,
                progress,
                cancellationToken, route).ConfigureAwait(false),
            cancellationToken);
    }

    private async Task<ApeiFrontEndResult> AnalyzeCoreAsync(
        IMobileApeiPanoramaSource source,
        string modelVersion,
        IProgress<MobileApeiFrontendProgress>? progress,
        CancellationToken cancellationToken,MobileApeiFrontendRoute route)
    {
        MobileApeiAnalysisSampling sampling = MobileApeiAnalysisSampling.Create(source.Duration, source.FramesPerSecond,route);
        int[] frameIndices = sampling.FrameIndices.ToArray();
        progress?.Report(new MobileApeiFrontendProgress(0, frameIndices.Length, frameIndices[0]));

        if (source is IMobileApeiPreparedPanoramaSource prepared) prepared.Prepare(frameIndices);
        var results = new SortedDictionary<int, IReadOnlyList<MobileApeiModelOutput>>();
        for (int index = 0; index < frameIndices.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int sourceFrameIndex = frameIndices[index];
            TimeSpan position = TimeSpan.FromSeconds(sourceFrameIndex / source.FramesPerSecond);
            RgbFrame frame = await source.ReadAsync(
                position,
                InputWidth,
                InputHeight,
                cancellationToken).ConfigureAwait(false);
            frame.Validate();
            if (frame.Width != InputWidth || frame.Height != InputHeight)
            {
                throw new InvalidDataException(
                    $"APEI frame source returned {frame.Width}x{frame.Height}; expected {InputWidth}x{InputHeight}.");
            }

            // Android's apei.pb preserves all 100 candidates, including scores
            // below 0.5. Filtering happens in later selection stages.
            results[sourceFrameIndex] = runner.AnalyzeRgb24(frame.Pixels, -1f);
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new MobileApeiFrontendProgress(
                index + 1,
                frameIndices.Length,
                sourceFrameIndex));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return MobileApeiFrontendResultBuilder.Build(
            results,
            sampling.VideoInfo,
            sampling.StoredModelVersion??modelVersion,
            isFromCamera: sampling.StoredComeFrom==0);
    }
}
