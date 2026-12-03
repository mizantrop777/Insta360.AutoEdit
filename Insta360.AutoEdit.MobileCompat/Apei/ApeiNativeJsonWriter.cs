using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.MobileCompat.Hybrid;
namespace Insta360.AutoEdit.MobileCompat.Apei;

// Explicit wire writers; no reflection or runtime contract generation.
internal static class ApeiNativeJsonWriter
{
    internal static JObject Write(MobileApeiFrontendConfig v)
    {
        var o = new JObject();
        if (v.CachePath is not null) o["cachePath"] = new JValue(v.CachePath);
        if (v.DebugConfig is not null) o["debugConfig"] = Write(v.DebugConfig);
        if (v.ModelIdPaths is not null) o["modelIDPaths"] = new JArray(v.ModelIdPaths.Select(x => Write(x)));
        if (v.ModelPath is not null) o["modelPath"] = new JValue(v.ModelPath);
        if (v.ModelPathSnpe is not null) o["modelPathSnpe"] = new JValue(v.ModelPathSnpe);
        o["modelVariant"] = new JValue(v.ModelVariant);
        if (v.NnapiCachePath is not null) o["nnapicachePath"] = new JValue(v.NnapiCachePath);
        o["parallel"] = new JValue(v.Parallel);
        if (v.RenderConfig is not null) o["renderConfig"] = Write(v.RenderConfig);
        if (v.RootDirectory is not null) o["rootDir"] = new JValue(v.RootDirectory);
        o["saveResultJson"] = new JValue(v.SaveResultJson);
        if (v.StabilizerCachePath is not null) o["stabCachePath"] = new JValue(v.StabilizerCachePath);
        o["thumbnailColorAdjustEnable"] = new JValue(v.ThumbnailColorAdjustEnable);
        o["thumbnailHeight"] = new JValue(v.ThumbnailHeight);
        if (v.ThumbnailStitchOffset is not null) o["thumbnailStitchOffset"] = new JValue(v.ThumbnailStitchOffset);
        o["thumbnailWidth"] = new JValue(v.ThumbnailWidth);
        if (v.TriggerSource is not null) o["triggerSource"] = new JValue(v.TriggerSource);
        if (v.TrimEndInMsArray is not null) o["trimEndInMsArray"] = new JArray(v.TrimEndInMsArray.Select(x => Finite(x)));
        if (v.TrimStartInMsArray is not null) o["trimStartInMsArray"] = new JArray(v.TrimStartInMsArray.Select(x => Finite(x)));
        if (v.Urls is not null) o["urls"] = new JArray(v.Urls.Select(x => new JValue(x)));
        return o;
    }
    internal static JObject Write(MobileApeiDebugConfig v)
    {
        var o = new JObject();
        if (v.InputFrameDirectory is not null) o["inputFrameDir"] = new JValue(v.InputFrameDirectory);
        o["saveFrame"] = new JValue(v.SaveFrame);
        if (v.SaveFrameDirectory is not null) o["saveFrameDir"] = new JValue(v.SaveFrameDirectory);
        return o;
    }
    internal static JObject Write(MobileApeiRenderConfig v)
    {
        var o = new JObject();
        o["isStitchedImage"] = new JValue(v.IsStitchedImage);
        return o;
    }
    internal static JObject Write(MobileApeiModelRuntimeConfig v)
    {
        var o = new JObject();
        if (v.ModelConfig is not null) o["model_config"] = Write(v.ModelConfig);
        if (v.AnalysisContext is not null) o["analysis_context"] = Write(v.AnalysisContext);
        if (v.ExtractConfig is not null) o["extract_config"] = Write(v.ExtractConfig);
        return o;
    }
    internal static JObject Write(MobileApeiModelRuntimePaths v)
    {
        var o = new JObject();
        if (v.Variant is not null) o["variant"] = new JValue(v.Variant);
        if (v.ModelPath is not null) o["model_path"] = new JValue(v.ModelPath);
        if (v.SnpeModelPath is not null) o["snpe_model_path"] = new JValue(v.SnpeModelPath);
        if (v.BackboneModelPath is not null) o["backbone_model_path"] = new JValue(v.BackboneModelPath);
        if (v.TransformerModelPath is not null) o["transformer_model_path"] = new JValue(v.TransformerModelPath);
        if (v.CachePath is not null) o["cache_path"] = new JValue(v.CachePath);
        if (v.NnapiCachePath is not null) o["nnapi_cache_path"] = new JValue(v.NnapiCachePath);
        return o;
    }
    internal static JObject Write(MobileApeiModelAnalysisContext v)
    {
        var o = new JObject();
        o["trim_start_ms"] = Finite(v.TrimStartMs);
        o["trim_end_ms"] = Finite(v.TrimEndMs);
        if (v.VideoRootDirectory is not null) o["video_root_dir"] = new JValue(v.VideoRootDirectory);
        return o;
    }
    internal static JObject Write(MobileApeiModelExtractConfig v)
    {
        var o = new JObject();
        o["interval"] = Finite(v.Interval);
        o["urls_count"] = new JValue(v.UrlsCount);
        return o;
    }
    internal static JObject Write(MobileApeiOneShotVideoInfo v)
    {
        var o = new JObject();
        o["video_fps"] = Finite(v.VideoFps);
        o["sample_fps"] = Finite(v.SampleFps);
        o["finial_frame_id"] = new JValue(v.FinialFrameId);
        o["scene"] = new JValue(v.Scene);
        return o;
    }
    internal static JObject Write(MobileApeiOneShotConfig v)
    {
        var o = new JObject();
        o["video_info"] = v.VideoInfo is null ? JValue.CreateNull() : Write(v.VideoInfo);
        o["target_aspect"] = new JValue(v.TargetAspect);
        o["more_track"] = new JValue(v.MoreTrack);
        o["extern_cfg"] = v.ExternConfig is null ? JValue.CreateNull() : new JValue(v.ExternConfig);
        o["model_version"] = v.ModelVersion is null ? JValue.CreateNull() : new JValue(v.ModelVersion);
        o["bva_model_variant"] = v.BvaModelVariant is null ? JValue.CreateNull() : new JValue(v.BvaModelVariant);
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
    private static JValue Finite(double v) => double.IsFinite(v) ? new JValue(v) : throw new JsonSerializationException("Non-finite native configuration number.");
}
