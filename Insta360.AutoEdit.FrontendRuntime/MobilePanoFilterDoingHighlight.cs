namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterHighlightObservation(bool? Highlight,float Activity,float? ZeroedMotion,float? Motion);
/// <summary>Original DoingHighlight score preparation and interval helpers.
/// Sparse keys remain sparse. Closing intervals include the first below-threshold
/// frame; MergeClose uses the immediately preceding end, even for nested ranges.</summary>
public static class MobilePanoFilterDoingHighlight
{
    public static MobilePanoFilterHighlightObservation Position(MobilePanoMainPosition p,bool acceptedMainRole)
    {
        if(!acceptedMainRole)return new(null,0f,0f,null);
        var labels=MobilePanoFilterClassNames.Parse(p);
        float motion=p.Weights[2],activity=p.Weights[3];
        float factor=MobilePanoFilterGroups.AnyOf("sport_equipment_set",labels)?.7f:.2f;
        float score=MathF.Min(MathF.FusedMultiplyAdd(motion,.8f,activity*factor),10f);
        return new(MobilePanoFilterGroups.AnyOf("all_hl_group",labels),score,null,motion);
    }
    public static float[] Smooth1D(IReadOnlyList<float> values,int window)
    {
        int radius=window%2;var result=new float[values.Count];
        // Production passes3. Other nonnegative windows preserve the original
        // modulo operation rather than treating the argument as a radius.
        if(radius<0)throw new ArgumentOutOfRangeException(nameof(window));
        for(int i=0;i<values.Count;i++)
        {
            int first=Math.Max(0,i-radius),last=Math.Min(values.Count-1,i+radius);float sum=0;
            for(int j=first;j<=last;j++)sum+=values[j];
            result[i]=sum/(last-first+1);
        }
        return result;
    }
    public static IReadOnlyDictionary<int,float> SmoothWeights(IReadOnlyDictionary<int,float> weights)
    {
        var keys=weights.Keys.Order().ToArray();var values=Smooth1D(keys.Select(k=>weights[k]).ToArray(),3);
        return keys.Select((k,i)=>(k,values[i])).ToDictionary(v=>v.k,v=>v.Item2);
    }
    public static IReadOnlyList<(int Start,int End)> Continuous(IReadOnlyDictionary<int,float> weights,float threshold)
    {
        var result=new List<(int,int)>();int? start=null;int last=0;
        foreach(var p in weights.OrderBy(p=>p.Key))
        {
            last=p.Key;
            if((double)p.Value-(double)threshold<=.000001)
            {
                if(start is int s)result.Add((s,p.Key));start=null;
            }
            else start??=p.Key;
        }
        if(start is int tail)result.Add((tail,last));
        return result.AsReadOnly();
    }
    public static IReadOnlyList<(int Start,int End)> DurationFilter(IReadOnlyList<(int Start,int End)> ranges,int fps,float seconds)
        =>Array.AsReadOnly(ranges.Where(r=>(double)((float)unchecked(r.End-r.Start)/fps)-(double)seconds>.000001).ToArray());
    public static IReadOnlyList<(int Start,int End)> Union(IReadOnlyList<(int Start,int End)> ranges)
    {
        var sorted=ranges.OrderBy(r=>r.Start).ToArray();if(sorted.Length==0)return Array.Empty<(int,int)>();
        var output=new List<(int Start,int End)>{sorted[0]};
        foreach(var r in sorted.Skip(1))
        {
            var last=output[^1];
            if(r.Start>last.End)output.Add(r);else output[^1]=(last.Start,Math.Max(last.End,r.End));
        }
        return output.AsReadOnly();
    }
    public static IReadOnlyList<(int Start,int End)> MergeClose(IReadOnlyList<(int Start,int End)> ranges,int fps)
    {
        var sorted=ranges.OrderBy(r=>r.Start).ToArray();if(sorted.Length==0)return Array.Empty<(int,int)>();
        var output=new List<(int,int)>();int start=sorted[0].Start,previousEnd=sorted[0].End;
        foreach(var r in sorted.Skip(1))
        {
            if(unchecked(r.Start-previousEnd)>(int)(float)fps){output.Add((start,previousEnd));start=r.Start;}
            previousEnd=r.End;
        }
        output.Add((start,previousEnd));return output.AsReadOnly();
    }

    public static IReadOnlyList<(int Start,int End)> PersonCoverage(IReadOnlyList<(int Start,int End)> ranges,MobilePanoMainProposal proposal)
    {
        var positions=proposal.Positions;if(positions.Count==0)throw new ArgumentException("Original FilterInters requires positions.",nameof(proposal));
        int first=positions[0].FrameIndex,last=positions[^1].FrameIndex;
        int minimum=(int)MathF.Round((float)proposal.FramesPerSecond+(float)proposal.FramesPerSecond,MidpointRounding.AwayFromZero);
        var output=new List<(int,int)>();
        foreach(var r in ranges)
        {
            if(r.Start>=last||r.End<=first)continue;
            int start=Math.Max(first,r.Start),end=Math.Min(last,r.End);if(unchecked(end-start)<minimum)continue;
            int count=0,persons=0;
            foreach(var p in positions)
            {
                if(p.FrameIndex<start||p.FrameIndex>end)continue;
                count++;if(MobilePanoFilterGroups.AnyOf("person_group",MobilePanoFilterClassNames.Parse(p)))persons++;
            }
            float fraction=count>0?(float)persons/count:0;
            if(.5-(double)fraction<=.000001)output.Add(r);
        }
        return output.AsReadOnly();
    }
    public static (IReadOnlyList<(int Start,int End)> Doing,IReadOnlyList<(int Start,int End)> Highlight,IReadOnlyList<(int Start,int End)> Imu) Result(
        MobilePanoMainProposal proposal,bool acceptedMainRole,bool rawHolder,string activity,
        IReadOnlyList<(int Start,int End)> forwardIntervals,float threshold)
    {
        var scores=new Dictionary<int,float>();var motions=new Dictionary<int,float>();
        foreach(var p in proposal.Positions)
        {
            var observation=Position(p,acceptedMainRole);scores[p.FrameIndex]=observation.Activity;
            if(observation.Motion is float motion)motions[p.FrameIndex]=motion;
        }
        float seconds=activity is "ski" or "sport" or "riding" or "diving"?2f:4f;
        IReadOnlyList<(int Start,int End)> Process(IReadOnlyDictionary<int,float> weights)
        {
            var ranges=DurationFilter(Continuous(SmoothWeights(weights),threshold),proposal.FramesPerSecond,seconds);
            if(rawHolder)ranges=Union(ranges.Concat(forwardIntervals).ToArray());
            return MergeClose(PersonCoverage(ranges,proposal),proposal.FramesPerSecond);
        }
        var imu=rawHolder?MergeClose(PersonCoverage(DurationFilter(forwardIntervals,proposal.FramesPerSecond,seconds),proposal),proposal.FramesPerSecond):Array.Empty<(int,int)>();
        return (Process(scores),Process(motions),imu);
    }

    public static IReadOnlyList<(int Start,int End)> ForwardIntervals(IReadOnlyList<(int Start,int End)> prior,MobilePanoMainProposal? forward)
    {
        if(prior.Count>0)return prior;
        var weights=new Dictionary<int,float>();
        if(forward is not null)foreach(var p in forward.Positions)weights[p.FrameIndex]=p.Weights.TryGetValue(12,out float v)?v:0f;
        return Continuous(weights,0f);
    }
}
