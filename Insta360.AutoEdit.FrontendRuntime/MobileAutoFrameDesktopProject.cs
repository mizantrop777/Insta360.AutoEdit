using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Desktop project persistence adapter. Reuses the validated animation/timeline schema,
/// retains complete analysis proposals, and explicitly identifies its own format; not a phone cache serializer.</summary>
public static class MobileAutoFrameDesktopProject
{
    // Only reject the proven old desktop bug signature. Correct completed
    // projects and phone movie references remain usable; no files are removed.
    public static bool HasLegacyInvertedMusicSpeed(JToken movie)
    {
        if(movie.TryProperty("desktop_music_edit_revision",out var revision)&&revision.Int32Value()>=2)return false;
        foreach(var shot in movie.Required("fine_shots").ArrayItems())
        {
            if(!shot.TryProperty("desktop_source_proposal",out var proposal)||!proposal.TryProperty("RenderSpeed",out var speedValue))continue;
            float speed=speedValue.SingleValue();if(speed<=0||Math.Abs(speed-1f)<.000001f)continue;
            var animation=shot.Required("uni_trans_result");
            string? name=animation.Required("trans_name").StringValue();
            if(name is not ("no_movement-normal" or "general-forward_zoom_in" or "general-forward_zoom_out" or "forward_push_and_pull-normal" or "super_camera_movement_of_forward-normal"))continue;
            var scales=animation.Required("timescaleConfigs");
            if(scales.ArrayCount()>0&&scales.ArrayItems().All(v=>Math.Abs(v.Required("factor").SingleValue()-speed)<.000001f))return true;
        }
        return false;
    }

    public static MobileAutoFrameMovie CreateMovie(MobileAutoFrameMusicEditedPlan edited,string musicSourcePath,string musicAnalysisWavPath)
    {
        var ids=new HashSet<int>();
        var shots=edited.Plan.Shots.Select(item=>
        {
            var shot=item.Shot;if(shot.FineShotId<0 || !ids.Add(shot.FineShotId))throw new InvalidDataException("Final project requires unique fine shot IDs.");
            var animation=item.Animation;
            var scales=animation.Required("timescaleConfigs").ArrayItems().Select(v=>new MobileAutoFrameTimeScale(v.Required("startTimeRatio").SingleValue(),v.Required("endTimeRatio").SingleValue(),v.Required("factor").SingleValue())).ToArray();
            float duration=MobileAutoFrameTiming.CalculateDurationSeconds(animation.Required("startTime").SingleValue(),animation.Required("endTime").SingleValue(),scales);
            return new JObject
            {
                ["fine_shot_id"]=shot.FineShotId,["filter_id"]=shot.Id,["filter_name"]=shot.Category,["scene_name"]=shot.Activity,
                ["shot_type"]=shot.ShotType switch{0=>"normal",1=>"opening",2=>"ending",3=>"speedup_forward",_=>throw new NotSupportedException("Unknown shot type.")},
                ["is_apei_shot"]=shot.NativeApeiFlags?.IsApeiShot??false,["render_duration"]=(double)duration,["uni_trans_result"]=animation.DeepClone(),
                ["desktop_source_proposal"]=AnalysisJsonContracts.Write(shot.Proposal),["desktop_source_shot"]=AnalysisJsonContracts.WithApeiFlags(new JObject{["RenderFactor"]=item.RenderFactor,["ShotType"]=shot.ShotType,["Priority"]=shot.Priority,["Picked"]=shot.Picked,["IsEdited"]=shot.IsEdited,["IsStatic"]=shot.IsStatic,["AssociatedCategory"]=shot.AssociatedCategory,["MergedFilterIds"]=new JArray(shot.MergedFilterIds),["TargetToTargetIndices"]=new JArray(shot.TargetToTargetIndices)},shot)
            };
        }).ToArray();
        var root=new JObject
        {
            ["desktop_project_version"]=1,["desktop_music_edit_revision"]=2,["desktop_project_origin"]="fresh desktop MAIN/Forward/Montage/music ports",
            ["edit_configs"]=new JObject{["music_path"]=Path.GetFullPath(musicSourcePath)},["desktop_analysis_music_path"]=Path.GetFullPath(musicAnalysisWavPath),
            ["desktop_audio"]=new JObject{["music_gain"]=.7f,["source_audio_gain"]=0f},["fine_shots"]=new JArray(shots),
            ["music_template"]=new JObject{["start"]=(double)edited.Music.Start,["end"]=(double)edited.Music.End,["loop_times"]=(int)edited.Music.LoopTimes,["beats"]=new JArray(edited.Music.Beats.Select(v=>(double)v)),["src_beats"]=new JArray(edited.Music.SourceBeats),["src_downbeats"]=new JArray(edited.Music.SourceDownbeats)}
        };
        return MobileAutoFrameMovieCodec.Read(root.Utf8Json());
    }
}
