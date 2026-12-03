using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
internal static partial class AnalysisJsonContracts
{
    internal static JToken Write(MobilePanoMainProposal p)=>new JObject
    {
        ["IsActive"]=p.IsActive,["Id"]=p.Id,["SourceWidth"]=p.SourceWidth,["SourceHeight"]=p.SourceHeight,["FramesPerSecond"]=p.FramesPerSecond,
        ["TrackerId"]=p.TrackerId,["MatchDetectionId"]=p.MatchDetectionId,["DecayCount"]=p.DecayCount,["UnmatchedWeightDecay"]=Number(p.UnmatchedWeightDecay),
        ["StopStatus"]=p.StopStatus,["PathProposalIds"]=new JArray(p.PathProposalIds),["ClipType"]=p.ClipType,["ClipIndex"]=p.ClipIndex,["CamMoverType"]=p.CamMoverType,
        ["RenderSpeed"]=Number(p.RenderSpeed),["CfoStatus"]=p.CfoStatus,["OnChest"]=p.OnChest,["VideoName"]=Text(p.VideoName),["Cursor"]=p.Cursor,
        ["SaveFlag"]=p.SaveFlag,["RunEndFlag"]=p.RunEndFlag,["FirstLastFlag"]=p.FirstLastFlag,["Positions"]=WriteArray(p.Positions,Write)
    };
    internal static JObject ShotMetadata(MobilePanoFilterShot s)=>WithApeiFlags(new JObject()
    {
        ["Id"]=s.Id,["Activity"]=s.Activity,["Category"]=s.Category,["Priority"]=s.Priority,["Duration"]=Number(s.Duration),["Picked"]=s.Picked,
        ["FineShotId"]=s.FineShotId,["TransitionName"]=s.TransitionName,["AssociatedCategory"]=s.AssociatedCategory,["IsStatic"]=s.IsStatic,["IsEdited"]=s.IsEdited,
        ["ShotType"]=s.ShotType,["MergedFilterIds"]=new JArray(s.MergedFilterIds),["TargetToTargetIndices"]=new JArray(s.TargetToTargetIndices)
    },s);
    internal static JObject WithApeiFlags(JObject json,MobilePanoFilterShot shot)
    {
        if(shot.NativeApeiFlags is { } flags)json["ApeiFlags"]=new JObject{["IsCompose"]=flags.IsCompose,["IsApeiShot"]=flags.IsApeiShot,["IsAsteroid"]=flags.IsAsteroid,["IsLowScore"]=flags.IsLowScore};
        return json;
    }
    internal static MobilePanoNativeApeiFlags? ReadApeiFlags(JToken? json)
    {
        if(json is null||json.Type==JTokenType.Null)return null;
        var flags=Object(json);return new(ReadBool(flags["IsCompose"]),ReadBool(flags["IsApeiShot"]),ReadBool(flags["IsAsteroid"]),ReadBool(flags["IsLowScore"]));
    }
}
