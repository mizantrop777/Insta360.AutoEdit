using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoDirection;
using Insta360.AutoEdit.Stitching;
using Insta360.AutoEdit.MobileCompat.Container;
using Insta360.AutoEdit.MobileCompat.ExtraMetadataProtobuf;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoForwardProposalResult(string PipelineId,string TrackCacheKey,string BufferPath,
    string BufferSha256,int PositionCount,int DenseCount,int GyroCount,int AhrsCount,int ImuIntervalCount,
    double AssetFramesPerSecond,float StartMicroseconds,string MotionProvenanceJson)
{
    public int ParserFrameCount {get;init;}
    [JsonIgnore] public MobilePanoMainProposal? InputProposal {get;init;}
    [JsonIgnore] public IReadOnlyList<MobilePanoBottomPoint> BottomPoints {get;init;}=[];
    public string BottomPointsPath {get;init;}=string.Empty;
    public string BottomPointsSha256 {get;init;}=string.Empty;
}

/// <summary>Normal Finish2 following the completed Forward track: original IMU
/// selection, dense source-FPS interpolation and TransformForwardData. The output
/// remains a pre-Parser proposal, not Filter output or a montage.</summary>
public sealed class MobilePanoForwardProposalAnalysis(string outputDirectory)
{
    public const string PipelineId="mobile-2.34.7-forward-proposal-v2";
    public async Task<MobilePanoForwardProposalResult> AnalyzeAsync(Insta360MediaBundle bundle,
        MobilePanoForwardTrackResult track,StitchCalibrationSelection calibration,MediaSdkOptions options,
        IProgress<string>? progress=null,CancellationToken cancellationToken=default)
    {
        bool proxy=track.PipelineId==MobilePanoForwardTrackAnalysis.PipelineId+"-lrv-v1";
        bool supported=proxy?bundle.HasProxy&&track.PreparationId==MediaSdkFrameBatch.AcceptedLrvPreparationId:
            track.PipelineId==MobilePanoForwardTrackAnalysis.PipelineId&&track.PreparationId==MediaSdkFrameBatch.AcceptedPreparationId;
        if(!supported||track.Times.Length<2||track.Directions.Length!=track.Times.Length||track.Info.Length!=track.Times.Length)
            throw new InvalidDataException("Неполная или устаревшая траектория Forward.");
        void CheckInputs()
        {
            var inputs=MediaSdkApeiPanoramaSource.AnalysisDependencyPaths(bundle,proxy).Select(path=>{var f=new FileInfo(Path.GetFullPath(path));return new MobilePanoMainAnalysisInput(f.FullName,f.Length,f.LastWriteTimeUtc.Ticks);});
            if(!inputs.SequenceEqual(track.Inputs))throw new IOException("Исходные файлы Forward изменились.");
            cancellationToken.ThrowIfCancellationRequested();
        }
        CheckInputs();progress?.Report("Чтение инерциальных данных");
        var captured=await MediaSdkMotionMetadata.ExportAhrsAsync(bundle,calibration,options,cancellationToken).ConfigureAwait(false);
        return await Task.Run(async()=>
        {
            CheckInputs();var data=MobilePanoForwardImuDataReader.Read(captured.Data,bundle.OriginalPaths[0]);
            progress?.Report("Отбор инерциальных интервалов");
            var selected=MobileImuClipSelection.Select(data.GyroRecords,data.GyroType,data.Ahrs.Count,
                t=>data.Ahrs.At(t).Quaternion,BitConverter.Int64BitsToDouble(0x3f8eb851eb851eb8));
            if(selected.Code!=0)throw new InvalidDataException($"IMU selection failed: {selected.Code}");
            cancellationToken.ThrowIfCancellationRequested();
            using var media=NativeMediaFile.Open(bundle.OriginalPaths[0]);var info=media.Info;
            progress?.Report("Формирование предложений направления");
            var dense=MobilePanoForwardResampler.Resample(track.Times,track.Directions,info.FrameRate);
            var flags=track.Info.Select(i=>new MobilePanoForwardFlag((float)i.Time,i.Valid?1:0)).ToArray();
            var gyro=data.GyroRecords.Select(g=>new MobilePanoForwardGyroGate(g[9],g[3],g[4],g[5])).ToArray();
            // GetFirstFrameTimeOffsetMs (ExtraInfoAsset 535fd38) divides packed
            // timestamps by 1000; Finish2 multiplies its DOUBLE result by 1000
            // before passing FLOAT S0. Preserve both operations.
            double offsetMs=data.Packed?(double)data.FirstTimestampRaw/1000:data.FirstTimestampRaw;
            float start=(float)(offsetMs*1000);
            var proposal=MobilePanoForwardTransformer.Transform(dense,flags,gyro,start,bundle.OriginalPaths[0],track.RoundedFps,
                info.Width==info.Height?checked(info.Width*2):info.Width,info.Height,
                selected.Intervals.Select(i=>new MobilePanoForwardInterval(i.Start,i.End)).ToArray(),data.Packed?1000000:1000);
            byte[] buffer=MobilePanoMainBufferWriter.Serialize([proposal]);CheckInputs();
            using var container=Insta360ExtraInfoReader.Open(bundle.OriginalPaths[0]);
            var metadata=ExtraMetadata.Parser.ParseFrom(container.ReadFrame(1));
            // generateForward uses AssetInfo auto-clip total_frame when nonzero;
            // otherwise truncates the container duration * source rational FPS.
            int parserCount=metadata.AutoClipPara?.TotalFrame is >0?checked((int)metadata.AutoClipPara.TotalFrame):checked((int)(info.Duration.TotalSeconds*info.FrameRate));
            progress?.Report("Нижние точки панорамы");
            // Current JNI nativeSetConfig2eed3bc..d788: missing normal bottom
            // data falls back to parseBottomPointsX3 using proposal geometry/FPS,
            // source duration and the DOUBLE first-frame offset. Source PTS comes
            // from the SDK table, never frameIndex / rounded FPS.
            int bottomFps=metadata.AutoClipPara?.Fps is >0?checked((int)metadata.AutoClipPara.Fps):track.RoundedFps;
            string battery=metadata.BatteryType switch{0=>"THICK",1=>"THIN",2=>"VERTICAL",_=>string.Empty};
            var bottomRunner=new MobilePanoBottomPointRunner(proposal.SourceWidth,proposal.SourceHeight,bottomFps,battery,false);
            var picker=MobileClipVideoTimePicker.Select(captured.ParserTimeline.Select(t=>new MobileClipFrameTime(0,t.SourceTimestampMs,t.SourceTimestampMs)).ToArray(),0,(int)(info.Duration.TotalSeconds*1000));
            int bottomIndex=0;
            foreach(var time in picker)
            {
                if((bottomIndex&255)==0)cancellationToken.ThrowIfCancellationRequested();
                while(bottomIndex<captured.ParserTimeline.Count&&captured.ParserTimeline[bottomIndex].SourceTimestampMs!=time.SourceTimestampMs)bottomIndex++;
                if(bottomIndex>=captured.ParserTimeline.Count)throw new InvalidDataException("Picker/SDK source clocks differ.");
                var mapped=captured.ParserTimeline[bottomIndex++];
                var matrix=data.Ahrs.MatrixAt(mapped.GyroTimestampMs/1000,data.GyroType);
                bottomRunner.Add((float)(mapped.GyroTimestampMs/1000-offsetMs/1000),matrix.ColumnMajor);
            }
            var (bottomCode,bottomPoints)=bottomRunner.Complete(parserCount);
            if(bottomCode!=0||bottomPoints.Any(p=>!float.IsFinite(p.X)||!float.IsFinite(p.Y)))throw new InvalidDataException($"Bottom point processing failed: {bottomCode}");
            byte[] bottomBuffer=new byte[checked(bottomPoints.Length*8)];
            for(int i=0;i<bottomPoints.Length;i++)
            {
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(bottomBuffer.AsSpan(i*8),bottomPoints[i].X);
                System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(bottomBuffer.AsSpan(i*8+4),bottomPoints[i].Y);
            }
            string key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(PipelineId+track.CacheKey)));
            string directory=Path.GetFullPath(outputDirectory);Directory.CreateDirectory(directory);
            string path=Path.Combine(directory,key+".bin"),temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            var result=new MobilePanoForwardProposalResult(PipelineId,track.CacheKey,path,Convert.ToHexString(SHA256.HashData(buffer)),
                proposal.Positions.Count,dense.Length,data.GyroRecords.Length,data.Ahrs.Count,selected.Intervals.Length,info.FrameRate,start,captured.MotionProvenanceJson)
                {ParserFrameCount=parserCount,InputProposal=proposal,BottomPoints=bottomPoints,BottomPointsPath=path+".bottom.f32",BottomPointsSha256=Convert.ToHexString(SHA256.HashData(bottomBuffer))};
            try
            {
                await File.WriteAllBytesAsync(temporary,buffer,cancellationToken).ConfigureAwait(false);CheckInputs();File.Move(temporary,path,true);
                await File.WriteAllBytesAsync(temporary,bottomBuffer,cancellationToken).ConfigureAwait(false);CheckInputs();File.Move(temporary,result.BottomPointsPath,true);
                await File.WriteAllTextAsync(temporary,AnalysisJsonContracts.Serialize(AnalysisJsonContracts.Write(result)),cancellationToken).ConfigureAwait(false);CheckInputs();File.Move(temporary,path+".json",true);
            }
            finally{if(File.Exists(temporary))File.Delete(temporary);}
            return result;
        },cancellationToken).ConfigureAwait(false);
    }
}
