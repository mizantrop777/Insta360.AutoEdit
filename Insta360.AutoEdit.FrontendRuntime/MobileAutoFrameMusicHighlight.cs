namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original2.34.7 FindMusicHighlightByRMS361ab18 and TrackByData361b750.
/// Candidate admission retains only strictly increasing spans above the percentile;
/// winner is the first maximum RMS variance, not maximum energy.</summary>
public static class MobileAutoFrameMusicHighlight
{
    public static (float Start,float End) Find(IReadOnlyList<float> rms,IReadOnlyList<float> times,float duration,float window,float percent=90)
    {
        if(!float.IsFinite(duration)||duration<0||!float.IsFinite(window)||window<=0||!float.IsFinite(percent))throw new ArgumentOutOfRangeException(nameof(window));
        var fallback=(Start:0f,End:MathF.Min(duration,window));
        if(rms.Count==0||times.Count==0)return fallback;
        if(times.Count<2||times.Count!=rms.Count||times[1]<=0)throw new ArgumentException("RMS times must contain a positive sampling step and match RMS values.");
        var sorted=rms.Order().ToArray();int percentile=Math.Clamp((int)((percent/100f)*sorted.Length),0,sorted.Length-1);float threshold=sorted[percentile];
        var high=Enumerable.Range(0,rms.Count).Where(i=>rms[i]>threshold).ToArray();if(high.Length<=1)return fallback;
        int width=(int)(window/times[1]),longest=0,end=0;var candidates=new List<(int Start,int End)>();
        for(int i=0;i<high.Length;i++)
        {
            int start=high[i];
            for(int j=i+1;j<high.Length&&high[j]-start<=width;j++)end=high[j];
            if(end-start>longest){longest=end-start;candidates.Add((start,end));}
        }
        if(candidates.Count==0)return fallback;
        int winner=0;float maximum=Variance(candidates[0]);
        for(int i=1;i<candidates.Count;i++){float score=Variance(candidates[i]);if(maximum<score){maximum=score;winner=i;}}
        float selected=times[Math.Clamp(candidates[winner].Start,0,times.Count-1)],stop=selected+window;
        if(stop>duration){selected=duration-window;stop=duration;}
        return(MathF.Max(0,selected),stop);
        float Variance((int Start,int End) candidate)
        {
            int start=Math.Clamp(candidate.Start,0,rms.Count-1),last=Math.Clamp(candidate.End,0,rms.Count-1),count=last-start+1;
            double sum=0;for(int i=start;i<=last;i++)sum+=rms[i];float mean=(float)sum/count,variance=0;
            for(int i=start;i<=last;i++){float delta=rms[i]-mean;float square=delta*delta;variance=variance+square;}
            return variance/count;
        }
    }
    public static int Track(ReadOnlySpan<float> samples,float window,out (float Start,float End) interval,int rate=22050,int frame=2048,int hop=512)
    {
        interval=default;if(rate<=0||frame<=0||hop<=0)throw new ArgumentOutOfRangeException(nameof(rate));
        if(samples.Length==0)return 200;
        float absolute=0;foreach(float value in samples)absolute=absolute+MathF.Abs(value);
        if((double)(absolute/samples.Length)<.001)return 200;
        var rms=MobileAutoFrameMusicFeatures.Rms(samples,frame,hop);
        var times=MobileAutoFrameMusicFeatures.TimesLike(rms.Length,rate,hop);
        interval=Find(rms,times,(float)samples.Length/rate,window);return 0;
    }
}
