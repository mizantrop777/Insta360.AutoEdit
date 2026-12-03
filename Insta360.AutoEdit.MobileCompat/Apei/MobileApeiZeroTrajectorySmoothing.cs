namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiDetectionRun(int DetectionIndex,int First,int Last);
public sealed record MobileApeiZeroSmoothingResult(MobileApeiSmoothView[] Views,MobileApeiSmoothingParameters Parameters);

/// <summary>Detection-index runs and id=0 branch of MultiSmoothForTracks467400c.
/// Last is exclusive; direction "both" includes left context. Other strings do not.</summary>
public static class MobileApeiZeroTrajectorySmoothing
{
    public static MobileApeiDetectionRun[] Runs(IReadOnlyList<MobileApeiSmoothView> views)
    {
        var result=new List<MobileApeiDetectionRun>();
        for(int first=0;first<views.Count;)
        {
            int last=first+1;while(last<views.Count && views[last].DetectionIndex==views[first].DetectionIndex)last++;
            result.Add(new(views[first].DetectionIndex,first,last));first=last;
        }
        return result.ToArray();
    }
    public static MobileApeiZeroSmoothingResult Process(IReadOnlyList<MobileApeiSmoothView> views,
        int maximumFrame,int paddingFrames,string direction,bool secondPass,MobileApeiSmoothingParameters parameters,bool wide=false)
    {
        var result=MobileApeiAsteroidPostProcess.Process(MobileApeiTrajectoryPostProcess.Process(views,"fov","quat",maximumFrame));
        return SmoothPrepared(result,paddingFrames,direction,secondPass,parameters,wide);
    }
    internal static MobileApeiZeroSmoothingResult SmoothPrepared(MobileApeiSmoothView[] result,
        int paddingFrames,string direction,bool secondPass,MobileApeiSmoothingParameters parameters,bool wide)
    {
        var runs=Runs(result);
        foreach(var run in runs)
        {
            int left=direction=="both"?Math.Max(0,run.First-paddingFrames):run.First;
            int right=Math.Min(result.Length,checked(run.Last+paddingFrames));
            var region=result.Skip(left).Take(right-left).ToArray();
            var smoothed=MobileApeiTrajectorySmoothing.Smooth(region,parameters.Fov,parameters.Euler.Core,wide);
            int offset=Math.Min(run.First,paddingFrames),length=Math.Min(smoothed.Length-offset,run.Last-run.First);
            // Native keeps this offset even for a direction without left context.
            for(int i=0;i<length;i++)result[run.First+i]=smoothed[offset+i];
        }
        if(secondPass && runs.Length>=2)
        {
            parameters=parameters with { Fov=parameters.Fov with { Window=parameters.Fov.Window/2 },
                Euler=parameters.Euler with { Core=parameters.Euler.Core with { Window=parameters.Euler.Core.Window/2,RequireStationaryEndpoint=true } } };
            result=MobileApeiTrajectorySmoothing.Smooth(result,parameters.Fov,parameters.Euler.Core,wide);
        }
        return new(result,parameters);
    }
}
