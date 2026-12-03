namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiOneShotStageProfile(string NativeVersionKey, bool Portrait, int NativeTaskType,
    MobileApeiViewingProfile Viewing, MobileApeiFovTrackerConfig Tracker, MobileApeiSotConfig Sot);

/// <summary>2.34.7 SelectViewingCfg/SelectFovByteTrackercfg/SelectSotCfg, after ELF initializer4669628.
/// The key is the constructor's normalized bva_model_variant, never the frontend model filename.
/// Older selection helpers retain their separately verified library behavior.</summary>
public static class MobileApeiOneShotStageProfiles
{
    // PanoEditFilterProcessor.Init47ce810 leaves config+96 empty.
    public static MobileApeiOneShotStageProfile ForPanoFilter(bool portrait) => Create("", portrait, 0);

    // ApeiBackEndProcessor.Process489f89c copies convertFromProtobuf's model version to config+96.
    public static MobileApeiOneShotStageProfile ForStandaloneBackend(string frontendModelVersion, bool portrait) =>
        Create(MobileApeiOneShotModelVariant.Normalize(frontendModelVersion), portrait, 0);

    public static MobileApeiOneShotStageProfile Create(string nativeVersionKey, bool portrait, int nativeTaskType)
    {
        ArgumentNullException.ThrowIfNull(nativeVersionKey);
        if (nativeTaskType is not (0 or 1)) throw new ArgumentOutOfRangeException(nameof(nativeTaskType));
        var viewing = MobileApeiViewingProfileFactory.FromNativeVersionKey(nativeVersionKey, portrait, nativeTaskType);
        var tracker = MobileApeiTrackerProfile.Apply(nativeVersionKey, portrait, nativeTaskType,
            MobileApeiFovTrackerConfig.OneShotBaseline);
        var sot = MobileApeiSotProfile.Apply(nativeVersionKey, portrait, nativeTaskType,
            MobileApeiSotConfig.OneShotBaseline);
        // This task1 branch differs from the earlier library's selection profile.
        if (nativeVersionKey == "0d04d87f" && nativeTaskType == 1)
        {
            viewing = viewing with { Config = viewing.Config with {
                ScoreThreshold = .75, NmsThreshold = portrait ? .69 : .58,
                GeometryScoreThreshold = portrait ? .52 : .86,
                RetryThresholds = Array.AsReadOnly(new double[] { .65, .55, .45, .35, -1 }),
                PanoSortField = MobileApeiNmsSortField.Score } };
            tracker = tracker with { HighScoreThreshold = portrait ? .52 : .7,
                NewTrackScoreThreshold = .76, SecondMatchThreshold = .45 };
            sot = MobileApeiSotProfile.Apply("", portrait, nativeTaskType, MobileApeiSotConfig.OneShotBaseline);
        }
        return new(nativeVersionKey, portrait, nativeTaskType, viewing, tracker, sot);
    }
}
