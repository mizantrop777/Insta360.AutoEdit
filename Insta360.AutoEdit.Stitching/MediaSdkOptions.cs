namespace Insta360.AutoEdit.Stitching;

public sealed record MediaSdkOptions(string PackageDirectory, string WorkerPath)
{
    public string? FrameWorkspaceDirectory { get; init; }

    public string RuntimeDirectory => Path.Combine(PackageDirectory, "bin");
    public string ModelsDirectory => Path.Combine(RuntimeDirectory, "models");

    public static MediaSdkOptions Discover()
    {
        // Only the application-local package and freshly built worker.
        // Explicit environment overrides remain available for diagnostic tools.
        string? package = Environment.GetEnvironmentVariable("INSTA360_MEDIASDK_ROOT");
        string? worker = Environment.GetEnvironmentVariable("INSTA360_SDK_WORKER_PATH");
        return new(
            string.IsNullOrWhiteSpace(package) ? Path.Combine(AppContext.BaseDirectory, "runtime", "mediasdk") : Path.GetFullPath(package),
            string.IsNullOrWhiteSpace(worker) ? Path.Combine(AppContext.BaseDirectory, "sdk-worker", "Insta360SdkWorker.exe") : Path.GetFullPath(worker));
    }
}
