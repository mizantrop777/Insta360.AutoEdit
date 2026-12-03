using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Stitching;
using Insta360.AutoEdit.MediaRuntime;
namespace Insta360.AutoEdit.FrontendRuntime;

public static class MobilePanoMainModelLocator
{
    public static IReadOnlyList<string> RequiredFiles { get; }=Array.AsReadOnly(MobilePanoMainModelContract.ObservedMainModels.Select(m=>m.FileName)
        .Concat(new[]{"tsm_hl_b35ec9da.FP16.ins","action_twohead_e74323ef.FP16.ins","orient_92993da3.ins",MobilePanoMainTrackerModels.TemplateFile,MobilePanoMainTrackerModels.SearchFile,MobilePanoMainTrackerModels.HeadFile}).ToArray());
    public static string? Find(string startDirectory)
    {
        foreach (string? configured in new[]{Environment.GetEnvironmentVariable("INSTA360_MAIN_MODEL_DIRECTORY"),Environment.GetEnvironmentVariable("INSTA360_MODEL_DIRECTORY")})
            if (Complete(configured)) return Path.GetFullPath(configured!);
        for (DirectoryInfo? directory=new(Path.GetFullPath(startDirectory));directory is not null;directory=directory.Parent)
            foreach (string candidate in new[]{Path.Combine(directory.FullName,"models"),Path.Combine(directory.FullName,"research","jadx-resources","resources","assets","model")})
                if (Complete(candidate)) return candidate;
        return null;
    }
    private static bool Complete(string? directory)=>!string.IsNullOrWhiteSpace(directory) && RequiredFiles.All(file=>File.Exists(Path.Combine(directory,file)));
}
public sealed record MobilePanoMainAnalysisProgress(int ProcessedSamples,int TotalSamples,int CompletedWindows,string Phase)
{ public double Fraction=>TotalSamples==0 ? 0:Math.Clamp((double)ProcessedSamples/TotalSamples,0,1); }
public sealed record MobilePanoMainAnalysisInput(string FullPath,long Length,long LastWriteTimeUtcTicks);
public sealed record MobilePanoMainAnalysisArtifact(string FileName,string Sha256);
public sealed record MobilePanoMainAnalysisRunResult(int SchemaVersion,string PipelineId,string CacheKey,string PreparationId,
    bool FullRecordingAnalysisCompleted,double SourceFramesPerSecond,double SourceDurationSeconds,int SourceFrameCount,
    int ProcessedSamples,int CompletedWindows,int PendingWindowFrames,IReadOnlyList<MobilePanoMainAnalysisInput> Inputs,
    IReadOnlyList<MobilePanoMainAnalysisArtifact> ModelArtifacts,IReadOnlyList<MobilePanoMainProposalResult> Results,
    IReadOnlyList<JToken> PreparationReceipts,string CachePath,bool LoadedFromCache)
{
    public IReadOnlyList<MobilePanoMainAnalysisArtifact> ExecutionArtifacts { get; init; }=Array.Empty<MobilePanoMainAnalysisArtifact>();
    public string? EditorBufferPath { get; init; }
    public string? EditorBufferSha256 { get; init; }
    public int EditorProposalCount { get; init; }
}

