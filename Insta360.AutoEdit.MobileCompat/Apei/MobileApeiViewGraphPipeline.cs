namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiViewGraphParameters(int MinimumSeconds,int MaximumSeconds,int Percentile,
    int AngularThreshold,int ShortSectionSeconds,int MaximumGap,int AsteroidMinimumSeconds,int AsteroidMaximumSeconds,
    int AsteroidLimit,int ThresholdCap,string RankingPolicy,string ScorePolicy,double AsteroidWeight,
    double MaximumScoreDelta,double MinimumRidingBoostDifference,bool ConnectMissingFrames,
    IReadOnlyList<int> ReducedAsteroidPenaltyScenes,double ConfidenceThreshold);
public sealed record MobileApeiViewGraphPipelineResult(MobileApeiViewGraphParameters EffectiveParameters,
    IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> Tracks,IReadOnlyDictionary<int,IReadOnlyList<double>> Scores,
    int PreferredRidingTrack,MobileApeiTrajectorySection[] IntersectionSections,MobileApeiTrajectorySection[] MergedSections,
    MobileApeiPreparedBranchesResult Branches);

/// <summary>Current MultiTrajToOne45e33c0 from caller-prepared MultiSot trajectories through both frame maps.
/// Final OneShot smoothing and serialization are downstream of this graph stage.</summary>
public static class MobileApeiViewGraphPipeline
{
    public static MobileApeiViewGraphPipelineResult Run(IReadOnlyList<int> frameIds,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,IReadOnlyList<int> trackIds,
        MobileApeiViewGraphParameters config,int scene,int sampleFps,int finalFrameId,bool secondaryEnabled,
        int scoreThreshold=-1,int minimumAverage=0)
    {
        ArgumentNullException.ThrowIfNull(config);
        if(sampleFps<=0)throw new ArgumentOutOfRangeException(nameof(sampleFps));
        if(tracks.Count==0)throw new ArgumentException("MultiTrajToOne requires caller-prepared trajectories.",nameof(tracks));
        if(config.ReducedAsteroidPenaltyScenes.Contains(scene))config=config with {AsteroidWeight=.85};
        var scored=MobileApeiViewGraphTrackScores.Calculate(tracks,config.ScorePolicy,config.ConfidenceThreshold,config.AsteroidWeight);
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> current=scored.Tracks;
        IReadOnlyDictionary<int,IReadOnlyList<double>> scores=scored.Scores.ToDictionary(p=>p.Key,p=>(IReadOnlyList<double>)p.Value);
        int preferred=-1;
        if(scene==0)
        {
            var riding=MobileApeiViewGraphRiding.Apply(current,scores,config.MinimumRidingBoostDifference);preferred=riding.PreferredTrackId;
            current=riding.Tracks.ToDictionary(p=>p.Key,p=>(IReadOnlyList<MobileApeiSmoothView>)p.Value);
            scores=riding.Scores.ToDictionary(p=>p.Key,p=>(IReadOnlyList<double>)p.Value);
            config=config with {MaximumScoreDelta=0,Percentile=60,MaximumGap=2,MinimumSeconds=5,MaximumSeconds=25};minimumAverage=-5;
        }
        int minimum=checked(config.MinimumSeconds*sampleFps),maximum=checked(config.MaximumSeconds*sampleFps);
        int asteroidMinimum=checked(config.AsteroidMinimumSeconds*sampleFps),asteroidMaximum=checked(config.AsteroidMaximumSeconds*sampleFps);
        var candidates=scores.OrderBy(p=>p.Key).Select(p=>new MobileApeiViewGraphIntersectionTrack(p.Key,p.Value,current[p.Key].Select(v=>v.IsAsteroid).ToArray())).ToArray();
        MobileApeiTrajectorySection[] sections;
        if(scores.Count<2)sections=FirstTrack();
        else
        {
            sections=MobileApeiViewGraphIntersection.Select(candidates,new(minimum,maximum,asteroidMinimum,asteroidMaximum,
                scoreThreshold,config.Percentile,minimumAverage,config.ThresholdCap,config.RankingPolicy));
            if(scene!=2)
            {
                int bonus=Array.FindIndex(sections,s=>s.TrackId==preferred);
                if(bonus>=0)sections[bonus]=sections[bonus] with {Score=sections[bonus].Score+5};
            }
        }
        if(sections.Length==0)
        {
            sections=MobileApeiViewGraphIntersection.Select(candidates,new(1,maximum,1,asteroidMaximum,
                scoreThreshold,config.Percentile,minimumAverage,config.ThresholdCap,config.RankingPolicy));
            if(sections.Length==0)sections=FirstTrack();
        }
        var merged=MobileApeiViewGraphSectionMerge.Merge(sections,current,config.MaximumGap,maximum,config.MaximumScoreDelta);
        var branches=MobileApeiViewGraphPreparedBranches.Build(frameIds,current,trackIds,scores,merged,minimum,asteroidMinimum,
            config.AsteroidLimit,maximum,finalFrameId,checked(config.ShortSectionSeconds*sampleFps),config.AngularThreshold,
            config.ConnectMissingFrames,secondaryEnabled);
        return new(config,current,scores,preferred,sections,merged,branches);
        MobileApeiTrajectorySection[] FirstTrack()
        {
            int id=current.Keys.Min();var values=scores[id];float sum=0;
            // Native45e3af0/45e4060 promotes the float accumulator, adds a double value,
            // then rounds it back to float on EVERY step. HexRays flattens this to double.
            foreach(double value in values)sum=(float)(value+(double)sum);
            return [new(id,(double)sum/values.Count,0,values.Count)];
        }
    }
}
