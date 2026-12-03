using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Templates;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileMeisheCutsceneAssignment(int NodeIndex,MeisheStreamTransition Transition);
public sealed record MobileMeisheNodeCutscene(int FineShotId,MeisheStreamTransition? Transition);
public sealed record MobileMeisheFrozenTemplate(MobileMeisheExtraVideo? StartVideo,IReadOnlyList<MobileMeisheCutsceneAssignment> Cutscenes);
public sealed partial record MobileMeisheTemplatePlan
{
    public const int IntroNodeId=int.MinValue;
    private MobileMeisheFrozenTemplate Frozen()=>FrozenTemplate??new(StartVideo,Transitions.Select(t=>new MobileMeisheCutsceneAssignment(t.ClipIndex+(StartVideo is null?0:1),t)).ToArray());
    /// <summary>TemplateApiExtension.setTemplate(existing TemplateV2Info): preserve
    /// the original global FX and absolute-index cutscene assignments. No rule/RNG rerun.</summary>
    public MobileMeisheTemplatePlan Reapply(MobileAutoFrameTimeline timeline)
    {
        var frozen=Frozen();var start=ExtraVideoPolicy.SetStartVideo?frozen.StartVideo:StartVideo;
        var bindings=new Dictionary<int,MeisheStreamTransition?>();
        if(start is not null)bindings[IntroNodeId]=null;
        foreach(var shot in timeline.Movie.Shots)bindings[shot.FineShotId]=null;
        foreach(var cutscene in frozen.Cutscenes)
        {
            int index=cutscene.NodeIndex-(start is null?0:1);
            if(index==-1&&start is not null)bindings[IntroNodeId]=cutscene.Transition;
            else if(index>=0&&index<timeline.Movie.Shots.Count)bindings[timeline.Movie.Shots[index].FineShotId]=cutscene.Transition;
        }
        var nodes=bindings.Select(v=>new MobileMeisheNodeCutscene(v.Key,v.Value)).ToArray();
        return this with{FrozenTemplate=frozen,StartVideo=start,NodeCutscenes=nodes,Transitions=PlaceCutscenes(timeline,start,nodes)};
    }
    /// <summary>swapNode/applySwap keeps global FX; each work node keeps its
    /// cutscene, including a temporarily last node whose cutscene cannot render.</summary>
    public MobileMeisheTemplatePlan Reorder(MobileAutoFrameTimeline before,MobileAutoFrameTimeline after)
    {
        var nodes=NodeCutscenes??CaptureNodes(before);
        return this with{FrozenTemplate=Frozen(),NodeCutscenes=nodes,Transitions=PlaceCutscenes(after,StartVideo,nodes)};
    }
    public MobileMeisheTemplatePlan DeleteIntro(MobileAutoFrameTimeline timeline)=>
        (this with{FrozenTemplate=Frozen(),StartVideo=null,ExtraVideoPolicy=ExtraVideoPolicy with{SetStartVideo=false}}).Reapply(timeline);
    private IReadOnlyList<MobileMeisheNodeCutscene> CaptureNodes(MobileAutoFrameTimeline timeline)
    {
        var nodes=timeline.Movie.Shots.Select(s=>new MobileMeisheNodeCutscene(s.FineShotId,null)).ToList();
        if(StartVideo is not null)nodes.Add(new(IntroNodeId,null));
        foreach(var cutscene in Transitions)
        {
            int key=cutscene.ClipIndex<0?IntroNodeId:timeline.Movie.Shots[cutscene.ClipIndex].FineShotId;
            int index=nodes.FindIndex(n=>n.FineShotId==key);if(index>=0)nodes[index]=new(key,cutscene);
        }
        return nodes;
    }
    private static IReadOnlyList<MeisheStreamTransition> PlaceCutscenes(MobileAutoFrameTimeline timeline,MobileMeisheExtraVideo? intro,IReadOnlyList<MobileMeisheNodeCutscene> nodes)
    {
        var result=new List<MeisheStreamTransition>();
        foreach(var node in nodes)
        {
            if(node.Transition is not {} transition||transition.DurationMilliseconds<=0)continue;
            int index=node.FineShotId==IntroNodeId?-1:timeline.Movie.Shots.ToList().FindIndex(s=>s.FineShotId==node.FineShotId);
            if((index<0&&(node.FineShotId!=IntroNodeId||intro is null))||index>=timeline.Clips.Count-1)continue;
            double start=index<0?0:timeline.Clips[index].TimelineStartSeconds,duration=index<0?intro!.DurationSeconds:timeline.Clips[index].DurationSeconds;
            var timing=new MobileMeisheClipTiming(start*1000,duration*1000,0,transition.DurationMilliseconds);
            result.Add(transition with{ClipIndex=index,StartMilliseconds=timing.EndTransitionRange.Start+(index<0?0:(intro?.DurationSeconds??0)*1000)});
        }
        return result.OrderBy(t=>t.ClipIndex).ToArray();
    }
}
