using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameTransitionResult(int Status,JToken? Animation);
/// <summary>Original general ApplyTransByName with one major proposal,
/// including generated T2T/F2T no_movement, raw Forward, APEI categories and chest mount. Multitarget source preparation is a
/// separate step; this API retains the original insufficient-material status.</summary>
public static class MobileAutoFrameSingleTransition
{
    public static MobileAutoFrameTransitionResult Apply(string name,MobilePanoMainProposal major,MobilePanoMainProposal? forward,string activity,string category,
        float minimumDuration=0,float maximumDuration=100,bool center=true,bool randomize=false,float renderFactor=1,Func<uint>? entropy=null,int smoothWindow=18,IReadOnlyList<MobilePanoMainProposal>? additional=null,bool onChest=false)
    {
        if(!MobileAutoFrameTransitionTemplates.ParsedAssets.TryGetValue(name,out var template))return new(367,null);
        if(major.Positions.Count==0)return new(363,null);
        var fixedTemplate=MobileAutoFrameFixedTemplateGenerator.Generate(template,MobilePanoFilterShotCore.Duration(major),maximumDuration,center,randomize,renderFactor,entropy);
        if(fixedTemplate.Status!=0)return new(fixedTemplate.Status,null);
        // Native dispatcher selects additional-target preprocessing only for
        // these groups. The ordinary single-material route has no extra targets.
        string group=name.Split('-',2)[0];
        var materials=MobileAutoFrameMultiMaterial.Prepare(group,fixedTemplate,category,major,additional??Array.Empty<MobilePanoMainProposal>());
        if(materials.Status!=0)return new(materials.Status,null);
        if(major.ClipType is 2 or 3&&group=="no_movement")
        {
            // Native runner reduces the default four-state no_movement template
            // to its first two states before inserting movement timing states.
            if(fixedTemplate.States.Count==4)fixedTemplate=fixedTemplate with{States=Array.AsReadOnly(new[]{fixedTemplate.States[0],fixedTemplate.States[1] with{TimeRatio=1}}),Transitions=Array.AsReadOnly(new[]{fixedTemplate.Transitions[0]})};
            fixedTemplate=MobileAutoFrameTransitionPath.Prepare(fixedTemplate,major,group,smoothWindow);
            if(fixedTemplate.Status!=0)return new(fixedTemplate.Status,null);
        }
        var poses=MobileAutoFrameCameraPoseSelection.ResolveSingle(fixedTemplate,major,forward,activity,category,materials.Materials);if(poses.Status!=0)return new(poses.Status,null);
        var cameras=MobileAutoFrameCameraStates.Compose(poses.Inputs,major.SourceWidth,major.SourceHeight,onChest);var scales=MobileAutoFrameGeneralEffects.Apply(name,fixedTemplate.TimeScales);
        JObject Zero(string id,double time)=>new(){["camera_id"]=id,["timeRatio"]=time,["yaw"]=0d,["pitch"]=0d,["roll"]=0d,["fov"]=0d,["distance"]=0d};
        var result=new JObject
        {
            ["version"]=1,["video_name"]=major.VideoName,["scene_name"]=activity,["filter_name"]=category,["trans_name"]=name,["trans_group"]="general",["from_apei"]=category.Contains("apei",StringComparison.Ordinal),
            ["startTime"]=(double)(((float)major.Positions[0].FrameIndex/major.FramesPerSecond)*1000f),["endTime"]=(double)(((float)unchecked(major.Positions[^1].FrameIndex+1)/major.FramesPerSecond)*1000f),
            ["duration_min"]=(double)minimumDuration,["duration_max"]=(double)maximumDuration,["isduration"]="no",["turningpoint"]=.5d,
            ["cameraStates"]=new JArray(cameras.Select(s=>new JObject{["camera_id"]=s.Id,["timeRatio"]=(double)s.TimeRatio,["yaw"]=(double)s.Yaw,["pitch"]=(double)s.Pitch,["roll"]=(double)s.Roll,["fov"]=(double)s.Fov,["distance"]=(double)s.Distance})),
            ["cameraTransitions"]=new JArray(fixedTemplate.Transitions.Select(t=>new JObject{["fromState"]=t.FromState,["toState"]=t.ToState,["bezierCubic"]=new JArray(t.Bezier.Select(v=>(double)v))})),
            ["objectStates"]=new JArray(Zero("id1",0),Zero("id2",1)),["objectTransitions"]=new JArray(new JObject{["fromState"]="id1",["toState"]="id2",["bezierCubic"]=new JArray(.5d,.5d,.5d,.5d)}),
            ["timescaleConfigs"]=new JArray(scales.Select(s=>new JObject{["startTimeRatio"]=(double)s.Start,["endTimeRatio"]=(double)s.End,["factor"]=(double)s.Factor})),["alphaTransition"]=new JObject{["duration"]=1500d,["transitionFile"]="BASIC_FADE_IN_FADE_OUT"}
        };
        return new(0,result);
    }
}
