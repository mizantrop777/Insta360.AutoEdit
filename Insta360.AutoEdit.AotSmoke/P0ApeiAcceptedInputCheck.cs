using System.Security.Cryptography;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.Container;
using Insta360.AutoEdit.MobileCompat.ExtraMetadataProtobuf;
using Insta360.AutoEdit.Stitching;
using Newtonsoft.Json.Linq;

internal static class P0ApeiAcceptedInputCheck
{
    // An opt-in production runtime check: real originals and real models. It does
    // not run MAIN again, synthesize, export, or access any connected phone.
    internal static async Task<int> RunAsync(string input, string output)
    {
        output=Path.GetFullPath(output);Directory.CreateDirectory(output);
        var resolver=new Insta360MediaBundleResolver();
        var bundle=resolver.ResolveFiles(resolver.ExpandRecordingFiles([input])).Single();
        if(!bundle.HasCompleteDualLensOriginal)throw new InvalidDataException("Both originals required.");
        var calibration=new StitchCalibrationSelection(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault);
        var options=MediaSdkOptions.Discover() with {FrameWorkspaceDirectory=Path.Combine(output,"frames")};
        using var media=NativeMediaFile.Open(bundle.OriginalPaths[0]);
        var info=media.Info;
        using var container=Insta360ExtraInfoReader.Open(bundle.OriginalPaths[0]);
        var metadata=ExtraMetadata.Parser.ParseFrom(container.ReadFrame(1));
        int count=metadata.AutoClipPara?.TotalFrame is >0?checked((int)metadata.AutoClipPara.TotalFrame):checked((int)(info.Duration.TotalSeconds*info.FrameRate));
        var source=new MobilePanoApeiBackendSource(new MobilePanoMainFrontTiming(info.FrameRate).FramesPerSecond,
            info.Width==info.Height?checked(info.Width*2):info.Width,info.Height,count,bundle.OriginalPaths[0]);
        var models=MobileApeiModelLocator.FindStandard(AppContext.BaseDirectory)??throw new FileNotFoundException("Standard model missing.");
        string mainModels=MobilePanoMainModelLocator.Find(AppContext.BaseDirectory)??throw new FileNotFoundException("Riding models missing.");
        var cycling=await new MobilePanoCyclingAnalysis(mainModels).AnalyzeAcceptedAsync(bundle,calibration,options,cancellationToken:default);
        Console.WriteLine($"Real source {info.Duration.TotalSeconds:R}s; riding={cycling.IsCycling}");
        using var session=new MobileApeiFrontendSession(models,Path.Combine(output,"cache"));
        var progress=new InlineProgress<MobileApeiFrontendProgress>(p=>{if(p.ProcessedFrameCount%32==0||p.ProcessedFrameCount==p.TotalFrameCount)Console.WriteLine($"APEI frames {p.ProcessedFrameCount}/{p.TotalFrameCount}");});
        var first=await MobilePanoApeiAnalysisService.RunAsync(session,bundle,calibration,options,source,cycling.IsCycling,progress);
        byte[] front=await File.ReadAllBytesAsync(first.Frontend.CachePath),one=await File.ReadAllBytesAsync(first.OneShotPath);
        var parsed=MobileApeiFrontendResultCodec.Parse(front);
        if(parsed.ResultMap.Entries.Count!=first.Frontend.AnalyzedFrameCount)throw new InvalidDataException("Saved frontend differs.");
        if(first.Backend.OneShot.Views.SelectMany(a=>a.Tracks).SelectMany(t=>t.Views).Any(v=>v.Geometry.Any(d=>!double.IsFinite(d))))throw new InvalidDataException("Nonfinite trajectory.");
        var second=await MobilePanoApeiAnalysisService.RunAsync(session,bundle,calibration,options,source,cycling.IsCycling);
        byte[] replayFront=await File.ReadAllBytesAsync(second.Frontend.CachePath),replayOne=await File.ReadAllBytesAsync(second.OneShotPath);
        if(!second.Frontend.LoadedFromCache||!front.SequenceEqual(replayFront)||!one.SequenceEqual(replayOne))throw new InvalidDataException("Cache replay changed analysis or trajectories.");
        var report=new JObject{
            ["status"]="PASS",["scope"]="real originals -> accepted frames -> actual Standard MNN -> frontend apei.pb -> OneShot -> aspect8 proposals; second complete-cache replay byte-exact; no MAIN/filter/synthesis/export parity claim",
            ["revision"]=MobilePanoApeiAnalysisService.AlgorithmRevision,["source"]=source.Name,["durationSeconds"]=info.Duration.TotalSeconds,
            ["sourceFrames"]=source.TotalFrames,["riding"]=cycling.IsCycling,["samples"]=first.Frontend.AnalyzedFrameCount,
            ["frontendPath"]=first.Frontend.CachePath,["frontendSha256"]=Convert.ToHexString(SHA256.HashData(front)),
            ["oneShotPath"]=first.OneShotPath,["oneShotSha256"]=Convert.ToHexString(SHA256.HashData(one)),
            ["aspects"]=new JArray(first.Backend.OneShot.Views.Select(a=>a.Aspect)),["proposals"]=first.Backend.Segments.Count,
            ["secondRunFromCache"]=second.Frontend.LoadedFromCache};
        await File.WriteAllTextAsync(Path.Combine(output,"runtime-check.json"),report.ToString());
        Console.WriteLine(report.ToString());return 0;
    }
    private sealed class InlineProgress<T>(Action<T> report):IProgress<T>{public void Report(T value)=>report(value);}
}
