namespace Insta360.AutoEdit.MobileCompat.Storage;

/// <summary>
/// Reproduces the directory layout created by fcp::FileMan in libarvbmg.
/// </summary>
public sealed class MobileFileManLayout
{
    public const string InputDirectoryName = "input";
    public const string IntermediateDirectoryName = "intermediate";
    public const string DebugFrameDirectoryName = "debugFrame";
    public const string InterruptCacheDirectoryName = "interrupt_cache";
    public const string OutputDirectoryName = "output";
    public const string PerformanceDirectoryName = "perf";

    public MobileFileManLayout(string rootDirectory, string tag, int segmentStart, int segmentEnd)
    {
        ArgumentException.ThrowIfNullOrEmpty(rootDirectory);
        ArgumentException.ThrowIfNullOrEmpty(tag);

        RootDirectory = rootDirectory;
        Tag = tag;
        SegmentStart = segmentStart;
        SegmentEnd = segmentEnd;
    }

    public string RootDirectory { get; }

    public string Tag { get; }

    public int SegmentStart { get; }

    public int SegmentEnd { get; }

    public string AlgorithmDirectory => Path.Combine(RootDirectory, Tag);

    public string SegmentDirectory =>
        Path.Combine(AlgorithmDirectory, $"seg_{SegmentStart}_{SegmentEnd}");

    public string InputDirectory => Path.Combine(SegmentDirectory, InputDirectoryName);

    public string IntermediateDirectory => Path.Combine(SegmentDirectory, IntermediateDirectoryName);

    public string DebugFrameDirectory => Path.Combine(SegmentDirectory, DebugFrameDirectoryName);

    public string InterruptCacheDirectory => Path.Combine(SegmentDirectory, InterruptCacheDirectoryName);

    public string OutputDirectory => Path.Combine(SegmentDirectory, OutputDirectoryName);

    public string PerformanceDirectory => Path.Combine(SegmentDirectory, PerformanceDirectoryName);

    public string CustomDirectory(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return Path.Combine(SegmentDirectory, name);
    }

    public string InputFile(string fileName) => JoinFile(InputDirectory, fileName);

    public string IntermediateFile(string fileName) => JoinFile(IntermediateDirectory, fileName);

    public string DebugFrameFile(string fileName) => JoinFile(DebugFrameDirectory, fileName);

    public string InterruptFile(string fileName) => JoinFile(InterruptCacheDirectory, fileName);

    public string PerformanceFile(string fileName) => JoinFile(PerformanceDirectory, fileName);

    public string OutputFile(string? fileName = null) =>
        Path.Combine(
            OutputDirectory,
            string.IsNullOrEmpty(fileName) ? $"{Tag}_output" : fileName);

    private static string JoinFile(string directory, string fileName)
    {
        ArgumentException.ThrowIfNullOrEmpty(fileName);
        return Path.Combine(directory, fileName);
    }
}
