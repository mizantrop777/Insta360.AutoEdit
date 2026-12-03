using System.Globalization;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

/// <summary>Research input: frame-index.rgb, RGB24 at the analyzer's input dimensions.</summary>
internal sealed class SavedRgbApeiPanoramaSource : IMobileApeiPanoramaSource
{
    private readonly string _directory;
    public SavedRgbApeiPanoramaSource(string directory, VideoInfo video)
    {
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException(directory);
        if (video.VideoFps <= 0 || video.TotalFrameCount <= 0)
            throw new InvalidDataException("Invalid reference video metadata.");
        _directory = directory;
        FramesPerSecond = video.VideoFps;
        Duration = TimeSpan.FromSeconds(video.TotalFrameCount / FramesPerSecond);
    }
    public TimeSpan Duration { get; }
    public string Name => "Saved RGB frames: " + _directory;
    public double FramesPerSecond { get; }
    public async ValueTask<RgbFrame> ReadAsync(TimeSpan position, int width, int height,
        CancellationToken cancellationToken = default)
    {
        if (width != MobileApeiFrontendAnalyzer.InputWidth || height != MobileApeiFrontendAnalyzer.InputHeight)
            throw new ArgumentException("Saved frames require the analyzer's exact input dimensions.");
        long index = checked((long)Math.Round(position.TotalSeconds * FramesPerSecond, MidpointRounding.AwayFromZero));
        byte[] pixels = await File.ReadAllBytesAsync(Path.Combine(_directory,
            index.ToString(CultureInfo.InvariantCulture) + ".rgb"), cancellationToken).ConfigureAwait(false);
        var frame = new RgbFrame(pixels, width, height);
        frame.Validate();
        return frame;
    }
    public void Dispose() { }
}
