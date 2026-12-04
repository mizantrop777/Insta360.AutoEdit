using Insta360.AutoEdit.Core.Services;
using System.Diagnostics;
using System.Globalization;
using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Stitching;

public enum MediaSdkFramePreparation { Direct, MobileApeiOriginals, MobileApeiLrv, AcceptedMobileOriginals, ExportOriginals, AcceptedMobileLrv }

/// <summary>One SDK session for a bounded set of AI samples; owns only its temporary output.</summary>
public sealed class MediaSdkFrameBatch : IDisposable
{
    private readonly string _directory;
    private readonly int _width;
    private readonly int _height;
    private readonly long[] _frames;
    private bool _disposed;
    public const string AcceptedPreparationId = "mobile-995365-recipe-windows-v1";
    public const string AcceptedLrvPreparationId = "mobile-995365-recipe-lrv-windows-v1";
    public string? PreparationProvenanceJson { get; private set; }
    public string? ColorPlusProvenanceJson { get; private set; }
    public string? ImageTransportProvenanceJson { get; private set; }

    private MediaSdkFrameBatch(string directory, int width, int height, long[] frames) =>
        (_directory, _width, _height, _frames) = (directory, width, height, frames);

    public static async Task<MediaSdkFrameBatch> ExportAsync(
        Insta360MediaBundle bundle, IReadOnlyList<long> frameIndices, int width, int height,
        StitchCalibrationSelection calibration, MediaSdkOptions? options = null,
        CancellationToken cancellationToken = default,
        MediaSdkFramePreparation preparation = MediaSdkFramePreparation.Direct,bool colorPlus = false)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        ArgumentNullException.ThrowIfNull(frameIndices);
        if (!Enum.IsDefined(preparation)) throw new ArgumentOutOfRangeException(nameof(preparation));
        bool highResolution=preparation==MediaSdkFramePreparation.ExportOriginals;
        bool acceptedRecipe=preparation is MediaSdkFramePreparation.AcceptedMobileOriginals or MediaSdkFramePreparation.AcceptedMobileLrv;
        if(colorPlus && preparation!=MediaSdkFramePreparation.AcceptedMobileOriginals&&!highResolution)throw new ArgumentException("ColorPlus включается только для экспортных кадров.");
        bool lrv = preparation is MediaSdkFramePreparation.MobileApeiLrv or MediaSdkFramePreparation.AcceptedMobileLrv;
        if (lrv ? !bundle.HasProxy : !bundle.HasCompleteDualLensOriginal)
            throw new InvalidOperationException(lrv ? "Для мобильного APEI не найден LRV." : "Для анализа нужны оба оригинала X3.");
        if(highResolution&&(width<2560||width>8192||width%8!=0||height*2!=width))throw new ArgumentException("Некорректное разрешение экспортной панорамы.");
        if (preparation != MediaSdkFramePreparation.Direct && !highResolution && (width != 896 || height != 448) &&
            !(acceptedRecipe && width == 1280 && height == 640))
            throw new ArgumentException("Мобильный APEI требует выход 896×448.");
        if (width < 2 || height < 1 || (long)height * 2 != width || frameIndices.Count is < 1 or > 128)
            throw new ArgumentException("Некорректный размер пакета кадров SDK.");
        long[] frames = frameIndices.ToArray();
        for (int i = 0; i < frames.Length; i++)
            if (frames[i] < 0 || (i > 0 && frames[i] <= frames[i-1]))
                throw new ArgumentException("Индексы кадров должны строго возрастать.", nameof(frameIndices));
        options ??= MediaSdkOptions.Discover();
        if (!OperatingSystem.IsWindows() || !File.Exists(options.WorkerPath) ||
            !File.Exists(Path.Combine(options.RuntimeDirectory, "MediaSDK.dll")))
            throw new InvalidOperationException("Не найден официальный MediaSDK runtime или SDK worker.");
        string[] inputs = lrv ? [bundle.ProxyPath!] : bundle.OriginalPaths;
        foreach (string path in inputs)
            if (!File.Exists(path)) throw new FileNotFoundException("Не найден оригинал X3.", path);
        int accessory = (int)MediaSdkCalibrationMap.Resolve(calibration);
        cancellationToken.ThrowIfCancellationRequested();
        string workspace = options.FrameWorkspaceDirectory ?? ApplicationStoragePaths.Work;
        if (acceptedRecipe || highResolution)
        {
            // Only one bounded batch lives on disk, never the full sample schedule.
            // Account for RGBA/PNG and output RGB plus a generous fixed reserve.
            long requiredBytes = highResolution?checked(frames.Length*(long)width*height*11+256L*1024*1024):AcceptedRequiredFreeBytes(frames.Length, width, height);
            string root = Path.GetPathRoot(Path.GetFullPath(workspace))!;
            if (new DriveInfo(root).AvailableFreeSpace < requiredBytes)
                throw new IOException($"Для текущего пакета кадров нужно {requiredBytes / (1024 * 1024)} МБ свободного места.");
        }
        string directory = Path.Combine(workspace, "sdk-batch-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string manifest = Path.Combine(directory, "frames.txt");
            await File.WriteAllLinesAsync(manifest, frames.Select(frame => frame.ToString(CultureInfo.InvariantCulture)),
                cancellationToken).ConfigureAwait(false);
            var start = new ProcessStartInfo(options.WorkerPath)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = directory
            };
            int nativeTimeoutMs = 90_000 + frames.Length * 2_000;
            string command = preparation switch {
                MediaSdkFramePreparation.ExportOriginals => colorPlus?"--export-colorplus-frames":"--export-frames",
                MediaSdkFramePreparation.MobileApeiOriginals => "--apei-frames",
                MediaSdkFramePreparation.AcceptedMobileLrv => "--accepted-lrv-frames",
                MediaSdkFramePreparation.AcceptedMobileOriginals => colorPlus?"--accepted-colorplus-frames":"--accepted-frames",
                MediaSdkFramePreparation.MobileApeiLrv => "--apei-lrv-frames",
                _ => "--frames"
            };
            foreach (string argument in new[] { command, Path.GetFullPath(inputs[0]),
                lrv ? "-" : Path.GetFullPath(inputs[1]), directory, width.ToString(CultureInfo.InvariantCulture),
                height.ToString(CultureInfo.InvariantCulture), manifest, accessory.ToString(CultureInfo.InvariantCulture),
                "1", nativeTimeoutMs.ToString(CultureInfo.InvariantCulture) }) start.ArgumentList.Add(argument);
            start.Environment["PATH"] = options.RuntimeDirectory + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
            start.Environment["INSTA360_MEDIASDK_MODELS"] = options.ModelsDirectory;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMilliseconds(nativeTimeoutMs + 20_000));
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Не удалось запустить SDK worker.");
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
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
                cancellationToken.ThrowIfCancellationRequested();
                throw new TimeoutException("MediaSDK не завершил пакет кадров за отведённое время.");
            }
            string outputLog = await stdout.ConfigureAwait(false);
            string errorLog = await stderr.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (process.ExitCode != 0)
            {
                string logPath = Path.Combine(ApplicationStoragePaths.Logs, "sdk-batch-" + Guid.NewGuid().ToString("N") + ".log");
                string diagnostic = $"ExitCode: {process.ExitCode}\nPreparation: {preparation}\nCommand: {command}\nWorker: {options.WorkerPath}\nSDK: {options.RuntimeDirectory}\nInputs: {string.Join(" | ", inputs)}\nSize: {width}x{height}\nAccessory: {accessory}\nTimeoutMs: {nativeTimeoutMs}\nFrames: {string.Join(",", frames)}\n--- stdout ---\n{outputLog}\n--- stderr ---\n{errorLog}";
                try
                {
                    Directory.CreateDirectory(ApplicationStoragePaths.Logs);
                    await File.WriteAllTextAsync(logPath, diagnostic, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    logPath = "не удалось записать журнал: " + error.Message;
                }
                string detail = errorLog.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .LastOrDefault(line => line.Contains("MediaSDK error ", StringComparison.Ordinal))?.Trim()
                    ?? ("SDK worker exit " + process.ExitCode);
                throw new InvalidOperationException($"MediaSDK worker ({process.ExitCode}): {detail}. Журнал: {logPath}");
            }
            long byteCount = checked((long)width * height * 3);
            foreach (long frame in frames)
                if (new FileInfo(Path.Combine(directory, frame.ToString(CultureInfo.InvariantCulture) + ".rgb")) is not { Exists: true } file || file.Length != byteCount)
                    throw new InvalidDataException($"SDK не вернул полный кадр {frame}.");
            var batch = new MediaSdkFrameBatch(directory, width, height, frames);
            if (acceptedRecipe || highResolution)
            {
                string receiptPath = Path.Combine(directory, "preparation.json");
                if (!File.Exists(receiptPath) || new FileInfo(receiptPath).Length > 16 * 1024)
                    throw new InvalidDataException("Worker не вернул подтверждение принятого рецепта.");
                string receipt = await File.ReadAllTextAsync(receiptPath, cancellationToken).ConfigureAwait(false);
                _ = AcceptedFramePreparationReceipt.Parse(receipt, frames.Length,highResolution?"originals-export-highres-v2-aiflow-fusion":lrv?AcceptedLrvPreparationId:AcceptedPreparationId);
                if(highResolution){var size=StrictJson.Parse(receipt);if(size.Required("renderWidth").Int32Value()!=width||size.Required("renderHeight").Int32Value()!=height)throw new InvalidDataException("Worker не подтвердил разрешение экспорта.");}
                batch.PreparationProvenanceJson = receipt;
            }
            if(highResolution){
                string stitchingPath=Path.Combine(directory,"stitching.json");
                if(!File.Exists(stitchingPath))throw new InvalidDataException("Worker не подтвердил AI-сшивку и смешивание линз.");
                OutputStitchingReceipt.Validate(await File.ReadAllTextAsync(stitchingPath,cancellationToken).ConfigureAwait(false),width,height,frames.Length);
            }
            string transportPath=Path.Combine(directory,"image-transport.json");
            if(File.Exists(transportPath))
            {
                if(!highResolution||new FileInfo(transportPath).Length>16*1024)throw new InvalidDataException("Некорректный профиль передачи экспортного кадра.");
                string json=await File.ReadAllTextAsync(transportPath,cancellationToken).ConfigureAwait(false);
                var transport=StrictJson.Parse(json);var value=transport;
                if(value.Required("transportId").StringValue()!="lossless-bmp-export-v1"||value.Required("renderWidth").Int32Value()!=width||
                    value.Required("renderHeight").Int32Value()!=height||value.Required("completedFrameCount").Int32Value()!=frames.Length||
                    value.Required("encodedFormat").StringValue()!="BMP"||value.Required("decodedFormat").StringValue()!="RGB24")
                    throw new InvalidDataException("Worker не подтвердил передачу экспортных кадров без потерь.");
                batch.ImageTransportProvenanceJson=json;
            }
            if(colorPlus)
            {
                string colorReceipt=Path.Combine(directory,"colorplus.json");
                if(!File.Exists(colorReceipt)||new FileInfo(colorReceipt).Length>16*1024)throw new InvalidDataException("Нет подтверждения исполнения ColorPlus.");
                string json=await File.ReadAllTextAsync(colorReceipt,cancellationToken).ConfigureAwait(false);
                var parsed=StrictJson.Parse(json);
                if(!parsed.Required("enabled").BooleanValue()||!parsed.Required("verifiedOn").BooleanValue()||parsed.Required("features").Required("colorplus").Int32Value()!=1)
                    throw new InvalidDataException("SDK не подтвердил включение ColorPlus.");
                batch.ColorPlusProvenanceJson=json;
            }
            return batch;
        }
        catch { Directory.Delete(directory, recursive: true); throw; }
    }

    public static long AcceptedRequiredFreeBytes(int frameCount, int width, int height)
    {
        if (frameCount is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(frameCount));
        if (!((width == 896 && height == 448) || (width == 1280 && height == 640)))
            throw new ArgumentException("Неподдерживаемый размер принятого рецепта.");
        return checked(frameCount * (1280L * 640 * 8 + (long)width * height * 3) + 256L * 1024 * 1024);
    }

    public async ValueTask<RgbFrame> ReadAsync(long frameIndex, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Array.BinarySearch(_frames, frameIndex) < 0) throw new ArgumentOutOfRangeException(nameof(frameIndex));
        byte[] pixels = await File.ReadAllBytesAsync(Path.Combine(_directory,
            frameIndex.ToString(CultureInfo.InvariantCulture) + ".rgb"), cancellationToken).ConfigureAwait(false);
        var frame = new RgbFrame(pixels, _width, _height);
        frame.Validate();
        return frame;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Directory.Delete(_directory, recursive: true);
    }
}
