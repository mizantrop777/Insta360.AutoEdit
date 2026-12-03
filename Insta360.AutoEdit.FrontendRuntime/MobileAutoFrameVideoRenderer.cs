using Insta360.AutoEdit.MobileCompat.Templates;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;
public readonly record struct MobileAutoFrameRenderProgress(int CompletedFrames,int TotalFrames,int ClipIndex);
/// <summary>Desktop video track renderer over the accepted ERP provider and original
/// camera geometry. Audio, alpha effects and downloaded templates are separate stages.
/// Output cadence/nearest source-frame selection are explicit desktop policies.</summary>
public static class MobileAutoFrameVideoRenderer
{
    public static Task RenderVideoOnlyAsync(MobileAutoFrameTimeline timeline,Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,string outputPath,int width,int height,MediaSdkOptions options,
        IProgress<MobileAutoFrameRenderProgress>? progress=null,CancellationToken cancellationToken=default,
        Func<string,int,int,int,long,IVideoFrameWriter>? writerFactory=null,IReadOnlyList<MeisheStreamTransition>? transitions=null,MobileMeisheExtraVideo? startVideo=null,long? bitRate=null,bool colorPlus=false,bool highQuality=false,int previewPanoramaWidth=1280) =>
        Task.Run(() => RenderVideoOnlyCore(timeline,bundle,calibration,outputPath,width,height,options,progress,cancellationToken,writerFactory,transitions,startVideo,bitRate,colorPlus,highQuality,previewPanoramaWidth),cancellationToken);

