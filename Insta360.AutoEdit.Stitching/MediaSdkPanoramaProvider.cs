using Insta360.AutoEdit.Core.Services;
using System.Diagnostics;
using System.Globalization;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;

namespace Insta360.AutoEdit.Stitching;

/// <summary>
/// Official SDK selected-frame export. This provides still/seek preview, not a
/// realtime video decoder. A bounded in-memory cache makes viewport changes reuse
/// the stitched panorama. Native SDK dependencies live in an isolated worker.
/// </summary>
public sealed class MediaSdkPanoramaProvider : IStitchedPanoramaProvider
{
    private readonly MediaSdkOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Dictionary<string, RgbFrame> _cache = new(StringComparer.Ordinal);
    private readonly Queue<string> _cacheOrder = new();
    private readonly Dictionary<string, NativeMediaInfo> _sourceInfo = new(StringComparer.Ordinal);
    private bool _disposed;

    public MediaSdkPanoramaProvider(MediaSdkOptions? options = null) => _options = options ?? MediaSdkOptions.Discover();

    public bool IsAvailable => OperatingSystem.IsWindows() && File.Exists(_options.WorkerPath) &&
        File.Exists(Path.Combine(_options.RuntimeDirectory, "MediaSDK.dll"));

    public bool SupportsCalibration(StitchCalibrationSelection selection)
    {
        try { _ = MediaSdkCalibrationMap.Resolve(selection); return true; }
        catch (NotSupportedException) { return false; }
    }

    public async Task<RgbFrame> ReadAsync(StitchedPanoramaRequest request, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(request);
        if (!IsAvailable) throw new InvalidOperationException("Не найден официальный MediaSDK runtime или Insta360SdkWorker. Выполните tools/build-sdk-bridge.ps1.");
        if (!request.Bundle.HasCompleteDualLensOriginal) throw new InvalidOperationException("Для сшивки X3 нужны оба оригинала VID_00 и VID_10.");
        if (request.Width < 2 || request.Height < 1 || (long)request.Height * 2 != request.Width)
            throw new ArgumentException("Панорама должна иметь соотношение 2:1 и положительные размеры.", nameof(request));
        if (request.Position < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(request));
        int accessory = (int)MediaSdkCalibrationMap.Resolve(request.Calibration);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
        await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            var files = request.Bundle.OriginalPaths.Select(path => new FileInfo(path)).ToArray();
            foreach (var file in files)
                if (!file.Exists) throw new FileNotFoundException("Не найден оригинал X3.", file.FullName);
            string signature = string.Join("|", files.Select(file => $"{file.FullName}:{file.Length}:{file.LastWriteTimeUtc.Ticks}"));
            // Cache metadata as well as pixels: a viewport change must not reopen
            // a multi-gigabyte source just to locate its already cached frame.
            if (!_sourceInfo.TryGetValue(signature, out NativeMediaInfo? info))
            {
                info = await Task.Run(() =>
                {
                    using var media = NativeMediaFile.Open(files[0].FullName);
                    return media.Info;
                }, linked.Token).ConfigureAwait(false);
                if (_sourceInfo.Count >= 8) _sourceInfo.Clear();
                _sourceInfo[signature] = info;
            }
            double fps = info.FrameRate;
            if (!double.IsFinite(fps) || fps <= 0) throw new InvalidDataException("У оригинала X3 некорректная частота кадров.");
            long lastFrame = Math.Max(0, (long)Math.Ceiling(info.Duration.TotalSeconds * fps) - 1);
            long frame = Math.Clamp((long)Math.Round(request.Position.TotalSeconds * fps), 0, lastFrame);
            string key = signature +
                FormattableString.Invariant($"|{frame}|{request.Width}|{request.Height}|{accessory}|flowstate=1");
            if (_cache.TryGetValue(key, out RgbFrame? cached)) return cached;

            string job = Path.Combine(_options.FrameWorkspaceDirectory??ApplicationStoragePaths.Work, "sdk-frame-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(job);
            try
            {
                var start = new ProcessStartInfo(_options.WorkerPath)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = job
                };
                foreach (string argument in new[] { "--frame", files[0].FullName, files[1].FullName, job,
                    request.Width.ToString(CultureInfo.InvariantCulture), request.Height.ToString(CultureInfo.InvariantCulture),
                    frame.ToString(CultureInfo.InvariantCulture), accessory.ToString(CultureInfo.InvariantCulture), "1", "90000" })
                    start.ArgumentList.Add(argument);
                start.Environment["PATH"] = _options.RuntimeDirectory + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
                start.Environment["INSTA360_MEDIASDK_MODELS"] = _options.ModelsDirectory;
                using var process = Process.Start(start) ?? throw new InvalidOperationException("Не удалось запустить MediaSDK worker.");
                Task<string> stdout = process.StandardOutput.ReadToEndAsync();
                Task<string> stderr = process.StandardError.ReadToEndAsync();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(linked.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(110));
                using var killOnCancellation = timeout.Token.Register(() =>
                {
                    try { process.Kill(entireProcessTree: true); }
                    catch (InvalidOperationException) { }
                });
                try { await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false); }
                catch (OperationCanceledException)
                {
                    try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                    await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                    await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
                    linked.Token.ThrowIfCancellationRequested();
                    throw new TimeoutException("MediaSDK не завершил подготовку кадра за 110 секунд.");
                }

                string logs = (await stdout.ConfigureAwait(false)) + (await stderr.ConfigureAwait(false));
                if (process.ExitCode != 0)
                    throw new InvalidOperationException($"MediaSDK worker ({process.ExitCode}): {logs[^Math.Min(logs.Length, 3000)..]}");
                string imagePath = Path.Combine(job, frame.ToString(CultureInfo.InvariantCulture) + ".rgb");
                if (!File.Exists(imagePath)) throw new InvalidDataException("MediaSDK не вернул запрошенный кадр.");
                byte[] pixels = await File.ReadAllBytesAsync(imagePath, linked.Token).ConfigureAwait(false);
                linked.Token.ThrowIfCancellationRequested();
                var result = new RgbFrame(pixels, request.Width, request.Height);
                result.Validate();
                _cache.Add(key, result);
                _cacheOrder.Enqueue(key);
                while (_cacheOrder.Count > 4) _cache.Remove(_cacheOrder.Dequeue());
                return result;
            }
            finally { Directory.Delete(job, recursive: true); }
        }
        finally { _gate.Release(); }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lifetime.Cancel();
    }
}
