using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameMusicBeatRequest(int Count,float Start,float End,float MinimumDuration);
public sealed record MobileAutoFrameMusicBeatTemplate(float Start,float End,float LoopTimes,IReadOnlyList<float> Beats,IReadOnlyList<float> SourceBeats,IReadOnlyList<float> SourceDownbeats);
/// <summary>BeatCutter's original generator request and type-dependent beat consolidation.</summary>
public static class MobileAutoFrameMusicBeatCutter
{
    public static int CreateRequest(IReadOnlyList<float> durations,IReadOnlyList<int> types,float start,out MobileAutoFrameMusicBeatRequest? request)
    {
        request=null;if(durations.Count!=types.Count)throw new ArgumentException("Shot durations/types differ.");
        if(durations.Count==0)return 430;
        float total=0;int count=durations.Count;for(int i=0;i<durations.Count;i++){total=total+durations[i];if(types[i]!=0)count++;}
        if(MathF.Abs(total)<.000001d)return 430;
        float length=total*.75f,minimum=length/durations.Count,end=length+start;
        if(start<0){start=-1;end=-1;}
        request=new(count,start,end,minimum);return 0;
    }
    public static float[] Consolidate(IReadOnlyList<float> beats,IReadOnlyList<int> types)
    {
        var output=new List<float>();if(beats.Count>0)output.Add(beats[0]);int index=0;
        foreach(int type in types){index+=type==0?1:2;if(index<beats.Count)output.Add(beats[index]);}
        return output.ToArray();
    }
    public static MobileAutoFrameMusicBeatTemplate Select(MobileAutoFrameTransitionPlan plan,MobileAutoFrameMusicFeatureSet features,MobileAutoFrameWaveBeatSectionsResult rhythm,int sampleCount,int rate=22050,float start=0,float[]? samples=null)
    {
        var types=plan.Shots.Select(s=>s.Shot.ShotType).ToArray();
        var durations=plan.Shots.Select(s=>Duration(s.Animation)).ToArray();
        int status=CreateRequest(durations,types,start,out var request);
        if(status!=0 || request is null)throw new InvalidDataException($"BeatCutter returned {status}.");
        float begin=request.Start,end=MathF.Min(request.End,(float)sampleCount/rate);
        if(begin<0)
        {
            if(samples is null||samples.Length!=sampleCount)throw new ArgumentException("Automatic music interval requires the original prepared PCM samples.",nameof(samples));
            int highlightStatus=MobileAutoFrameMusicHighlight.Track(samples,request.Count*request.MinimumDuration,out var highlight,rate);
            if(highlightStatus!=0)throw new InvalidDataException($"Music highlight tracker returned {highlightStatus}.");
            begin=highlight.Start;end=highlight.End;
        }
        if(begin>=end)throw new InvalidDataException("Music interval is empty (406).");
        var selected=new List<float>();status=MobileAutoFrameMusicBeatSearch.BeatPick(selected,rhythm.Downbeats,rhythm.Beats,features.PeakTimes,features.PeakWeights,features.RmsTimes,features.Rms,begin,end,request.Count);
        if(status!=0)throw new InvalidDataException($"BeatPick returned {status}.");
        return new(begin,end,1,Consolidate(selected,types),rhythm.Beats,rhythm.Downbeats);
    }
    private static float Duration(JToken animation)
    {
        var map=animation.Required("timescaleConfigs").ArrayItems().Select(v=>new MobileAutoFrameTimeScale(v.Required("startTimeRatio").SingleValue(),v.Required("endTimeRatio").SingleValue(),v.Required("factor").SingleValue())).ToArray();
        return MobileAutoFrameTiming.CalculateDurationSeconds(animation.Required("startTime").SingleValue(),animation.Required("endTime").SingleValue(),map);
    }
}
