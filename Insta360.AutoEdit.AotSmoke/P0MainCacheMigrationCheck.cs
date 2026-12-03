using System.Security.Cryptography;
using System.Text;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.Stitching;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal static class P0MainCacheMigrationCheck
{
    // Opt-in check on a COPY of one real completed cache. Cache-only service
    // mode fails before creating a frame source or loading inference models.
    internal static async Task<int> RunAsync(string sourceCache,string output)
    {
        sourceCache=Path.GetFullPath(sourceCache);output=Path.GetFullPath(output);
        if(Directory.Exists(output))throw new IOException("Use a fresh isolated output directory.");
        byte[] original=await File.ReadAllBytesAsync(sourceCache);
        var old=StrictJson.Parse(Encoding.UTF8.GetString(original));
        if(old.Required("SchemaVersion").Int32Value()!=2||!old.Required("FullRecordingAnalysisCompleted").BooleanValue())
            throw new InvalidDataException("Requires a completed schema2 cache.");
        string pipeline=old.Required("PipelineId").StringValue()??throw new InvalidDataException("Missing pipeline.");
        if(pipeline!=MobilePanoMainAnalysisService.PipelineId+"-lrv-v1")throw new InvalidDataException("Unexpected legacy execution/preparation profile.");
        string key=old.Required("CacheKey").StringValue()??throw new InvalidDataException("Missing cache key.");
        StitchCalibrationSelection? calibration=null;
        foreach(var profile in Enum.GetValues<StitchCalibrationProfile>())
        foreach(var origin in Enum.GetValues<StitchCalibrationSelectionSource>())
        {
            var identity=new JObject{["PipelineId"]=pipeline,["preparationId"]=old["PreparationId"]!.DeepClone(),
                ["inputs"]=old["Inputs"]!.DeepClone(),["models"]=old["ModelArtifacts"]!.DeepClone(),
                ["calibration"]=new JObject{["Profile"]=(int)profile,["Source"]=(int)origin}};
            if(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity.ToString(Formatting.None))))==key)
                calibration=new(profile,origin);
        }
        if(calibration is null)throw new InvalidDataException("Could not recover the exact original calibration identity.");
        var paths=old.Required("Inputs").ArrayItems().Select(i=>i.Required("FullPath").StringValue()??throw new InvalidDataException("Missing source path.")).ToArray();
        var resolver=new Insta360MediaBundleResolver();
        var bundle=resolver.ResolveFiles(paths).Single();
        string models=MobilePanoMainModelLocator.Find(AppContext.BaseDirectory)??throw new FileNotFoundException("MAIN models missing.");
        Directory.CreateDirectory(output);
        await File.WriteAllBytesAsync(Path.Combine(output,key+".json"),original);
        var service=new MobilePanoMainAnalysisService(models,output,preferProxy:true,panoHighlightApeiEnabled:true);
        var progress=new List<string>();
        var reports=new InlineProgress(p=>progress.Add(p.Phase));
        var options=new MediaSdkOptions(Path.Combine(output,"SDK-MUST-NOT-RUN"),Path.Combine(output,"NO-WORKER.exe"));
        var first=await service.AnalyzeWithPreparedFramesAsync(bundle,calibration,options,reports,
            (_,_,_,_)=>throw new InvalidDataException("Frame replay is prohibited."),requireCachedAnalysis:true);
        if(!first.LoadedFromCache||first.CacheKey==key||!File.Exists(first.CachePath+".pano-migration.json"))
            throw new InvalidDataException("Expected verified legacy cache migration.");
        var migrated=StrictJson.Parse(await File.ReadAllTextAsync(first.CachePath));
        foreach(string field in new[]{"Results","PreparationReceipts","Inputs","ModelArtifacts","ExecutionArtifacts","ProcessedSamples","CompletedWindows","PendingWindowFrames"})
            if(!JToken.DeepEquals(old[field],migrated[field]))throw new InvalidDataException("Migration changed "+field);
        if(!(await File.ReadAllBytesAsync(sourceCache)).AsSpan().SequenceEqual(original))throw new InvalidDataException("Source cache changed.");
        var second=await service.AnalyzeWithPreparedFramesAsync(bundle,calibration,options,reports,
            (_,_,_,_)=>throw new InvalidDataException("Frame replay is prohibited."),requireCachedAnalysis:true);
        if(!second.LoadedFromCache||first.EditorBufferSha256!=second.EditorBufferSha256||first.CacheKey!=second.CacheKey)
            throw new InvalidDataException("New cache replay changed its identity or editor buffer.");
        var report=new JObject{["status"]="PASS",["sourceCache"]=sourceCache,["sourceSha256"]=Convert.ToHexString(SHA256.HashData(original)),
            ["newCache"]=first.CachePath,["samples"]=first.ProcessedSamples,["windows"]=first.CompletedWindows,
            ["resultsUnchanged"]=true,["sourceCacheUnchanged"]=true,["secondPassCacheHit"]=true,
            ["editorBufferSha256"]=first.EditorBufferSha256,["progress"]=new JArray(progress),
            ["scope"]="Actual production cache-only service on an isolated copy; exact identity and entire frame-sequence guard; no SDK, frame preparation, inference, synthesis or export"};
        await File.WriteAllTextAsync(Path.Combine(output,"validation.json"),report.ToString());Console.WriteLine(report);return 0;
    }
    private sealed class InlineProgress(Action<MobilePanoMainAnalysisProgress> action):IProgress<MobilePanoMainAnalysisProgress>
    {public void Report(MobilePanoMainAnalysisProgress value)=>action(value);}
}
