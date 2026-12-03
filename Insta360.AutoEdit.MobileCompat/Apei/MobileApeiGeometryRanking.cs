using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiGeometryRank(double Score, bool NativeFlag128);

/// <summary>Android NmsFrameFov sort 5 row, 0x3b352c0..0x3b3552c.</summary>
public static class MobileApeiGeometryRanking
{
    /// <summary>Native sort4/default row0x3b35e80, without the sort5 span penalty.</summary>
    public static MobileApeiGeometryRank EvaluateCombined(ApeiModelResult candidate, double scoreThreshold)
    {
        Validate(candidate, scoreThreshold);
        bool above = candidate.Scores - scoreThreshold > .000001;
        bool shapeFlag = above && MobileApeiViewKindClassifier.IsAsteroid(candidate.Sfovs);
        if (above && !shapeFlag) return new(candidate.ViewScores + 45, false);
        double scaled = candidate.Scores * 100;
        return new(Math.FusedMultiplyAdd(scaled, .5, candidate.ViewScores), shapeFlag);
    }

    private static void Validate(ApeiModelResult candidate, double scoreThreshold)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (!double.IsFinite(scoreThreshold) || !double.IsFinite(candidate.Scores) ||
            !double.IsFinite(candidate.ViewScores) || candidate.Sfovs.Count < 6 ||
            candidate.Sfovs.Any(value => !double.IsFinite(value)))
            throw new ArgumentException("Geometry ranking requires finite scores, threshold and six finite SFOV components.");
    }

    // The fifth NmsFrameFov argument is required: it is not the suppression threshold.
    public static MobileApeiGeometryRank Evaluate(ApeiModelResult candidate, double scoreThreshold)
    {
        Validate(candidate, scoreThreshold);

        var sfov = candidate.Sfovs;
        // This row uses full double pi/180; GetClosestResolution has its own float-derived constant.
        double angle = (sfov[2] * Math.PI) / 180.0;
        double arc = Math.Asin(Math.Clamp(sfov[4] * Math.Sin(angle * .5), -1.0, 1.0));
        bool shapeFlag = MobileApeiViewKindClassifier.IsAsteroid(sfov);

        double span = Math.FusedMultiplyAdd(angle, .5, arc);
        span = span + span;
        span += -2.7;
        double adjusted = shapeFlag || span <= .000001 ? candidate.Scores : candidate.Scores + -.1;
        if (adjusted - scoreThreshold <= .000001)
        {
            double scaled = adjusted * 100.0;
            return new(Math.FusedMultiplyAdd(scaled, .5, candidate.ViewScores), false);
        }
        if (shapeFlag)
        {
            double scaled = candidate.Scores * 100.0;
            return new(Math.FusedMultiplyAdd(scaled, .5, candidate.ViewScores), true);
        }
        return new(candidate.ViewScores + 45.0, false);
    }
}
