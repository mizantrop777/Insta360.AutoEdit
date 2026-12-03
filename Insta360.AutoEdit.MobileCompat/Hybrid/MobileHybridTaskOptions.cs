using Insta360.AutoEdit.MobileCompat.Backend;

namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public sealed class MobileHybridTaskOptions
{
    public required MobileHybridTaskType TaskType { get; init; }

    public required MobileHybridBusiness Business { get; init; }

    public required bool ReturnMaxDuration { get; init; }

    public required bool UseLastSelectedResult { get; init; }

    public required bool NeedRunSceneAnalyze { get; init; }

    public required double LastStartTimeMs { get; init; }

    public required string HybridEditMusicJson { get; init; }

    public bool InvokesEffectCallback =>
        TaskType is not MobileHybridTaskType.SwitchMusic and
        not MobileHybridTaskType.SwitchTemplate;
}

public static class MobileHybridTaskOptionsFactory
{
    public const double MissingPreviousMusicStartTimeMs = -1000d;

    public static MobileHybridTaskOptions Create(
        MobileHybridTaskType taskType,
        MobileHybridBusiness requestedBusiness,
        bool needRunSceneAnalyze,
        string? hybridEditMusicJson,
        bool hasCacheMaterialsChanged,
        double? previousFinalMusicStartTimeMs = null)
    {
        bool isAdd = taskType == MobileHybridTaskType.Add;

        return new MobileHybridTaskOptions
        {
            TaskType = taskType,
            Business = isAdd ? MobileHybridBusiness.Editing : requestedBusiness,
            ReturnMaxDuration = !isAdd &&
                (taskType != MobileHybridTaskType.AdjustDuration || hasCacheMaterialsChanged),
            UseLastSelectedResult = isAdd,
            NeedRunSceneAnalyze = needRunSceneAnalyze,
            LastStartTimeMs = isAdd
                ? previousFinalMusicStartTimeMs ?? MissingPreviousMusicStartTimeMs
                : 0d,
            HybridEditMusicJson = isAdd ? string.Empty : hybridEditMusicJson ?? string.Empty
        };
    }
}
