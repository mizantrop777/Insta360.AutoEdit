// Explicit cache contracts: no runtime DTO reflection.
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.Templates;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Services;
namespace Insta360.AutoEdit.FrontendRuntime;
internal static partial class AnalysisJsonContracts
{
    internal static JToken Write(DesktopMontageCacheManifest? value) {
        if(value is null)return JValue.CreateNull();
        var output=new JObject {
        ["Version"]=new JValue(value.Version),
        ["Recipe"]=Text(value.Recipe),
        ["Calibration"]=Write(value.Calibration),
        ["PreviewName"]=Text(value.PreviewName),
        ["PreviewSha256"]=Text(value.PreviewSha256),
        ["MovieSha256"]=Text(value.MovieSha256),
        ["Sources"]=WriteArray(value.Sources,x=>Write(x)),
        ["Template"]=Write(value.Template),
        ["MovieName"]=Text(value.MovieName),
        };
        if(value.AnalysisRevision is not null)output["AnalysisRevision"]=Text(value.AnalysisRevision);
        return output;
    }
    internal static DesktopMontageCacheManifest ReadDesktopMontageCacheManifest(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadInt(o["Version"]),ReadString(o["Recipe"])!,ReadStitchCalibrationSelection(o["Calibration"]),ReadString(o["PreviewName"])!,ReadString(o["PreviewSha256"])!,ReadString(o["MovieSha256"])!,ReadArray(o["Sources"],x=>ReadDesktopMontageFileStamp(x))!,ReadMobileMeisheTemplatePlan(o["Template"]),ReadString(o["MovieName"]),ReadString(o["AnalysisRevision"]));
    }
    internal static JToken Write(StitchCalibrationSelection? value) => value is null ? JValue.CreateNull() : new JObject {
        ["Profile"]=new JValue((int)value.Profile),
        ["Source"]=new JValue((int)value.Source),
    };
    internal static StitchCalibrationSelection ReadStitchCalibrationSelection(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new((StitchCalibrationProfile)ReadInt(o["Profile"]),(StitchCalibrationSelectionSource)ReadInt(o["Source"]));
    }
    internal static JToken Write(DesktopMontageFileStamp? value) => value is null ? JValue.CreateNull() : new JObject {
        ["Path"]=Text(value.Path),
        ["Length"]=new JValue(value.Length),
        ["LastWriteUtcTicks"]=new JValue(value.LastWriteUtcTicks),
    };
    internal static DesktopMontageFileStamp ReadDesktopMontageFileStamp(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadString(o["Path"])!,ReadLong(o["Length"]),ReadLong(o["LastWriteUtcTicks"]));
    }
    internal static JToken Write(MobileMeisheTemplatePlan? value) => value is null ? JValue.CreateNull() : new JObject {
        ["TemplateId"]=new JValue(value.TemplateId),
        ["Name"]=Text(value.Name),
        ["Effects"]=WriteArray(value.Effects,x=>Write(x)),
        ["Transitions"]=WriteArray(value.Transitions,x=>Write(x)),
        ["StartVideo"]=Write(value.StartVideo),
        ["ExtraVideoPolicy"]=Write(value.ExtraVideoPolicy),
        ["ResourceNotices"]=WriteArray(value.ResourceNotices,x=>Text(x)),
        ["FrozenTemplate"]=Write(value.FrozenTemplate),
        ["NodeCutscenes"]=WriteArray(value.NodeCutscenes,x=>Write(x)),
    };
    internal static MobileMeisheTemplatePlan ReadMobileMeisheTemplatePlan(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadLong(o["TemplateId"]),ReadString(o["Name"])!,ReadArray(o["Effects"],x=>ReadMeisheFilterStreamEffect(x))!,ReadArray(o["Transitions"],x=>ReadMeisheStreamTransition(x))!,ReadMobileMeisheExtraVideo(o["StartVideo"]),ReadMobileTemplateExtraVideoPolicy(o["ExtraVideoPolicy"]),ReadArray(o["ResourceNotices"],x=>ReadString(x)!)!,ReadMobileMeisheFrozenTemplate(o["FrozenTemplate"]),ReadArray(o["NodeCutscenes"],x=>ReadMobileMeisheNodeCutscene(x))!);
    }
    internal static JToken Write(MeisheFilterStreamEffect? value) => value is null ? JValue.CreateNull() : new JObject {
        ["InstanceId"]=Text(value.InstanceId),
        ["PackageId"]=Text(value.PackageId),
        ["PackagePath"]=Text(value.PackagePath),
        ["LicensePath"]=Text(value.LicensePath),
        ["StartMilliseconds"]=Number(value.StartMilliseconds),
        ["EndMilliseconds"]=Number(value.EndMilliseconds),
        ["RightOpen"]=new JValue(value.RightOpen),
        ["ReuseKey"]=Text(value.ReuseKey),
        ["Caption"]=Write(value.Caption),
        ["Priority"]=new JValue(value.Priority),
    };
    internal static MeisheFilterStreamEffect ReadMeisheFilterStreamEffect(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadString(o["InstanceId"])!,ReadString(o["PackageId"])!,ReadString(o["PackagePath"])!,ReadString(o["LicensePath"])!,ReadDouble(o["StartMilliseconds"]),ReadDouble(o["EndMilliseconds"]),ReadBool(o["RightOpen"]),ReadString(o["ReuseKey"])!,ReadMeisheStreamCaption(o["Caption"]),ReadInt(o["Priority"]));
    }
    internal static JToken Write(MeisheStreamCaption? value) => value is null ? JValue.CreateNull() : new JObject {
        ["FontPaths"]=WriteArray(value.FontPaths,x=>Text(x)),
    };
    internal static MeisheStreamCaption ReadMeisheStreamCaption(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadArray(o["FontPaths"],x=>ReadString(x)!)!);
    }
    internal static JToken Write(MeisheStreamTransition? value) => value is null ? JValue.CreateNull() : new JObject {
        ["InstanceId"]=Text(value.InstanceId),
        ["PackageId"]=Text(value.PackageId),
        ["PackagePath"]=Text(value.PackagePath),
        ["LicensePath"]=Text(value.LicensePath),
        ["StartMilliseconds"]=Number(value.StartMilliseconds),
        ["DurationMilliseconds"]=new JValue(value.DurationMilliseconds),
        ["ClipIndex"]=new JValue(value.ClipIndex),
    };
    internal static MeisheStreamTransition ReadMeisheStreamTransition(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadString(o["InstanceId"])!,ReadString(o["PackageId"])!,ReadString(o["PackagePath"])!,ReadString(o["LicensePath"])!,ReadDouble(o["StartMilliseconds"]),ReadInt(o["DurationMilliseconds"]),o.ContainsKey("ClipIndex")?ReadInt(o["ClipIndex"]):-1);
    }
    internal static JToken Write(MobileMeisheExtraVideo? value) => value is null ? JValue.CreateNull() : new JObject {
        ["Path"]=Text(value.Path),
        ["DurationSeconds"]=Number(value.DurationSeconds),
        ["Volume"]=Number(value.Volume),
    };
    internal static MobileMeisheExtraVideo ReadMobileMeisheExtraVideo(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadString(o["Path"])!,ReadDouble(o["DurationSeconds"]),ReadFloat(o["Volume"]));
    }
    internal static JToken Write(MobileTemplateExtraVideoPolicy value) => new JObject {
        ["SetStartVideo"]=new JValue(value.SetStartVideo),
        ["SetEndVideo"]=new JValue(value.SetEndVideo),
    };
    internal static MobileTemplateExtraVideoPolicy ReadMobileTemplateExtraVideoPolicy(JToken? token) {
        if(token is null)return default!;
        var o=Object(token);
        return new(ReadBool(o["SetStartVideo"]),ReadBool(o["SetEndVideo"]));
    }
    internal static JToken Write(MobileMeisheFrozenTemplate? value) => value is null ? JValue.CreateNull() : new JObject {
        ["StartVideo"]=Write(value.StartVideo),
        ["Cutscenes"]=WriteArray(value.Cutscenes,x=>Write(x)),
    };
    internal static MobileMeisheFrozenTemplate ReadMobileMeisheFrozenTemplate(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadMobileMeisheExtraVideo(o["StartVideo"]),ReadArray(o["Cutscenes"],x=>ReadMobileMeisheCutsceneAssignment(x))!);
    }
    internal static JToken Write(MobileMeisheCutsceneAssignment? value) => value is null ? JValue.CreateNull() : new JObject {
        ["NodeIndex"]=new JValue(value.NodeIndex),
        ["Transition"]=Write(value.Transition),
    };
    internal static MobileMeisheCutsceneAssignment ReadMobileMeisheCutsceneAssignment(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadInt(o["NodeIndex"]),ReadMeisheStreamTransition(o["Transition"]));
    }
    internal static JToken Write(MobileMeisheNodeCutscene? value) => value is null ? JValue.CreateNull() : new JObject {
        ["FineShotId"]=new JValue(value.FineShotId),
        ["Transition"]=Write(value.Transition),
    };
    internal static MobileMeisheNodeCutscene ReadMobileMeisheNodeCutscene(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadInt(o["FineShotId"]),ReadMeisheStreamTransition(o["Transition"]));
    }
    internal static JToken Write(MobileMontageSoundtrack? value) => value is null ? JValue.CreateNull() : new JObject {
        ["Path"]=Text(value.Path),
        ["Name"]=Text(value.Name),
        ["SourceDurationSeconds"]=Number(value.SourceDurationSeconds),
        ["StartSeconds"]=Number(value.StartSeconds),
        ["Gain"]=Number(value.Gain),
        ["MusicId"]=(value.MusicId is {} nMusicId ? new JValue(nMusicId) : JValue.CreateNull()),
        ["TemplateId"]=(value.TemplateId is {} nTemplateId ? new JValue(nTemplateId) : JValue.CreateNull()),
    };
    internal static MobileMontageSoundtrack ReadMobileMontageSoundtrack(JToken? token) {
        if(token is null)return default!;
        if(token.Type==JTokenType.Null)return null!;
        var o=Object(token);
        return new(ReadString(o["Path"])!,ReadString(o["Name"])!,ReadDouble(o["SourceDurationSeconds"]),ReadDouble(o["StartSeconds"]),ReadFloat(o["Gain"]),(o["MusicId"] is null || o["MusicId"]!.Type==JTokenType.Null ? (long?)null : ReadLong(o["MusicId"])),(o["TemplateId"] is null || o["TemplateId"]!.Type==JTokenType.Null ? (long?)null : ReadLong(o["TemplateId"])));
    }
    internal static DesktopMontageCacheManifest? ReadManifest(string json)
    {
        try{return ReadDesktopMontageCacheManifest(StrictJson.Parse(json));}
        catch(Exception error) when(error is InvalidOperationException or FormatException or OverflowException){throw new JsonSerializationException("Invalid preview manifest contract.",error);}
    }
}
