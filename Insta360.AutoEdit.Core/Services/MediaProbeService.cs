using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;

namespace Insta360.AutoEdit.Core.Services;

public sealed class MediaProbeService
{
    public Task<MediaSource> ProbeAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            using NativeMediaFile media = NativeMediaFile.Open(path);
            NativeMediaInfo info = media.Info;
            return new MediaSource(
                path,
                info.Duration,
                info.Width,
                info.Height,
                info.FrameRate,
                info.HasAudio,
                info.RotationDegrees);
        }, cancellationToken);
    }
}
