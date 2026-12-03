using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.AutoDirection;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoForwardProgress(int Completed,int Total,string Phase)
{public double Fraction=>Total==0?0:Math.Clamp((double)Completed/Total,0,1);}
public sealed record MobilePanoForwardTrackResult(string PipelineId,string CacheKey,string PreparationId,
    IReadOnlyList<MobilePanoMainAnalysisInput> Inputs,int SourceFrameCount,int RoundedFps,long[] FrameIndices,
    double[] Times,MobileAutoDirectionQuaternion[] Quaternions,MobileAutoDirectionVector[] Raw,
    MobileAutoDirectionVector[] World,MobileAutoDirectionVector[] Directions,MobileAutoDirectionInfo[] Info,
    string MotionProvenanceJson,IReadOnlyList<JToken> PreparationReceipts,string CachePath,bool LoadedFromCache);

/// <summary>Full recording Forward motion track, before TransformForwardData.
/// This artifact is not a Filter proposal or a synthesized montage.</summary>
public sealed partial class MobilePanoForwardTrackAnalysis(string cacheDirectory,bool preferProxy=false)
{
    private bool PreferProxy=>preferProxy;
    public const string PipelineId="mobile-2.34.7-forward-track-sdk-v2";
    private readonly string _cache=Path.GetFullPath(cacheDirectory);
    private readonly SemaphoreSlim _gate=new(1,1);
    public async Task<MobilePanoForwardTrackResult> AnalyzeAcceptedAsync(Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,MediaSdkOptions options,IProgress<MobilePanoForwardProgress>? progress=null,
        CancellationToken cancellationToken=default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try{return await Task.Run(()=>RunAsync(bundle,calibration,options,progress,cancellationToken),cancellationToken).ConfigureAwait(false);}
        finally{_gate.Release();}
    }
    private string PreparationFor(Insta360MediaBundle bundle)=>MediaSdkApeiPanoramaSource.AcceptedPreparationFor(bundle,preferProxy);
    private string PipelineFor(Insta360MediaBundle bundle)=>PipelineId+(preferProxy&&bundle.HasProxy?"-lrv-v1":"");
    private MobilePanoMainAnalysisInput[] Inputs(Insta360MediaBundle bundle)=>MediaSdkApeiPanoramaSource.AnalysisDependencyPaths(bundle,preferProxy).Select(path=>
    {var f=new FileInfo(Path.GetFullPath(path));return new MobilePanoMainAnalysisInput(f.FullName,f.Length,f.LastWriteTimeUtc.Ticks);}).ToArray();
    private async Task<MobilePanoForwardTrackResult> RunAsync(Insta360MediaBundle bundle,StitchCalibrationSelection calibration,
        MediaSdkOptions options,IProgress<MobilePanoForwardProgress>? progress,CancellationToken token)
    {
        if(!bundle.HasCompleteDualLensOriginal)throw new ArgumentException("Для Forward нужны оба оригинала.");
        token.ThrowIfCancellationRequested();var inputs=Inputs(bundle);
        string pipelineId=PipelineFor(bundle),preparationId=PreparationFor(bundle);
        string cvPath=Path.Combine(AppContext.BaseDirectory,"Insta360CvBridge.dll");
        string cvSha=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(cvPath)));
        string key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(AnalysisJsonContracts.ForwardIdentity(pipelineId,inputs,calibration,cvSha,preparationId,MediaSdkMotionMetadata.ProviderId))));
        string cachePath=Path.Combine(_cache,key+".json");
        using var source=new MediaSdkApeiPanoramaSource(bundle,calibration,options,acceptedRecipe:true,preferProxy:preferProxy);
        var timing=new MobilePanoMainFrontTiming(source.FramesPerSecond);
        int frameCount=checked((int)Math.Round(source.Duration.TotalSeconds*source.FramesPerSecond,MidpointRounding.AwayFromZero));
        long[] indices=timing.SourceIndices(frameCount).Select(i=>(long)i).ToArray();
        if(indices.Length<2)throw new InvalidDataException("Недостаточно кадров для Forward.");
        if(File.Exists(cachePath))
        {
            try
            {
                await using var stream=File.OpenRead(cachePath);
                var cached=await AnalysisJsonContracts.ReadForwardAsync(stream,token).ConfigureAwait(false);
                if(cached!=null && cached.PipelineId==pipelineId && cached.CacheKey==key && cached.PreparationId==preparationId &&
                    cached.Inputs.SequenceEqual(inputs) && cached.FrameIndices.SequenceEqual(indices) && Valid(cached))
                {progress?.Report(new(indices.Length,indices.Length,"Направление движения из кэша"));return cached with{CachePath=cachePath,LoadedFromCache=true};}
            }
            catch(Exception e)when(e is JsonException or IOException or InvalidDataException or ArgumentException){}
        }
        progress?.Report(new(0,indices.Length,"Чтение стабилизатора"));
        var metadata=await MediaSdkMotionMetadata.ExportAsync(bundle,indices,timing.FramesPerSecond,calibration,options,token,preferProxy:preferProxy).ConfigureAwait(false);
        if(metadata.SourceFrameCount!=frameCount)throw new InvalidDataException("Шкалы кадров SDK и видео различаются.");
        source.Prepare(indices.Select(i=>checked((int)i)).ToArray());
        using var opencv=new SdkOpenCvRgbResizer(options);var session=new MobilePanoForwardSession(opencv);
        var receipts=new List<JToken>();string? previousReceipt=null;int completed=0;
        foreach(var sample in metadata.Samples)
        {
            token.ThrowIfCancellationRequested();progress?.Report(new(completed,indices.Length,"Расчёт направления движения"));
            var frame=await source.ReadAsync(TimeSpan.FromSeconds(sample.FrameIndex/source.FramesPerSecond),1280,640,token).ConfigureAwait(false);
            session.Update(frame.Pixels,1280,640,sample);completed++;
            if(source.LastBatchProvenanceJson is string receipt && receipt!=previousReceipt)
            {var doc=StrictJson.Parse(receipt);receipts.Add(doc.DeepClone());previousReceipt=receipt;}
            progress?.Report(new(completed,indices.Length,"Расчёт направления движения"));
        }
        token.ThrowIfCancellationRequested();progress?.Report(new(completed,indices.Length,"Уточнение и сглаживание направления"));
        var finish=session.Finish();
        var state=session.State;
        var result=new MobilePanoForwardTrackResult(pipelineId,key,source.PreparationId,inputs,frameCount,timing.FramesPerSecond,indices,
            state.Times.ToArray(),state.Quaternions.ToArray(),state.Raw.ToArray(),state.World.ToArray(),finish.Directions,finish.Info,
            metadata.ProvenanceJson,receipts,cachePath,false);
        if(!Valid(result))throw new InvalidDataException("Forward вернул неполную или нечисловую траекторию.");
        if(!inputs.SequenceEqual(Inputs(bundle)))throw new IOException("Запись изменилась во время Forward.");
        Directory.CreateDirectory(_cache);string temporary=cachePath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            await using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                await AnalysisJsonContracts.WriteAsync(stream,AnalysisJsonContracts.Write(result),token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();File.Move(temporary,cachePath,true);
        }
        finally{if(File.Exists(temporary))File.Delete(temporary);}
        return result;
    }
    private static bool Valid(MobilePanoForwardTrackResult value)
    {
        int n=value.FrameIndices.Length;
        if(value.Times.Length!=n||value.Quaternions.Length!=n||value.Raw.Length!=n||value.World.Length!=n||value.Directions.Length!=n||value.Info.Length!=n)return false;
        static bool Finite(MobileAutoDirectionVector v)=>double.IsFinite(v.X)&&double.IsFinite(v.Y)&&double.IsFinite(v.Z);
        for(int i=0;i<n;i++)
        {
            var q=value.Quaternions[i];
            if(!double.IsFinite(value.Times[i])||(i>0&&value.Times[i]<=value.Times[i-1])||!Finite(value.Raw[i])||!Finite(value.World[i])||!Finite(value.Directions[i])||
                !double.IsFinite(q.X)||!double.IsFinite(q.Y)||!double.IsFinite(q.Z)||!double.IsFinite(q.W))return false;
        }
        _=MediaSdkMotionMetadata.Parse(value.MotionProvenanceJson,value.FrameIndices,value.RoundedFps);
        return true;
    }
}
