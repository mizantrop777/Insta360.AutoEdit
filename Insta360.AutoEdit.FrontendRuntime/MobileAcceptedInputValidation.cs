using System.Security.Cryptography;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Runs the production provider at explicit source-frame indices; never runs or loads a model.</summary>
public static class MobileAcceptedInputValidation
{
    public static async Task ValidateAsync(Insta360MediaBundle bundle, StitchCalibrationSelection calibration,
        MediaSdkOptions options, IReadOnlyList<int> frameIndices, int width, int height, string newReportPath,
        IProgress<MobileApeiFrontendProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        string reportPath = Path.GetFullPath(newReportPath);
        if (File.Exists(reportPath)) throw new IOException("Отчёт уже существует.");
        if (string.IsNullOrWhiteSpace(options.FrameWorkspaceDirectory))
            throw new ArgumentException("Явно укажите рабочую папку кадров на диске с видео.", nameof(options));
        using var source = new MediaSdkApeiPanoramaSource(bundle, calibration, options, acceptedRecipe: true);
        source.Prepare(frameIndices);
        var frames = new List<AcceptedInputFrame>();
        var receipts = new List<string>();
        string? previousReceipt = null;
        foreach (int index in frameIndices)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RgbFrame frame = await source.ReadAsync(TimeSpan.FromSeconds(index / source.FramesPerSecond), width, height,
                cancellationToken).ConfigureAwait(false);
            frames.Add(new(index, Convert.ToHexString(SHA256.HashData(frame.Pixels))));
            string receipt = source.LastBatchProvenanceJson ?? throw new InvalidDataException("Нет подтверждения пакета.");
            if (!ReferenceEquals(receipt, previousReceipt)) { receipts.Add(receipt); previousReceipt = receipt; }
            progress?.Report(new(frames.Count, frameIndices.Count, index));
        }
        cancellationToken.ThrowIfCancellationRequested();
        var report = new AcceptedInputValidationReport(1, "complete-requested-indices", source.PreparationId,
            source.Name, source.Duration.TotalSeconds, source.FramesPerSecond, width, height,
            bundle.OriginalPaths, calibration.Profile.ToString(), frames.ToArray(), receipts.ToArray(), false);
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
        byte[] bytes = AcceptedInputValidationJson.Write(report);
        // CreateNew protects older evidence and never publishes a complete report for cancellation/failure.
        string temporary = reportPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporary, bytes, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, reportPath);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

internal sealed record AcceptedInputFrame(int SourceFrameIndex, string RgbSha256);
internal sealed record AcceptedInputValidationReport(int SchemaVersion, string Status, string PreparationId,
    string SourceName, double SourceDurationSeconds, double SourceFramesPerSecond, int Width, int Height,
    string[] OriginalPaths, string CalibrationProfile, AcceptedInputFrame[] Frames, string[] BatchReceipts,
    bool PhonePixelParityClaimed);
