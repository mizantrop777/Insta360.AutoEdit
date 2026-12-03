using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameMusicEditedPlan(MobileAutoFrameTransitionPlan Plan,MobileAutoFrameMusicBeatTemplate Music);
/// <summary>Ordinary Editor.EditFollowMusic material/cut/camera pass, using the immutable pre-music mirror.</summary>
public static class MobileAutoFrameMusicEditing
{
    public static MobileAutoFrameMusicEditedPlan Apply(MobileAutoFrameTransitionPlan original,MobileAutoFrameMusicBeatTemplate music,IReadOnlyDictionary<int,MobilePanoFilterShot> rawShots,MobilePanoMainProposal? forward,float minimumDuration=3,bool randomize=false,Func<uint>? entropy=null,IReadOnlyList<int>? clipWhitelist=null,CancellationToken cancellationToken=default)
        =>Apply(original,music,rawShots.ToDictionary(v=>v.Key,v=>v.Value.Picked),forward,minimumDuration,randomize,entropy,clipWhitelist,cancellationToken);
    public static MobileAutoFrameMusicEditedPlan Apply(MobileAutoFrameTransitionPlan original,MobileAutoFrameMusicBeatTemplate music,IReadOnlyDictionary<int,bool> rawPicked,MobilePanoMainProposal? forward,float minimumDuration=3,bool randomize=false,Func<uint>? entropy=null,IReadOnlyList<int>? clipWhitelist=null,CancellationToken cancellationToken=default)
    {
        if(music.Beats.Count==0)throw new InvalidDataException("Editor music pass requires a nonempty beat list.");
        clipWhitelist??=new[]{2,3};
        var mirror=original.Shots.Where(s=>rawPicked.TryGetValue(s.Shot.Id,out var picked)&&(picked || (clipWhitelist?.Contains(s.Shot.Proposal.ClipType)??false))).ToArray();
        var output=new List<MobileAutoFramePlannedTransition>();float cursor=music.Start;
        for(int index=0;index<mirror.Length;index++)
        {
            cancellationToken.ThrowIfCancellationRequested();var source=mirror[index];var current=source;
            if(index<music.Beats.Count-1)
            {
                float next=music.Beats[index+1],duration=Duration(source);
                if(cursor+duration>=next)
                {
                    float target=next-cursor;
                    if(target>=minimumDuration)
                    {
                        var proposal=source.Shot.Proposal.Copy();MobileAutoFrameProposalCuts.CenterCut(proposal,target,-1);
                        var animation=source.Animation;
                        if(source.Shot.TransitionName.Length>0)
                        {
                            var regenerated=MobileAutoFrameSingleTransition.Apply(source.Shot.TransitionName,proposal,forward,source.Shot.Activity,source.Shot.Category,center:false,randomize:randomize,renderFactor:source.RenderFactor,entropy:entropy);
                            if(regenerated.Status==0)animation=regenerated.Animation??throw new InvalidDataException("Successful camera regeneration returned no animation.");
                            else
                            {
                                // Original Shot.Trim(source=current, writeTransition=true,
                                // markEdited=existing, copyRange=false), after CenterCut.
                                var trimmed=(JObject)source.Animation.DeepClone();
                                trimmed["startTime"]=(double)(((float)proposal.Positions[0].FrameIndex/proposal.FramesPerSecond)*1000f);
                                trimmed["endTime"]=(double)(((float)proposal.Positions[^1].FrameIndex/proposal.FramesPerSecond)*1000f);
                                animation=trimmed;
                            }
                        }
                        current=source with{Shot=source.Shot with{Proposal=proposal},Animation=animation};
                    }
                }
            }
            if(index<music.Beats.Count-1)
            {
                float duration=Duration(current);current=current with{Shot=current.Shot with{Duration=duration}};cursor=cursor+duration;
            }
            output.Add(current);
        }
        // Native stops its editing loop at the shorter of mirror and beat interval list.
        // Remaining shots stay intact and are not included in the cumulative music end.
        var editedMusic=music with{End=cursor,Beats=music.Beats.Where(v=>v<cursor).Append(cursor).ToArray()};
        for(int index=0;index<output.Count;index++)
        {
            var item=output[index];output[index]=item with{Animation=item.Shot.NativeApeiFlags?.IsApeiShot==true?MobileAutoFrameApeiMusicUpdate.Update(item.Animation,item.Shot.Proposal):UpdateFov(item.Animation)};
        }
        return new(original with{Shots=output.AsReadOnly()},editedMusic);
    }
    private static float Duration(MobileAutoFramePlannedTransition item)
    {
        if(item.Shot.TransitionName.Length==0)return MobilePanoFilterShotCore.Duration(item.Shot.Proposal);
        return Duration(item.Animation);
    }
    private static float Duration(JToken animation)
    {
        var map=animation.Required("timescaleConfigs").ArrayItems().Select(v=>new MobileAutoFrameTimeScale(v.Required("startTimeRatio").SingleValue(),v.Required("endTimeRatio").SingleValue(),v.Required("factor").SingleValue())).ToArray();
        return MobileAutoFrameTiming.CalculateDurationSeconds(animation.Required("startTime").SingleValue(),animation.Required("endTime").SingleValue(),map);
    }
    private static JToken UpdateFov(JToken animation)
    {
        var root=(JObject)animation.DeepClone();
        foreach(var state in (JArray)root["cameraStates"]!)
        {
            float fov=state.Required("fov").SingleValue();state["fov"]=(double)(MobilePanoTargetViewBuilder.ConvertDegrees(fov,.5625f,true)*.9f);
        }
        return root;
    }
}
