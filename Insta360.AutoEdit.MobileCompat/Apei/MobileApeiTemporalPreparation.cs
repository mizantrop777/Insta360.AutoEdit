using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiPreparedFrame(int FrameIndex, int[] OriginalSlots,
    ApeiModelResult[] Candidates, MobileApeiSelectedPanoView[] Views);

public sealed record MobileApeiTemporalPreparationResult(string NativeVersionKey, bool Portrait,
    MobileApeiViewingProfile ViewingProfile, MobileApeiFovTrackerConfig TrackerConfig,
    MobileApeiPreparedFrame[] Frames)
{
    public int NativeTaskType { get; init; } = 1;
}

/// <summary>Confirmed selection_imple_more input stages: aspect partition, ViewingCfg and GetBigboom.
/// Temporal tracking, trajectory smoothing and section output remain separate stages.</summary>
public static class MobileApeiTemporalPreparation
{
    public static MobileApeiTemporalPreparationResult PrepareSelectionMore(ApeiFrontEndResult frontEnd, bool portrait,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frontEnd);
        var input = frontEnd.ResultMap ?? throw new ArgumentException("Missing APEI result map.", nameof(frontEnd));
        string version = MobileApeiModelVersion.Extract(input.ModelVersion);
        // selection_imple_more sets native TaskType=1 and explicitly calls GetBigboom with enum4.
        var profile = MobileApeiViewingProfileFactory.FromNativeVersionKey(version, portrait, 1);
        var trackerConfig = MobileApeiTrackerProfile.Apply(version, portrait, 1, MobileApeiFovTrackerConfig.OneShotBaseline);
        return Prepare(input, version, portrait, 1, profile, trackerConfig,
            MobileApeiNmsSortField.Combined, cancellationToken);
    }

    /// <summary>Input preparation for 2.34.7 __one_shot_imple_more464f198 (local TaskType0).
    /// PanoFilter supplies an empty constructor variant; a frontend A8 filename does not override it.
    /// This is an intermediate stage, not a complete OneShot/FilterRes implementation.</summary>
    public static MobileApeiTemporalPreparationResult PrepareOneShotMore(ApeiFrontEndResult frontEnd,
        bool portrait, string nativeVersionKey, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frontEnd);
        var input = frontEnd.ResultMap ?? throw new ArgumentException("Missing APEI result map.", nameof(frontEnd));
        var selected = MobileApeiOneShotStageProfiles.Create(nativeVersionKey, portrait, 0);
        return Prepare(input, nativeVersionKey, portrait, 0, selected.Viewing, selected.Tracker,
            selected.Viewing.NmsSortField, cancellationToken);
    }

    private static MobileApeiTemporalPreparationResult Prepare(ApeiResultMap input, string version,
        bool portrait, int taskType, MobileApeiViewingProfile profile, MobileApeiFovTrackerConfig trackerConfig,
        MobileApeiNmsSortField nmsSort, CancellationToken cancellationToken)
    {
        var frames = new List<MobileApeiPreparedFrame>();
        foreach (var frame in input.Entries.OrderBy(frame => frame.Key))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var inputRows = frame.Value.ToArray();
            // Native multi-output ScreenSpecificAspect partitions codes1/2/16 and8.
            // The anamorphic code4 and unknown64 are excluded from both branches.
            var screened = MobileApeiAspectScreening.Select(inputRows, portrait ? [8] : [1, 2, 16]);
            var rows = screened.Select(slot => inputRows[slot.OriginalIndex]).ToArray();
            var views = MobileApeiFrameSelector.Select(rows, screened.Select(slot => slot.AspectCode).ToArray(),
                profile.Config, nmsSort);
            frames.Add(new(frame.Key, views.Select(view => screened[view.OriginalIndex].OriginalIndex).ToArray(),
                views.Select(view => rows[view.OriginalIndex].Clone()).ToArray(), views));
        }
        return new(version, portrait, profile, trackerConfig, frames.ToArray()) { NativeTaskType = taskType };
    }
}
