using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFramePlannedTransition(MobilePanoFilterShot Shot,JToken Animation)
{
    // Native Shot+560 stores the applied UniTrans render factor, independently
    // of the proposal metadata's playback speed (which is its reciprocal).
    public float RenderFactor { get; init; } = 1;
}
public sealed record MobileAutoFrameTransitionPlan(IReadOnlyList<MobileAutoFramePlannedTransition> Shots,int RemainingBudget,IReadOnlySet<string> Used);
/// <summary>Original UniTransPlanner policy, ordinary/APEI and chest-mount materials.
/// Preserves selection order, entropy draws, quotas and original early returns.</summary>
public static class MobileAutoFrameTransitionPlanner
{
    private static readonly string[] Highlights=["freeze-normal","freeze-change_view","highlight_push_and_pull-normal","highlight_pull_and_push-normal"];
    private static readonly string[] Unboring=["asteroid-south_pole","asteroid-south_pole_fixed","asteroid_unfold-normal","focus_change_asteroids-reversed","slow_pull-normal"];
    private static readonly string[] RidingSpeed=["no_movement-normal","general-forward_zoom_in","general-forward_zoom_out","forward_push_and_pull-normal","super_camera_movement_of_forward-normal"];
    public static MobileAutoFrameTransitionPlan Plan(IReadOnlyList<MobilePanoFilterShot> input,MobilePanoMainProposal? forward,string activity,bool fixedChoices=false,Func<uint>? entropy=null,int smoothWindow=18,CancellationToken cancellationToken=default,bool onChest=false)
    {
        var configuration=MobileAutoFrameTransitionSetup.ForMovie(input,activity,onChest);int budget=configuration.EffectBudget;
        var used=new HashSet<string>(configuration.Excluded,StringComparer.Ordinal);var shots=input.ToArray();var animations=new JToken?[shots.Length];var renderFactors=Enumerable.Repeat(1f,shots.Length).ToArray();
        if(shots.Length==0)return new(Array.Empty<MobileAutoFramePlannedTransition>(),budget,used);
        if(shots.Any(s=>s.TransitionName.Length>0))throw new NotSupportedException("Restoring pre-existing transition animations requires their serialized camera state.");
        string Pick(IReadOnlyList<string> names)=>MobileAutoFrameTransitionSelection.PickAvailable(names,used,fixedChoices,entropy);
        bool Apply(int index,string name,float min,float max,bool center,float factor,bool countEffect=false)
        {
            cancellationToken.ThrowIfCancellationRequested();var s=shots[index];
            var result=MobileAutoFrameSingleTransition.Apply(name,s.Proposal,forward,s.Activity,s.Category,min,max,center,!fixedChoices,factor,entropy,smoothWindow,onChest:onChest);
            if(result.Status!=0)return false;var animation=result.Animation!;string actual=animation.Required("trans_name").StringValue()!;
            animations[index]=animation;renderFactors[index]=factor;shots[index]=s with{TransitionName=actual};
            if(countEffect){if(actual!=MobileAutoFrameTransitionSelection.NoMovement)used.Add(actual);used.Add(name);budget--;}
            return true;
        }
        // Opening selection occurs even with no quota remaining.
        if(shots[0].ShotType==1&&shots.Length>=3&&shots[0].Category=="hero"&&shots[0].Proposal.ClipType is not (2 or 3))
        {
            string name=Pick(configuration.Opening);if(name.Length>0&&budget>0)Apply(0,name,0,5,true,1,true);
        }
        if(shots[^1].ShotType==2&&shots[^1].Proposal.ClipType is not (2 or 3))
        {
            string name=Pick(configuration.Ending);if(name.Length>0&&budget>0)Apply(shots.Length-1,name,0,5,true,1,true);
        }
        // Original non-fixed branch skips this highlight assignment pass.
        if(fixedChoices)
        {
            int index=Array.FindIndex(shots,s=>s.Category is "imu_highlight" or "doing_highlight" or "highlight");
            if(index>=0){string name=Pick(Highlights);if(name.Length>0&&budget>0)Apply(index,name,0,100,false,1,true);}
        }
        if(activity=="ski"&&budget>0)
        {
            int index=Array.FindIndex(shots,s=>s.Category=="forward_orient");
            if(index>=0&&index!=shots.Length-1)
            {
                string[] names=["surrounding-normal","surrounding-reversed"];
                int first=fixedChoices?0:MobileAutoFrameFineShuffle.Indices(2,false,entropy)[0];Apply(index,names[first],0,100,false,1,true);
            }
        }
        for(int i=0;i<shots.Length;i++)
        {
            if(shots[i].TransitionName.Length>0)continue;
            float factor=1f/shots[i].Proposal.RenderSpeed;
            if(Math.Abs((double)(factor-1f))>.01)
            {
                string name=Pick(activity=="riding"?RidingSpeed:new[]{MobileAutoFrameTransitionSelection.NoMovement});
                if(name.Length>0&&Apply(i,name,0,100,false,factor)&&name!=MobileAutoFrameTransitionSelection.NoMovement)used.Add(name);
            }
            if(shots[i].TransitionName.Length==0)Apply(i,MobileAutoFrameTransitionSelection.NoMovement,0,100,false,factor);
        }
        bool Boring(int index)
        {
            float factor=animations[index] is JToken a?a.Required("timescaleConfigs").ArrayItem(0).Required("factor").SingleValue():1;
            return MobileAutoFrameTransitionSelection.IsBoring(shots[index],factor);
        }
        // Original uses a strict window-start bound: count-window, not +1.
        for(int start=0;start<shots.Length-5;start++)
        {
            if(!Enumerable.Range(start,5).All(Boring))continue;
            string name=Pick(Unboring);if(name.Length==0||budget<=0)break;
            Apply(start+2,name,0,3,true,1,true);
        }
        if(activity=="riding")
        {
            var candidates=new List<int>();bool abort=false;
            for(int i=0;i<shots.Length;i++)
            {
                var s=shots[i];if(!s.IsStatic)continue;
                if(s.Category is "doing_highlight" or "forward_orient" or "cutted_forward" or "apei_focus" or "apei_landscape"||s.Proposal.ClipType is 2 or 3||Unboring.Contains(s.TransitionName,StringComparer.Ordinal)){abort=true;break;}
                candidates.Add(i);
            }
            if(!abort&&candidates.Count>1){string name=Pick(Unboring);if(name.Length>0&&budget>0)Apply(candidates[0],name,0,3,true,1,true);}
        }
        if(animations.Any(a=>a is null))throw new InvalidDataException("Original transition assignment produced no animation for a source shot.");
        return new(Array.AsReadOnly(shots.Select((s,i)=>new MobileAutoFramePlannedTransition(s,animations[i]!){RenderFactor=renderFactors[i]}).ToArray()),budget,used);
    }
}
