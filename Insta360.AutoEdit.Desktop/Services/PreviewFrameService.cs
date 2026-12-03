using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.Stitching;

namespace Insta360.AutoEdit.Desktop.Services;

public sealed class PreviewFrameService : IDisposable
{
    public const int Width = 960;
    public const int Height = 540;
    private const int PanoramaWidth = 3840;
    private const int PanoramaHeight = 1920;
    private readonly IStitchedPanoramaProvider _panoramaProvider;
    private readonly SphericalFrameProjector _projector;

    public PreviewFrameService(
        IStitchedPanoramaProvider? panoramaProvider = null,
        SphericalFrameProjector? projector = null)
    {
        _panoramaProvider = panoramaProvider ?? new MediaSdkPanoramaProvider();
        _projector = projector ?? new SphericalFrameProjector();
    }

    public bool IsStitchedPreviewAvailable => _panoramaProvider.IsAvailable;

    public Task<WriteableBitmap> ReadAsync(
        MediaSource media, Insta360MediaBundle? bundle, StitchCalibrationSelection calibration,
        TimeSpan position, SphericalView sphericalView, CancellationToken cancellationToken = default) =>
        ReadFrameAsync(media, bundle, calibration, position, sphericalView,
            Width, Height, PanoramaWidth, PanoramaHeight, cancellationToken);

    public Task<WriteableBitmap> ReadThumbnailAsync(
        MediaSource media, Insta360MediaBundle? bundle, StitchCalibrationSelection calibration,
        CancellationToken cancellationToken = default) =>
        ReadFrameAsync(media, bundle, calibration, TimeSpan.Zero, SphericalView.Default,
            320, 180, 640, 320, cancellationToken);

    private async Task<WriteableBitmap> ReadFrameAsync(
        MediaSource media, Insta360MediaBundle? bundle, StitchCalibrationSelection calibration,
        TimeSpan position, SphericalView sphericalView, int width, int height,
        int panoramaWidth, int panoramaHeight, CancellationToken cancellationToken)
    {
        RgbFrame frame;
        if (bundle is not null)
        {
            var request = new StitchedPanoramaRequest(
                bundle,
                position,
                panoramaWidth,
                panoramaHeight,
                calibration);
            RgbFrame panorama = await _panoramaProvider.ReadAsync(request, cancellationToken)
                .ConfigureAwait(false);
            frame = await Task.Run(
                () => _projector.Project(panorama, width, height, sphericalView),
                cancellationToken).ConfigureAwait(false);
        }
        else
        {
            byte[] pixels = await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using NativeMediaFile source = NativeMediaFile.Open(media.Path);
                byte[] result = source.ReadRgb24Fit(position, width, height);
                cancellationToken.ThrowIfCancellationRequested();
                return result;
            }, cancellationToken).ConfigureAwait(false);
            frame = new RgbFrame(pixels, width, height);
        }

        return CreateBitmap(frame.Pixels, frame.Width, frame.Height);
    }

    // A single decoded poster preserves a paused video through native-window
    // repaint/occlusion changes. Playback itself continues to use LibVLC.
    public async Task<WriteableBitmap> ReadVideoPosterAsync(string path,TimeSpan position)
    {
        byte[] pixels=await Task.Run(()=>
        {
            using var source=NativeMediaFile.Open(path);
            double last=Math.Max(0,source.Info.Duration.TotalSeconds-1/Math.Max(1,source.Info.FrameRate));
            return source.ReadRgb24Fit(TimeSpan.FromSeconds(Math.Clamp(position.TotalSeconds,0,last)),Width,Height);
        }).ConfigureAwait(false);
        return CreateBitmap(pixels,Width,Height);
    }

    public bool SupportsCalibration(StitchCalibrationSelection selection) =>
        _panoramaProvider.SupportsCalibration(selection);

    public void Dispose() => _panoramaProvider.Dispose();

    private static WriteableBitmap CreateBitmap(byte[] rgb, int width, int height)
    {
        var bitmap = new WriteableBitmap(
            new PixelSize(width, height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Opaque);

        using ILockedFramebuffer frameBuffer = bitmap.Lock();
        var row = new byte[width * 4];
        for (int y = 0; y < height; y++)
        {
            int sourceOffset = y * width * 3;
            for (int x = 0; x < width; x++)
            {
                int source = sourceOffset + (x * 3);
                int target = x * 4;
                row[target] = rgb[source + 2];
                row[target + 1] = rgb[source + 1];
                row[target + 2] = rgb[source];
                row[target + 3] = 255;
            }

            Marshal.Copy(row, 0, frameBuffer.Address + (y * frameBuffer.RowBytes), row.Length);
        }

        return bitmap;
    }
}
