using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Templates;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileMeisheExtraVideo(string Path,double DurationSeconds,float Volume);
public sealed partial record MobileMeisheTemplatePlan(long TemplateId,string Name,IReadOnlyList<MeisheFilterStreamEffect> Effects,IReadOnlyList<MeisheStreamTransition> Transitions,MobileMeisheExtraVideo? StartVideo=null,MobileTemplateExtraVideoPolicy ExtraVideoPolicy=default,IReadOnlyList<string>? ResourceNotices=null,MobileMeisheFrozenTemplate? FrozenTemplate=null,IReadOnlyList<MobileMeisheNodeCutscene>? NodeCutscenes=null)
{
    public MobileMeisheTemplatePlan WithProtectedLicenses()
    {
        static string License(string id,string package,string original)
        {
            string file=Path.GetFileName(package);
            if(!TemplateResourceOverrides.IsResourceFile(id,file))return original;
            string candidate=Path.Combine(Path.GetDirectoryName(package)!,".licenses",file,id+".lic");
            return File.Exists(candidate)?candidate:original;
        }
        return this with{Effects=Effects.Select(e=>e with{LicensePath=License(e.PackageId,e.PackagePath,e.LicensePath)}).ToArray(),Transitions=Transitions.Select(t=>t with{LicensePath=License(t.PackageId,t.PackagePath,t.LicensePath)}).ToArray(),FrozenTemplate=FrozenTemplate is null?null:FrozenTemplate with{Cutscenes=FrozenTemplate.Cutscenes.Select(c=>c with{Transition=c.Transition with{LicensePath=License(c.Transition.PackageId,c.Transition.PackagePath,c.Transition.LicensePath)}}).ToArray()},NodeCutscenes=NodeCutscenes?.Select(c=>c.Transition is {} t?c with{Transition=t with{LicensePath=License(t.PackageId,t.PackagePath,t.LicensePath)}}:c).ToArray()};
    }
    public double DurationSeconds(MobileAutoFrameTimeline timeline)=>timeline.DurationSeconds+(StartVideo?.DurationSeconds??0);
    public static MobileMeisheTemplatePlan Create(TemplateItemData item,MobileTemplateBundle bundle,TemplateCachePaths paths,MobileAutoFrameTimeline timeline,MobileMeisheTemplatePlan? previous=null,bool checkExistingInserts=false)
    {
        if(!bundle.IsUsable||bundle.TemplateId!=item.Id)throw new InvalidDataException("Template resources are not ready.");
        if(item.NewTemplateType=="ugc"||(item.EndVideos?.Count??0)>0)
            throw new NotSupportedException("Конечные и UGC-видеовставки шаблона ещё не перенесены.");
        MobileMeisheExtraVideo? parsedStart=null;
        var start=(item.StartVideos??[]).FirstOrDefault(v=>v.VideoRatio=="9:16");
        if(start?.VideoUrl is {} url)
        {
            string path=paths.GetVideoPath(item.Id,url);
            if(!File.Exists(path))throw new FileNotFoundException("Вступление шаблона не загружено.",path);
            using var media=NativeMediaFile.Open(path);var timing=media.ReadVideoTrackTiming();
            double duration=timing.Duration.TotalSeconds;
            if(duration<=0||Math.Abs(duration*30-Math.Round(duration*30))>1e-6)
                throw new NotSupportedException("Длительность вставки не укладывается в текущую частоту 30 кадров/с.");
            parsedStart=new(path,duration,1);
        }
        var policy=MobileTemplateExtraVideoPolicy.Resolve(previous?.TemplateId,item.Id,previous?.ExtraVideoPolicy??default,
            checkExistingInserts,parsedStart is not null,false,previous?.StartVideo is not null,false);
        var appliedStart=policy.SetStartVideo?parsedStart:previous?.StartVideo;
        var details=bundle.Details!;
        foreach(var rule in details.Rules??[])
        {
            if(rule.Rule is not ("clip" or "timestamp" or "backwards" or "middle" or "cycle" or "effectCycle"))throw new NotSupportedException("Неперенесённое правило шаблона: "+rule.Rule);
            foreach(var resource in rule.Effects??[])
                if(resource.Type is not ("videoFilter" or "compoundCaption"))throw new NotSupportedException("Неперенесённый вид эффекта: "+resource.Type);
        }
        var durations=MobileTemplateProjectNodes.ParserDurations(timeline.Clips.Select(c=>c.DurationSeconds*1000).ToArray(),(previous?.StartVideo?.DurationSeconds??0)*1000);
        var schedule=MobileTemplateRuleScheduler.Schedule(details,durations,(parsedStart?.DurationSeconds??0)*1000);
        var effects=new List<MeisheFilterStreamEffect>();
        foreach(var layered in MobileTemplateEffectLayers.Assign(schedule.Effects).OrderBy(e=>e.Priority))
        {
            var effect=layered.Effect;var resource=effect.Resource;
            // Original BaseMeisheRule keeps filter RightOpen=false. Resource opacity/layout
            // belong to other kinds; do not guess their SDK mapping here.
            effects.Add(new("filter-"+effects.Count,resource.PackageId??throw new InvalidDataException("Missing filter package ID."),
                TemplateResourceOverrides.Resolve(paths,resource.PackageId,resource.FxFileName),TemplateResourceOverrides.ResolveLicense(paths,resource.PackageId,resource.FxFileName,resource.VerifyId),
                effect.StartMilliseconds,effect.EndMilliseconds,false,
                effect.Type=="videoFilter"?MobileMeisheEffectIdentity.PackageUuidFromLicensePath(resource.VerifyId??string.Empty):null,
                effect.Type=="compoundCaption"?new MeisheStreamCaption((resource.Fonts??[]).Select(font=>paths.GetMeisheFontPath(font.Font)).ToArray()):null,
                layered.Priority));
        }
        var frozen=new MobileMeisheFrozenTemplate(parsedStart,schedule.Transitions.Where(t=>t.Resource is not null&&t.DurationMilliseconds>0).Select(boundary=>
        {
            var resource=boundary.Resource!;
            return new MobileMeisheCutsceneAssignment(boundary.ClipIndex,new("transition-"+boundary.ClipIndex,
                resource.PackageId??throw new InvalidDataException("Missing transition package ID."),
                TemplateResourceOverrides.Resolve(paths,resource.PackageId,resource.FxFileName),
                TemplateResourceOverrides.ResolveLicense(paths,resource.PackageId,resource.FxFileName,resource.VerifyId),
                0,boundary.DurationMilliseconds,boundary.ClipIndex));
        }).ToArray());
        return new MobileMeisheTemplatePlan(item.Id,item.Name??item.Id.ToString(),effects,[],appliedStart,policy,TemplateResourceOverrides.Notices(paths,details),frozen).Reapply(timeline);
    }
}
