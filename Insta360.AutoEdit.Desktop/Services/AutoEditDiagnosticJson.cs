using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.Desktop.Services;

// Explicit persisted diagnostics: their DTO shape must remain available under Native AOT.
internal static class AutoEditDiagnosticJson
{
    internal static string BeforeMusic(string activity,MobileAutoFrameTransitionPlan plan,int fineShotCounter)=>new JObject
    {
        ["Stage"]="before music edit",["Activity"]=activity,["RemainingBudget"]=plan.RemainingBudget,["FineShotCounter"]=fineShotCounter,["Shots"]=Shots(plan)
    }.CompactJson();
    internal static string MusicEvents(MobileAutoFramePreparedMusic prepared,MobileAutoFrameWaveBeatSectionsResult beats,MobileAutoFrameMusicFeatureSet features)=>new JObject
    {
        ["Stage"]="WaveBeat before BeatPick and music clip editing",["SourcePath"]=prepared.SourcePath,["WavPath"]=prepared.WavPath,["SourceSha256"]=prepared.SourceSha256,["WavSha256"]=prepared.WavSha256,["SampleRate"]=prepared.SampleRate,
        ["Beats"]=new JArray(beats.Beats),["Downbeats"]=new JArray(beats.Downbeats),["PeakTimes"]=new JArray(features.PeakTimes),["PeakWeights"]=new JArray(features.PeakWeights),["RmsTimes"]=new JArray(features.RmsTimes),["Rms"]=new JArray(features.Rms)
    }.CompactJson();
    internal static string SelectedMusic(MobileAutoFrameMusicBeatTemplate template)=>new JObject{["Stage"]="selected music boundaries before Editor.EditFollowMusic clip changes",["Template"]=Music(template)}.CompactJson();
    internal static string EditedMusic(MobileAutoFrameMusicEditedPlan edit)=>new JObject{["Stage"]="Editor music pass complete, before movie serialization/player",["Music"]=Music(edit.Music),["Shots"]=Shots(edit.Plan)}.CompactJson();
    private static JObject Music(MobileAutoFrameMusicBeatTemplate value)=>new()
    {
        ["Start"]=value.Start,["End"]=value.End,["LoopTimes"]=value.LoopTimes,["Beats"]=new JArray(value.Beats),["SourceBeats"]=new JArray(value.SourceBeats),["SourceDownbeats"]=new JArray(value.SourceDownbeats)
    };
    private static JArray Shots(MobileAutoFrameTransitionPlan plan)=>new(plan.Shots.Select(s=>new JObject
    {
        ["Id"]=s.Shot.Id,["FineShotId"]=s.Shot.FineShotId,["ClipIndex"]=s.Shot.Proposal.ClipIndex,["ProposalId"]=s.Shot.Proposal.Id,["Category"]=s.Shot.Category,["TransitionName"]=s.Shot.TransitionName,["Animation"]=s.Animation.DeepClone()
    }));
}
