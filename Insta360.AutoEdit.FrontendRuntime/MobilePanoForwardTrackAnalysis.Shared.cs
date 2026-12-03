using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed partial class MobilePanoForwardTrackAnalysis
{
    public SharedPreparedFrames ObservePreparedFrames(Insta360MediaBundle bundle,StitchCalibrationSelection calibration,
        MediaSdkOptions options,IProgress<MobilePanoForwardProgress>? progress=null)=>new(this,bundle,calibration,options,progress);

    /// <summary>Consumes exactly the normal Forward sequence without a second
    /// ERP export. PanoEditFrontProcessor.AnalyzeCore feeds Forward before MAIN.
    /// Unstarted (MAIN cache-hit) and partial sequences never publish a cache.</summary>
    public sealed class SharedPreparedFrames : IAsyncDisposable
    {
        private readonly MobilePanoForwardTrackAnalysis _owner;
        private readonly Insta360MediaBundle _bundle;
        private readonly StitchCalibrationSelection _calibration;
        private readonly MediaSdkOptions _options;
        private readonly IProgress<MobilePanoForwardProgress>? _progress;
        private MobilePanoMainAnalysisInput[] _inputs=[];
        private long[] _indices=[];
        private IReadOnlyList<MediaSdkMotionSample> _samples=[];
        private int _sourceFrames,_roundedFps,_processed;
        private string _key="",_cachePath="",_motion="",_pipelineId="",_preparationId="";
        private string? _priorReceipt;
        private readonly List<JToken> _receipts=[];
        private SdkOpenCvRgbResizer? _opencv;
        private MobilePanoForwardSession? _session;
        private MobilePanoForwardTrackResult? _cached,_finished;
        private bool _started,_lockHeld,_sealed,_disposed;
        internal SharedPreparedFrames(MobilePanoForwardTrackAnalysis owner,Insta360MediaBundle bundle,
            StitchCalibrationSelection calibration,MediaSdkOptions options,IProgress<MobilePanoForwardProgress>? progress)
            =>(_owner,_bundle,_calibration,_options,_progress)=(owner,bundle,calibration,options,progress);
        public int ProcessedSamples=>_processed;
        public int ExpectedSamples=>_indices.Length;
        private async Task InitializeAsync(CancellationToken token)
        {
            await _owner._gate.WaitAsync(token).ConfigureAwait(false);_lockHeld=true;_started=true;
            if(!_bundle.HasCompleteDualLensOriginal)throw new ArgumentException("Для Forward нужны оба оригинала.");
            _pipelineId=_owner.PipelineFor(_bundle);_preparationId=_owner.PreparationFor(_bundle);
            _inputs=_owner.Inputs(_bundle);var inputs=_inputs;var calibration=_calibration;
            string cvSha=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Insta360CvBridge.dll"))));
            _key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(AnalysisJsonContracts.ForwardIdentity(_pipelineId,inputs,calibration,cvSha,_preparationId,MediaSdkMotionMetadata.ProviderId))));
            _cachePath=Path.Combine(_owner._cache,_key+".json");
            using var source=new MediaSdkApeiPanoramaSource(_bundle,_calibration,_options,acceptedRecipe:true,preferProxy:_owner.PreferProxy);
            var timing=new MobilePanoMainFrontTiming(source.FramesPerSecond);_roundedFps=timing.FramesPerSecond;
            _sourceFrames=checked((int)Math.Round(source.Duration.TotalSeconds*source.FramesPerSecond,MidpointRounding.AwayFromZero));
            _indices=timing.SourceIndices(_sourceFrames).Select(i=>(long)i).ToArray();
            if(_indices.Length<2)throw new InvalidDataException("Недостаточно кадров для Forward.");
            if(File.Exists(_cachePath))
            {
                try
                {
                    await using var stream=File.OpenRead(_cachePath);
                    var cached=await AnalysisJsonContracts.ReadForwardAsync(stream,token).ConfigureAwait(false);
                    if(cached is not null&&cached.PipelineId==_pipelineId&&cached.CacheKey==_key&&cached.PreparationId==_preparationId&&
                        cached.Inputs.SequenceEqual(inputs)&&cached.FrameIndices.SequenceEqual(_indices)&&Valid(cached))
                    {_cached=cached with{CachePath=_cachePath,LoadedFromCache=true};return;}
                }
                catch(Exception e)when(e is JsonException or IOException or InvalidDataException or ArgumentException){}
            }
            _progress?.Report(new(0,_indices.Length,"Чтение стабилизатора для общего прохода"));
            var metadata=await MediaSdkMotionMetadata.ExportAsync(_bundle,_indices,_roundedFps,_calibration,_options,token,preferProxy:_owner.PreferProxy).ConfigureAwait(false);
            if(metadata.SourceFrameCount!=_sourceFrames||metadata.Samples.Count!=_indices.Length)throw new InvalidDataException("Неполная шкала кадров общего прохода.");
            _samples=metadata.Samples;_motion=metadata.ProvenanceJson;
            _opencv=new(_options);_session=new(_opencv);
        }
        public async ValueTask ObserveAsync(int sourceFrameIndex,byte[] rgb,string? provenance,CancellationToken token)
        {
            ObjectDisposedException.ThrowIf(_disposed,this);token.ThrowIfCancellationRequested();
            if(_sealed)throw new InvalidOperationException("Shared Forward is already complete.");
            if(!_started)await InitializeAsync(token).ConfigureAwait(false);
            if(_cached is not null)return;
            if(_processed>=_indices.Length||_indices[_processed]!=sourceFrameIndex)throw new InvalidDataException("Нарушен порядок кадров общего прохода.");
            if(provenance is not null&&provenance!=_priorReceipt)
            {
                var document=StrictJson.Parse(provenance);
                _=AcceptedFramePreparationReceipt.Parse(provenance,document.Required("completedFrameCount").Int32Value(),_preparationId);
                _receipts.Add(document.DeepClone());_priorReceipt=provenance;
            }
            _session!.Update(rgb,1280,640,_samples[_processed]);_processed++;
            _progress?.Report(new(_processed,_indices.Length,"Расчёт направления в общем проходе"));
        }
        public async Task<MobilePanoForwardTrackResult?> CompleteAsync(CancellationToken token=default)
        {
            ObjectDisposedException.ThrowIf(_disposed,this);token.ThrowIfCancellationRequested();
            if(_finished is not null)return _finished;
            if(!_started)return null; // MAIN resumed without decoding; use independent Forward cache/run.
            if(_cached is not null){_sealed=true;Release();return _finished=_cached;}
            if(_processed!=_indices.Length)throw new InvalidDataException("Нельзя сохранить неполный общий проход Forward.");
            var finish=_session!.Finish();var state=_session.State;
            var result=new MobilePanoForwardTrackResult(_pipelineId,_key,_preparationId,_inputs,_sourceFrames,_roundedFps,_indices,
                state.Times.ToArray(),state.Quaternions.ToArray(),state.Raw.ToArray(),state.World.ToArray(),finish.Directions,finish.Info,_motion,_receipts,_cachePath,false);
            if(!Valid(result))throw new InvalidDataException("Forward вернул неполную или нечисловую траекторию.");
            if(!_inputs.SequenceEqual(_owner.Inputs(_bundle)))throw new IOException("Запись изменилась во время Forward.");
            Directory.CreateDirectory(_owner._cache);string temporary=_cachePath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                await using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    await AnalysisJsonContracts.WriteAsync(stream,AnalysisJsonContracts.Write(result),token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();File.Move(temporary,_cachePath,true);
            }
            finally{if(File.Exists(temporary))File.Delete(temporary);}
            _sealed=true;_finished=result;Release();return result;
        }
        private void Release()
        {
            try{_opencv?.Dispose();}finally{_opencv=null;if(_lockHeld){_lockHeld=false;_owner._gate.Release();}}
        }
        public ValueTask DisposeAsync(){if(!_disposed){_disposed=true;Release();}return ValueTask.CompletedTask;}
    }
}
