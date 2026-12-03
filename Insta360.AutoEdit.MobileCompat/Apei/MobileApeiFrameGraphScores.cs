namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <param name="NativeTag">SmoothBigboomTracks offset104; positive values use the missing-score branch.</param>
public readonly record struct MobileApeiGraphScoreView(double Confidence, double ViewScore, bool IsAsteroid, int NativeTag = -1);

/// <summary>FrameGraph::CaluTracScores0x3be0374 per-view arithmetic, preserving native branch order.</summary>
public static class MobileApeiFrameGraphScores
{
    public static SortedDictionary<int, double[]> CalculateTracks(IReadOnlyList<MobileApeiSotTrack> tracks,
        string scoreMode, double confidenceThreshold, double asteroidScale, double missingScore = -10000)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var result = new SortedDictionary<int, double[]>();
        foreach (var track in tracks)
            result.Add(track.Id, track.Views.Select(view => CalculateView(
                new(view.Score, view.ViewScore, view.IsAsteroid, view.NativeTag), scoreMode,
                confidenceThreshold, asteroidScale, missingScore)).ToArray());
        return result;
    }

    public static double CalculateView(MobileApeiGraphScoreView view, string scoreMode,
        double confidenceThreshold, double asteroidScale, double missingScore = -10000)
    {
        ArgumentNullException.ThrowIfNull(scoreMode);
        if (view.ViewScore == missingScore) return missingScore;
        double score = missingScore;
        if (view.NativeTag <= 0)
            score = scoreMode == "view_score" || scoreMode == "high_confidence_view_score" && !(view.Confidence < confidenceThreshold)
                ? view.ViewScore : view.ViewScore * view.Confidence;
        return score * (view.IsAsteroid ? asteroidScale : 1);
    }
}
