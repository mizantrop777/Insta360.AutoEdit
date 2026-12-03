namespace Insta360.AutoEdit.MobileCompat.Apei;

public enum MobileAutoFrameWorkflowPhase
{
    Analysis,
    PreviewSynthesis,
    Ready,
}

public readonly record struct MobileAutoFrameWorkflowPresentation(
    MobileAutoFrameWorkflowPhase Phase,
    bool IsDeterminate,
    int? Progress,
    string Title,
    string? Description)
{
    public bool IsEditorBlocked => Phase != MobileAutoFrameWorkflowPhase.Ready;

    public bool CanExport => Phase == MobileAutoFrameWorkflowPhase.Ready;
}

public static class MobileAutoFrameWorkflow
{
    public const string AnalysisDescription =
        "After analysis, view the AI-selected moments and select clips to create your video.";

    // This typo is present in the English resource of the mobile application.
    public const string PreviewSynthesisTitle = "Processing…less then 1min";

    public static MobileAutoFrameWorkflowPresentation Analysis(int progress)
    {
        int clamped = Math.Clamp(progress, 0, 100);
        return new MobileAutoFrameWorkflowPresentation(
            MobileAutoFrameWorkflowPhase.Analysis,
            true,
            clamped,
            $"Analyzing... {clamped}%",
            AnalysisDescription);
    }

    public static MobileAutoFrameWorkflowPresentation PreviewSynthesis() => new(
        MobileAutoFrameWorkflowPhase.PreviewSynthesis,
        false,
        null,
        PreviewSynthesisTitle,
        null);

    public static MobileAutoFrameWorkflowPresentation Ready() => new(
        MobileAutoFrameWorkflowPhase.Ready,
        false,
        null,
        string.Empty,
        null);
}

public readonly record struct MobileAutoFrameEditorContent(
    bool IsTemplateCarouselPopulated,
    bool IsMusicListPopulated,
    bool IsRetryVisible);

public static class MobileAutoFrameEditorContentResolver
{
    public static MobileAutoFrameEditorContent Resolve(
        bool isValidData,
        int categoryCount,
        int templateCount,
        int musicCount)
    {
        return new MobileAutoFrameEditorContent(
            isValidData && categoryCount > 0 && templateCount > 0,
            musicCount > 0,
            !isValidData);
    }
}
