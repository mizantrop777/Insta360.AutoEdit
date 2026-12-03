namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>ConnectCfg fields retained in addition to the graph's consumed values.
/// Native128/136 and flag161 keep neutral names until their consumers are established.</summary>
public sealed record MobileApeiConnectionParameters(MobileApeiViewGraphParameters Graph,string RotationMode,
    double Native128,double Native136,bool NativeFlag161);

/// <summary>Inline OneShot ConnectCfg defaults and whole SelectConnectCfg46dcea4.
/// The original selector does not read its taskType argument. Unknown keys preserve current values.</summary>
public static class MobileApeiConnectionProfiles
{
    private static readonly IReadOnlyList<int> ReducedPenaltyScenes=Array.AsReadOnly(new[]{0});
    public static MobileApeiConnectionParameters CreateDefaults()=>new(
        new(3,100,55,30,4,3,5,10,1,70,"avg","high_confidence_view_score",.97,3,4.46,true,ReducedPenaltyScenes,.7),
        "quat",1,0,false);
    public static MobileApeiConnectionParameters Apply(MobileApeiConnectionParameters current,string mode,bool portrait,int taskType)
    {
        ArgumentNullException.ThrowIfNull(current);ArgumentNullException.ThrowIfNull(mode);_=taskType;
        if(mode is not ("" or "ee692947" or "50361d62" or "0d04d87f"))return current;
        bool special=mode=="0d04d87f",primary=mode is "" or "ee692947";
        var graph=current.Graph with {
            MinimumSeconds=3,MaximumSeconds=100,Percentile=55,AngularThreshold=30,ShortSectionSeconds=4,MaximumGap=3,
            AsteroidMinimumSeconds=portrait?6:5,AsteroidMaximumSeconds=10,AsteroidLimit=1,
            ThresholdCap=special?65:current.Graph.ThresholdCap,RankingPolicy="avg",ScorePolicy="high_confidence_view_score",
            AsteroidWeight=special?1.1:portrait?.95:.97,MaximumScoreDelta=portrait?3:2,
            MinimumRidingBoostDifference=primary?9:4.46,ConnectMissingFrames=true,ConfidenceThreshold=special&&portrait?.95:.7 };
        return new(graph,"quat",1,0,false);
    }
    public static MobileApeiConnectionParameters ForPanoFilter(bool portrait)=>Apply(CreateDefaults(),"",portrait,0);
    public static MobileApeiConnectionParameters ForStandaloneBackend(string modelVersion,bool portrait)=>
        Apply(CreateDefaults(),MobileApeiOneShotModelVariant.Normalize(modelVersion),portrait,0);
}
