using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

/// <summary>
/// Handler-level transformations recovered from the mobile Auto Edit frontend.
/// </summary>
public static class MobileFrontendSignalExtractor
{
    public const float CleanFrameThreshold = 0.3f;
    public const float PovOtherThreshold = 0.2f;

    public static float ExtractOcclusionCleanSignal(
        IReadOnlyList<MobileClassificationResult> results)
    {
        MobileClassificationResult? clean = Find(results, "clean");
        return clean is not null && clean.Score >= CleanFrameThreshold ? 1.0f : 0.0f;
    }

    public static float ExtractOutdoorSignal(
        IReadOnlyList<MobileClassificationResult> sortedResults) =>
        sortedResults.Count > 0 &&
        string.Equals(sortedResults[0].ClassName, "outdoor", StringComparison.Ordinal)
            ? 1.0f
            : 0.0f;

    public static float ExtractPovSignal(
        IReadOnlyList<MobileClassificationResult> results)
    {
        MobileClassificationResult? other = Find(results, "other");
        return other is not null && other.Score < PovOtherThreshold ? 1.0f : 0.0f;
    }

    public static float ExtractHighlightScore(
        IReadOnlyList<MobileClassificationResult> results) =>
        Find(results, "yes")?.Score ?? 0.0f;

    /// <summary>
    /// Mirrors HighlightHandler::HandleFrame: when the person gate is disabled
    /// or the selected frame interval has no person detection, the handler emits
    /// its default "no" result without invoking the TSM model.
    /// </summary>
    public static bool ShouldRunHighlightModel(bool personGateEnabled, bool hasPerson) =>
        personGateEnabled && hasPerson;

    private static MobileClassificationResult? Find(
        IReadOnlyList<MobileClassificationResult> results,
        string className)
    {
        for (int index = 0; index < results.Count; index++)
        {
            if (string.Equals(results[index].ClassName, className, StringComparison.Ordinal))
            {
                return results[index];
            }
        }

        return null;
    }
}
