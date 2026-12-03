namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiSotConfig(double SuppressionThreshold, double MissingViewScore,
    double AsteroidCandidateScore, double PreferredMatchThreshold, double FallbackMatchThreshold, float VideoFps)
{
    public static MobileApeiSotConfig OneShotBaseline { get; } = new(.6, 0, 0, .45, .45, 30);
}

/// <summary>SelectSotCfg0x3bcfab0; untouched fields retain the caller's values.</summary>
public static class MobileApeiSotProfile
{
    public static MobileApeiSotConfig Apply(string nativeVersionKey, bool portrait, int nativeTaskType,
        MobileApeiSotConfig baseline)
    {
        ArgumentNullException.ThrowIfNull(nativeVersionKey);
        ArgumentNullException.ThrowIfNull(baseline);
        if (nativeVersionKey is "" or "ee692947" || nativeVersionKey == "50361d62" &&
            (portrait && nativeTaskType is 0 or 1 || !portrait && nativeTaskType == 1))
            return Standard(baseline, .45);
        if (nativeVersionKey == "50361d62" && !portrait && nativeTaskType == 0)
            return Standard(baseline, .4);
        if (nativeVersionKey == "0d04d87f")
            return baseline with { SuppressionThreshold=.6, MissingViewScore=.1,
                PreferredMatchThreshold=portrait ? .48 : .5,
                FallbackMatchThreshold=!portrait && nativeTaskType == 1 ? .4 : .45 };
        return baseline;
    }

    private static MobileApeiSotConfig Standard(MobileApeiSotConfig baseline, double threshold) => baseline with {
        SuppressionThreshold=.6, MissingViewScore=0, PreferredMatchThreshold=threshold, FallbackMatchThreshold=threshold };
}
