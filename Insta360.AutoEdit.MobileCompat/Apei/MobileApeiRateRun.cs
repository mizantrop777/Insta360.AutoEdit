namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRateRunResult(MobileApeiRateSelectionResult Forward,
    MobileApeiRateSelectionResult? Reverse,MobileApeiRateIntervalGroup[] ReverseRemainder,
    MobileApeiRateIntervalGroup[] InclusiveGroups);

/// <summary>Current Rate.Run4689c4c, ReverseTrackScores468a91c and MergeReverseIntervals468abb0.
/// Additional reverse trajectories use ID+2; final end indices are inclusive.</summary>
public static class MobileApeiRateRun
{
    public static MobileApeiRateRunResult Run(MobileApeiRateInput input,MobileApeiRateSelectionConfig config,bool useReverse)
    {
        var forward=MobileApeiRateSelection.Select(input,config);
        MobileApeiRateSelectionResult? reverse=null;MobileApeiRateIntervalGroup[] remainder=[];
        if(useReverse)
        {
            reverse=MobileApeiRateSelection.Select(ReverseScores(input),config,true);
            remainder=MergeReverse(forward.Groups,reverse.Groups,checked(3*config.SampleFps));
        }
        var groups=forward.Groups.Concat(remainder.Select(g=>g with { TrackId=checked(g.TrackId+2) }))
            .Select(g=>g with { Ranges=g.Ranges.Select(r=>(r.First,checked(r.Last-1))).ToArray() }).ToArray();
        return new(forward,reverse,remainder,groups);
    }
    public static MobileApeiRateInput ReverseScores(MobileApeiRateInput input)
    {
        var raw=input.RawScores.Select(t=>new MobileApeiRateTrackScores(t.TrackId,
            t.Scores.Select((value,i)=>t.TrackId==-1?-value-unchecked(40*input.Auxiliary[t.TrackId][i]):-value).ToArray())).ToArray();
        double maximum=double.NegativeInfinity,minimum=double.PositiveInfinity;
        foreach(var track in raw)foreach(double value in track.Scores)
        {
            if(!(maximum>=value))maximum=value;
            if(!(value>=minimum))minimum=value;
        }
        return input with { RawScores=raw,Maximum=maximum,Minimum=minimum };
    }
    public static MobileApeiRateIntervalGroup[] MergeReverse(IReadOnlyList<MobileApeiRateIntervalGroup> forward,
        IReadOnlyList<MobileApeiRateIntervalGroup> reverse,int minimum)
    {
        var output=new List<MobileApeiRateIntervalGroup>();
        foreach(var group in reverse)
        {
            var existing=forward.FirstOrDefault(g=>g.TrackId==group.TrackId);
            if(existing is null)continue; // Original skips reverse keys absent from forward output.
            var spans=new List<(int First,int Last)>();
            foreach(var range in group.Ranges)
            {
                var overlaps=existing.Ranges.Where(r=>range.First<r.Last && range.Last>r.First).ToArray();
                if(overlaps.Length==0){spans.Add(range);continue;}
                for(int i=0;i<overlaps.Length;i++)
                {
                    var overlap=overlaps[i];
                    int first=i==0?range.First:Math.Max(range.First,overlaps[i-1].Last);
                    if(overlap.First-first>minimum)spans.Add((first,overlap.First));
                    int last=i+1==overlaps.Length?range.Last:Math.Min(range.Last,overlaps[i+1].First);
                    if(last-overlap.Last>minimum)spans.Add((overlap.Last,last));
                }
            }
            var merged=new List<(int First,int Last)>();
            foreach(var span in spans.OrderBy(r=>r.First).ThenBy(r=>r.Last))
            {
                if(merged.Count>0 && merged[^1].Last>span.First)merged[^1]=(merged[^1].First,Math.Max(merged[^1].Last,span.Last));
                else merged.Add(span);
            }
            output.Add(new(group.TrackId,merged.ToArray()));
        }
        return output.ToArray();
    }
}
