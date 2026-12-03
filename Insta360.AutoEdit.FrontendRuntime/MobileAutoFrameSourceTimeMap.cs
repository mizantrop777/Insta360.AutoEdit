using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Constant-factor intervals from AutoFrame timescaleConfigs. Each stored
/// factor multiplies source duration; it is the reciprocal of playback speed.</summary>
public static class MobileAutoFrameSourceTimeMap
{
    public static double MapConstant(double start,double end,double factor,double elapsedMilliseconds)
    {
        if(!double.IsFinite(start)||!double.IsFinite(end)||end<=start||!double.IsFinite(factor)||factor<=0||!double.IsFinite(elapsedMilliseconds)||elapsedMilliseconds<-.00001||elapsedMilliseconds-(end-start)*factor>.00001)throw new ArgumentException("Invalid source-time mapping interval.");
        return start+elapsedMilliseconds/factor;
    }
    /// <summary>PwFileClip.Build extends the first/last constant speed segment by half the
    /// neighbouring transition in media time. Nominal clip duration remains unchanged.</summary>
    public static double MapExtended(MobileAutoFrameTimelineClip clip,double elapsedSeconds,double startTransitionSeconds,double endTransitionSeconds)
    {
        if(!double.IsFinite(elapsedSeconds)||elapsedSeconds < -startTransitionSeconds/2-1e-9||elapsedSeconds>clip.DurationSeconds+endTransitionSeconds/2+1e-9)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        if(elapsedSeconds<0)return clip.Shot.SourceStartMilliseconds+elapsedSeconds*1000/clip.TimeScales[0].DurationFactor;
        if(elapsedSeconds>clip.DurationSeconds)return clip.Shot.SourceEndMilliseconds+(elapsedSeconds-clip.DurationSeconds)*1000/clip.TimeScales[^1].DurationFactor;
        return Map(clip,elapsedSeconds);
    }
    public static double Map(MobileAutoFrameTimelineClip clip,double elapsedSeconds)
    {
        if(!double.IsFinite(elapsedSeconds)||elapsedSeconds<0||elapsedSeconds>clip.DurationSeconds)throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        double start=clip.Shot.SourceStartMilliseconds,span=clip.Shot.SourceEndMilliseconds-start,remaining=elapsedSeconds*1000;
        foreach(var scale in clip.TimeScales)
        {
            double a=Math.FusedMultiplyAdd(span,scale.StartRatio,start),b=Math.FusedMultiplyAdd(span,scale.EndRatio,start),duration=(b-a)*scale.DurationFactor;
            if(remaining<=duration)return MapConstant(a,b,scale.DurationFactor,remaining);
            remaining-=duration;
        }
        // Stored render duration is a float; its rounding may extend past the double map.
        return clip.Shot.SourceEndMilliseconds;
    }
}
