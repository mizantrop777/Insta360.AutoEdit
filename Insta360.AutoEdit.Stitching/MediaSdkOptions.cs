namespace Insta360.AutoEdit.Stitching;

public sealed record MediaSdkOptions(string PackageDirectory, string WorkerPath)
{
    public string? FrameWorkspaceDirectory { get; init; }

    public string RuntimeDirectory => Path.Combine(PackageDirectory, "bin");
    public string ModelsDirectory => Path.Combine(RuntimeDirectory, "models");

    public static MediaSdkOptions Discover()
    {
        string? package = Environment.GetEnvironmentVariable("INSTA360_MEDIASDK_ROOT");
        string? worker = Environment.GetEnvironmentVariable("INSTA360_SDK_WORKER_PATH");
        foreach (string start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            for (DirectoryInfo? directory = new(start); directory is not null; directory = directory.Parent)
            {
                string adjacentWorker = Path.Combine(directory.FullName, "sdk-worker", "Insta360SdkWorker.exe");
                string builtWorker = Path.Combine(directory.FullName, "native", "Insta360.AutoEdit.SdkBridge", "build", "Insta360SdkWorker.exe");
                if (string.IsNullOrWhiteSpace(worker))
                {
                    if (File.Exists(adjacentWorker)) worker = adjacentWorker;
                    else if (File.Exists(builtWorker)) worker = builtWorker;
                }

                string bundled = Path.Combine(directory.FullName, "runtime", "mediasdk");
                if (string.IsNullOrWhiteSpace(package) && File.Exists(Path.Combine(bundled, "bin", "MediaSDK.dll")))
                    package = bundled;

                string sdk = Path.Combine(directory.FullName, "sdk", "Windows_CameraSDK-2.1.8_MediaSDK-3.1.5");
                if (string.IsNullOrWhiteSpace(package) && Directory.Exists(sdk))
                {
                    package = Directory.EnumerateDirectories(sdk, "MediaSDK-*")
                        .OrderBy(path => path, StringComparer.Ordinal).LastOrDefault();
                }
            }
        }

        return new(package ?? string.Empty, worker ?? string.Empty);
    }
}
