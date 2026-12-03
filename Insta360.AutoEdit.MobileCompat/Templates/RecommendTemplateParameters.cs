namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed record RecommendTemplateParameters(
    string UserScene,
    int? RequiredClipCount,
    string Ratio,
    double AlgorithmSegmentLength,
    IReadOnlyList<string> CameraModels,
    IReadOnlyList<string> MaterialTypes)
{
    public const string RequestTypes = "common,beat,ugc";

    // The APK obtains this from the recommend_template A/B experiment.
    // Its exact fallback when no experiment is assigned is the control group 0.
    public const int ControlAlgorithmGroup = 0;
}
