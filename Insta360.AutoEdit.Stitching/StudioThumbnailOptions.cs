using Insta360.AutoEdit.Core.Services;
namespace Insta360.AutoEdit.Stitching;

public sealed record StudioThumbnailOptions
{
    public string ServiceExecutablePath { get; init; } =
        Path.Combine(
            AppContext.BaseDirectory,
            "runtime", "studio-services",
            "studio-thumbnail-service.exe");

    public string WorkingDirectory =>
        Path.GetDirectoryName(ServiceExecutablePath)
        ?? throw new InvalidOperationException("Insta360 Studio service path has no directory.");

    public string LogDirectory { get; init; } = Path.Combine(ApplicationStoragePaths.Logs,"StudioThumbnailLogs");

    public TimeSpan StartTimeout { get; init; } = TimeSpan.FromSeconds(20);
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(45);
}