/// <summary>Production desktop MAIN analysis entry point. Always consumes the full
/// normal sample sequence and the accepted recipe. Explicit mobile source preference
/// chooses LRV when present, with original geometry dependencies and an isolated cache,
/// and keeps its own source/model/config-scoped cache separate from phone data.</summary>
public sealed class MobilePanoMainAnalysisService
{
    public const string PipelineId="mobile-2.34.7-main-observer-windows-v3";
    private readonly string _models,_cache;
    private readonly bool _preferProxy;
    private readonly bool? _panoHighlightApeiEnabled;
    private readonly MobilePanoMainExecutionProfile? _execution;
    private string LegacyEffectivePipelineId=>_execution is null?PipelineId:PipelineId+"-"+_execution.Id;
    public string EffectivePipelineId=>LegacyEffectivePipelineId+(_panoHighlightApeiEnabled is bool apei
        ?"-"+MobilePanoMainSampling.AlgorithmRevision+"-apei"+(apei?"1":"0"):"");
    private readonly SemaphoreSlim _operationGate=new(1,1);
    /// <param name="panoHighlightApeiEnabled">Explicit Highlight/Pano caller;
    /// null retains the separately verified legacy AutoPanoCut API contract.</param>
    public MobilePanoMainAnalysisService(string modelDirectory,string cacheDirectory,MobilePanoMainExecutionProfile? execution=null,bool preferProxy=false,bool? panoHighlightApeiEnabled=null)
    {_models=Path.GetFullPath(modelDirectory);_cache=Path.GetFullPath(cacheDirectory);_execution=execution;_preferProxy=preferProxy;_panoHighlightApeiEnabled=panoHighlightApeiEnabled;}
    public Task<MobilePanoMainAnalysisRunResult> AnalyzeAcceptedAsync(Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,MediaSdkOptions options,IProgress<MobilePanoMainAnalysisProgress>? progress=null,CancellationToken cancellationToken=default)
        =>AnalyzeWithPreparedFramesAsync(bundle,calibration,options,progress,null,cancellationToken);
    /// <summary>Forward and MAIN can consume the same immutable ERP frame, in
    /// the original PanoEditFrontProcessor.AnalyzeCore order. Cache hits do not
    /// replay nonexistent frames; callers retain their independent cache path.</summary>
    public async Task<MobilePanoMainAnalysisRunResult> AnalyzeWithPreparedFramesAsync(Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,MediaSdkOptions options,IProgress<MobilePanoMainAnalysisProgress>? progress,
        Func<int,byte[],string?,CancellationToken,ValueTask>? preparedFrameObserver,CancellationToken cancellationToken=default,
        bool requireCachedAnalysis=false)
    {
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try {return await Task.Run(()=>RunAsync(bundle,calibration,options,progress,cancellationToken,preparedFrameObserver,requireCachedAnalysis),cancellationToken).ConfigureAwait(false);}
        finally {_operationGate.Release();}
    }
    private async Task<MobilePanoMainAnalysisRunResult> RunAsync(Insta360MediaBundle bundle,StitchCalibrationSelection calibration,
        MediaSdkOptions options,IProgress<MobilePanoMainAnalysisProgress>? progress,CancellationToken token,
        Func<int,byte[],string?,CancellationToken,ValueTask>? preparedFrameObserver,bool requireCachedAnalysis)
    {
        if (!bundle.HasCompleteDualLensOriginal) throw new ArgumentException("Для ИИ-анализа нужны оба оригинала записи.",nameof(bundle));
        token.ThrowIfCancellationRequested();
        string preparationId=MediaSdkApeiPanoramaSource.AcceptedPreparationFor(bundle,_preferProxy);
        var dependencyPaths=MediaSdkApeiPanoramaSource.AnalysisDependencyPaths(bundle,_preferProxy);
        var inputs=dependencyPaths.Select(path=>{var f=new FileInfo(Path.GetFullPath(path));return new MobilePanoMainAnalysisInput(f.FullName,f.Length,f.LastWriteTimeUtc.Ticks);}).ToArray();
        var models=MobilePanoMainModelLocator.RequiredFiles.Select(file=>new MobilePanoMainAnalysisArtifact(file,Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(_models,file)))))).ToArray();
        var executionArtifacts=_execution?.ValidateRuntime(AppContext.BaseDirectory)??Array.Empty<MobilePanoMainAnalysisArtifact>();
        string pipelineId=EffectivePipelineId+(preparationId==MediaSdkFrameBatch.AcceptedLrvPreparationId?"-lrv-v1":"");
        string identity=AnalysisJsonContracts.MainIdentity(pipelineId,preparationId,inputs,models,calibration,_execution is null?null:executionArtifacts);
        string key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        string cachePath=Path.Combine(_cache,key+".json");
        async Task<MobilePanoMainAnalysisRunResult?> ReadValidatedCacheAsync(string path,string expectedPipeline,string expectedKey)
        {
            if(!File.Exists(path))return null;
            try
            {
                await using var stream=File.OpenRead(path);var cached=await AnalysisJsonContracts.ReadMainAsync(stream,token);
                if (cached is not null && cached.SchemaVersion is >=1 and <=MobilePanoMainAnalysisCacheMigration.CurrentSchemaVersion && cached.PipelineId==expectedPipeline && cached.CacheKey==expectedKey && cached.FullRecordingAnalysisCompleted &&
                    cached.PreparationId==preparationId && cached.ProcessedSamples>0 && cached.Results is not null && cached.Results.Any(r=>r is not null && r.Id==-5) && (_execution is null || cached.SchemaVersion==2 && cached.ExecutionArtifacts is not null && cached.ExecutionArtifacts.SequenceEqual(executionArtifacts)) && cached.Inputs is not null && cached.Inputs.SequenceEqual(inputs) && cached.ModelArtifacts is not null && cached.ModelArtifacts.SequenceEqual(models))
                    return (cached.SchemaVersion==2?cached:MobilePanoMainAnalysisCacheMigration.Upgrade(cached)) with {CachePath=path,LoadedFromCache=true};
            }
            catch (Exception error) when (error is JsonException or IOException or InvalidDataException) { }
            return null;
        }
        var cached=await ReadValidatedCacheAsync(cachePath,pipelineId,key).ConfigureAwait(false);
        if(cached is not null)
        {
            progress?.Report(new(cached.ProcessedSamples,cached.ProcessedSamples,cached.CompletedWindows,"ИИ-анализ загружен"));
            return await CompleteFrontAsync(cached,bundle,token).ConfigureAwait(false);
        }
        if(_panoHighlightApeiEnabled is bool panoApei)
        {
            string legacyPipeline=LegacyEffectivePipelineId+(preparationId==MediaSdkFrameBatch.AcceptedLrvPreparationId?"-lrv-v1":"");
            string legacyIdentity=AnalysisJsonContracts.MainIdentity(legacyPipeline,preparationId,inputs,models,calibration,_execution is null?null:executionArtifacts);
            string legacyKey=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(legacyIdentity)));
            string legacyPath=Path.Combine(_cache,legacyKey+".json");
            var legacy=await ReadValidatedCacheAsync(legacyPath,legacyPipeline,legacyKey).ConfigureAwait(false);
            if(legacy is not null&&MobilePanoMainPanoCacheReuse.HasIdenticalObserverFrames(legacy,panoApei))
            {
                // Exact source/model/calibration identity was validated above;
                // the whole observer frame sequence was checked, not its count.
                // Only cache identity changes. Retain all original result objects.
                var migrated=legacy with {PipelineId=pipelineId,CacheKey=key,CachePath=cachePath,LoadedFromCache=true};
                migrated=await CompleteFrontAsync(migrated,bundle,token).ConfigureAwait(false);
                await SaveCacheAsync(migrated,token).ConfigureAwait(false);
                var receipt=new JObject { ["sourceCache"]=legacyPath,["destinationCache"]=cachePath,
                    ["sourcePipeline"]=legacyPipeline,["destinationPipeline"]=pipelineId,
                    ["sourceSha256"]=Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(legacyPath,token).ConfigureAwait(false))),
                    ["observerFrameSequenceEqual"]=true,["processedSamples"]=legacy.ProcessedSamples,
                    ["resultObjectsRetained"]=ReferenceEquals(legacy.Results,migrated.Results),
                    ["scope"]="Validated source/model/calibration/preparation and entire MAIN frame sequence; no inference replay or score changes" };
                await File.WriteAllTextAsync(cachePath+".pano-migration.json",receipt.CompactJson(),token).ConfigureAwait(false);
                progress?.Report(new(migrated.ProcessedSamples,migrated.ProcessedSamples,migrated.CompletedWindows,"ИИ-анализ загружен · последовательность кадров проверена"));
                return migrated;
            }
        }
        if(requireCachedAnalysis)throw new InvalidDataException("No compatible complete MAIN cache; analysis replay was explicitly prohibited.");
        using var source=new MediaSdkApeiPanoramaSource(bundle,calibration,options,acceptedRecipe:true,preferProxy:_preferProxy);
        var sampling=new MobilePanoMainFrontTiming(source.FramesPerSecond);int frames=checked((int)Math.Round(source.Duration.TotalSeconds*source.FramesPerSecond,MidpointRounding.AwayFromZero));
        var panoSampling=_panoHighlightApeiEnabled.HasValue?new MobilePanoMainSampling(source.FramesPerSecond):null;
        int[] indices=panoSampling is null?sampling.SourceIndices(frames):panoSampling.EditorSourceIndices(frames,_panoHighlightApeiEnabled!.Value);
        if (indices.Length==0) throw new InvalidDataException("В записи нет кадров для ИИ-анализа.");
        source.Prepare(indices);using var observer=new MobilePanoMainObserverSession(_models,options,panoSampling?.ConfigFramesPerSecond??sampling.FramesPerSecond,_execution?.Detector,_execution is null?null:_execution.Score,_execution?.Cpu,_execution?.Cpu);
        _execution?.ValidateLoadedRuntime(executionArtifacts);
        int processed=0;string? priorReceipt=null;var receipts=new List<JToken>();
        observer.Operation+=step=>progress?.Report(new(processed,indices.Length,observer.CompletedWindows,step.Action switch
        {
            MobilePanoMainObserverAction.ForwardDetectorPreprocess or MobilePanoMainObserverAction.LastDetectorPreprocess=>"Распознавание объектов",
            MobilePanoMainObserverAction.Scene or MobilePanoMainObserverAction.Transition=>"Распознавание сцены",
            MobilePanoMainObserverAction.OrientScores or MobilePanoMainObserverAction.HighlightScores or MobilePanoMainObserverAction.DoingScores=>"Оценка фрагментов",
            MobilePanoMainObserverAction.TrackerResults=>"Отслеживание объектов",_=>"Подготовка кадров"
        }));
        foreach (int index in indices)
        {
            token.ThrowIfCancellationRequested();progress?.Report(new(processed,indices.Length,observer.CompletedWindows,"Подготовка кадров"));
            var frame=await source.ReadAsync(TimeSpan.FromSeconds(index/source.FramesPerSecond),1280,640,token).ConfigureAwait(false);
            if(preparedFrameObserver is not null)
                await preparedFrameObserver(index,frame.Pixels,source.LastBatchProvenanceJson,token).ConfigureAwait(false);
            observer.ProcessFrame(index,frame.Pixels,token);processed++;
            if (source.LastBatchProvenanceJson is string receipt && receipt!=priorReceipt)
            {var document=StrictJson.Parse(receipt);receipts.Add(document.DeepClone());priorReceipt=receipt;}
            progress?.Report(new(processed,indices.Length,observer.CompletedWindows,"ИИ-анализ"));
        }
        observer.Finish();
        if (!inputs.SequenceEqual(dependencyPaths.Select(path=>{var f=new FileInfo(Path.GetFullPath(path));return new MobilePanoMainAnalysisInput(f.FullName,f.Length,f.LastWriteTimeUtc.Ticks);})))
            throw new IOException("Исходная запись изменилась во время анализа.");
        var result=new MobilePanoMainAnalysisRunResult(MobilePanoMainAnalysisCacheMigration.CurrentSchemaVersion,pipelineId,key,source.PreparationId,true,source.FramesPerSecond,source.Duration.TotalSeconds,frames,
            processed,observer.CompletedWindows,observer.PendingWindowFrames,inputs,models,observer.Results.ToArray(),receipts,cachePath,false){ExecutionArtifacts=executionArtifacts};
        result=await CompleteFrontAsync(result,bundle,token).ConfigureAwait(false);
        await SaveCacheAsync(result,token).ConfigureAwait(false);
        return result;
    }
    private static async Task SaveCacheAsync(MobilePanoMainAnalysisRunResult result,CancellationToken token)
    {
        string cachePath=result.CachePath;
        Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);string temporary=cachePath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            await using (var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)) await AnalysisJsonContracts.WriteAsync(stream,AnalysisJsonContracts.Write(result),token).ConfigureAwait(false);
            File.Move(temporary,cachePath,true);
        }
        finally {if (File.Exists(temporary)) File.Delete(temporary);}
    }
    private static async Task<MobilePanoMainAnalysisRunResult> CompleteFrontAsync(MobilePanoMainAnalysisRunResult result,Insta360MediaBundle bundle,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();using var media=NativeMediaFile.Open(bundle.OriginalPaths[0]);
        var proposals=MobilePanoMainFrontResult.Assemble(result.Results,Path.GetFullPath(bundle.OriginalPaths[0]),media.Info.Width,media.Info.Height,new MobilePanoMainFrontTiming(result.SourceFramesPerSecond).FramesPerSecond);
        byte[] data=MobilePanoMainBufferWriter.Serialize(proposals.Values);string path=Path.ChangeExtension(result.CachePath,".editor.bin");
        string sha=Convert.ToHexString(SHA256.HashData(data));Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        bool valid=File.Exists(path) && Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path,token).ConfigureAwait(false)))==sha;
        if(!valid)
        {
            string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {await File.WriteAllBytesAsync(temporary,data,token).ConfigureAwait(false);File.Move(temporary,path,true);}
            finally {if(File.Exists(temporary)) File.Delete(temporary);}
        }
        return result with {EditorBufferPath=path,EditorBufferSha256=sha,EditorProposalCount=proposals.Count};
    }
}
