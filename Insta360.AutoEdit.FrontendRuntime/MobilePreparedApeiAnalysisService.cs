using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePreparedApeiAnalysisResult(ApeiFrontEndResult Result,
    string ResultPath, string ProvenancePath, string ResultSha256);

/// <summary>Fresh model inference on explicitly prepared inputs; never loads phone result caches.</summary>
public sealed class MobilePreparedApeiAnalysisService(MobileApeiModelFiles models)
{
    public async Task<MobilePreparedApeiAnalysisResult> AnalyzeAsync(string inputManifestPath, string outputPath,
        IProgress<MobileApeiFrontendProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        string path = Path.GetFullPath(outputPath);
        string provenancePath = path + ".analysis.json";
        if (File.Exists(path) || File.Exists(provenancePath))
            throw new IOException("Выход анализа уже существует; укажите новый путь, чтобы сохранить прежний результат.");
        using var source = MobileApeiFrameArchiveSource.Open(inputManifestPath);
        MobileApeiAnalysisSampling sampling = MobileApeiAnalysisSampling.Create(source.Duration, source.FramesPerSecond);
        // Fail on missing coverage BEFORE loading/running a model. Do not truncate the
        // source to the last saved frame or fall back to a different frame preparation.
        source.Prepare(sampling.FrameIndices);
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report(new MobileApeiFrontendProgress(0, sampling.FrameIndices.Count, sampling.FrameIndices[0]));
        // Keep the model read-locked while hashing/loading so provenance describes
        // the exact file used, rather than just an opaque model filename.
        await using var modelStream = new FileStream(models.PrimaryModelPath, FileMode.Open, FileAccess.Read,
            FileShare.Read, 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        string modelSha256 = Convert.ToHexString(await SHA256.HashDataAsync(modelStream, cancellationToken).ConfigureAwait(false));
        using var runner = await Task.Run(() => MobileApeiModelRunner.LoadPrimary(models.ModelType,
            models.PrimaryModelPath, Math.Clamp(Environment.ProcessorCount / 2, 1, 4)), cancellationToken)
            .ConfigureAwait(false);
        ApeiFrontEndResult result = await new MobileApeiFrontendAnalyzer(runner).AnalyzeAsync(source,
            models.ModelVersion, progress, cancellationToken).ConfigureAwait(false);
        if (!sampling.IsComplete(result, models.ModelVersion))
            throw new InvalidDataException("Неполный анализ не может передаваться в синтезацию.");
        byte[] bytes = MobileApeiFrontendResultCodec.Serialize(result);
        string sha = Convert.ToHexString(SHA256.HashData(bytes));
        var provenance = new PreparedApeiAnalysisProvenance(1, "complete", source.Name,
            source.Duration.TotalSeconds, source.FramesPerSecond, source.PreparationId,
            source.ManifestSha256, models.ModelVersion, modelSha256, sampling.FrameIndices.Count,
            sampling.FrameIndices.ToArray(), Path.GetFileName(path), sha, DateTimeOffset.UtcNow);
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, ".apei-analysis-" + Guid.NewGuid().ToString("N") + ".tmp");
        string temporaryProvenance = temporary + ".json";
        try
        {
            await File.WriteAllBytesAsync(temporary, bytes, cancellationToken).ConfigureAwait(false);
            await File.WriteAllBytesAsync(temporaryProvenance,
                AnalysisJsonContracts.Bytes(AnalysisJsonContracts.Write(provenance)),
                cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, path);
            File.Move(temporaryProvenance, provenancePath);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
            if (File.Exists(temporaryProvenance)) File.Delete(temporaryProvenance);
        }
        return new(result, path, provenancePath, sha);
    }
}

internal sealed record PreparedApeiAnalysisProvenance(int SchemaVersion, string Status,
    string SourceName, double SourceDurationSeconds, double SourceFramesPerSecond,
    string PreparationId, string InputManifestSha256, string ModelVersion, string ModelSha256,
    int AnalyzedFrameCount, int[] SourceFrameIndices, string ResultFileName,
    string ResultSha256, DateTimeOffset CompletedUtc);
