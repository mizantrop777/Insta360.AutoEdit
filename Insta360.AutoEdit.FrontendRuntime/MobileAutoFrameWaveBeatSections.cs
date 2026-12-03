namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameWaveBeatSectionEvents(IReadOnlyList<float> Beats,IReadOnlyList<float> Downbeats);
public sealed record MobileAutoFrameWaveBeatSectionsResult(int Status,IReadOnlyList<float> Beats,IReadOnlyList<float> Downbeats);
/// <summary>Original SectionTracker windows, tail overlap and timestamp merging.
/// Model predictions are an explicit boundary; the production delegate runs MNN.</summary>
public static class MobileAutoFrameWaveBeatSections
{
    public static MobileAutoFrameWaveBeatSectionsResult Track(ReadOnlyMemory<float> samples,int sampleRate,Func<ReadOnlyMemory<float>,MobileAutoFrameWaveBeatSectionEvents> infer,float seconds=30,float initialProgress=0,Action<float>? progress=null,CancellationToken cancellationToken=default)
    {
        if(sampleRate<=0||!float.IsFinite(seconds)||seconds<=0)throw new ArgumentOutOfRangeException(nameof(sampleRate));
        int window=checked((int)MathF.Round(seconds*sampleRate,MidpointRounding.AwayFromZero));if(window<1)throw new ArgumentOutOfRangeException(nameof(seconds));
        var beats=new List<float>();var down=new List<float>();if(samples.Length==0)return new(200,beats.AsReadOnly(),down.AsReadOnly());
        float current=initialProgress;int full=samples.Length/window;float increment=full==0?0:(float)((float)(1f-initialProgress)*.9)/full;
        for(int index=0;index<full;index++)
        {
            cancellationToken.ThrowIfCancellationRequested();int start=index*window;var result=infer(samples.Slice(start,window));cancellationToken.ThrowIfCancellationRequested();float offset=(float)start/sampleRate;
            foreach(float time in result.Beats)beats.Add(offset+time);foreach(float time in result.Downbeats)down.Add(offset+time);
            current=Math.Min(1,current+increment);progress?.Invoke(current);
        }
        if(samples.Length%window!=0)
        {
            int start=Math.Max(0,samples.Length-window);cancellationToken.ThrowIfCancellationRequested();var result=infer(samples[start..]);cancellationToken.ThrowIfCancellationRequested();float offset=(float)start/sampleRate,beatLimit=beats.Count==0?-1:beats[^1],downLimit=down.Count==0?-1:down[^1];
            foreach(float time in result.Beats){float absolute=offset+time;if(absolute>beatLimit)beats.Add(absolute);}
            foreach(float time in result.Downbeats){float absolute=offset+time;if(absolute>downLimit)down.Add(absolute);}
        }
        return new(0,beats.AsReadOnly(),down.AsReadOnly());
    }
}
