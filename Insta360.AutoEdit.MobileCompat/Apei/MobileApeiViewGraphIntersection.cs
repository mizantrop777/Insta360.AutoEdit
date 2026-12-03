namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiViewGraphIntersectionConfig(int MinimumSamples,int MaximumSamples,
    int AsteroidMinimumSamples,int AsteroidMaximumSamples,int ScoreThreshold,int Percentile,
    int MinimumAverage,int ThresholdCap,string Mode);
public sealed record MobileApeiViewGraphIntersectionTrack(int Id,IReadOnlyList<double> Scores,IReadOnlyList<bool> Asteroid);

/// <summary>2.34.7 ViewGraph.MultiGetIntersection45c8384, distinct from apei.FrameGraph.GetIntersection.</summary>
public static class MobileApeiViewGraphIntersection
{
    public static MobileApeiTrajectorySection[] Select(IReadOnlyList<MobileApeiViewGraphIntersectionTrack> tracks,
        MobileApeiViewGraphIntersectionConfig config,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(tracks);ArgumentNullException.ThrowIfNull(config);
        if(tracks.Select(t=>t.Id).Distinct().Count()!=tracks.Count)throw new ArgumentException("Native score map requires unique IDs.",nameof(tracks));
        var output=new List<MobileApeiTrajectorySection>();
        foreach(var track in tracks.OrderBy(t=>t.Id))
        {
            cancellationToken.ThrowIfCancellationRequested();var scores=track.Scores;
            if(scores.Count==0)continue;
            if(track.Asteroid.Count<scores.Count || scores.Any(v=>!double.IsFinite(v)))throw new ArgumentException("Invalid ViewGraph score/flag range.",nameof(tracks));
            // Unlike the legacy FrameGraph path, ViewGraph includes zero/negative/missing scores in its percentile.
            double threshold=config.ScoreThreshold;
            if(config.ScoreThreshold<=0)
                threshold=Math.Min(MobileApeiSectionSignals.Percentile(scores,config.Percentile) ?? threshold,config.ThresholdCap);
            var prefix=new double[scores.Count];var adjusted=new double[scores.Count];var unused=new bool[scores.Count];
            double sum=0;
            for(int i=0;i<scores.Count;i++){sum+=scores[i];prefix[i]=sum;adjusted[i]=scores[i]-threshold;unused[i]=true;}
            while(true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var sections=MobileApeiSectionSignals.MaxCumulativeSum(adjusted);
                var order=MobileApeiSectionRanking.DescendingIndices(config.Mode=="sum" ? sections.Sums : sections.Means);
                bool restart=false;
                foreach(int ending in order)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int first=sections.Ranges[ending].Start,last=sections.Ranges[ending].End,length=last-first;
                    var low=new double[length];
                    for(int i=0;i<length;i++)if(scores[first+i]<10)low[i]=1;
                    var filtered=MobileApeiSectionSignals.UniformFilter(low,3);
                    for(int i=0;i<filtered.Length;i++)if(filtered[i]<1)filtered[i]=0;
                    if(MobileApeiSectionSignals.ContinuousOnes(filtered).Any(r=>r.End-r.Start>4))continue;
                    double average=(prefix[last-1]-(first==0 ? 0 : prefix[first-1]))/length;
                    bool asteroid=false;for(int i=first;i<last;i++)if(track.Asteroid[i]){asteroid=true;break;}
                    int minimum=asteroid ? config.AsteroidMinimumSamples : config.MinimumSamples;
                    int maximum=asteroid ? config.AsteroidMaximumSamples : config.MaximumSamples;
                    if(average<config.MinimumAverage || length<minimum || length>maximum)continue;
                    bool free=true;for(int i=first;i<last;i++)if(!unused[i]){free=false;break;}
                    if(!free)continue;
                    for(int i=first;i<last;i++)unused[i]=false;
                    output.Add(new(track.Id,average,first,last));
                    var remaining=Enumerable.Range(0,scores.Count).Where(i=>unused[i]).Select(i=>scores[i]).ToArray();
                    if(remaining.Length>minimum)
                    {
                        // Native initial threshold cap is NOT reapplied during subsequent percentile updates.
                        threshold=MobileApeiSectionSignals.Percentile(remaining,config.Percentile) ?? 0;
                        for(int i=0;i<scores.Count;i++)adjusted[i]=unused[i] ? scores[i]-threshold : double.NegativeInfinity;
                        restart=true;
                    }
                    break;
                }
                if(!restart)break;
            }
        }
        return output.ToArray();
    }
}
