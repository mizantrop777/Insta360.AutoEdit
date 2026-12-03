using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiMultiSmoothingResult(MobileApeiSmoothTrack[] Tracks,
    MobileApeiRateIntervalGroup[] Groups,double Similarity,MobileApeiSmoothingParameters Parameters);

/// <summary>Current MultiSmoothForTracks467400c orchestration. This result is not
/// the final OneShot/APEI protobuf and still requires its downstream caller.</summary>
public static class MobileApeiMultiTracksSmoothing
{
    public static MobileApeiMultiSmoothingResult Process(IReadOnlyList<MobileApeiSmoothTrack> tracks,
        IReadOnlyList<MobileApeiRateIntervalGroup> groups,double similarity,int sampleFps,int maximumFrame,
        int paddingFrames,string direction,bool portrait,bool secondPass,int taskType,
        MobileApeiSmoothingParameters parameters,string mode,bool preprocessAndRerate,
        Action<int>? progress=null,int progressStart=0,int progressLength=100)
    {
        var result=tracks.Select(t=>new MobileApeiSmoothTrack(t.Id,t.Views.Select(Clone).ToArray())).ToArray();
        for(int i=0;i<result.Length;i++)if(result[i].Id is 0 or -1)
            result[i]=result[i] with { Views=Prepare(result[i].Views,maximumFrame) };
        progress?.Invoke(progressStart+progressLength/5);
        if(preprocessAndRerate)
            result=MobileApeiTrajectoryPreprocessor.Process(result,new(2,.1,40),3,maximumFrame,sampleFps);
        var internalParameters=MobileApeiSmoothingProfiles.Apply(MobileApeiSmoothingProfiles.CreateDefaults(),mode,0,portrait,false,true);
        progress?.Invoke(progressStart+progressLength/4);
        for(int i=0;i<result.Length;i++)
        {
            if(result[i].Views.Length==0)continue;
            if(result[i].Id==0)
            {
                var zero=MobileApeiZeroTrajectorySmoothing.SmoothPrepared(result[i].Views,paddingFrames,direction,secondPass,parameters,!portrait);
                result[i]=result[i] with { Views=zero.Views };parameters=zero.Parameters;
                progress?.Invoke(progressStart+2*progressLength/5);
            }
            else if(result[i].Id==-1)
                result[i]=result[i] with { Views=MobileApeiPrimaryTrajectorySmoothing.Process(result,i,maximumFrame,paddingFrames,mode,portrait,secondPass,internalParameters,progress,progressStart,progressLength) };
        }
        var outputGroups=groups.Select(g=>g with { Ranges=g.Ranges.ToArray() }).ToArray();
        if(preprocessAndRerate)
        {
            int step=MobilePanoViewTransformer.OriginalRound((float)(sampleFps*.5));
            var evaluated=MobileApeiTrajectorySimilarity.Evaluate(result,step,.8);result=evaluated.Tracks;similarity=evaluated.Similarity;
            for(int i=0;i<result.Length;i++)if(result[i].Id is not (0 or -1))
                result[i]=result[i] with { Views=MobileApeiTrajectorySmoothing.SmoothWithBak(Prepare(result[i].Views,maximumFrame),internalParameters.Fov,internalParameters.Euler.ToBak(),!portrait) };
            var input=MobileApeiRateInputPreparation.Prepare(result.Select(t=>new KeyValuePair<int,IReadOnlyList<MobileApeiSmoothView>>(t.Id,t.Views)).ToArray(),sampleFps);
            outputGroups=MobileApeiRateRun.Run(input,new(sampleFps),(taskType&255)!=0).InclusiveGroups;
        }
        result=result.Where(t=>t.Id is 0 or -1).ToArray();
        return new(result,outputGroups,similarity,parameters);
    }
    private static MobileApeiSmoothView[] Prepare(IReadOnlyList<MobileApeiSmoothView> views,int maximumFrame)=>
        MobileApeiAsteroidPostProcess.Process(MobileApeiTrajectoryPostProcess.Process(views,"fov","quat",maximumFrame));
    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view)=>view with
        { Sfovs=(double[])view.Sfovs.Clone(),AttributeIndices=(int[])view.AttributeIndices.Clone() };
}
