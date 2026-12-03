namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>ViewGraph section tuple: trajectory ID, score and half-open sample-index interval.</summary>
public sealed record MobileApeiTrajectorySection(int TrackId, double Score, int First, int Last);

/// <summary>2.34.7 MergeTrackSections45c9e60 and TrajSectionAsteroidRatio45c81a8.</summary>
public static class MobileApeiViewGraphSectionMerge
{
    public static MobileApeiTrajectorySection[] Merge(IReadOnlyList<MobileApeiTrajectorySection> sections,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        int maximumGap, int maximumTotalSpan, double maximumScoreDelta)
    {
        ArgumentNullException.ThrowIfNull(sections);ArgumentNullException.ThrowIfNull(tracks);
        var ranks=sections.Select(v=>(v.TrackId,v.First)).Distinct().Order()
            .Select((key,index)=>(key,index)).ToDictionary(v=>v.key,v=>v.index);
        var result=MobileApeiNativeSort.DescendingIndices(sections.Select(v=>-(double)ranks[(v.TrackId,v.First)]).ToArray())
            .Select(i=>sections[i]).ToList();
        // Native walks backwards: the next comparison sees a previously merged interval.
        for(int i=result.Count-1;i>=1;i--)
        {
            var current=result[i];var previous=result[i-1];
            if(AsteroidRatio(tracks[current.TrackId],current.First,current.Last)>0)continue;
            if(current.TrackId!=previous.TrackId || current.First-previous.Last>maximumGap ||
                !(Math.Abs(current.Score-previous.Score)<=maximumScoreDelta) || current.Last-previous.First>maximumTotalSpan)continue;
            int previousSpan=previous.Last-previous.First,currentSpan=current.Last-current.First;
            // Original45c9f94 multiplies the previous term, then45c9fa8 uses FMADD for the current term.
            double value=Math.FusedMultiplyAdd(current.Score,currentSpan,previous.Score*previousSpan)/(currentSpan+previousSpan);
            result[i-1]=previous with { Score=value,Last=current.Last };result.RemoveAt(i);
        }
        return result.ToArray();
    }
    public static double AsteroidRatio(IReadOnlyList<MobileApeiSmoothView> views,int first,int last)
    {
        ArgumentNullException.ThrowIfNull(views);
        if(last<=first)return 0;
        if(first<0 || last>views.Count)throw new ArgumentOutOfRangeException(nameof(first));
        int count=0;for(int i=first;i<last;i++)if(views[i].IsAsteroid)count++;
        return count==0 ? 0 : (double)((float)count/(last-first));
    }
}

