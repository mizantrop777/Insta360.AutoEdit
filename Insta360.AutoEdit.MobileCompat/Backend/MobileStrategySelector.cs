using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.MobileCompat.Backend;

/// <summary>
/// Values consumed by the strategy selector after the native frontend has
/// produced base Story, Highlight and Flashback sections.
/// </summary>
public sealed record MobileStrategyEvidence(
    int BaseStorySectionCount,
    int StoryTaggedSectionCount,
    int GeneralHighlightSectionCount,
    int ImuTaggedSectionCount,
    TimeSpan StoryDuration,
    int RawFlashbackSectionCount);

/// <summary>
/// Reproduces AutoeditorGeneralBackendImpl::SelectStrategy from libarvbmg.
/// It deliberately accepts already-derived counts: section extraction remains
/// the responsibility of the recovered frontend/backend compatibility layer.
/// </summary>
public static class MobileStrategySelector
{
    public static IReadOnlyList<string> StoryTags { get; } = ["face", "vad"];

    public static IReadOnlyList<string> FlashbackTags { get; } =
        ["emotion", "highlight", "doing", "imu"];

    public const int MinimumGeneralHighlightSections = 5;
    public const double MinimumGeneralHighlightRatio = 0.35;
    public const int FirstImuSectionThreshold = 8;
    public const double FirstImuRatioThreshold = 0.20;
    public const int SecondImuSectionThreshold = 16;
    public const double SecondImuRatioThreshold = 0.15;
    public const double MinimumStoryTaggedRatio = 0.40;
    public static readonly TimeSpan MinimumFlashbackDuration = TimeSpan.FromSeconds(30);
    public const int MinimumRawFlashbackSectionsExclusive = 6;
    public const int MinimumBurnCutSections = 11;
    public const int MaximumBurnCutSections = 59;

    public static MobileAutoEditStrategy Select(MobileStrategyEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        Validate(evidence);

        if (SelectHighlight(evidence))
        {
            return MobileAutoEditStrategy.Highlight;
        }

        if (SelectStory(evidence))
        {
            return SelectFlashbackStory(evidence)
                ? MobileAutoEditStrategy.FlashbackStory
                : MobileAutoEditStrategy.Story;
        }

        return SelectBurnCut(evidence)
            ? MobileAutoEditStrategy.BurnCut
            : MobileAutoEditStrategy.Story;
    }

    public static bool SelectHighlight(MobileStrategyEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        Validate(evidence);
        if (evidence.BaseStorySectionCount == 0)
        {
            return false;
        }

        double generalRatio = evidence.GeneralHighlightSectionCount /
            (double)evidence.BaseStorySectionCount;
        if (evidence.GeneralHighlightSectionCount >= MinimumGeneralHighlightSections &&
            generalRatio >= MinimumGeneralHighlightRatio)
        {
            return true;
        }

        double imuRatio = evidence.ImuTaggedSectionCount /
            (double)evidence.BaseStorySectionCount;
        return (evidence.ImuTaggedSectionCount >= FirstImuSectionThreshold &&
                imuRatio >= FirstImuRatioThreshold) ||
            (evidence.ImuTaggedSectionCount >= SecondImuSectionThreshold &&
             imuRatio >= SecondImuRatioThreshold);
    }

    public static bool SelectStory(MobileStrategyEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        Validate(evidence);
        return evidence.BaseStorySectionCount > 0 &&
            evidence.StoryTaggedSectionCount / (double)evidence.BaseStorySectionCount >=
            MinimumStoryTaggedRatio;
    }

    public static bool SelectFlashbackStory(MobileStrategyEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        Validate(evidence);
        return evidence.StoryDuration >= MinimumFlashbackDuration &&
            evidence.RawFlashbackSectionCount > MinimumRawFlashbackSectionsExclusive;
    }

    public static bool SelectBurnCut(MobileStrategyEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        Validate(evidence);
        return evidence.BaseStorySectionCount is >= MinimumBurnCutSections and <= MaximumBurnCutSections;
    }

    private static void Validate(MobileStrategyEvidence evidence)
    {
        if (evidence.BaseStorySectionCount < 0 ||
            evidence.StoryTaggedSectionCount < 0 ||
            evidence.GeneralHighlightSectionCount < 0 ||
            evidence.ImuTaggedSectionCount < 0 ||
            evidence.RawFlashbackSectionCount < 0 ||
            evidence.StoryDuration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(evidence), "Strategy evidence cannot be negative.");
        }

        if (evidence.StoryTaggedSectionCount > evidence.BaseStorySectionCount ||
            evidence.ImuTaggedSectionCount > evidence.BaseStorySectionCount)
        {
            throw new ArgumentException("Tagged section counts cannot exceed base Story sections.", nameof(evidence));
        }
    }
}
