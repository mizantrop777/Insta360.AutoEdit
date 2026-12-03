using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiOneShotTemporalResult(MobileApeiTemporalPreparationResult Prepared,
    MobileApeiSotFrame[] AllFrames,MobileApeiSotFrame[] PreferredFrames,MobileApeiSotTrack[] SeedTracks,
    MobileApeiSmoothTrack[] Tracks);

/// <summary>Current OneShot input→GetBigboom→TrackBigboom→MultiSot chain.
/// ViewGraph, final smoothing, aspect aggregation and FilterRes conversion remain subsequent stages.</summary>
public static class MobileApeiOneShotTemporalPipeline
{
    public static MobileApeiOneShotTemporalResult Build(ApeiFrontEndResult frontEnd,int totalFrames,
        bool portrait,string nativeVersionKey,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(frontEnd);
        var info=frontEnd.VideoInfo ?? throw new ArgumentException("Missing video metadata.",nameof(frontEnd));
        if(totalFrames<=0 || info.VideoFps<=0 || info.SampleFps<=0)throw new ArgumentOutOfRangeException(nameof(totalFrames));
        var prepared=MobileApeiTemporalPreparation.PrepareOneShotMore(frontEnd,portrait,nativeVersionKey,cancellationToken);
        var temporal=MobileApeiTrackPostprocessor.Build(prepared,info.VideoFps,info.SampleFps,
            (double)totalFrames/info.VideoFps,cancellationToken);
        var frameMap=prepared.Frames.ToDictionary(f=>f.FrameIndex);
        var seeds=temporal.Select(t=>new MobileApeiSotTrack(t.Id,t.Views.Select(v=>{
            int detectionIndex=Array.IndexOf(frameMap[v.FrameIndex].OriginalSlots,v.OriginalSlot);
            if(detectionIndex<0)throw new InvalidOperationException("Temporal view lost its selected slot.");
            return new MobileApeiSotView(v.FrameIndex,t.Id,detectionIndex,
                MobileApeiFovByteTracker.GetTrackKind(v.AttributeIndices),v.Score,v.ViewScore,v.IsAsteroid,
                (double[])v.Sfovs.Clone(),(int[])v.AttributeIndices.Clone(),(double[])v.Attributes.Clone(),NativeLabel:"mot");
        }).ToArray())).ToArray();
        var all=frontEnd.ResultMap.Entries.OrderBy(e=>e.Key).Select(entry=>{
            cancellationToken.ThrowIfCancellationRequested();var rows=entry.Value.ToArray();
            var slots=MobileApeiAspectScreening.Select(rows,portrait ? [8] : [1,2,16]);
            return new MobileApeiSotFrame(entry.Key,slots.Select(s=>Raw(rows[s.OriginalIndex],false)).ToArray());
        }).ToArray();
        var preferred=prepared.Frames.Select(f=>new MobileApeiSotFrame(f.FrameIndex,
            f.Candidates.Select((row,i)=>Raw(row,f.Views[i].NativeFlag128)).ToArray())).ToArray();
        var profile=MobileApeiOneShotStageProfiles.Create(nativeVersionKey,portrait,0);
        var tracker=new MobileApeiFovByteTracker(info.VideoFps,prepared.TrackerConfig);
        var tracks=MobileApeiMultiSot.Build(tracker,all,preferred,seeds,portrait,
            profile.Sot with { VideoFps=info.VideoFps },cancellationToken);
        return new(prepared,all,preferred,seeds,tracks);
    }
    private static MobileApeiSotView Raw(ApeiModelResult model,bool asteroid)
    {
        var attributes=MobileApeiOneShotCandidatePreprocessor.PrepareAttributes(model);
        // Model→Bigboom does not assign per-view frame/track/detection/kind fields.
        // The outer map key is the source frame. MOT/TrackResultToFrame1 assign view metadata later.
        return new(0,0,0,0,model.Scores,model.ViewScores,asteroid,model.Sfovs.ToArray(),attributes.Indices,attributes.Values);
    }
}
