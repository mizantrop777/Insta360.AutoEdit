using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Mobile APEI preparation: stabilized 1280x640 render, OpenCV linear resize to model input.</summary>
public sealed class MediaSdkApeiPanoramaSource : IMobileApeiPreparedPanoramaSource
{
    private const int BatchSize = 32;
    private readonly Insta360MediaBundle _bundle;
    private readonly StitchCalibrationSelection _calibration;
    private readonly MediaSdkOptions? _options;
    private readonly MediaSdkFramePreparation _preparation;
    private readonly CancellationTokenSource _lifetime = new();
    private int[] _prepared = [];
    private MediaSdkFrameBatch? _batch;
    private int[] _batchFrames = [];
    private int _batchWidth;
    private int _batchHeight;
    private bool _disposed;

    public MediaSdkApeiPanoramaSource(Insta360MediaBundle bundle, StitchCalibrationSelection calibration,
        MediaSdkOptions? options = null, bool acceptedRecipe = false, bool preferProxy = false)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        string[] inputs = acceptedRecipe ? GetAcceptedInputPaths(bundle,preferProxy) : GetInputPaths(bundle);
        _bundle = bundle;
        _calibration = calibration;
        _options = options;
        IsAcceptedRecipe = acceptedRecipe;
        _preparation = acceptedRecipe ? preferProxy&&bundle.HasProxy?MediaSdkFramePreparation.AcceptedMobileLrv:MediaSdkFramePreparation.AcceptedMobileOriginals : bundle.HasProxy ? MediaSdkFramePreparation.MobileApeiLrv : MediaSdkFramePreparation.MobileApeiOriginals;
        using var media = NativeMediaFile.Open(inputs[0]);
        Duration = media.Info.Duration;
        FramesPerSecond = media.Info.FrameRate;
        Name = Path.GetFileName(inputs[0]);
    }

    public bool IsAcceptedRecipe { get; }
    public string? LastBatchProvenanceJson => _batch?.PreparationProvenanceJson;
    public string PreparationId => IsAcceptedRecipe ? _preparation==MediaSdkFramePreparation.AcceptedMobileLrv?MediaSdkFrameBatch.AcceptedLrvPreparationId:MediaSdkFrameBatch.AcceptedPreparationId : "legacy-sdk-mobile-v6";

    public static string[] GetAcceptedInputPaths(Insta360MediaBundle bundle,bool preferProxy)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        if(preferProxy&&bundle.HasProxy)return [bundle.ProxyPath!];
        if(bundle.HasCompleteDualLensOriginal)return bundle.OriginalPaths.ToArray();
        throw new ArgumentException("Для анализа нужен LRV или оба оригинала записи.",nameof(bundle));
    }
    public static string AcceptedPreparationFor(Insta360MediaBundle bundle,bool preferProxy)=>
        preferProxy&&bundle.HasProxy?MediaSdkFrameBatch.AcceptedLrvPreparationId:MediaSdkFrameBatch.AcceptedPreparationId;
    // Original geometry/AHRS remain downstream dependencies even when model pixels use LRV.
    public static string[] AnalysisDependencyPaths(Insta360MediaBundle bundle,bool preferProxy)=>
        GetAcceptedInputPaths(bundle,preferProxy).Concat(bundle.OriginalPaths).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public string Name { get; }
    public TimeSpan Duration { get; }
    public double FramesPerSecond { get; }

    public static string[] GetInputPaths(Insta360MediaBundle bundle)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        if (bundle.ProxyPath is not null) return [bundle.ProxyPath];
        if (bundle.HasCompleteDualLensOriginal) return bundle.OriginalPaths.ToArray();
        throw new ArgumentException("Для APEI нужен LRV или оба оригинала X3.", nameof(bundle));
    }

    public void Prepare(IReadOnlyList<int> sourceFrameIndices)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(sourceFrameIndices);
        int[] frames = sourceFrameIndices.ToArray();
        if (frames.Length == 0) throw new ArgumentException("Нет запрошенных кадров.", nameof(sourceFrameIndices));
        long count = (long)Math.Round(Duration.TotalSeconds * FramesPerSecond, MidpointRounding.AwayFromZero);
        for (int i = 0; i < frames.Length; i++)
            if (frames[i] < 0 || frames[i] >= count || (i > 0 && frames[i] <= frames[i-1]))
                throw new ArgumentException("Некорректная последовательность APEI samples.", nameof(sourceFrameIndices));
        _prepared = frames;
        _batch?.Dispose();
        _batch = null;
        _batchFrames = [];
    }

    public async ValueTask<RgbFrame> ReadAsync(TimeSpan position, int width, int height,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (position < TimeSpan.Zero || position >= Duration) throw new ArgumentOutOfRangeException(nameof(position));
        int frame = checked((int)Math.Round(position.TotalSeconds * FramesPerSecond, MidpointRounding.AwayFromZero));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
        if (_batch is null || _batchWidth != width || _batchHeight != height || Array.BinarySearch(_batchFrames, frame) < 0)
        {
            _batch?.Dispose();
            _batch = null;
            int index = Array.BinarySearch(_prepared, frame);
            _batchFrames = index < 0 ? [frame] : _prepared.Skip(index).Take(BatchSize).ToArray();
            MediaSdkFrameBatch batch = await MediaSdkFrameBatch.ExportAsync(_bundle,
                _batchFrames.Select(value => (long)value).ToArray(), width, height, _calibration, _options, linked.Token,
                _preparation)
                .ConfigureAwait(false);
            if (_disposed || linked.IsCancellationRequested)
            {
                batch.Dispose();
                linked.Token.ThrowIfCancellationRequested();
                throw new ObjectDisposedException(nameof(MediaSdkApeiPanoramaSource));
            }
            _batch = batch;
            (_batchWidth, _batchHeight) = (width, height);
        }
        return await _batch.ReadAsync(frame, linked.Token).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lifetime.Cancel();
        _batch?.Dispose();
    }
}
