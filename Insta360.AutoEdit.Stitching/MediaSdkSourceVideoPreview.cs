using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;

namespace Insta360.AutoEdit.Stitching;

/// <summary>Continuous stitched video for native 360 playback. No PNG frame slideshow.
/// Preview output and atomic temporary files belong to the application cache.</summary>
public static class MediaSdkSourceVideoPreview
{
    private static readonly SemaphoreSlim ExportGate = new(1, 1);
    public static async Task<string> PrepareAsync(Insta360MediaBundle bundle, StitchCalibrationSelection calibration,
        MediaSdkOptions options, string cacheDirectory, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        await ExportGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await PrepareCoreAsync(bundle, calibration, options, cacheDirectory, progress, cancellationToken).ConfigureAwait(false); }
        finally { ExportGate.Release(); }
    }

    private static async Task<string> PrepareCoreAsync(Insta360MediaBundle bundle, StitchCalibrationSelection calibration,
        MediaSdkOptions options, string cacheDirectory, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        string[] inputs = bundle.OriginalPaths.Length > 0 ? bundle.OriginalPaths :
            bundle.ProxyPath is { } proxy ? [proxy] : throw new InvalidDataException("No recording input.");
        if (inputs.Length > 2) throw new InvalidDataException("Unexpected number of camera streams.");
        string sdk = Path.Combine(options.RuntimeDirectory, "MediaSDK.dll");
        if (!File.Exists(options.WorkerPath) || !File.Exists(sdk))
            throw new FileNotFoundException("В папке приложения отсутствует MediaSDK runtime или SDK worker.");
        string key = await Task.Run(() => CacheKey(inputs, calibration, sdk), cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(cacheDirectory);
        string output = Path.Combine(cacheDirectory, key + ".mp4");
        if (Valid(output)) { progress?.Report(100); return output; }
        string temporary = Path.Combine(cacheDirectory, key + "." + Guid.NewGuid().ToString("N") + ".partial.mp4");
        try
        {
            var start = new ProcessStartInfo(options.WorkerPath) { UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = cacheDirectory };
            foreach (string argument in new[] { "--preview-video", inputs[0], inputs.Length == 2 ? inputs[1] : "-", temporary,
                "1920", "960", ((int)MediaSdkCalibrationMap.Resolve(calibration)).ToString(CultureInfo.InvariantCulture),
                options.ModelsDirectory, "21600000" }) start.ArgumentList.Add(argument);
            start.Environment["PATH"] = options.RuntimeDirectory + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
            using var process = Process.Start(start) ?? throw new InvalidOperationException("SDK preview worker did not start.");
            using var cancel = cancellationToken.Register(() => { try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } });
            Task<string> errors = process.StandardError.ReadToEndAsync();
            try
            {
            while (await process.StandardOutput.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
                if (line.StartsWith("PREVIEW_PROGRESS ", StringComparison.Ordinal) &&
                    int.TryParse(line.AsSpan(17), CultureInfo.InvariantCulture, out int percent)) progress?.Report(Math.Clamp(percent, 0, 100));
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                await errors.ConfigureAwait(false);
                throw;
            }
            string error = await errors.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (process.ExitCode != 0 || !Valid(temporary))
                throw new InvalidOperationException($"Не удалось подготовить 360° видеопредпросмотр: {error[^Math.Min(error.Length, 2000)..]}");
            File.Move(temporary, output, overwrite: true);
            return output;
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static bool Valid(string path)
    {
        if (!File.Exists(path)) return false;
        try { using var media = NativeMediaFile.Open(path); return media.Info.Width == 1920 && media.Info.Height == 960 && media.Info.Duration > TimeSpan.Zero; }
        catch (NativeMediaException) { return false; }
    }

    public static string CacheKey(IReadOnlyList<string> inputs, StitchCalibrationSelection calibration, string sdkLibrary)
    {
        var value = new StringBuilder("source360-vlc-1920-v1\n").Append(calibration.Profile).Append('\n').Append(calibration.Source);
        foreach (string path in inputs)
        {
            var file = new FileInfo(path);
            value.Append('\n').Append(file.FullName.ToUpperInvariant()).Append('|').Append(file.Length).Append('|').Append(file.LastWriteTimeUtc.Ticks);
        }
        value.Append('\n').Append(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(sdkLibrary))));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value.ToString())));
    }
}
