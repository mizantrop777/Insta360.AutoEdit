namespace Insta360.AutoEdit.Core.Models;

public sealed record MediaSource(
    string Path,
    TimeSpan Duration,
    int Width,
    int Height,
    double FrameRate,
    bool HasAudio,
    int Rotation = 0)
{
    public string FileName => System.IO.Path.GetFileName(Path);
    public string Resolution => $"{Width}x{Height}";
}

public sealed record AutoEditInput(
    string Path,
    Insta360MediaBundle? Bundle,
    StitchCalibrationSelection Calibration)
{
    public static AutoEditInput Regular(string path) => new(
        path,
        null,
        new StitchCalibrationSelection(
            StitchCalibrationProfile.Original,
            StitchCalibrationSelectionSource.OriginalDefault));
}

public sealed record AnalysisSample(
    TimeSpan Position,
    double Sharpness,
    double Exposure,
    double Contrast,
    double Colorfulness,
    double Motion,
    double Stability,
    double AudioEnergy)
{
    public double QualityScore =>
        (Sharpness * 0.24) +
        (Exposure * 0.18) +
        (Contrast * 0.10) +
        (Colorfulness * 0.10) +
        (Motion * 0.13) +
        (Stability * 0.20) +
        (AudioEnergy * 0.05);
}

public sealed record CandidateSegment(
    int SourceIndex,
    TimeSpan Start,
    TimeSpan Duration,
    double Score,
    double Motion,
    double Stability)
{
    public TimeSpan End => Start + Duration;
}

public sealed record EditClip(
    int SourceIndex,
    string SourcePath,
    TimeSpan SourceStart,
    TimeSpan Duration,
    double Score,
    TimeSpan TimelineStart)
{
    public TimeSpan TimelineEnd => TimelineStart + Duration;
    public Insta360MediaBundle? Recording { get; init; }
    public SphericalView? CameraView { get; init; }
    public StitchCalibrationSelection? Calibration { get; init; }
}

public sealed record EditPlan(
    IReadOnlyList<EditClip> Clips,
    TimeSpan Duration,
    IReadOnlyList<string> Warnings);

public enum OutputAspect
{
    Landscape16x9,
    Portrait9x16,
    Square1x1,
    Source
}

public enum EditPace
{
    Calm,
    Balanced,
    Dynamic
}

public sealed record AutoEditSettings
{
    public TimeSpan? TargetDuration { get; init; } = TimeSpan.FromSeconds(60);
    public TimeSpan MinimumClipDuration { get; init; } = TimeSpan.FromSeconds(2.5);
    public TimeSpan MaximumClipDuration { get; init; } = TimeSpan.FromSeconds(6);
    public TimeSpan TransitionDuration { get; init; } = TimeSpan.FromMilliseconds(350);
    public OutputAspect Aspect { get; init; } = OutputAspect.Landscape16x9;
    public EditPace Pace { get; init; } = EditPace.Balanced;
    public int OutputWidth { get; init; } = 1920;
    public int OutputHeight { get; init; } = 1080;
    public string? MusicPath { get; init; }
    public bool KeepOriginalAudio { get; init; } = true;
    public bool PreferHardwareEncoding { get; init; } = true;
}

public sealed record AutoEditProgress(
    string Stage,
    double Fraction,
    string Message);

