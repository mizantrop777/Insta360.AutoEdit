namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiViewGraphScoreResult(
    IReadOnlyDictionary<int, double[]> Scores,
    IReadOnlyDictionary<int, IReadOnlyList<MobileApeiSmoothView>> Tracks);

/// <summary>2.34.7 ViewGraph.CaluTracScores45c7b98/45c77e0.
/// Scoring precedes trajectory intersection and section merging; it is not the complete ViewGraph.</summary>
public static class MobileApeiViewGraphTrackScores
{
    public static MobileApeiViewGraphScoreResult Calculate(
        IReadOnlyDictionary<int, IReadOnlyList<MobileApeiSmoothView>> tracks, string policy,
        double confidenceThreshold, double asteroidWeight)
    {
        ArgumentNullException.ThrowIfNull(tracks); ArgumentNullException.ThrowIfNull(policy);
        var scores=new SortedDictionary<int,double[]>();
        var updated=new SortedDictionary<int,IReadOnlyList<MobileApeiSmoothView>>();
        foreach (var (id,views) in tracks.OrderBy(t=>t.Key))
        {
            var values=new double[views.Count];var output=new MobileApeiSmoothView[views.Count];
            for(int i=0;i<views.Count;i++)
            {
                var view=views[i];
                double value=policy switch {
                    "high_confidence_view_score"=>view.Score<confidenceThreshold ? view.Score*view.ViewScore : view.ViewScore,
                    "view_score"=>view.ViewScore,
                    _=>view.Score*view.ViewScore };
                // Native reclassifies geometry with forcePortrait=false; a stored true flag alone
                // does not apply the penalty. It sets true when detected, without clearing old flags.
                bool asteroid=MobileApeiViewKindClassifier.IsAsteroid(view.Sfovs);
                if(asteroid)value*=asteroidWeight;
                values[i]=value;output[i]=asteroid ? view with { IsAsteroid=true } : view;
            }
            scores.Add(id,values);updated.Add(id,output);
        }
        return new(scores,updated);
    }
}
