namespace Insta360.AutoEdit.MobileCompat.Apei;

public enum MobileApeiAnalysisStage
{
    Frontend,
    Cycling,
    OneShot,
}

public readonly record struct MobileApeiStageProgress(
    MobileApeiAnalysisStage Stage,
    double StageProgress,
    double OverallProgress);

public static class MobileApeiProgressMapper
{
    public static MobileApeiStageProgress Map(
        MobileApeiAnalysisStage stage,
        double stageProgress)
    {
        double clamped = Math.Clamp(stageProgress, 0, 1);
        return stage switch
        {
            MobileApeiAnalysisStage.Frontend => new(stage, clamped, clamped * 0.90),
            MobileApeiAnalysisStage.Cycling => new(stage, clamped, 0.90 + (clamped * 0.05)),
            MobileApeiAnalysisStage.OneShot => new(stage, clamped, 0.95 + (clamped * 0.05)),
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null),
        };
    }
}

public enum MobileApeiLoadingStep
{
    ParseVideoContent,
    SelectPerspective,
    AdjustMovement,
    OptimizeEffect,
}

public readonly record struct MobileApeiLoadingStepText(
    string Initial,
    string Executing,
    string Completed);

public static class MobileApeiLoadingPresentation
{
    public const int SelectPerspectiveThreshold = 40;
    public const int AdjustMovementThreshold = 60;
    public const int OptimizeEffectThreshold = 80;

    public static MobileApeiLoadingStep GetStep(int realProgress)
    {
        int progress = Math.Clamp(realProgress, 0, 100);
        return progress switch
        {
            < SelectPerspectiveThreshold => MobileApeiLoadingStep.ParseVideoContent,
            < AdjustMovementThreshold => MobileApeiLoadingStep.SelectPerspective,
            < OptimizeEffectThreshold => MobileApeiLoadingStep.AdjustMovement,
            _ => MobileApeiLoadingStep.OptimizeEffect,
        };
    }

    public static MobileApeiLoadingStepText GetText(MobileApeiLoadingStep step) => step switch
    {
        MobileApeiLoadingStep.ParseVideoContent => new(
            "Parsing video content",
            "Parsing video content",
            "Content recognition completed"),
        MobileApeiLoadingStep.SelectPerspective => new(
            "Select perspective",
            "Finding the best persepective",
            "Select the best viewing angle"),
        MobileApeiLoadingStep.AdjustMovement => new(
            "Movement adjustment",
            "Applying movement effects",
            "Preparing movement effect"),
        MobileApeiLoadingStep.OptimizeEffect => new(
            "Effect optimization",
            "Optimizing final effect, almost done!",
            "Optimizing final effect, almost done!"),
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, null),
    };
}
