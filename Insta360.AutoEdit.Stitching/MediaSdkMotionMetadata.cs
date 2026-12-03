using Insta360.AutoEdit.Core.Services;
using System.Diagnostics;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
namespace Insta360.AutoEdit.Stitching;

public sealed record MediaSdkMotionSample(long FrameIndex,long SourceTimestampMs,double RenderTimeMs,long GyroTimestampMs,float[] RawQuaternion);
public sealed record MediaSdkMotionResult(int RoundedFps,long SourceFrameCount,IReadOnlyList<MediaSdkMotionSample> Samples,string ProvenanceJson);

/// <summary>Separate SDK initialization pass querying native source->gyro time
/// and quaternions at the mobile caller's integer gyro timestamp.</summary>
public sealed record MediaSdkAhrsExport(byte[] Data,string MotionProvenanceJson,IReadOnlyList<MediaSdkParserTime> ParserTimeline);

public static class MediaSdkMotionMetadata
{
    public const string ProviderId="sdk-native-mobile-timeline-v1";
    public static MediaSdkMotionResult Parse(string json,IReadOnlyList<long> frames,int roundedFps)
    {
        var document=StrictJson.Parse(json);var root=document;
        if(root.Required("schema").Int32Value()!=1 || root.Required("provider").StringValue()!=ProviderId ||
            root.Required("quaternionLayout").StringValue()!="raw-sdk-float4" || root.Required("roundedFps").Int32Value()!=roundedFps)
            throw new InvalidDataException("Неподдерживаемый контракт данных стабилизатора.");
        long count=root.Required("sourceFrameCount").Int64Value();
        if(frames.Count is <1 or >100000 || roundedFps is <1 or >1000 || count is <1 or >10000000)
            throw new InvalidDataException("Некорректная временная шкала стабилизатора.");
        var values=root.Required("samples").ArrayItems().ToArray();
        if(values.Length!=frames.Count)throw new InvalidDataException("Неполные данные стабилизатора.");
        var samples=new MediaSdkMotionSample[values.Length];
        for(int i=0;i<values.Length;i++)
        {
            var value=values[i];long frame=value.Required("frameIndex").Int64Value();
            long source=value.Required("sourceTimestampMs").Int64Value();
            double render=value.Required("renderTimeMs").DoubleValue();
            long gyro=value.Required("gyroTimestampMs").Int64Value();
            float[] q=value.Required("rawQuaternion").ArrayItems().Select(x=>x.SingleValue()).ToArray();
            if(frame!=frames[i] || frame<0 || frame>=count || (i>0 && frame<=frames[i-1]) ||
                source!=(long)((double)frame/roundedFps*1000) || !double.IsFinite(render) ||
                render<=long.MinValue || render>=long.MaxValue || gyro!=(long)render ||
                q.Length!=4 || q.Any(x=>!float.IsFinite(x)) || q.Sum(x=>(double)x*x)<1e-12)
                throw new InvalidDataException("Некорректный отсчёт стабилизатора.");
            samples[i]=new(frame,source,render,gyro,q);
        }
        return new(roundedFps,count,samples,json);
    }
    public static async Task<MediaSdkMotionResult> ExportAsync(Insta360MediaBundle bundle,IReadOnlyList<long> frameIndices,
        int roundedFps,StitchCalibrationSelection calibration,MediaSdkOptions? options=null,CancellationToken cancellationToken=default,bool preferProxy=false)=>
        (await ExportCoreAsync(bundle,frameIndices,roundedFps,calibration,options,false,cancellationToken,preferProxy).ConfigureAwait(false)).Motion;
    public static async Task<MediaSdkAhrsExport> ExportAhrsAsync(Insta360MediaBundle bundle,StitchCalibrationSelection calibration,
        MediaSdkOptions? options=null,CancellationToken cancellationToken=default)
    {
        var result=await ExportCoreAsync(bundle,[0],30,calibration,options,true,cancellationToken).ConfigureAwait(false);
        return new(result.Ahrs??throw new InvalidDataException("Worker did not return AHRS state."),result.Motion.ProvenanceJson,result.ParserTimes??throw new InvalidDataException("Worker did not return Parser timeline."));
    }
    private static async Task<(MediaSdkMotionResult Motion,byte[]? Ahrs,IReadOnlyList<MediaSdkParserTime>? ParserTimes)> ExportCoreAsync(Insta360MediaBundle bundle,IReadOnlyList<long> frameIndices,
        int roundedFps,StitchCalibrationSelection calibration,MediaSdkOptions? options,bool captureAhrs,CancellationToken cancellationToken,bool preferProxy=false)
    {
        ArgumentNullException.ThrowIfNull(bundle);ArgumentNullException.ThrowIfNull(frameIndices);
        bool lrv=preferProxy&&bundle.HasProxy&&!captureAhrs;
        string[] inputs=lrv?[bundle.ProxyPath!]:bundle.OriginalPaths;
        if(!bundle.HasCompleteDualLensOriginal)throw new InvalidOperationException("Для стабилизатора нужны оба оригинала.");
        long[] frames=frameIndices.ToArray();
        if(frames.Length is <1 or >100000 || roundedFps is <1 or >1000)throw new ArgumentException("Некорректный запрос стабилизатора.");
        for(int i=0;i<frames.Length;i++)if(frames[i]<0 || (i>0 && frames[i]<=frames[i-1]))throw new ArgumentException("Индексы должны возрастать.");
        options??=MediaSdkOptions.Discover();
        if(!OperatingSystem.IsWindows() || !File.Exists(options.WorkerPath)||!File.Exists(Path.Combine(options.RuntimeDirectory,"MediaSDK.dll")))
            throw new InvalidOperationException("Не найден MediaSDK worker/runtime.");
        foreach(var path in inputs)if(!File.Exists(path))throw new FileNotFoundException("Не найден оригинал.",path);
        string workspace=options.FrameWorkspaceDirectory??ApplicationStoragePaths.Work;
        string directory=Path.Combine(workspace,"sdk-motion-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string manifest=Path.Combine(directory,"frames.txt");
            await File.WriteAllLinesAsync(manifest,frames.Select(f=>f.ToString(CultureInfo.InvariantCulture)),cancellationToken).ConfigureAwait(false);
            var start=new ProcessStartInfo(options.WorkerPath){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,WorkingDirectory=directory};
            const int nativeTimeout=180000;
            string[] args=[captureAhrs?"--forward-imu-state":lrv?"--forward-lrv-motion":"--forward-motion",Path.GetFullPath(inputs[0]),lrv?"-":Path.GetFullPath(inputs[1]),directory,
                "1280","640",manifest,((int)MediaSdkCalibrationMap.Resolve(calibration)).ToString(CultureInfo.InvariantCulture),"1",
                nativeTimeout.ToString(CultureInfo.InvariantCulture),roundedFps.ToString(CultureInfo.InvariantCulture)];
            foreach(var argument in args)start.ArgumentList.Add(argument);
            start.Environment["PATH"]=options.RuntimeDirectory+Path.PathSeparator+Environment.GetEnvironmentVariable("PATH");
            start.Environment["INSTA360_MEDIASDK_MODELS"]=options.ModelsDirectory;
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);timeout.CancelAfter(nativeTimeout+20000);
            using var process=Process.Start(start)??throw new InvalidOperationException("Не удалось запустить SDK worker.");
            Task<string> stdout=process.StandardOutput.ReadToEndAsync(),stderr=process.StandardError.ReadToEndAsync();
            using var cancel=timeout.Token.Register(()=>{try{process.Kill(entireProcessTree:true);}catch(InvalidOperationException){}});
            try {await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);}
            catch(OperationCanceledException)
            {
                try{process.Kill(entireProcessTree:true);}catch(InvalidOperationException){}
                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                await Task.WhenAll(stdout,stderr).ConfigureAwait(false);cancellationToken.ThrowIfCancellationRequested();
                throw new TimeoutException("MediaSDK не завершил чтение стабилизатора.");
            }
            string logs=await stdout.ConfigureAwait(false)+await stderr.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if(process.ExitCode!=0)throw new InvalidOperationException($"MediaSDK motion ({process.ExitCode}): {logs[^Math.Min(logs.Length,3000)..]}");
            string path=Path.Combine(directory,"forward-motion.json");
            if(!File.Exists(path)||new FileInfo(path).Length>64*1024*1024)throw new InvalidDataException("Worker не вернул данные стабилизатора.");
            _=AcceptedFramePreparationReceipt.Parse(await File.ReadAllTextAsync(Path.Combine(directory,"preparation.json"),cancellationToken).ConfigureAwait(false),1,lrv?MediaSdkFrameBatch.AcceptedLrvPreparationId:MediaSdkFrameBatch.AcceptedPreparationId);
            var motion=Parse(await File.ReadAllTextAsync(path,cancellationToken).ConfigureAwait(false),frames,roundedFps);
            byte[]? ahrs=null;IReadOnlyList<MediaSdkParserTime>? parserTimes=null;
            if(captureAhrs)
            {
                string ahrsPath=Path.Combine(directory,"forward-ahrs.bin");
                if(!File.Exists(ahrsPath)||new FileInfo(ahrsPath).Length is <56 or >120000056)throw new InvalidDataException("Worker returned invalid AHRS state length.");
                ahrs=await File.ReadAllBytesAsync(ahrsPath,cancellationToken).ConfigureAwait(false);
                string timelinePath=Path.Combine(directory,"forward-parser-timeline.bin");
                if(!File.Exists(timelinePath)||new FileInfo(timelinePath).Length is <16 or >160000016)throw new InvalidDataException("Invalid SDK Parser timeline length.");
                parserTimes=MediaSdkParserTimeline.Parse(await File.ReadAllBytesAsync(timelinePath,cancellationToken).ConfigureAwait(false));
                if(parserTimes.Count!=motion.SourceFrameCount)throw new InvalidDataException("Parser source frame counts differ.");
            }
            return(motion,ahrs,parserTimes);
        }
        finally {Directory.Delete(directory,recursive:true);}
    }
}
