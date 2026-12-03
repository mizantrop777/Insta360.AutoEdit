namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRateIntervalConfig(int MinimumSamples,int MaximumSamples,int BoundaryWindow,
    double Percentile=70,double ScoreThreshold=-1,double MinimumAverage=0,double AngularThreshold=30,
    double FlatThreshold=.05f,string RankingPolicy="sum");

/// <summary>Rate GetIntersection4685e6c: global/per-track centering, limited cumulative ranking,
/// native handover boundary refinement and per-track overlap masks. Deduplication and packing follow.</summary>
public static class MobileApeiRateIntervalSelection
{
    public static MobileApeiTrajectorySection[] Select(IReadOnlyList<MobileApeiRateTrackScores> tracks,
        MobileApeiRateMetadata metadata,MobileApeiRateIntervalConfig config)
    {
        ArgumentNullException.ThrowIfNull(tracks);ArgumentNullException.ThrowIfNull(metadata);ArgumentNullException.ThrowIfNull(config);
        var all=tracks.SelectMany(t=>t.Scores).ToArray();if(all.Length==0)return [];
        double global=config.ScoreThreshold>.000001?config.ScoreThreshold:MobileApeiSectionSignals.Percentile(all,config.Percentile)??config.ScoreThreshold;
        var output=new List<MobileApeiTrajectorySection>();
        foreach(var track in tracks)
        {
            var scores=track.Scores;if(scores.Length==0)continue;
            double local=config.ScoreThreshold>.000001?config.ScoreThreshold:MobileApeiSectionSignals.Percentile(scores,config.Percentile)??config.ScoreThreshold;
            double threshold=Math.Min(global,local);var centered=new double[scores.Length];var prefix=new double[scores.Length];
            var unused=Enumerable.Repeat(true,scores.Length).ToArray();double sum=0;
            for(int i=0;i<scores.Length;i++){centered[i]=scores[i]-threshold;sum=centered[i]+sum;prefix[i]=sum;}
            var cumulative=MobileApeiRateCumulative.Calculate(centered,config.MaximumSamples);
            var order=MobileApeiSectionRanking.DescendingIndices(config.RankingPolicy=="sum"?cumulative.Sums:cumulative.Means);
            foreach(int index in order)
            {
                int originalFirst=cumulative.Ranges[index].Start,originalLast=cumulative.Ranges[index].End;
                int first=originalFirst,last=originalLast;
                var begin=MobileApeiRateBreakpoints.Find(track.TrackId,first,metadata,config.BoundaryWindow,config.AngularThreshold);
                var end=MobileApeiRateBreakpoints.Find(track.TrackId,last,metadata,config.BoundaryWindow,config.AngularThreshold);
                var geometry=metadata.Geometries[track.TrackId];
                if(begin.IsBreak)
                {
                    int stop=Math.Min(originalLast,begin.Position+config.BoundaryWindow);
                    var yaw=new List<double>();var pitch=new List<double>();
                    for(int i=begin.Position;i<stop;i++){yaw.Add(geometry[i][0]);pitch.Add(geometry[i][1]);}
                    first=begin.Position+MobileApeiRateBreakpoints.Refine(yaw,pitch,config.FlatThreshold);
                }
                if(end.IsBreak)
                {
                    int stop=Math.Max(originalFirst,end.Position-config.BoundaryWindow);
                    var yaw=new List<double>();var pitch=new List<double>();
                    for(int i=end.Position-1;i>=stop;i--){yaw.Add(geometry[i][0]);pitch.Add(geometry[i][1]);}
                    last=end.Position-MobileApeiRateBreakpoints.Refine(yaw,pitch,config.FlatThreshold);
                }
                // The original scores the untrimmed, CENTERED candidate while checking the trimmed length.
                double average=(prefix[originalLast-1]-(originalFirst==0?0:prefix[originalFirst-1]))/(originalLast-originalFirst);
                if(average-config.MinimumAverage<=.000001 || last-first<config.MinimumSamples || last-first>config.MaximumSamples)continue;
                bool free=true;for(int i=first;i<last;i++)if(!unused[i]){free=false;break;}
                if(!free)continue;
                for(int i=first;i<last;i++)unused[i]=false;
                output.Add(new(track.TrackId,average,first,last));
            }
        }
        return output.ToArray();
    }
}
