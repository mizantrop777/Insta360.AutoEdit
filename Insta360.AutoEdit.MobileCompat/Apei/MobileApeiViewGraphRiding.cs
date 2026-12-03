namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRidingResult(int PreferredTrackId,
    IReadOnlyDictionary<int,MobileApeiSmoothView[]> Tracks,IReadOnlyDictionary<int,double[]> Scores);

/// <summary>Current SceneRiding45e4528. Mutates trajectory view scores and the separate graph score map;
/// selecting the preferred trajectory is only the first part of this original operation.</summary>
public static class MobileApeiViewGraphRiding
{
    public static MobileApeiRidingResult Apply(IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        IReadOnlyDictionary<int,IReadOnlyList<double>> scores,double minimumBoostDifference)
    {
        ArgumentNullException.ThrowIfNull(tracks);ArgumentNullException.ThrowIfNull(scores);
        var output=tracks.ToDictionary(p=>p.Key,p=>p.Value.Select(v=>v with
            {Sfovs=(double[])v.Sfovs.Clone(),AttributeIndices=(int[])v.AttributeIndices.Clone()}).ToArray());
        var values=scores.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
        if(values.Count<2)return new(0,output,values);
        int preferred=0;double bestMean=-1;
        foreach(var pair in values.OrderBy(p=>p.Key))
        {
            double mean=Sum(pair.Value)/pair.Value.Length;
            if(mean>bestMean){bestMean=mean;preferred=pair.Key;}
        }
        if(!values.TryGetValue(preferred,out var best) || best.Length==0 || !output.ContainsKey(preferred))
            throw new NotSupportedException("SceneRiding requires a nonempty preferred score track.");
        var sorted=best.Order().ToArray();int middle=sorted.Length/2;
        double median=sorted.Length%2==0?(sorted[middle-1]+sorted[middle])*.5:sorted[middle];
        if(bestMean-median>=1.5)
        {
            var high=best.Where(v=>v>bestMean).ToArray();var low=best.Where(v=>v<=bestMean).ToArray();
            double delta=Sum(high)/high.Length-Sum(low)/low.Length;
            for(int i=0;i<best.Length;i++)if(best[i]<bestMean)best[i]=delta+best[i];
            bestMean=Sum(best)/best.Length;
        }
        var thresholds=new Dictionary<int,double>();
        foreach(var pair in output.OrderBy(p=>p.Key))
        {
            if(pair.Key==preferred)
            {
                for(int i=0;i<pair.Value.Length;i++)if(pair.Value[i].ViewScore>80)
                    pair.Value[i]=pair.Value[i] with {ViewScore=pair.Value[i].ViewScore+5};
            }
            else thresholds[pair.Key]=MobileApeiSectionSignals.Percentile(values[pair.Key],5)??0;
        }
        foreach(var pair in output.OrderBy(p=>p.Key))
        {
            if(pair.Key==preferred)continue;
            var marked=new List<int>();
            for(int i=0;i<pair.Value.Length;i++)
            {
                if(MobileApeiViewKindClassifier.IsAsteroid(pair.Value[i].Sfovs))continue;
                double similarity=MobileApeiPanoSimilarity.Compare(pair.Value[i].Sfovs,output[preferred][i].Sfovs,false,.5);
                if(i<10 || values[pair.Key][i]<thresholds[pair.Key] || !(bestMean-values[pair.Key][i]>1) || similarity>.5)continue;
                marked.Add(i);
            }
            if(marked.Count==0)continue;
            double sum=0;foreach(int i in marked)sum=sum+pair.Value[i].ViewScore;
            double difference=bestMean-sum/marked.Count;
            if(difference>=minimumBoostDifference)
            {
                double boost=difference*pair.Value.Length/marked.Count+.5;
                foreach(int i in marked)values[pair.Key][i]=boost+values[pair.Key][i];
            }
        }
        return new(preferred,output,values);
    }
    private static double Sum(IReadOnlyList<double> values)
    {double sum=0;for(int i=0;i<values.Count;i++)sum=sum+values[i];return sum;}
}
