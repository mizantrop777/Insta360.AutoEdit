namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiPreparedBranchesResult(MobileApeiPrimaryBranchResult Primary,
    MobileApeiSecondaryBranchResult? Secondary,MobileApeiTrajectorySection[] SecondaryCandidates);

/// <summary>MultiTrajToOne's prepared branch orchestration after scoring, SceneRiding, intersection and merging.
/// Those preceding stages and final OneShot smoothing are deliberately outside this entry point.</summary>
public static class MobileApeiViewGraphPreparedBranches
{
    public static MobileApeiPreparedBranchesResult Build(IReadOnlyList<int> frameIds,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,IReadOnlyList<int> trackIds,
        IReadOnlyDictionary<int,IReadOnlyList<double>> scores,IReadOnlyList<MobileApeiTrajectorySection> mergedSections,
        int minimumContinuousSamples,int asteroidFragmentThreshold,int asteroidLimit,int maximumSpan,
        int finalFrameId,int shortSectionSamples,int angularThreshold,bool connectMissingFrames,bool secondaryEnabled,
        IReadOnlyCollection<int>? previouslySelected=null)
    {
        var primary=MobileApeiViewGraphPrimaryBranch.Build(frameIds,tracks,scores,MobileApeiViewGraphPriority.Sort(mergedSections),
            minimumContinuousSamples,asteroidFragmentThreshold,asteroidLimit,maximumSpan,finalFrameId,angularThreshold,previouslySelected);
        if(!secondaryEnabled)return new(primary,null,[]);
        var candidates=MobileApeiViewGraphPriority.Sort(primary.MissingSections);
        if(candidates.Length==0)return new(primary,null,candidates);
        var references=primary.Primary.FrameViews.ToDictionary(p=>p.Key,p=>(IReadOnlyList<MobileApeiSmoothView>)p.Value);
        var secondary=MobileApeiViewGraphSecondaryBranch.Build(frameIds,primary.Primary.Assignments,references,tracks,trackIds,scores,
            candidates,minimumContinuousSamples,asteroidFragmentThreshold,asteroidLimit,maximumSpan,finalFrameId,
            shortSectionSamples,angularThreshold,connectMissingFrames,primary.Primary.SelectedTrackIds);
        return new(primary,secondary,candidates);
    }
}
