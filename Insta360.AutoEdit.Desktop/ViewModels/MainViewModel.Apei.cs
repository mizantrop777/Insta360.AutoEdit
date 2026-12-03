using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    private const string CurrentAnalysisRevision=MobilePanoApeiAnalysisService.AlgorithmRevision+"/"+MobilePanoMainSampling.AlgorithmRevision;
    private async Task<MobilePanoApeiBackendResult> AnalyzeMainApeiAsync(MediaItemViewModel selected,
        MobilePanoMainProposal geometry, int sourceFrameCount, bool isRiding,
        MediaSdkOptions options, IProgress<MobileApeiFrontendProgress> progress,
        CancellationToken cancellationToken)
    {
        if (_apeiFrontend is null)
            throw new InvalidOperationException("Для полного Auto Edit не найдена Standard-модель APEI.");
        var source = new MobilePanoApeiBackendSource(geometry.FramesPerSecond, geometry.SourceWidth,
            geometry.SourceHeight, sourceFrameCount, geometry.VideoName);
        var stages = new Progress<string>(phase =>
        {
            if (cancellationToken.IsCancellationRequested) return;
            SetAnalysisStep(5); Stage = phase; Status = $"{selected.FileName}: {phase}";
        });
        var result = await MobilePanoApeiAnalysisService.RunAsync(_apeiFrontend, selected.Bundle!,
            selected.CalibrationState.Selection,
            options with { FrameWorkspaceDirectory = Path.Combine(ApplicationStoragePaths.Work, "apei") },
            source, isRiding, progress, stages, cancellationToken);
        _apeiResults[selected.Bundle!.RecordingKey] = result.Frontend;
        return result.Backend;
    }
}