    // Media Foundation's H.264 encoder requires MTA. Keep open/write/finish on one
    // worker thread; starting the async method on Avalonia's STA UI thread fails.
    private static void RenderVideoOnlyCore(MobileAutoFrameTimeline timeline,Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,string outputPath,int width,int height,MediaSdkOptions options,
        IProgress<MobileAutoFrameRenderProgress>? progress,CancellationToken cancellationToken,
        Func<string,int,int,int,long,IVideoFrameWriter>? writerFactory,IReadOnlyList<MeisheStreamTransition>? transitions,MobileMeisheExtraVideo? startVideo,long? bitRate,bool colorPlus,bool highQuality,int previewPanoramaWidth)
    {
        // Original GenerateFilmRunnable initializes CameraAnimation from UniTrans for both
        // ordinary and APEI shots; original JNI and122APEI camera/object controls match.
        if(timeline.Clips.Count==0)throw new InvalidDataException("The AutoFrame timeline is empty.");
        if(width<=0||height<=0||width%2!=0||height%2!=0)throw new ArgumentException("Video dimensions must be positive and even.");
        if(bitRate is <=0)throw new ArgumentOutOfRangeException(nameof(bitRate));
        long outputBitRate=bitRate??Math.Max(2000000,(long)width*height*6);
        using var source=NativeMediaFile.Open(bundle.OriginalPaths[0]);double fps=source.Info.FrameRate;
        if(!double.IsFinite(fps)||fps<1)throw new InvalidDataException("Source frame rate is unavailable.");
        // Export renders the original sphere at source detail. Default adapter calls
        // retain1280x640; the UI requests3840x1920 for HD previews. AI is separate.
        // Dual X3 originals are square lens images.
        if(previewPanoramaWidth<1280||previewPanoramaWidth>8192||previewPanoramaWidth%8!=0)throw new ArgumentOutOfRangeException(nameof(previewPanoramaWidth));
        int originalSphereWidth=Math.Clamp(source.Info.Width*2/8*8,2560,8192);
        int panoramaWidth=highQuality?originalSphereWidth:Math.Min(previewPanoramaWidth,originalSphereWidth);
        int panoramaHeight=panoramaWidth/2;
        var preparation=panoramaWidth>1280?MediaSdkFramePreparation.ExportOriginals:MediaSdkFramePreparation.AcceptedMobileOriginals;
        int batchSize=panoramaWidth>1280?Math.Clamp((int)(256L*1024*1024/((long)panoramaWidth*panoramaHeight)),1,32):32;
        const int outputFps=30;int total=checked((int)Math.Ceiling(timeline.DurationSeconds*outputFps));
        int introFrames=startVideo is null?0:checked((int)Math.Round(startVideo.DurationSeconds*outputFps));
        int fullTotal=checked(total+introFrames);
        var frames=new List<(MobileAutoFrameTimelineClip Clip,double SourceTime,long Frame,MobileAutoFrameTimelineClip? NextClip,double NextTime,long? NextFrame)>(total);
        for(int i=0;i<total;i++)
        {
            double t=i/(double)outputFps;
            var active=(transitions??[]).Where(v=>v.IncludesFrame(i+introFrames,outputFps)).ToArray();
            if(active.Length>1)throw new InvalidDataException("Overlapping transitions require more than two source frames.");
            MobileAutoFrameTimelineClip clip;MobileAutoFrameTimelineClip? next=null;double sourceTime,nextTime=0;
            if(active.Length==1&&active[0].ClipIndex>=0)
            {
                var transition=active[0];int boundary=transition.ClipIndex;
                if(boundary<0||boundary>=timeline.Clips.Count-1)throw new InvalidDataException("Transition refers to a missing clip boundary.");
                clip=timeline.Clips[boundary];next=timeline.Clips[boundary+1];double duration=transition.DurationMilliseconds/1000d;
                sourceTime=MobileAutoFrameSourceTimeMap.MapExtended(clip,t-clip.TimelineStartSeconds,0,duration);
                nextTime=MobileAutoFrameSourceTimeMap.MapExtended(next,t-next.TimelineStartSeconds,duration,0);
            }
            else
            {
                clip=timeline.FindClip(t)??throw new InvalidDataException("Output frame is outside the final timeline.");
                sourceTime=active.Length==1?MobileAutoFrameSourceTimeMap.MapExtended(clip,t-clip.TimelineStartSeconds,active[0].DurationMilliseconds/1000d,0):MobileAutoFrameSourceTimeMap.Map(clip,t-clip.TimelineStartSeconds);
            }
            long Frame(double time)
            {
                if(time<0||time>=source.Info.Duration.TotalMilliseconds)throw new InvalidDataException("Montage scene exceeds the selected source recording.");
                return checked((long)Math.Round(time/1000*fps,MidpointRounding.AwayFromZero));
            }
            frames.Add((clip,sourceTime,Frame(sourceTime),next,nextTime,next is null?null:Frame(nextTime)));
        }
        string full=Path.GetFullPath(outputPath);Directory.CreateDirectory(Path.GetDirectoryName(full)!);string partial=full+"."+Guid.NewGuid().ToString("N")+".partial.mp4";
        try
        {
            using(var writer=writerFactory is null
                ? new NativeVideoWriter(partial,width,height,outputFps,outputBitRate)
                : writerFactory(partial,width,height,outputFps,outputBitRate))
            {
                using var intro=startVideo is null?null:NativeMediaFile.Open(startVideo.Path);
                byte[] IntroFrame(double seconds)
                {
                    // Desktop output cadence: hold the last decoded intro frame beyond
                    // its media end during a transition; do not seek past decoder EOF.
                    double last=(introFrames-1)/(double)outputFps;
                    return intro!.ReadRgb24Fit(TimeSpan.FromSeconds(Math.Clamp(seconds,0,last)),width,height);
                }
                if(startVideo is not null)
                {
                    var introPairs=Enumerable.Range(0,introFrames).Select(i=>(Frame:i,Transition:(transitions??[]).SingleOrDefault(t=>t.ClipIndex==-1&&t.IncludesFrame(i,outputFps))))
                        .Where(v=>v.Transition is not null).Select(v=>
                        {
                            double time=MobileAutoFrameSourceTimeMap.MapExtended(timeline.Clips[0],v.Frame/(double)outputFps-startVideo.DurationSeconds,v.Transition!.DurationMilliseconds/1000d,0);
                            return(Frame:v.Frame,Time:time,SourceFrame:checked((long)Math.Round(time/1000*fps,MidpointRounding.AwayFromZero)));
                        }).ToDictionary(v=>v.Frame);
                    for(int introStart=0;introStart<introFrames;introStart+=batchSize)
                    {
                    int introEnd=Math.Min(introStart+batchSize,introFrames);
                    var incomingIndices=introPairs.Where(v=>v.Key>=introStart&&v.Key<introEnd).Select(v=>v.Value.SourceFrame).Distinct().Order().ToArray();
                    using var incoming=incomingIndices.Length==0?null:MediaSdkFrameBatch.ExportAsync(bundle,incomingIndices,panoramaWidth,panoramaHeight,calibration,options,cancellationToken,preparation,colorPlus:colorPlus).GetAwaiter().GetResult();
                    for(int i=introStart;i<introEnd;i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        byte[] pixels=IntroFrame(i/(double)outputFps);
                        if(introPairs.TryGetValue(i,out var pair))
                        {
                            if(writer is not IDualVideoFrameWriter dual)throw new InvalidOperationException("Intro transition requires a dual-input writer.");
                            var panorama=incoming!.ReadAsync(pair.SourceFrame,cancellationToken).GetAwaiter().GetResult();
                            var image=MobileAutoFrameRgbProjector.Project(panorama,timeline.Clips[0].EvaluateSourceCameraAndObject(pair.Time),width,height,cancellationToken);
                            dual.WriteRgb24Pair(pixels,image.Pixels);
                        }
                        else writer.WriteRgb24(pixels);
                        progress?.Report(new(i+1,fullTotal,-1));
                    }
                    }
                }
                for(int start=0;start<frames.Count;start+=batchSize)
                {
                    cancellationToken.ThrowIfCancellationRequested();var items=frames.Skip(start).Take(batchSize).ToArray();long[] indices=items.SelectMany(v=>v.NextFrame is {} second?new[]{v.Frame,second}:new[]{v.Frame}).Distinct().Order().ToArray();
                    using var batch=MediaSdkFrameBatch.ExportAsync(bundle,indices,panoramaWidth,panoramaHeight,calibration,options,cancellationToken,preparation,colorPlus:colorPlus).GetAwaiter().GetResult();
                    for(int i=0;i<items.Length;i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();var item=items[i];var panorama=batch.ReadAsync(item.Frame,cancellationToken).GetAwaiter().GetResult();
                        var camera=item.Clip.EvaluateSourceCameraAndObject(item.SourceTime);
                        var image=MobileAutoFrameRgbProjector.Project(panorama,camera,width,height,cancellationToken);
                        if(item.NextClip is not null&&item.NextFrame is {} secondFrame)
                        {
                            if(writer is not IDualVideoFrameWriter dual)throw new InvalidOperationException("Transition renderer requires a dual-input video writer.");
                            var secondPanorama=batch.ReadAsync(secondFrame,cancellationToken).GetAwaiter().GetResult();
                            var secondCamera=item.NextClip.EvaluateSourceCameraAndObject(item.NextTime);
                            var secondImage=MobileAutoFrameRgbProjector.Project(secondPanorama,secondCamera,width,height,cancellationToken);
                            dual.WriteRgb24Pair(image.Pixels,secondImage.Pixels);
                        }
                        else if((transitions??[]).Any(t=>t.ClipIndex==-1&&t.IncludesFrame(introFrames+start+i,outputFps)))
                        {
                            if(writer is not IDualVideoFrameWriter dual)throw new InvalidOperationException("Intro transition requires a dual-input writer.");
                            dual.WriteRgb24Pair(IntroFrame((introFrames+start+i)/(double)outputFps),image.Pixels);
                        }
                        else writer.WriteRgb24(image.Pixels);
                        progress?.Report(new(introFrames+start+i+1,fullTotal,item.Clip.Index));
                    }
                }
                writer.Finish();
            }
            File.Move(partial,full,true);
        }
        finally{if(File.Exists(partial))File.Delete(partial);}
    }
}
