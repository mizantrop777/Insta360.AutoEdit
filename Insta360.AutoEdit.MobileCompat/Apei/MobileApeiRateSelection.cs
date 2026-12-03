namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRateSelectionConfig(int SampleFps,int Percentile=70,int VarianceGate=150,
    int AngularThreshold=30,float FlatThreshold=.05f);
public sealed record MobileApeiRateSelectionResult(MobileApeiRateScoreMapResult ScoreMaps,
    MobileApeiTrajectorySection[] Intersections,MobileApeiTrajectorySection[] Ordered,
    MobileApeiTrajectorySection[] Deduplicated,MobileApeiRateIntervalGroup[] Groups);

/// <summary>Complete current GetSelection468a44c on prepared Rate input.
/// reverseSelection forces normalization; it does not negate scores or perform Run's optional reverse pass.</summary>
public static class MobileApeiRateSelection
{
    public static MobileApeiRateSelectionResult Select(MobileApeiRateInput input,
        MobileApeiRateSelectionConfig config,bool reverseSelection=false)
    {
        ArgumentNullException.ThrowIfNull(input);ArgumentNullException.ThrowIfNull(config);
        if(config.SampleFps<=0)throw new ArgumentOutOfRangeException(nameof(config));
        var scores=MobileApeiRateScoreMaps.Prepare(input.RawScores,input.Maximum,input.Minimum,config.VarianceGate,reverseSelection);
        int minimum=checked(3*config.SampleFps);
        var intersections=MobileApeiRateIntervalSelection.Select(scores.Selected,input.Metadata,
            new(minimum,checked(20*config.SampleFps),minimum,config.Percentile,
                AngularThreshold:config.AngularThreshold,FlatThreshold:config.FlatThreshold));
        var ordered=MobileApeiRateSectionPacking.Order(intersections);
        var deduplicated=MobileApeiRateSectionPacking.Deduplicate(ordered,input.Auxiliary,minimum);
        return new(scores,intersections,ordered,deduplicated,MobileApeiRateSectionPacking.Pack(deduplicated,minimum));
    }
}
