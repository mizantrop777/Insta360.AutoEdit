using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.MobileCompat.Hybrid;

// Explicit versioned native wire contracts, independent of reflection.
internal static class HybridNativeJsonWriter
{
    internal static JObject Write(MobileHybridAnalyzeConfig v)
    {
        var o = new JObject();
        if (v.AbTestConfig is not null) o["abTestConfig"] = Write(v.AbTestConfig);
        o["allowDuplicateSection"] = new JValue(v.AllowDuplicateSection);
        o["business"] = new JValue(v.Business);
        if (v.ConfigList is not null) o["configList"] = new JArray(v.ConfigList.Select(x => Write(x)));
        if (v.CurrentSessionDir is not null) o["currentSessionDir"] = new JValue(v.CurrentSessionDir);
        if (v.EditorModelIdPathList is not null) o["editorModelIDPathList"] = new JArray(v.EditorModelIdPathList.Select(x => Write(x)));
        if (v.HybridEditMusicJson is not null) o["hybridEditMusicJson"] = new JValue(v.HybridEditMusicJson);
        if (v.HybridEditRootDir is not null) o["hybridEditRootDir"] = new JValue(v.HybridEditRootDir);
        if (v.InputClipList is not null) o["inputClipList"] = new JArray(v.InputClipList.Select(x => Write(x)));
        o["lastStartTimeMs"] = Finite(v.LastStartTimeMs);
        o["maxOutputDuration"] = Finite(v.MaxOutputDuration);
        o["minOutputDuration"] = Finite(v.MinOutputDuration);
        o["needRunSceneAnalyze"] = new JValue(v.NeedRunSceneAnalyze);
        o["returnMaxDuration"] = new JValue(v.ReturnMaxDuration);
        o["useLastSelectedResult"] = new JValue(v.UseLastSelectedResult);
        return o;
    }
    internal static JObject Write(MobileHybridAbTestConfig v)
    {
        var o = new JObject();
        o["applyTimeFix"] = new JValue(v.ApplyTimeFix);
        o["enableStartEndingOptimization"] = new JValue(v.EnableStartEndingOptimization);
        o["selectBest"] = new JValue(v.SelectBest);
        return o;
    }
    internal static JObject Write(MobileHybridSingleConfig v)
    {
        var o = new JObject();
        if (v.AssetParams is not null) o["assetParams"] = Write(v.AssetParams);
        o["fps"] = Finite(v.Fps);
        o["frameCount"] = new JValue(v.FrameCount);
        o["hasCameraFrontResult"] = new JValue(v.HasCameraFrontResult);
        o["index"] = new JValue(v.Index);
        o["isStitched"] = new JValue(v.IsStitched);
        if (v.RootDir is not null) o["rootDir"] = new JValue(v.RootDir);
        o["shootingMode"] = new JValue(v.ShootingMode);
        o["shouldBvaTrimForApei"] = new JValue(v.ShouldBvaTrimForApei);
        o["speedFactor"] = Finite(v.SpeedFactor);
        o["srcType"] = new JValue(v.SourceType);
        if (v.StabilizerPath is not null) o["stabilizerPath"] = new JValue(v.StabilizerPath);
        if (v.StitchOffset is not null) o["stitchOffset"] = new JValue(v.StitchOffset);
        if (v.TrimEndInMsArray is not null) o["trimEndInMsArray"] = new JArray(v.TrimEndInMsArray.Select(x => Finite(x)));
        if (v.TrimStartInMsArray is not null) o["trimStartInMsArray"] = new JArray(v.TrimStartInMsArray.Select(x => Finite(x)));
        if (v.Urls is not null) o["urls"] = new JArray(v.Urls.Select(x => new JValue(x)));
        o["videoMediaDuration"] = Finite(v.VideoMediaDuration);
        if (v.VideoName is not null) o["videoName"] = new JValue(v.VideoName);
        return o;
    }
    internal static JObject Write(MobileHybridInputClip v)
    {
        var o = new JObject();
        if (v.ClipCurrentInfo is not null) o["clipCurrentInfo"] = Write(v.ClipCurrentInfo);
        o["clipStatus"] = new JValue(v.ClipStatus);
        if (v.VideoName is not null) o["videoName"] = new JValue(v.VideoName);
        return o;
    }
    internal static JObject Write(MobileHybridClipCurrentInfo v)
    {
        var o = new JObject();
        o["adjustEndMs"] = Finite(v.AdjustEndMs);
        o["adjustStartMs"] = Finite(v.AdjustStartMs);
        if (v.HashId is not null) o["hashId"] = new JValue(v.HashId);
        if (v.SpeedList is not null) o["speedList"] = new JArray(v.SpeedList.Select(x => Write(x)));
        return o;
    }
    internal static JObject Write(MobileHybridConfigSpeedInfo v)
    {
        var o = new JObject();
        o["endTimeMs"] = Finite(v.EndTimeMs);
        o["factor"] = Finite(v.Factor);
        o["scale"] = Finite(v.Scale);
        o["startTimeMs"] = Finite(v.StartTimeMs);
        return o;
    }
    internal static JObject Write(MobileHybridModelPath v)
    {
        var o = new JObject();
        o["modelID"] = new JValue(v.ModelId);
        if (v.ModelPath is not null) o["modelPath"] = new JValue(v.ModelPath);
        if (v.NnapiPath is not null) o["nnapiPath"] = new JValue(v.NnapiPath);
        if (v.SnpePath is not null) o["snpePath"] = new JValue(v.SnpePath);
        if (v.TunningPath is not null) o["tunningPath"] = new JValue(v.TunningPath);
        if (v.XmlPath is not null) o["xmlPath"] = new JValue(v.XmlPath);
        return o;
    }
    internal static JObject Write(MobileHybridAssetParams v)
    {
        var o = new JObject();
        if (v.CameraTypeName is not null) o["cameraTypeName"] = new JValue(v.CameraTypeName);
        o["durationMS"] = Finite(v.DurationMs);
        o["firstFrameTimeOffsetMs"] = Finite(v.FirstFrameTimeOffsetMs);
        o["fps"] = Finite(v.Fps);
        o["height"] = new JValue(v.Height);
        o["isImage"] = new JValue(v.IsImage);
        o["isReverseTrack"] = new JValue(v.IsReverseTrack);
        o["isStitched"] = new JValue(v.IsStitched);
        if (v.ResolvedOffset is not null) o["resolvedOffset"] = new JValue(v.ResolvedOffset);
        o["rotate"] = new JValue(v.Rotate);
        o["totalFrameCount"] = new JValue(v.TotalFrameCount);
        o["trackCount"] = new JValue(v.TrackCount);
        o["width"] = new JValue(v.Width);
        return o;
    }
    internal static JObject Write(MobileHybrid2347AnalyzeConfig v)
    {
        var o = new JObject();
        if (v.AbTestConfig is not null) o["abTestConfig"] = Write(v.AbTestConfig);
        o["allowDuplicateSection"] = new JValue(v.AllowDuplicateSection);
        o["business"] = new JValue(v.Business);
        if (v.ConfigList is not null) o["configList"] = new JArray(v.ConfigList.Select(x => Write(x)));
        if (v.CurrentSessionDir is not null) o["currentSessionDir"] = new JValue(v.CurrentSessionDir);
        if (v.EditorModelIdPathList is not null) o["editorModelIDPathList"] = new JArray(v.EditorModelIdPathList.Select(x => Write(x)));
        if (v.HybridEditMusicJson is not null) o["hybridEditMusicJson"] = new JValue(v.HybridEditMusicJson);
        if (v.HybridEditRootDir is not null) o["hybridEditRootDir"] = new JValue(v.HybridEditRootDir);
        if (v.InputClipList is not null) o["inputClipList"] = new JArray(v.InputClipList.Select(x => Write(x)));
        o["lastStartTimeMs"] = Finite(v.LastStartTimeMs);
        o["maxOutputDuration"] = Finite(v.MaxOutputDuration);
        o["minOutputDuration"] = Finite(v.MinOutputDuration);
        o["returnMaxDuration"] = new JValue(v.ReturnMaxDuration);
        o["taskType"] = new JValue((int)v.TaskType);
        o["apeiModelVariant"] = new JValue(v.ApeiModelVariant);
        o["isDebug"] = new JValue(v.IsDebug);
        return o;
    }
    internal static JObject Write(MobileHybrid2347AbTestConfig v)
    {
        var o = new JObject();
        o["applyTimeFix"] = new JValue(v.ApplyTimeFix);
        o["enableStartEndingOptimization"] = new JValue(v.EnableStartEndingOptimization);
        o["selectBest"] = new JValue(v.SelectBest);
        o["enableHttpReconnect"] = new JValue(v.EnableHttpReconnect);
        o["durationExperiment"] = new JValue(v.DurationExperiment);
        o["naturalLandscapeExperiment"] = new JValue(v.NaturalLandscapeExperiment);
        o["enableShortVideoAPEISelOpt"] = new JValue(v.EnableShortVideoApeiSelection);
        o["enableShortVideoArrangeOpt"] = new JValue(v.EnableShortVideoArrange);
        o["enableShortVideoSegmentOpt"] = new JValue(v.EnableShortVideoSegment);
        o["loadAPEIOneshotResult"] = new JValue(v.LoadApeiOneShotResult);
        return o;
    }
    internal static JObject Write(MobileHybrid2347InputClip v)
    {
        var o = new JObject();
        if (v.ClipCurrentInfo is not null) o["clipCurrentInfo"] = Write(v.ClipCurrentInfo);
        o["clipStatus"] = new JValue(v.ClipStatus);
        if (v.VideoName is not null) o["videoName"] = new JValue(v.VideoName);
        if (v.ExtraInfo is not null) o["extraInfo"] = Write(v.ExtraInfo);
        return o;
    }
    internal static JObject Write(MobileHybrid2347ClipCurrentInfo v)
    {
        var o = new JObject();
        o["adjustEndMs"] = Finite(v.AdjustEndMs);
        o["adjustStartMs"] = Finite(v.AdjustStartMs);
        if (v.HashId is not null) o["hashId"] = new JValue(v.HashId);
        if (v.SpeedList is not null) o["speedList"] = new JArray(v.SpeedList.Select(x => Write(x)));
        o["speedDurMs"] = Finite(v.SpeedDurationMs);
        return o;
    }
    internal static JObject Write(MobileHybrid2347InputExtraInfo v)
    {
        var o = new JObject();
        if (v.BusinessId is not null) o["businessId"] = new JValue(v.BusinessId);
        return o;
    }
    private static JRaw Finite(float v) => float.IsFinite(v) ? new JRaw(v.ToString("R", CultureInfo.InvariantCulture)) : throw new JsonSerializationException("Non-finite Hybrid configuration number.");
    private static JRaw Finite(double v) => double.IsFinite(v) ? new JRaw(v.ToString("R", CultureInfo.InvariantCulture)) : throw new JsonSerializationException("Non-finite Hybrid configuration number.");
}
