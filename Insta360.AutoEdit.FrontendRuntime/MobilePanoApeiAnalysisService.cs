using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoApeiAnalysisRunResult(MobileApeiFrontendRunResult Frontend,
    MobilePanoApeiBackendResult Backend, string OneShotPath);

/// <summary>The production Standard APEI path shared by Desktop and runtime verification.
/// A frontend cache contains model results; it never replaces trajectory construction.</summary>
public static class MobilePanoApeiAnalysisService
{
    public const string AlgorithmRevision=MobilePanoApeiBackend.AlgorithmRevision+"/"+MobilePanoApeiFrontendContract.AlgorithmRevision;
    public static async Task<MobilePanoApeiAnalysisRunResult> RunAsync(MobileApeiFrontendSession frontend,
        Insta360MediaBundle bundle, StitchCalibrationSelection calibration, MediaSdkOptions options,
        MobilePanoApeiBackendSource source, bool isRiding,
        IProgress<MobileApeiFrontendProgress>? progress = null, IProgress<string>? stageProgress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frontend);
        var input = await frontend.AnalyzeAcceptedAsync(bundle, calibration, options, progress,
            cancellationToken, forceFresh: false,route:MobileApeiFrontendRoute.PanoHighlight2347).ConfigureAwait(false);
        stageProgress?.Report("APEI · построение ракурсов и фрагментов");
        var backend = await Task.Run(() => MobilePanoApeiBackend.Build(input.Result, source,
            input.CachePath, isRiding, cancellationToken: cancellationToken), cancellationToken).ConfigureAwait(false);
        // These are different protobuf schemas. Never overwrite frontend apei.pb.
        string path = Path.Combine(Path.GetDirectoryName(input.CachePath)!, "pano-oneshot-standard.pb");
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporary, MobileApeiOneShotResultCodec.Serialize(backend.SavedOneShot), cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return new(input, backend, path);
    }
}
