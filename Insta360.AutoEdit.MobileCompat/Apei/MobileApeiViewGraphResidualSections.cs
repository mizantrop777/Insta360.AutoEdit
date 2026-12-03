namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Primary MergeFrameToDets residual-section angular filtering after the selected map is built.</summary>
public static class MobileApeiViewGraphResidualSections
{
    public static MobileApeiTrajectorySection[] Filter(IReadOnlyList<MobileApeiTrajectorySection> candidates,
        IReadOnlyList<int> frameIds,IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        IReadOnlyDictionary<int,MobileApeiSmoothView[]> primaryFrames,
        IReadOnlyDictionary<int,IReadOnlyList<double>> scores,int angularThreshold,
        int minimumSamples,int asteroidMinimumSamples)
    {
        ArgumentNullException.ThrowIfNull(candidates);ArgumentNullException.ThrowIfNull(frameIds);
        ArgumentNullException.ThrowIfNull(tracks);ArgumentNullException.ThrowIfNull(primaryFrames);ArgumentNullException.ThrowIfNull(scores);
        var result=new List<MobileApeiTrajectorySection>();
        foreach(var section in candidates)
        {
            if(section.First<0 || section.Last<section.First || section.Last>frameIds.Count)throw new ArgumentOutOfRangeException(nameof(candidates));
            var close=new double[section.Last-section.First];
            for(int i=section.First;i<section.Last;i++)
            {
                var candidate=MobileApeiViewGraphRotation.FromView(tracks[section.TrackId][i].Sfovs);
                var chosen=MobileApeiViewGraphRotation.FromView(primaryFrames[frameIds[i]][0].Sfovs);
                if(MobileApeiViewGraphRotation.RelativeAngle(candidate,chosen)*180.0/Math.PI<angularThreshold)close[i-section.First]=1;
            }
            var smoothed=MobileApeiSectionSignals.UniformFilter(close,3);
            var different=smoothed.Select(v=>v==1.0?0:1).ToArray();
            foreach(var range in MobileApeiViewGraphOccupancy.FindContinuousPositions(different,0,different.Length,minimumSamples))
            {
                int first=section.First+range.Start,last=section.First+range.End;double sum=0;bool asteroid=false;
                for(int i=first;i<last;i++){sum=sum+scores[section.TrackId][i];asteroid|=tracks[section.TrackId][i].IsAsteroid;}
                if(last-first<(asteroid?asteroidMinimumSamples:minimumSamples))continue;
                double average=sum/(last-first);if(asteroid)average=average*.95;
                result.Add(new(section.TrackId,average,first,last));
            }
        }
        return result.ToArray();
    }
}

public sealed record MobileApeiPrimaryBranchResult(MobileApeiPrimaryMapResult Primary,
    MobileApeiTrajectorySection[] MissingSections);

/// <summary>Connects the verified current primary map and its residual-section filter.
/// This is branch0, not the secondary branch, full ViewGraph or final OneShot backend.</summary>
public static class MobileApeiViewGraphPrimaryBranch
{
    public static MobileApeiPrimaryBranchResult Build(IReadOnlyList<int> frameIds,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        IReadOnlyDictionary<int,IReadOnlyList<double>> scores,IReadOnlyList<MobileApeiTrajectorySection> sections,
        int minimumContinuousSamples,int asteroidFragmentThreshold,int asteroidLimit,int maximumSpan,
        int finalFrameId,int angularThreshold,IReadOnlyCollection<int>? previouslySelected=null,
        IReadOnlyList<MobileApeiTrajectorySection>? previouslyMissing=null)
    {
        var primary=MobileApeiViewGraphPrimaryMap.Build(frameIds,tracks,sections,minimumContinuousSamples,
            asteroidFragmentThreshold,asteroidLimit,maximumSpan,finalFrameId,previouslySelected);
        var missing=primary.UnfilteredMissingSections.Length==0?previouslyMissing?.ToArray()??[]:
            MobileApeiViewGraphResidualSections.Filter(primary.UnfilteredMissingSections,frameIds,tracks,primary.FrameViews,
                scores,angularThreshold,minimumContinuousSamples,asteroidFragmentThreshold);
        return new(primary,missing);
    }
}
