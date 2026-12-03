using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;
using Insta360.AutoEdit.MobileCompat.ApeiOneShotProtobuf;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoApeiBackendSource(int FramesPerSecond, int Width, int Height,
    int TotalFrames, string Name);
public sealed record MobilePanoApeiBackendResult(MobileApeiOneShotSectionResult OneShot,
    ApeiOneShotResult SavedOneShot, IReadOnlyList<MobilePanoApeiSegmentInput> Segments);

/// <summary>PanoEditFilterProcessor.Init47ce810 and PanoAEFilter's backend caller. Frontend
/// metadata retains its own clock; the source video metadata controls expansion and proposal timing.</summary>
public static class MobilePanoApeiBackend
{
    public const string AlgorithmRevision = "pano2347-oneshot-sections-view2apei-aspect8-v1";

    public static MobilePanoApeiBackendResult Build(ApeiFrontEndResult frontend,
        MobilePanoApeiBackendSource source, string frontPbPath, bool isRiding,
        int targetAspect = 29, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frontend);
        ArgumentNullException.ThrowIfNull(source);
        var config = MobileApeiOneShotConfigFactory.Create(frontend, (MobileApeiViewAspect)targetAspect,
            isRiding, string.Empty);
        var backend = MobileApeiOneShotSectionPipeline.Build(frontend, config.TargetAspect,
            config.VideoInfo.Scene, MobileApeiOneShotModelVariant.Normalize(config.BvaModelVariant),
            0, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var saved = MobileApeiOneShotResultCodec.Create(backend.Views, frontPbPath);
        var segments = MobilePanoApeiViewConverter.ConvertOneShot(backend.Views, backend.Groups,
            source.FramesPerSecond, source.Width, source.Height, source.TotalFrames, source.Name,
            frontend.VideoInfo.VideoFps);
        return new(backend, saved, segments);
    }
}
