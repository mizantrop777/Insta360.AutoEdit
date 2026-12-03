namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiAlternateTrackResult(IReadOnlyDictionary<int,int> FrameTracks,int First,int Last);

/// <summary>Current ViewGraph::FindBestTrack1 (45d6124), with explicit graph sample positions.
/// Assignment values define consecutive groups; they are not a free/occupied boolean mask.</summary>
public static class MobileApeiViewGraphAlternateTracks
{
    public static MobileApeiAlternateTrackResult FindBest(
        IReadOnlyList<int> frameIds,IReadOnlyList<int> assignments,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> referenceFrames,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        IReadOnlyList<int> trackIds,IReadOnlyDictionary<int,IReadOnlyList<double>> scores,
        int first,int last,int minimumSamples,int angularThreshold,
        IReadOnlyDictionary<int,int>? existingFrameTracks=null)
    {
        ArgumentNullException.ThrowIfNull(frameIds);ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(referenceFrames);ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(trackIds);ArgumentNullException.ThrowIfNull(scores);
        if(first<0 || last<first || last>assignments.Count || last>frameIds.Count)throw new ArgumentOutOfRangeException(nameof(first));
        var output=existingFrameTracks?.ToDictionary(p=>p.Key,p=>p.Value)??new Dictionary<int,int>();
        int outputFirst=last,outputLast=first;
        for(int begin=first;begin<last;)
        {
            int end=begin+1;while(end<last && assignments[end]==assignments[begin])end++;
            int length=end-begin;
            if(length>=minimumSamples)
            {
                var reference=new double[length][];
                for(int i=begin;i<end;i++)reference[i-begin]=MobileApeiViewGraphRotation.FromView(referenceFrames[frameIds[i]][0].Sfovs);
                int best=-1;double bestScore=-1.0;
                var partial=new List<(int Id,int Ordinary)>();var close=new List<(int Id,double Score)>();
                foreach(int id in trackIds)
                {
                    var candidate=tracks[id];int asteroid=0;
                    for(int i=begin;i<end;i++)if(candidate[i].IsAsteroid)asteroid++;
                    if(asteroid!=0){partial.Add((id,length-asteroid));continue;}
                    double angleSum=0,scoreSum=0;
                    for(int i=begin;i<end;i++)
                    {
                        double angle=MobileApeiViewGraphRotation.RelativeAngle(MobileApeiViewGraphRotation.FromView(candidate[i].Sfovs),reference[i-begin]);
                        angleSum=angleSum+angle*180.0/Math.PI;scoreSum=scoreSum+scores[id][i];
                    }
                    double average=scoreSum/length;
                    if(angleSum/length>=angularThreshold)
                    {
                        if(average>bestScore){bestScore=average;best=id;}
                    }
                    else close.Add((id,average));
                }
                if(best>=0)Accept(best,begin,end);
                else
                {
                    var partialOrder=MobileApeiNativeSort.DescendingIndices(partial.Select(p=>(double)p.Ordinary).ToArray());
                    if(partialOrder.Length>0 && partial[partialOrder[0]].Ordinary>minimumSamples)
                    {
                        int id=partial[partialOrder[0]].Id;
                        var mask=tracks[id].Select(v=>v.IsAsteroid?0:1).ToArray();
                        foreach(var range in MobileApeiViewGraphOccupancy.FindContinuousPositions(mask,begin,end,minimumSamples))
                            Accept(id,range.Start,range.End);
                    }
                    else if(close.Count>0)
                    {
                        int index=MobileApeiNativeSort.DescendingIndices(close.Select(p=>p.Score).ToArray())[0];
                        Accept(close[index].Id,begin,end);
                    }
                }
            }
            begin=end;
        }
        return new(output,outputFirst,outputLast);
        void Accept(int id,int start,int end)
        {
            for(int i=start;i<end;i++)output[frameIds[i]]=id;
            outputFirst=Math.Min(outputFirst,start);outputLast=Math.Max(outputLast,end);
        }
    }
}
