using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original BeatDetector interval and nearest-beat passes (361ddac/361de84).</summary>
public static class MobileAutoFrameMusicBeatSearch
{
    public static int GetSpotsInterval(IReadOnlyList<float> values, float begin, float end, out (int Start,int End) interval)
    {
        interval=default;
        if(values.Count==0 || values[0]>end || values[^1]<begin) return 401;
        int start=0;while(start<values.Count && values[start]<begin) start++;
        if(start==values.Count || values[start]>=end) return 401;
        int stop=start+1;while(stop<values.Count && values[stop]<end) stop++;
        interval=(start,stop);return 0;
    }

    public static bool IsTooClose(IReadOnlyList<float> selected,float candidate,float minimum)
    {
        foreach(float value in selected) if(MathF.Abs(value-candidate)<minimum) return true;
        return false;
    }

    /// <summary>Whole BeatPick361bdcc. RMS slices are read by native but do not influence this version's selection.</summary>
    public static int BeatPick(List<float> output,IReadOnlyList<float> downbeats,IReadOnlyList<float> beats,IReadOnlyList<float> peakTimes,IReadOnlyList<float> peakWeights,IReadOnlyList<float> rmsTimes,IReadOnlyList<float> rms,float begin,float end,int wanted,float minimum=.2f,float radius=.3f)
    {
        if(peakTimes.Count!=peakWeights.Count || rmsTimes.Count!=rms.Count) throw new ArgumentException("Feature vectors have unequal lengths.");
        if(GetSpotsInterval(downbeats,begin,end,out var downInterval)!=0) return 401;
        if(GetSpotsInterval(peakTimes,begin,end,out var peakInterval)!=0) return 401;
        float[] Slice(IReadOnlyList<float> values,(int Start,int End) interval)=>Enumerable.Range(interval.Start,interval.End-interval.Start).Select(i=>values[i]).ToArray();
        var anchors=new List<float>{begin,end};
        SearchBeats(anchors,Slice(downbeats,downInterval),wanted,begin,end,minimum);
        var peaks=new List<float>();int remaining=wanted+1-anchors.Count;
        if(remaining>0) SearchPeaks(peaks,Slice(peakTimes,peakInterval),Slice(peakWeights,peakInterval),anchors,remaining,minimum,radius);
        output.AddRange(anchors);output.AddRange(peaks);remaining=wanted+1-output.Count;
        if(remaining>0)
        {
            if(GetSpotsInterval(beats,begin,end,out var beatInterval)!=0) return 401;
            var available=Slice(beats,beatInterval).Where(v=>!IsTooClose(output,v,minimum)).ToArray();
            if(remaining>=available.Length) output.AddRange(available);
            else
            {
                int stride=(int)MathF.Round((float)available.Length/remaining,MidpointRounding.AwayFromZero);
                for(int i=0,n=0;i<available.Length && n<remaining;i+=stride,n++) output.Add(available[i]);
            }
        }
        output.Sort();return 0;
    }

    public static int SearchPeaks(List<float> output,IReadOnlyList<float> times,IReadOnlyList<float> weights,IReadOnlyList<float> anchors,int wanted,float minimum=.2f,float radius=.3f)
    {
        if(wanted==0) return 0;
        if(anchors.Count<2) throw new ArgumentException("Original SearchPeaks requires two anchors.");
        if(times.Count!=weights.Count) throw new ArgumentException("Peak times and weights must have identical lengths.");
        var gaps=new double[anchors.Count-1];
        for(int i=0;i<gaps.Length;i++) gaps[i]=anchors[i+1]-anchors[i];
        gaps[0]=0;
        foreach(int gap in MobileApeiNativeSort.DescendingIndices(gaps))
        {
            if(wanted==0 || times.Count==0) break;
            float middle=(anchors[gap]+anchors[gap+1])*.5f;
            float begin=MathF.Max(middle-radius,anchors[gap]),end=MathF.Min(middle+radius,anchors[gap+1]);
            if(GetSpotsInterval(times,begin,end,out var interval)!=0) continue;
            double[] scores=Enumerable.Range(interval.Start,interval.End-interval.Start).Select(i=>(double)weights[i]).ToArray();
            foreach(int index in MobileApeiNativeSort.DescendingOrEqualIndices(scores))
            {
                float chosen=times[interval.Start+index];
                if(IsTooClose(anchors,chosen,minimum)) continue;
                output.Add(chosen);wanted--;break;
            }
        }
        return 0;
    }

    public static int SearchBeats(List<float> selected,IReadOnlyList<float> values,int wanted,float begin,float end,float minimum=.2f)
    {
        if(wanted>1)
        {
            float step=(end-begin)/wanted,target=begin;int cursor=0;
            for(int i=0;i<wanted-1;i++)
            {
                target=step+target;
                while(true)
                {
                    while(cursor<values.Count && (values[cursor]<target || IsTooClose(selected,values[cursor],minimum))) cursor++;
                    if(cursor==values.Count) goto Finished;
                    if(cursor!=0) break;
                    // Native repeats this ideal after appending the first source beat.
                    if(minimum<=0) throw new NotSupportedException("Original zero-spacing first-beat loop cannot advance.");
                    selected.Add(values[0]);
                }
                float previous=values[cursor-1],current=values[cursor];
                float chosen=MathF.Abs(previous-target)>=MathF.Abs(current-target)?current:previous;
                if(!IsTooClose(selected,chosen,minimum)) selected.Add(chosen);
            }
        }
        Finished:selected.Sort();return 0;
    }
}
