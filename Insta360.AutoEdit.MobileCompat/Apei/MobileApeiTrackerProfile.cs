namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Verified fields of the native FovByteTrackerConfig layout.</summary>
public sealed record MobileApeiFovTrackerConfig(int MaxLostTimeInSecond, double HighScoreThreshold, double LowScoreThreshold,
    double MinimumViewScore, double NewTrackScoreThreshold, double FirstMatchThreshold, double SecondMatchThreshold,
    double MixingCoefficient, double KindMismatchPenalty, bool NativeFlag72)
{
    public static MobileApeiFovTrackerConfig OneShotBaseline { get; } = new(4, .7, 0, 25, .76, .5, .45, .4, .22, false);
}

/// <summary>SelectFovByteTrackercfg0x3bbfd7c, preserving the caller's fields when the version has no override.</summary>
public static class MobileApeiTrackerProfile
{
    public static MobileApeiFovTrackerConfig Apply(string nativeVersionKey, bool portrait, int nativeTaskType,
        MobileApeiFovTrackerConfig baseline)
    {
        ArgumentNullException.ThrowIfNull(nativeVersionKey);
        ArgumentNullException.ThrowIfNull(baseline);
        if (nativeVersionKey is "" or "ee692947") return Standard(baseline, portrait);
        if (nativeVersionKey == "50361d62" && nativeTaskType is 0 or 1)
        {
            var config = Standard(baseline, portrait) with { NativeFlag72 = nativeTaskType == 1 };
            return !portrait && nativeTaskType == 0 ? config with { NewTrackScoreThreshold = .77 } : config;
        }
        if (nativeVersionKey == "0d04d87f")
            return baseline with { MaxLostTimeInSecond=4, HighScoreThreshold=.52, LowScoreThreshold=0, MinimumViewScore=25,
                NewTrackScoreThreshold=.52, FirstMatchThreshold=portrait ? .56 : .5, SecondMatchThreshold=.45,
                MixingCoefficient=portrait ? .5 : .4, KindMismatchPenalty=.22, NativeFlag72=nativeTaskType == 1 };
        return baseline;
    }

    private static MobileApeiFovTrackerConfig Standard(MobileApeiFovTrackerConfig baseline, bool portrait) =>
        baseline with { MaxLostTimeInSecond=4, HighScoreThreshold=.7, LowScoreThreshold=0, MinimumViewScore=25,
            NewTrackScoreThreshold=.76, FirstMatchThreshold=portrait ? .56 : .5, SecondMatchThreshold=.45,
            MixingCoefficient=portrait ? .5 : .4, KindMismatchPenalty=.22 };
}
