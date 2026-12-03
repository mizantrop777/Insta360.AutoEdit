using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.ModelRuntime;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoCyclingFrame(int SourceFrameIndex,string RgbSha256,IReadOnlyList<string> Classes);
public sealed record MobilePanoCyclingResult(bool IsCycling,int RiderFrames,int VehicleFrames,string PreparationId,
    IReadOnlyList<MobilePanoCyclingFrame> Frames,IReadOnlyList<MobilePanoMainAnalysisArtifact> Models,IReadOnlyList<JToken> PreparationReceipts);

/// <summary>Current RidingClassifyContext: two actual models, MMDetection NMS,
/// five sparse frames and the existing original substring/counter decision.
/// Does not apply Decider's person/chest, panorama NMS or small-object filters.</summary>
public sealed class MobilePanoCyclingAnalysis(string modelDirectory,MnnExecutionOptions? execution=null)
{
    public async Task<MobilePanoCyclingResult> AnalyzeAcceptedAsync(Insta360MediaBundle bundle,StitchCalibrationSelection calibration,
        MediaSdkOptions options,IProgress<double>? progress=null,CancellationToken cancellationToken=default)
    {
        return await Task.Run(async()=>
        {
            using var source=new MediaSdkApeiPanoramaSource(bundle,calibration,options,acceptedRecipe:true);
            int[] indices=MobileApeiCyclingFrameIndexCalculator.Build(source.Duration.TotalSeconds,source.FramesPerSecond);
            if(source.Duration<=TimeSpan.Zero) throw new InvalidDataException("Empty cycling source.");
            source.Prepare(indices.Distinct().ToArray());
            using var cv=new SdkOpenCvRgbResizer(options);
            var contracts=new[]{MobilePanoMainModelContract.ObservedMainModels.Single(c=>c.Role==MobilePanoMainModelRole.Person),MobilePanoMainModelContract.ObservedMainModels.Single(c=>c.Role==MobilePanoMainModelRole.VehicleSport)};
            using var person=new MobilePanoMainModelRunner(contracts[0],modelDirectory,4,execution);
            using var vehicle=new MobilePanoMainModelRunner(contracts[1],modelDirectory,4,execution);
            var classifier=new MobileApeiCyclingClassifier();var frames=new List<MobilePanoCyclingFrame>();var receipts=new List<JToken>();string? previousReceipt=null;
            progress?.Report(0);
            foreach(int index in indices)
            {
                cancellationToken.ThrowIfCancellationRequested();var frame=await source.ReadAsync(TimeSpan.FromSeconds(index/source.FramesPerSecond),1280,640,cancellationToken).ConfigureAwait(false);
                float[] tensor=MobilePanoMainTensorPreprocessor.FromRgb24(frame.Pixels,1280,640);
                var labels=new List<string>();
                foreach(var runner in new[]{person,vehicle})
                {
                    cancellationToken.ThrowIfCancellationRequested();var profile=MobilePanoMainDetectorProfile.For(runner.Contract.Role);
                    var raw=MobilePanoMainYoloX.DecodeBeforeNms(runner.Contract,runner.RunPreparedTensor(tensor));
                    float threshold=runner.Contract.Role==MobilePanoMainModelRole.Person ? MobileApeiCyclingModelCatalog.PersonScoreThreshold:MobileApeiCyclingModelCatalog.VehicleScoreThreshold;
                    var selected=MobilePanoMainYoloX.SelectMultiClassNms(raw,1280,threshold,MobilePanoMainDetectorProfile.ModelNmsThreshold,MobilePanoMainDetectorProfile.TopK);
                    labels.AddRange(selected.Select(i=>profile.ClassNames[raw[i].ClassIndex]));
                }
                classifier.Feed(labels);frames.Add(new(index,Convert.ToHexString(SHA256.HashData(frame.Pixels)),labels.AsReadOnly()));
                if(source.LastBatchProvenanceJson is string receipt && receipt!=previousReceipt)
                {var doc=StrictJson.Parse(receipt);receipts.Add(doc.DeepClone());previousReceipt=receipt;}
                cancellationToken.ThrowIfCancellationRequested();progress?.Report(frames.Count/5d);
            }
            var artifacts=contracts.Select(c=>new MobilePanoMainAnalysisArtifact(c.FileName,Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(modelDirectory,c.FileName)))))).ToArray();
            return new MobilePanoCyclingResult(classifier.GetIsRiding(),classifier.RiderFrameCount,classifier.VehicleFrameCount,source.PreparationId,frames.AsReadOnly(),artifacts,receipts);
        },cancellationToken).ConfigureAwait(false);
    }
}
