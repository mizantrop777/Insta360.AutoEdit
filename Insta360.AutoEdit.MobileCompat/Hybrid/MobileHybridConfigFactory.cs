namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public sealed record MobileHybridTrimRange(double StartTimeMs, double EndTimeMs);

public sealed record MobileHybridSingleInput
{
    public required string VideoName { get; init; }

    public required string RootDirectory { get; init; }

    public required string[] Urls { get; init; }

    public required int Index { get; init; }

    public required bool IsPhoto { get; init; }

    public required double DurationMs { get; init; }

    public required IReadOnlyList<MobileHybridTrimRange> TrimRanges { get; init; }

    public required double CurrentTrimStartMs { get; init; }

    public required double CurrentTrimEndMs { get; init; }

    public required double SpeedFactor { get; init; }

    public required bool IsStitched { get; init; }

    public required MobileHybridShootingMode ShootingMode { get; init; }

    public required MobileHybridSourceType SourceType { get; init; }

    public required double Fps { get; init; }

    public int? TotalFrameCount { get; init; }

    public string? StabilizerPath { get; init; }

    public string? StitchOffset { get; init; }

    public MobileHybridAssetParams? AssetParams { get; init; }
}

public sealed class MobileHybridConfigInput
{
    public required IReadOnlyList<MobileHybridSingleConfig> Configurations { get; init; }

    public required IReadOnlyList<MobileHybridInputClip> InputClips { get; init; }

    public required IReadOnlyList<MobileHybridModelPath> EditorModelPaths { get; init; }

    public required string HybridEditRootDirectory { get; init; }

    public required string CurrentSessionDirectory { get; init; }

    public required float MinimumOutputDuration { get; init; }

    public required float MaximumOutputDuration { get; init; }

    public required bool AllowDuplicateSection { get; init; }

    public required MobileHybridAbTestConfig AbTestConfig { get; init; }

    public required MobileHybridTaskOptions TaskOptions { get; init; }
}

public static class MobileHybridConfigFactory
{
    public const double MobilePhotoDurationSeconds = 3d;
    public const double MobilePhotoFps = 30d;

    public static MobileHybridSingleConfig CreateSingle(MobileHybridSingleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrEmpty(input.VideoName);
        ArgumentException.ThrowIfNullOrEmpty(input.RootDirectory);
        ArgumentNullException.ThrowIfNull(input.Urls);
        ArgumentNullException.ThrowIfNull(input.TrimRanges);
        if (input.TrimRanges.Count == 0)
        {
            throw new ArgumentException("At least one trim range is required.", nameof(input));
        }

        double fps = input.IsPhoto ? MobilePhotoFps : input.Fps;
        double mediaDuration = input.IsPhoto
            ? MobilePhotoDurationSeconds
            : input.DurationMs / 1000d;
        int frameCount = input.IsPhoto
            ? (int)(fps * mediaDuration)
            : input.TotalFrameCount ?? (int)((input.DurationMs * input.SpeedFactor * fps) / 1000d);

        return new MobileHybridSingleConfig
        {
            AssetParams = input.AssetParams,
            Fps = fps,
            FrameCount = frameCount,
            HasCameraFrontResult = false,
            Index = input.Index,
            IsStitched = input.IsStitched,
            RootDir = input.RootDirectory,
            ShootingMode = (int)input.ShootingMode,
            //2.34.7 DEX getAnalyzeConfig L24f..L26a: start>0 or end<duration ->false.
            // High-level JADX inverted the start predicate; use the branch instructions.
            ShouldBvaTrimForApei = input.CurrentTrimStartMs <= 0d &&
                input.CurrentTrimEndMs >= input.DurationMs,
            SpeedFactor = input.SpeedFactor,
            SourceType = (int)input.SourceType,
            StabilizerPath = input.StabilizerPath,
            StitchOffset = input.StitchOffset,
            TrimStartInMsArray = input.TrimRanges.Select(range => range.StartTimeMs).ToArray(),
            TrimEndInMsArray = input.TrimRanges.Select(range => range.EndTimeMs).ToArray(),
            Urls = input.Urls,
            VideoMediaDuration = mediaDuration,
            VideoName = input.VideoName
        };
    }

    public static MobileHybridAnalyzeConfig Create(MobileHybridConfigInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Configurations);
        ArgumentNullException.ThrowIfNull(input.InputClips);
        ArgumentNullException.ThrowIfNull(input.EditorModelPaths);
        ArgumentNullException.ThrowIfNull(input.TaskOptions);

        return new MobileHybridAnalyzeConfig
        {
            AbTestConfig = input.AbTestConfig,
            AllowDuplicateSection = input.AllowDuplicateSection,
            Business = (int)input.TaskOptions.Business,
            ConfigList = input.Configurations.ToList(),
            CurrentSessionDir = input.CurrentSessionDirectory,
            EditorModelIdPathList = input.EditorModelPaths.ToArray(),
            HybridEditMusicJson = input.TaskOptions.HybridEditMusicJson,
            HybridEditRootDir = input.HybridEditRootDirectory,
            InputClipList = input.InputClips.ToList(),
            LastStartTimeMs = input.TaskOptions.LastStartTimeMs,
            MaxOutputDuration = input.MaximumOutputDuration,
            MinOutputDuration = input.MinimumOutputDuration,
            NeedRunSceneAnalyze = input.TaskOptions.NeedRunSceneAnalyze,
            ReturnMaxDuration = input.TaskOptions.ReturnMaxDuration,
            UseLastSelectedResult = input.TaskOptions.UseLastSelectedResult
        };
    }
}
