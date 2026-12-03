using System.Diagnostics;
using System.Globalization;
using Google.Protobuf;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.Container;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.Desktop.Services;

/// <summary>Owns one bounded-buffer SDK → fragmented MP4 → VLC stream. No file proxy.</summary>
internal sealed class SdkSourceVideoStream : IDisposable
{
    private readonly Process _worker;
    private readonly Task<string> _errors;
    private bool _disposed;
    public Stream Stream { get; }
    private SdkSourceVideoStream(Process worker)
    {
        _worker = worker; Stream = worker.StandardOutput.BaseStream;
        _errors = ReadErrorTailAsync(worker.StandardError);
        _ = RecordWorkerExitAsync();
    }
    private static async Task<string> ReadErrorTailAsync(StreamReader reader)
    {
        var tail = new System.Text.StringBuilder();
        while (await reader.ReadLineAsync() is { } line)
        {
            tail.AppendLine(line);
            if (tail.Length > 16384) tail.Remove(0, tail.Length - 16384);
        }
        return tail.ToString();
    }
    private async Task RecordWorkerExitAsync()
    {
        try
        {
            await _worker.WaitForExitAsync();
            string errors = await _errors;
            if (!_disposed && _worker.ExitCode != 0)
                DesktopErrorLog.Write("SDK streaming preview", new InvalidOperationException($"Worker exit=0x{_worker.ExitCode:X8}; {errors[^Math.Min(errors.Length, 12000)..]}"));
        }
        catch (InvalidOperationException) { }
    }
    public static async Task<SdkSourceVideoStream> OpenAsync(Insta360MediaBundle bundle,
        StitchCalibrationSelection selection, double startSeconds, CancellationToken token)
    {
        string input = bundle.ProxyPath ?? throw new NotSupportedException(
            "Быстрый 360° просмотр требует LRV рядом с оригиналами. Полный предварительный экспорт не запускается.");
        // ExtraMetadata field numbers proved from 2.34.7 dynamicMethod descriptor.
        // Read THIS recording, never a calibration captured from another clip.
        using var extra = Insta360ExtraInfoReader.Open(input);
        using var coded = new CodedInputStream(extra.ReadFrame(Insta360ExtraInfoFrameType.Metadata));
        string? camera = null, offset = null;
        uint tag;
        while ((tag = coded.ReadTag()) != 0)
        {
            if (tag == (2 << 3 | 2)) camera = coded.ReadString();
            else if (tag == (5 << 3 | 2)) offset = coded.ReadString();
            else coded.SkipLastField();
        }
        if (string.IsNullOrWhiteSpace(camera) || string.IsNullOrWhiteSpace(offset))
            throw new InvalidDataException("В LRV отсутствует модель камеры или калибровка сшивки.");
        var options = MediaSdkOptions.Discover();
        // TODO: Move our preview worker to an application-owned worker directory.
        // Keep it beside MediaSDK.dll for now: the separate sdk-worker location
        // previously failed before main with loader status 0xC0000139. Relocation
        // must establish and verify deterministic SDK dependency loading first.
        string worker = Path.Combine(options.RuntimeDirectory, "Insta360SdkPreviewStream.exe");
        if (!File.Exists(worker)) throw new FileNotFoundException("В комплекте приложения отсутствует потоковый SDK-плеер.", worker);
        var start = new ProcessStartInfo(worker) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = AppContext.BaseDirectory };
        foreach (string value in new[] { input, "stdout",
            checked((long)(startSeconds * 1000000)).ToString(CultureInfo.InvariantCulture),
            ((int)MediaSdkCalibrationMap.Resolve(selection)).ToString(CultureInfo.InvariantCulture) })
            start.ArgumentList.Add(value);
        start.Environment["PATH"] = options.RuntimeDirectory + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
        SdkSourceVideoStream? result = null;
        try
        {
            var process = Process.Start(start) ?? throw new InvalidOperationException("SDK player did not start.");
            result = new(process);
            await process.StandardInput.WriteLineAsync(camera);
            await process.StandardInput.WriteLineAsync(offset);
            process.StandardInput.Close();
            token.ThrowIfCancellationRequested();
            return result;
        }
        catch { result?.Dispose(); throw; }
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        // Unblock VLC's read callback BEFORE Stop; never wait for libvlc while its input is blocked.
        try { if (!_worker.HasExited) _worker.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
        Stream.Dispose();
        _ = FinishAsync();
    }
    private async Task FinishAsync()
    {
        try { await _worker.WaitForExitAsync(); await _errors; }
        catch (InvalidOperationException) { }
        finally { _worker.Dispose(); }
    }
}
