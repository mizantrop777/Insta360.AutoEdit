namespace Insta360.AutoEdit.MobileCompat.OneClick;

public sealed record MobileOneClickMediaState(
    string Name,
    bool SupportsApei,
    bool HasApeiCache);

public sealed record MobileOneClickExecutionPlan(
    IReadOnlyList<string> ApeiWorkNames,
    float ApeiProgressWeight,
    float ApeiProgressWeightPerItem,
    float HybridProgressWeight);

public static class MobileOneClickExecutionRules
{
    public const float DefaultApeiProgressWeight = 0.5f;
    public const float DefaultHybridProgressWeight = 0.5f;
    public const double DefaultSkipMediaPercent = 0.4d;
    public const int LoadStabilizerFailed = -30006;
    public const int LoadExtraDataFailed = -30007;

    public static MobileOneClickExecutionPlan BuildPlan(
        IReadOnlyList<MobileOneClickMediaState> media)
    {
        ArgumentNullException.ThrowIfNull(media);

        string[] apeiWorkNames = media
            .Where(item => item.SupportsApei && !item.HasApeiCache)
            .Select(item => item.Name)
            .ToArray();

        if (apeiWorkNames.Length == 0)
        {
            return new MobileOneClickExecutionPlan(apeiWorkNames, 0f, 0f, 1f);
        }

        return new MobileOneClickExecutionPlan(
            apeiWorkNames,
            DefaultApeiProgressWeight,
            DefaultApeiProgressWeight / apeiWorkNames.Length,
            DefaultHybridProgressWeight);
    }

    public static bool CanSkipApeiFailure(
        int totalMediaCount,
        int alreadySkippedCount,
        int errorCode,
        double skipMediaPercent = DefaultSkipMediaPercent)
    {
        if (totalMediaCount <= 0)
        {
            return false;
        }

        double projectedSkippedRatio = (alreadySkippedCount + 1d) / totalMediaCount;
        return projectedSkippedRatio <= skipMediaPercent &&
            errorCode is LoadStabilizerFailed or LoadExtraDataFailed;
    }

    public static string NormalizeMediaName(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return Path.GetFileNameWithoutExtension(name);
    }

    public static bool IsSkipped(string name, IReadOnlySet<string> skippedNames)
    {
        ArgumentNullException.ThrowIfNull(skippedNames);
        return skippedNames.Contains(NormalizeMediaName(name));
    }
}
