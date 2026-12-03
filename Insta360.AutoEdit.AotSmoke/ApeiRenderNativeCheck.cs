using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.Stitching;
using Newtonsoft.Json.Linq;
internal static class ApeiRenderNativeCheck
{
    internal static async Task<int> Run(string first,string second,string fixture,string destination)
    {
        var row=StrictJson.Parse(File.ReadAllBytes(fixture)).Required("rows").ArrayItems().First(r=>r.Required("status").Int32Value()==0&&r.Required("file").StringValue()=="no_movement-normal.json"&&r.Required("category").StringValue()=="apei_focus");
        if(row.Required("jniStatus").Int32Value()!=0)throw new InvalidDataException("Animation was not accepted by originalJNI.");
        var animation=row.Required("animation");
        var scales=animation.Required("timescaleConfigs").ArrayItems().Select(v=>new MobileAutoFrameTimeScale(v.Required("startTimeRatio").SingleValue(),v.Required("endTimeRatio").SingleValue(),v.Required("factor").SingleValue())).ToArray();
        float duration=MobileAutoFrameTiming.CalculateDurationSeconds(animation.Required("startTime").SingleValue(),animation.Required("endTime").SingleValue(),scales);
        MobileAutoFrameTimeline Timeline(bool apei)
        {
            var movie=new JObject{["edit_configs"]=new JObject{["music_path"]="unused"},["music_template"]=new JObject{["start"]=0,["end"]=(double)duration,["loop_times"]=1,["beats"]=new JArray()},["fine_shots"]=new JArray(new JObject{["fine_shot_id"]=0,["filter_id"]=3,["filter_name"]="apei_focus",["scene_name"]="travel",["shot_type"]="normal",["is_apei_shot"]=apei,["render_duration"]=(double)duration,["uni_trans_result"]=animation.DeepClone()})};
            return MobileAutoFrameTimeline.CreateFinal(MobileAutoFrameMovieCodec.Read(movie.Utf8Json()));
        }
        destination=Path.GetFullPath(destination);Directory.CreateDirectory(destination);
        var bundle=new Insta360MediaBundle("native-apei-render-control",null,[Path.GetFullPath(first),Path.GetFullPath(second)]);
        var calibration=new StitchCalibrationSelection(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault);
        var options=MediaSdkOptions.Discover() with{FrameWorkspaceDirectory=Path.Combine(destination,"frames")};
        string baseline=Path.Combine(destination,"same-animation-ordinary-flag.mp4"),apeiPath=Path.Combine(destination,"original-jni-apei-animation.mp4");
        var ordinary=Timeline(false);var apei=Timeline(true);
        await MobileAutoFrameVideoRenderer.RenderVideoOnlyAsync(ordinary,bundle,calibration,baseline,180,320,options);
        await MobileAutoFrameVideoRenderer.RenderVideoOnlyAsync(apei,bundle,calibration,apeiPath,180,320,options);
        using var a=NativeMediaFile.Open(baseline);using var b=NativeMediaFile.Open(apeiPath);
        long expectedFrames=(long)Math.Ceiling(duration*30);var timing=b.ReadVideoTrackTiming();
        if(timing.FrameCount!=expectedFrames||Math.Abs(b.Info.Duration.TotalSeconds-duration)>.08)throw new InvalidDataException("APEI video frame count/duration differs.");
        int samples=0,bright=0;
        foreach(double t in new[]{0d,1d,3d,6d,9d}.Where(t=>t<duration))
        {
            var left=a.ReadRgb24(TimeSpan.FromSeconds(t),180,320);var right=b.ReadRgb24(TimeSpan.FromSeconds(t),180,320);
            if(!left.SequenceEqual(right))throw new InvalidDataException("APEI flag changed animation projection.");
            if(right.Count(v=>v>10)>right.Length/20)bright++;samples++;
        }
        if(bright!=samples)throw new InvalidDataException("APEI control has a dark sampled frame.");
        var report=new JObject{["animation"]="no_movement-normal",["originalJniStatus"]=0,["source"]="actual K video011 originals; original synthetic APEI stored-view animation used as renderer control",["durationSeconds"]=(double)duration,["frames"]=timing.FrameCount,["equalSampledFrames"]=samples,["nonDarkSampledFrames"]=bright,["apeiOutput"]=Path.GetFullPath(apeiPath),["phonePixelParityClaimed"]=false};
        await File.WriteAllBytesAsync(Path.Combine(destination,"apei-render-validation.json"),report.Utf8Json());Console.WriteLine(report.CompactJson());return 0;
    }
}