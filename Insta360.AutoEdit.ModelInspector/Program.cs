using Insta360.AutoEdit.Core.Services;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;
using MobilePanoProposalsBufferCodec = Insta360.AutoEdit.MobileCompat.FlatBuffers.MobilePanoProposalsBufferCodec;
using Insta360.AutoEdit.ModelCompat;
using Insta360.AutoEdit.Stitching;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.ModelRuntime;

if (args.Length == 2 && args[0] == "--source-info")
{
    using var media = NativeMediaFile.Open(Path.GetFullPath(args[1]));
    Console.WriteLine(InspectorJson.Serialize(new JObject{["durationSeconds"]=InspectorValue.Wrap(media.Info.Duration.TotalSeconds),["fps"]=InspectorValue.Wrap(media.Info.FrameRate),["width"]=InspectorValue.Wrap(media.Info.Width),["height"]=InspectorValue.Wrap(media.Info.Height )}));
    return 0;
}

if(args.Length==6 && args[0]=="--main-cycling-accepted")
{
    string front=Path.GetFullPath(args[1]),back=Path.GetFullPath(args[2]),report=Path.GetFullPath(args[4]);if(File.Exists(report)) throw new IOException("Report exists.");
    var service=new MobilePanoCyclingAnalysis(Path.GetFullPath(args[3]));var bundle=new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);
    var options=MediaSdkOptions.Discover() with {FrameWorkspaceDirectory=Path.GetFullPath(args[5])};
    var result=await service.AnalyzeAcceptedAsync(bundle,new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,new Progress<double>(f=>Console.Error.WriteLine($"Cycling {f*100:F0}%")));
    using var stream=new FileStream(report,FileMode.CreateNew,FileAccess.Write,FileShare.None);await InspectorJson.SerializeAsync(stream,result,Formatting.Indented);Console.WriteLine(InspectorJson.Serialize(new JObject{["IsCycling"]=InspectorValue.Wrap(result.IsCycling),["RiderFrames"]=InspectorValue.Wrap(result.RiderFrames),["VehicleFrames"]=InspectorValue.Wrap(result.VehicleFrames),["frames"]=InspectorValue.Wrap(result.Frames.Count)}));return 0;
}

// Finalize a completed explicit Observer report without rerunning models.
if(args.Length==4 && args[0]=="--main-finalize-observer-report")
{
    var input=StrictJson.Parse(File.ReadAllBytes(args[1]));var root=input;
    if(!root.Required("fullMainAnalysisCompleted").BooleanValue() || root.Required("processedMainSamples").Int32Value()!=root.Required("totalMainSamples").Int32Value()) throw new InvalidDataException("Completed MAIN report required.");
    var results=root.Required("results").ArrayItems().Select(AnalysisJsonContracts.ReadMobilePanoMainProposalResult).ToArray() ?? throw new InvalidDataException("No results.");
    using var media=NativeMediaFile.Open(args[2]);string outputPath=Path.GetFullPath(args[3]);
    var proposals=MobilePanoMainFrontResult.Assemble(results,Path.GetFullPath(args[2]),media.Info.Width,media.Info.Height,new MobilePanoMainFrontTiming(root.Required("sourceFramesPerSecond").DoubleValue()).FramesPerSecond);
    byte[] bytes=MobilePanoMainBufferWriter.Serialize(proposals.Values);var parsed=MobilePanoProposalsBufferCodec.Parse(bytes);
    using(var output=new FileStream(outputPath,FileMode.CreateNew,FileAccess.Write,FileShare.None)) await output.WriteAsync(bytes);
    Console.WriteLine(InspectorJson.Serialize(new JObject{["outputPath"]=InspectorValue.Wrap(outputPath),["proposals"]=InspectorValue.Wrap(parsed.Proposals.Count),["positions"]=InspectorValue.Wrap(parsed.Proposals.Sum(p=>p.Positions.Count)),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))),["Length"]=InspectorValue.Wrap(bytes.Length)}));return 0;
}

// Full normal MAIN observer on accepted original-pair frames. A nonzero limit
// deliberately produces a bounded control and never claims full-recording analysis.
if (args.Length==7 && args[0]=="--main-observer-accepted")
{
    string front=Path.GetFullPath(args[1]),back=Path.GetFullPath(args[2]),models=Path.GetFullPath(args[3]),reportPath=Path.GetFullPath(args[4]);
    int maximumSamples=int.Parse(args[6],CultureInfo.InvariantCulture);if (maximumSamples<0) throw new ArgumentOutOfRangeException(nameof(maximumSamples));
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    var bundle=new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);var options=MediaSdkOptions.Discover() with {FrameWorkspaceDirectory=Path.GetFullPath(args[5])};
    using var source=new MediaSdkApeiPanoramaSource(bundle,new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,acceptedRecipe:true);
    var sampling=new MobilePanoMainFrontTiming(source.FramesPerSecond);int sourceFrames=checked((int)Math.Round(source.Duration.TotalSeconds*source.FramesPerSecond,MidpointRounding.AwayFromZero));
    int[] all=sampling.SourceIndices(sourceFrames);
    int[] indices=maximumSamples==0 ? all:all.Take(maximumSamples).ToArray();source.Prepare(indices);
    using var observer=new MobilePanoMainObserverSession(models,options,sampling.FramesPerSecond);
    var hashes=new List<object>();var receipts=new List<JToken>();string? priorReceipt=null;var watch=System.Diagnostics.Stopwatch.StartNew();
    int processed=0;
    foreach (int index in indices)
    {
        var frame=await source.ReadAsync(TimeSpan.FromSeconds(index/source.FramesPerSecond),1280,640);
        hashes.Add(new JObject{["sourceFrameIndex"]=InspectorValue.Wrap(index),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(frame.Pixels)))});
        observer.ProcessFrame(index,frame.Pixels);processed++;
        if (source.LastBatchProvenanceJson is string receipt && receipt!=priorReceipt)
        {var document=StrictJson.Parse(receipt);receipts.Add(document.DeepClone());priorReceipt=receipt;}
        if (processed==1 || processed%25==0 || processed==indices.Length) Console.Error.WriteLine($"MAIN samples {processed}/{indices.Length}, windows {observer.CompletedWindows}, results {observer.Results.Count}, elapsed {watch.Elapsed.TotalSeconds:F1}s");
    }
    observer.Finish();watch.Stop();
    var files=MobilePanoMainModelContract.ObservedMainModels.Select(c=>c.FileName).Concat(new[]{"tsm_hl_b35ec9da.FP16.ins","action_twohead_e74323ef.FP16.ins","orient_92993da3.ins",MobilePanoMainTrackerModels.TemplateFile,MobilePanoMainTrackerModels.SearchFile,MobilePanoMainTrackerModels.HeadFile});
    var modelArtifacts=files.Select(file=>new JObject{["file"]=InspectorValue.Wrap(file),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(models,file)))))}).ToArray();
    var report=new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap(indices.Length==all.Length ? "fresh-normal-main-observer-full-recording":"fresh-normal-main-observer-bounded-control"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(indices.Length==all.Length),["mobileGpuModelParityClaimed"]=InspectorValue.Wrap(false),["PreparationId"]=InspectorValue.Wrap(source.PreparationId),["sourceFramesPerSecond"]=InspectorValue.Wrap(source.FramesPerSecond),["sourceDurationSeconds"]=InspectorValue.Wrap(source.Duration.TotalSeconds),["sourceFrameCount"]=InspectorValue.Wrap(sourceFrames),["totalMainSamples"]=InspectorValue.Wrap(all.Length),["processedMainSamples"]=InspectorValue.Wrap(indices.Length),["sourceFrameIndices"]=InspectorValue.Wrap(indices),["CompletedWindows"]=InspectorValue.Wrap(observer.CompletedWindows),["PendingWindowFrames"]=InspectorValue.Wrap(observer.PendingWindowFrames),["elapsedSeconds"]=InspectorValue.Wrap(watch.Elapsed.TotalSeconds),["modelArtifacts"]=InspectorValue.Wrap(        modelArtifacts),["frameHashes"]=InspectorValue.Wrap(hashes),["preparationReceipts"]=InspectorValue.Wrap(receipts),["actionCounts"]=InspectorValue.Wrap(observer.ActionCounts.ToDictionary(p=>p.Key.ToString(),p=>p.Value)),["results"]=InspectorValue.Wrap(observer.Results)};
    using var output=new FileStream(reportPath,FileMode.CreateNew,FileAccess.Write,FileShare.None);await InspectorJson.SerializeAsync(output,report,Formatting.Indented);Console.WriteLine(reportPath);return 0;
}

// Bounded real-model TopObjectsTracker control through native-style pool finish.
if (args.Length==7 && args[0]=="--main-top-tracker-window-accepted")
{
    string front=Path.GetFullPath(args[1]),back=Path.GetFullPath(args[2]),prefixPath=Path.GetFullPath(args[3]),models=Path.GetFullPath(args[4]),reportPath=Path.GetFullPath(args[5]);
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    var input=StrictJson.Parse(File.ReadAllText(prefixPath));var root=input;
    if (!root.Required("controllerObjectConversionReproduced").BooleanValue()) throw new InvalidDataException("Fresh controller observations are required.");
    var detections=root.Required("trackerObjects").ArrayItems().Select(o=>
    {
        var b=o.Required("Box");var weights=o.Required("WeightItems").ObjectProperties().ToDictionary(p=>int.Parse(p.Name,CultureInfo.InvariantCulture),p=>p.Value.SingleValue());
        return new MobilePanoMainTrackerObject(o.Required("FrameDetectionId").Int32Value(),new(b.Required("X").DoubleValue(),b.Required("Y").DoubleValue(),b.Required("Width").DoubleValue(),b.Required("Height").DoubleValue()),o.Required("DisplayName").StringValue()!,o.Required("Weight").SingleValue(),weights);
    }).ToArray();
    var bundle=new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);var options=MediaSdkOptions.Discover() with {FrameWorkspaceDirectory=Path.GetFullPath(args[6])};
    using var source=new MediaSdkApeiPanoramaSource(bundle,new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,acceptedRecipe:true);
    source.Prepare([0,6,12,18,24]);using var resize=new SdkOpenCvRgbResizer(options);using var tracker=new MobilePanoMainTopTracker(models,resize,source.FramesPerSecond);
    var hashes=new List<string>();
    foreach (int index in new[]{0,12,24})
    {
        var frame=await source.ReadAsync(TimeSpan.FromSeconds(index/source.FramesPerSecond),1280,640);string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(frame.Pixels));hashes.Add(hash);
        if (index==0)
        {
            if (hash!=root.Required("frameHashes").ArrayItem(0).Required("sha256").StringValue()) throw new InvalidDataException("Detector/tracker input mismatch.");
            tracker.Initialize(frame.Pixels,index,detections);
        }
        else tracker.UpdateGeneral(frame.Pixels,index);
    }
    var proposals=tracker.Finish();
    var report=new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap("fresh-first-window-top-tracker-finished-proposals"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(false),["allObserverWindowsCompleted"]=InspectorValue.Wrap(false),["trackedProposalsGenerated"]=InspectorValue.Wrap(true),["shortWindowOnly"]=InspectorValue.Wrap(true),["sourceFrameIndices"]=InspectorValue.Wrap(new[]{0,12,24}),["preparedSourceFrameIndices"]=InspectorValue.Wrap(new[]{0,6,12,18,24}),["PreparationId"]=InspectorValue.Wrap(source.PreparationId),["frameHashes"]=InspectorValue.Wrap(hashes),["controllerInputReportSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(prefixPath)))),["Updates"]=InspectorValue.Wrap(tracker.Updates),["proposals"]=InspectorValue.Wrap(proposals)};
    using var output=new FileStream(reportPath,FileMode.CreateNew,FileAccess.Write,FileShare.None);await InspectorJson.SerializeAsync(output,report,Formatting.Indented);Console.WriteLine(reportPath);return 0;
}

// Bounded algorithm-core control. Deliberately excludes LongTerm/proposals.
if (args.Length==7 && args[0] is "--main-tracker-core-accepted" or "--main-tracker-window-accepted")
{
    string front=Path.GetFullPath(args[1]),back=Path.GetFullPath(args[2]),prefixPath=Path.GetFullPath(args[3]),modelDirectory=Path.GetFullPath(args[4]),reportPath=Path.GetFullPath(args[5]);
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    var prefix=StrictJson.Parse(File.ReadAllText(prefixPath));var root=prefix;
    if (!root.Required("controllerObjectConversionReproduced").BooleanValue()) throw new InvalidDataException("Fresh controller input is required.");
    var bundle=new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);
    var options=MediaSdkOptions.Discover() with {FrameWorkspaceDirectory=Path.GetFullPath(args[6])};
    using var source=new MediaSdkApeiPanoramaSource(bundle,new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,acceptedRecipe:true);
    source.Prepare([0,6,12,18,24]);using var resize=new SdkOpenCvRgbResizer(options);
    bool fullTracker=args[0]=="--main-tracker-window-accepted";
    var frames=new List<byte[]>();var trackerFrames=new List<byte[]>();var hashes=new List<string>();
    foreach (int i in new[]{0,12,24})
    {
        var frame=await source.ReadAsync(TimeSpan.FromSeconds(i/source.FramesPerSecond),1280,640);
        string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(frame.Pixels));hashes.Add(hash);
        if (i==0 && hash!=root.Required("frameHashes").ArrayItem(0).Required("sha256").StringValue()) throw new InvalidDataException("Detector/tracker source frame mismatch.");
        var resized=resize.Resize(frame.Pixels,1280,640,640,320);trackerFrames.Add(resized);
        frames.Add(MobilePanoMainTrackerPadding.EnlargeRgb(resized,640,320));
    }
    var tracks=new List<object>();
    var deduper=fullTracker ? new MobilePanoMainDeduper(trackerFrames[0],640,320,resize):null;
    int proposalId=0;
    foreach (var obj in root.Required("trackerObjects").ArrayItems().Take(3))
    {
        var b=obj.Required("Box");double RoundHalf(string field)=>Math.Round(b.Required(field).DoubleValue()*.5,MidpointRounding.AwayFromZero);
        if (fullTracker)
        {
            using var padded=new MobilePanoMainPaddedTracker(modelDirectory,resize);
            padded.Initialize(trackerFrames[0],640,320,0,new(RoundHalf("X"),RoundHalf("Y"),RoundHalf("Width"),RoundHalf("Height")));
            var originalBox=new MobilePanoMainCropBox(b.Required("X").DoubleValue(),b.Required("Y").DoubleValue(),b.Required("Width").DoubleValue(),b.Required("Height").DoubleValue());
            string displayName=obj.Required("DisplayName").StringValue()!;
            float weight=obj.Required("Weight").SingleValue();
            var weights=obj.Required("WeightItems").ObjectProperties().ToDictionary(p=>int.Parse(p.Name,CultureInfo.InvariantCulture),p=>p.Value.SingleValue());
            var proposal=new MobilePanoMainProposal(proposalId++,1280,640,(int)source.FramesPerSecond);
            var histogram=deduper!.Feature(new(originalBox.X*.5,originalBox.Y*.5,originalBox.Width*.5,originalBox.Height*.5));
            // Observer ctor zeroes byte1153; InitProposal appends BEFORE assigning IDs.
            proposal.Append(0,originalBox,displayName,weight,weights,false,histogram);
            proposal.TrackerId=proposal.Id;proposal.MatchDetectionId=obj.Required("FrameDetectionId").Int32Value();proposal.UnmatchedWeightDecay=.5f;
            var framesOut=new List<object>();
            for (int n=1;n<trackerFrames.Count;n++)
            {
                var result=padded.Update(trackerFrames[n],640,320,n*12*33L);
                MobilePanoMainCropBox? sourceBox=null;MobilePanoMainBoxValidation? validation=null;
                if (result.Status is MobilePanoMainTrackerStatus.Tracking or MobilePanoMainTrackerStatus.Lost)
                {
                    sourceBox=MobilePanoMainTopTrackerGeometry.SourceBox(result.Position,.5f,1280,640);var boxForValidation=sourceBox.Value;
                    validation=MobilePanoMainGeometry.ValidateBox(new(0,0,boxForValidation.X,boxForValidation.Y,boxForValidation.Width,boxForValidation.Height),1280,640,.12f);
                    if (validation==MobilePanoMainBoxValidation.Valid) proposal.Append(n*12,boxForValidation,displayName,weight,weights,false,[]);
                }
                framesOut.Add(new JObject{["sourceFrameIndex"]=InspectorValue.Wrap(n*12),["result"]=InspectorValue.Wrap(result),["sourceBox"]=InspectorValue.Wrap(sourceBox),["validation"]=InspectorValue.Wrap(validation)});
            }
            tracks.Add(new JObject{["id"]=InspectorValue.Wrap(obj.Required("FrameDetectionId").Int32Value()),["name"]=InspectorValue.Wrap(displayName),["updates"]=InspectorValue.Wrap(framesOut),["positions"]=InspectorValue.Wrap(proposal.Positions)});continue;
        }
        var box=new MobilePanoMainCropBox(RoundHalf("X")+160,RoundHalf("Y")+80,RoundHalf("Width"),RoundHalf("Height"));
        using var tracker=new MobilePanoMainLightTracker(modelDirectory,resize);tracker.Initialize(frames[0],960,480,box);
        var referenceHistogram=MobilePanoMainTrackerHistogram.FromRgb(frames[0],960,480,box,resize);
        var updates=new List<object>();
        for (int n=1;n<frames.Count;n++)
        {
            var update=tracker.Update(frames[n],box);box=update.Box with {X=MobilePanoMainTrackerGeometry.MoveXToPaddedCenter(update.Box,640,160)};
            var histogram=MobilePanoMainTrackerHistogram.FromRgb(frames[n],960,480,update.Box,resize);
            updates.Add(new JObject{["sourceFrameIndex"]=InspectorValue.Wrap(n*12),["update"]=InspectorValue.Wrap(update),["paddedBoxForNextFrame"]=InspectorValue.Wrap(box),["histogramCorrelation"]=InspectorValue.Wrap(MobilePanoMainTrackerHistogram.Correlation(referenceHistogram,histogram))});
        }
        tracks.Add(new JObject{["id"]=InspectorValue.Wrap(obj.Required("FrameDetectionId").Int32Value()),["name"]=InspectorValue.Wrap(obj.Required("DisplayName").StringValue()),["updates"]=InspectorValue.Wrap(updates)});
    }
    var report=new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap(fullTracker ? "fresh-first-window-tracked-positions":"fresh-three-frame-core-tracker-only"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(false),["longTermRecoveryReproduced"]=InspectorValue.Wrap(fullTracker),["trackedPositionsGenerated"]=InspectorValue.Wrap(fullTracker),["trackedProposalsGenerated"]=InspectorValue.Wrap(false),["topTrackerAssociationAndFinishReproduced"]=InspectorValue.Wrap(false),["PreparationId"]=InspectorValue.Wrap(        source.PreparationId),["sourceFrameIndices"]=InspectorValue.Wrap(new[]{0,12,24}),["frameHashes"]=InspectorValue.Wrap(hashes),["controllerInputReportSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(prefixPath)))),["tracks"]=InspectorValue.Wrap(tracks)};
    using var output=new FileStream(reportPath,FileMode.CreateNew,FileAccess.Write,FileShare.None);
    await InspectorJson.SerializeAsync(output,report,Formatting.Indented);Console.WriteLine(reportPath);return 0;
}

// Raw model wiring control only; synthetic tensors are not a video analysis result.
if (args.Length==3 && args[0]=="--main-tracker-models-control")
{
    string modelDirectory=Path.GetFullPath(args[1]),reportPath=Path.GetFullPath(args[2]);
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    using var models=new MobilePanoMainTrackerModels(modelDirectory);
    models.CreateTemplate(new float[3*127*127]);var response=models.Search(new float[3*255*255]);
    var artifacts=new[]{MobilePanoMainTrackerModels.TemplateFile,MobilePanoMainTrackerModels.SearchFile,MobilePanoMainTrackerModels.HeadFile}
        .Select(file=>new JObject{["file"]=InspectorValue.Wrap(file),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(modelDirectory,file)))))}).ToArray();
    var report=new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap("synthetic-zero-tensor-model-wiring-only"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(false),["trackerStateAndPostprocessReproduced"]=InspectorValue.Wrap(false),["artifacts"]=InspectorValue.Wrap(artifacts),["response"]=InspectorValue.Wrap(response)};
    using var output=new FileStream(reportPath,FileMode.CreateNew,FileAccess.Write,FileShare.None);
    await InspectorJson.SerializeAsync(output,report,Formatting.Indented);Console.WriteLine(reportPath);return 0;
}

// A bounded fresh-inference diagnostic, not a completed MAIN analysis/cache.
if (args.Length == 7 && args[0] == "--main-detectors-accepted")
{
    string front = Path.GetFullPath(args[1]), back = Path.GetFullPath(args[2]);
    int index = int.Parse(args[3], CultureInfo.InvariantCulture);
    string modelDirectory = Path.GetFullPath(args[4]), reportPath = Path.GetFullPath(args[5]);
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    var bundle = new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);
    var options = MediaSdkOptions.Discover() with { FrameWorkspaceDirectory = Path.GetFullPath(args[6]) };
    using var source = new MediaSdkApeiPanoramaSource(bundle,
        new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,acceptedRecipe:true);
    source.Prepare([index]);
    RgbFrame frame = await source.ReadAsync(TimeSpan.FromSeconds(index / source.FramesPerSecond),1280,640);
    float[] tensor = MobilePanoMainTensorPreprocessor.FromRgb24(frame.Pixels,1280,640);
    var results = new List<object>();
    var modulePostprocessor = new MobilePanoMainDetectorPostprocessor();
    IReadOnlyList<MobilePanoMainDetection> personControl = Array.Empty<MobilePanoMainDetection>();
    foreach (var contract in MobilePanoMainModelContract.ObservedMainModels.Where(c => c.IsDetector))
    {
        Console.Error.WriteLine("Fresh MAIN detector: " + contract.Role);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        using var runner = new MobilePanoMainModelRunner(contract,modelDirectory,4);
        var outputs = runner.RunPreparedTensor(tensor);
        var candidates = MobilePanoMainYoloX.DecodeBeforeNms(contract,outputs);
        var moduleDetections = modulePostprocessor.Process(contract.Role,outputs,personControl);
        if (contract.Role == MobilePanoMainModelRole.Person) personControl = moduleDetections;
        var summaries = outputs.Select(pair =>
        {
            if (pair.Value.Any(v => !float.IsFinite(v))) throw new InvalidDataException("Non-finite detector output.");
            return new JObject{["name"]=InspectorValue.Wrap(pair.Key),["count"]=InspectorValue.Wrap(pair.Value.Length),["min"]=InspectorValue.Wrap(pair.Value.Min()),["max"]=InspectorValue.Wrap(pair.Value.Max()),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(MemoryMarshal.AsBytes(pair.Value.AsSpan()))) )};
        }).ToArray();
        results.Add(new JObject{["role"]=InspectorValue.Wrap(contract.Role.ToString()),["FileName"]=InspectorValue.Wrap(contract.FileName),["modelSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(modelDirectory,contract.FileName))))),["elapsedSeconds"]=InspectorValue.Wrap(watch.Elapsed.TotalSeconds),["beforeNmsCandidateCount"]=InspectorValue.Wrap(candidates.Count),["topBeforeNms"]=InspectorValue.Wrap(candidates.OrderByDescending(c => c.Score).Take(5).ToArray()),["modulePrefixDetections"]=InspectorValue.Wrap(moduleDetections),["outputs"]=InspectorValue.Wrap(summaries )});
    }
    var report = new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap("fresh-detector-module-prefix-only"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(false),["observerSchedulingReproduced"]=InspectorValue.Wrap(false),["diagnosticPersonSourceFrameIndex"]=InspectorValue.Wrap(index),["sourceFrameIndex"]=InspectorValue.Wrap(index),["sourceFramesPerSecond"]=InspectorValue.Wrap(source.FramesPerSecond),["PreparationId"]=InspectorValue.Wrap(source.PreparationId),["rgbSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(frame.Pixels))),["tensorSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(MemoryMarshal.AsBytes(tensor.AsSpan())))),["preparationReceipt"]=InspectorValue.Wrap(source.LastBatchProvenanceJson),["detectors"]=InspectorValue.Wrap(results )};
    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    string temporary = reportPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
    try
    {
        await File.WriteAllTextAsync(temporary,InspectorJson.Serialize(report,Formatting.Indented));
        File.Move(temporary,reportPath);
    }
    finally { if (File.Exists(temporary)) File.Delete(temporary); }
    Console.WriteLine(reportPath);
    return 0;
}

// First normal Observer window through actual object scoring, stopping before tracking.
if (args.Length == 7 && args[0] == "--main-score-window-accepted")
{
    string front=Path.GetFullPath(args[1]),back=Path.GetFullPath(args[2]);
    int first=int.Parse(args[3],CultureInfo.InvariantCulture);
    if (first!=0) throw new ArgumentException("This control requires the first analysis window.");
    string modelDirectory=Path.GetFullPath(args[4]),reportPath=Path.GetFullPath(args[5]);
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    var bundle=new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);
    var options=MediaSdkOptions.Discover() with { FrameWorkspaceDirectory=Path.GetFullPath(args[6]) };
    using var source=new MediaSdkApeiPanoramaSource(bundle,
        new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,acceptedRecipe:true);
    var sampling=new MobilePanoMainFrontTiming(source.FramesPerSecond);
    int totalFrames=checked((int)Math.Round(source.Duration.TotalSeconds*source.FramesPerSecond,MidpointRounding.AwayFromZero));
    int[] indices=sampling.SourceIndices(totalFrames).Take(5).ToArray();
    if (indices.Length!=5) throw new InvalidDataException("Source is too short for this bounded control.");
    source.Prepare(indices);
    using var resize=new SdkOpenCvRgbResizer(options);
    using var classifierPreparation=new MobilePanoMainClassifierPreparation(options);
    using var detectors=new MobilePanoMainDetectorSession(modelDirectory);
    using var scores=new MobilePanoMainObjectScoreSession(modelDirectory);
    var sourceCache=new MobilePanoMainSourceFrameCache();
    var objectCache=new MobilePanoMainObjectScoreCache((rgb,w,h,tw,th)=>resize.Resize(rgb,w,h,tw,th));
    var schedule=new MobilePanoMainObserverSchedule();
    var flags=new MobilePanoMainObserverFlags(false,true,true,true,true,true,false);
    var actions=new List<object>();var scoreResults=new List<object>();
    IReadOnlyList<MobilePanoMainTrackerObject>? trackerObjects=null;
    IReadOnlyList<MobilePanoMainDetection>? weightedDetections=null;var classificationResults=new List<object>();
    var frameHashes=new List<object>();
    RgbFrame? current=null,savedDetectorFrame=null;
    int currentIndex=-1;bool trackerBoundary=false;
    IReadOnlyList<MobilePanoMainDetection> persons=Array.Empty<MobilePanoMainDetection>();
    MobilePanoMainDetectorWindowResult? detectorResults=null;
    int Execute(MobilePanoMainObserverAction action,int? detectorIndex)
    {
        actions.Add(new JObject{["inputSourceFrameIndex"]=InspectorValue.Wrap(currentIndex),["action"]=InspectorValue.Wrap(action.ToString()),["detectorSourceFrameIndex"]=InspectorValue.Wrap(detectorIndex),["slot"]=InspectorValue.Wrap(schedule.Slot),["smallFrameCount"]=InspectorValue.Wrap(objectCache.SmallFrameCount),["bigFrameCounter"]=InspectorValue.Wrap(objectCache.BigFrameCounter )});
        switch (action)
        {
            case MobilePanoMainObserverAction.PushFrame:
                sourceCache.Push(current!.Pixels,currentIndex);return 0;
            case MobilePanoMainObserverAction.DetectFrame:
                savedDetectorFrame=current;return 0;
            case MobilePanoMainObserverAction.ForwardDetectorPreprocess:
                detectorResults=detectors.RunForward(savedDetectorFrame!.Pixels,detectorIndex!.Value);
                persons=detectorResults.Detections[MobilePanoMainModelRole.Person].Take(3).ToArray();return 0;
            case MobilePanoMainObserverAction.LastDetectorPreprocess:
                detectorResults=detectors.RunLast();
                persons=detectorResults.Detections[MobilePanoMainModelRole.Person].Take(3).ToArray();return 0;
            case MobilePanoMainObserverAction.CropCacheFrame:
                objectCache.CropNext(sourceCache,persons.Select(p=>new MobilePanoMainCropBox(p.Candidate.X,p.Candidate.Y,p.Candidate.Width,p.Candidate.Height)).ToArray());return 0;
            case MobilePanoMainObserverAction.Transition:
            case MobilePanoMainObserverAction.Scene:
                var prepared=classifierPreparation.PrepareRgb24(savedDetectorFrame!.Pixels,1280,640);
                var role=action==MobilePanoMainObserverAction.Scene ? MobilePanoMainModelRole.Scene : MobilePanoMainModelRole.Transition;
                var contract=MobilePanoMainModelContract.ObservedMainModels.Single(c=>c.Role==role);
                using (var runner=new MobilePanoMainModelRunner(contract,modelDirectory,4))
                {
                    float[] logits=runner.RunPreparedTensor(role==MobilePanoMainModelRole.Scene ? prepared.Scene : prepared.Transition).Single().Value;
                    var values=role==MobilePanoMainModelRole.Scene ? MobilePanoMainClassificationPostprocessor.Scene(logits) : MobilePanoMainClassificationPostprocessor.Transition(logits);
                    classificationResults.Add(new JObject{["inputSourceFrameIndex"]=InspectorValue.Wrap(currentIndex),["detectorSourceFrameIndex"]=InspectorValue.Wrap(detectorResults!.SourceFrameIndex),["role"]=InspectorValue.Wrap(role.ToString()),["values"]=InspectorValue.Wrap(values )});
                }
                return 0;
            case MobilePanoMainObserverAction.OrientScores:
            case MobilePanoMainObserverAction.HighlightScores:
            case MobilePanoMainObserverAction.DoingScores:
                for (int obj=0;obj<persons.Count;obj++)
                {
                    var result=action switch
                    {
                        MobilePanoMainObserverAction.OrientScores=>scores.Orient(objectCache.OrientFrame(obj)),
                        MobilePanoMainObserverAction.HighlightScores=>scores.Highlight(objectCache.HighlightFrames(obj)),
                        _=>scores.Doing(objectCache.DoingFrames(obj))
                    };
                    persons[obj].Weights.Set(result.Role==MobilePanoMainObjectScoreRole.Highlight ? 2 : result.Role==MobilePanoMainObjectScoreRole.Doing ? 3 : 5,result.Weight);
                    scoreResults.Add(new JObject{["inputSourceFrameIndex"]=InspectorValue.Wrap(currentIndex),["selectedPersonSlot"]=InspectorValue.Wrap(obj),["ClassName"]=InspectorValue.Wrap(persons[obj].ClassName),["result"]=InspectorValue.Wrap(result )});
                }
                return 0;
            case MobilePanoMainObserverAction.TrackerResults:
                weightedDetections=detectors.CollectDetections();
                foreach (var detection in weightedDetections)
                {
                    string[] labels=detection.Classifications.Select(c=>c.ClassName).ToArray();
                    detection.Weights.Set(1,MobilePanoMainDetectionWeights.DetectionBaseScore(labels));
                    detection.Weights.Complete(labels);
                }
                trackerObjects=MobilePanoMainControllerObjects.Convert(weightedDetections);
                trackerBoundary=true;throw new NotSupportedException("Diagnostic stops before TopObjectsTracker/proposals.");
            default:throw new InvalidOperationException("Unexpected normal first-window action: "+action);
        }
    }
    try
    {
        foreach (int index in indices)
        {
            currentIndex=index;current=await source.ReadAsync(TimeSpan.FromSeconds(index/source.FramesPerSecond),1280,640);
            frameHashes.Add(new JObject{["sourceFrameIndex"]=InspectorValue.Wrap(index),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(current.Pixels)) )});
            Console.Error.WriteLine("Actual first-window MAIN input: "+index);
            int result=schedule.Run(flags,index,Execute);
            if (result!=0) throw new InvalidDataException("Observer prefix failed: "+result);
        }
    }
    catch (NotSupportedException) when (trackerBoundary) { }
    if (!trackerBoundary) throw new InvalidOperationException("Expected tracking boundary was not reached.");
    var modelArtifacts=MobilePanoMainModelContract.ObservedMainModels.Select(c=>c.FileName)
        .Concat(new[]{"tsm_hl_b35ec9da.FP16.ins","action_twohead_e74323ef.FP16.ins","orient_92993da3.ins"})
        .Select(name=>new JObject{["fileName"]=InspectorValue.Wrap(name),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(modelDirectory,name)))) )}).ToArray();
    var report=new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap("fresh-first-window-through-object-scoring"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(false),["trackedProposalsGenerated"]=InspectorValue.Wrap(false),["controllerObjectConversionReproduced"]=InspectorValue.Wrap(true),["personCamholderAndRiderHandlingReproduced"]=InspectorValue.Wrap(true),["detResultWeightCompletionReproduced"]=InspectorValue.Wrap(true),["normalFirstWindowOnly"]=InspectorValue.Wrap(true),["sourceFrameIndices"]=InspectorValue.Wrap(indices),["sourceFramesPerSecond"]=InspectorValue.Wrap(source.FramesPerSecond),["PreparationId"]=InspectorValue.Wrap(        source.PreparationId),["preparationReceipt"]=InspectorValue.Wrap(source.LastBatchProvenanceJson),["modelArtifacts"]=InspectorValue.Wrap(modelArtifacts),["frameHashes"]=InspectorValue.Wrap(frameHashes),["actions"]=InspectorValue.Wrap(actions),["detectorResults"]=InspectorValue.Wrap(detectorResults),["weightedDetections"]=InspectorValue.Wrap(weightedDetections),["trackerObjects"]=InspectorValue.Wrap(trackerObjects),["classificationResults"]=InspectorValue.Wrap(classificationResults),["scoreResults"]=InspectorValue.Wrap(scoreResults )};
    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    using (var output=new FileStream(reportPath,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        await InspectorJson.SerializeAsync(output,report,Formatting.Indented);
    Console.WriteLine(reportPath);return 0;
}

// Native forward/last split control on one saved detector input.
if (args.Length == 7 && args[0] == "--main-detector-window-accepted")
{
    string front=Path.GetFullPath(args[1]),back=Path.GetFullPath(args[2]);
    int index=int.Parse(args[3],CultureInfo.InvariantCulture);
    string reportPath=Path.GetFullPath(args[5]);
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    var bundle=new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);
    var options=MediaSdkOptions.Discover() with { FrameWorkspaceDirectory=Path.GetFullPath(args[6]) };
    using var source=new MediaSdkApeiPanoramaSource(bundle,
        new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,acceptedRecipe:true);
    source.Prepare([index]);
    RgbFrame frame=await source.ReadAsync(TimeSpan.FromSeconds(index/source.FramesPerSecond),1280,640);
    using var session=new MobilePanoMainDetectorSession(args[4]);
    var forward=session.RunForward(frame.Pixels,index);
    var last=session.RunLast();
    var report=new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap("fresh-native-detector-split-only"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(false),["observerSchedulingReproduced"]=InspectorValue.Wrap(false),["sourceFrameIndex"]=InspectorValue.Wrap(index),["sourceFramesPerSecond"]=InspectorValue.Wrap(source.FramesPerSecond),["PreparationId"]=InspectorValue.Wrap(source.PreparationId),["rgbSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(frame.Pixels))),["preparationReceipt"]=InspectorValue.Wrap(source.LastBatchProvenanceJson),["forward"]=InspectorValue.Wrap(forward),["last"]=InspectorValue.Wrap(last )};
    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    using (var output=new FileStream(reportPath,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        await InspectorJson.SerializeAsync(output,report,Formatting.Indented);
    Console.WriteLine(reportPath);return 0;
}

// Same-frame classifier control; Observer scheduling is deliberately not inferred here.
if (args.Length == 7 && args[0] == "--main-classifiers-accepted")
{
    string front = Path.GetFullPath(args[1]), back = Path.GetFullPath(args[2]);
    int index = int.Parse(args[3],CultureInfo.InvariantCulture);
    string modelDirectory = Path.GetFullPath(args[4]), reportPath = Path.GetFullPath(args[5]);
    if (File.Exists(reportPath)) throw new IOException("Report already exists.");
    var bundle = new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front),null,[front,back]);
    var options = MediaSdkOptions.Discover() with { FrameWorkspaceDirectory=Path.GetFullPath(args[6]) };
    using var source = new MediaSdkApeiPanoramaSource(bundle,
        new(StitchCalibrationProfile.Original,StitchCalibrationSelectionSource.OriginalDefault),options,acceptedRecipe:true);
    source.Prepare([index]);
    RgbFrame frame = await source.ReadAsync(TimeSpan.FromSeconds(index / source.FramesPerSecond),1280,640);
    using var resize = new SdkOpenCvRgbResizer(options);
    byte[] resizedControl = resize.Resize(frame.Pixels,1280,640,896,448);
    using var preparation = new MobilePanoMainClassifierPreparation(options);
    var inputs = preparation.PrepareRgb24(frame.Pixels,1280,640);
    Console.Error.WriteLine("OpenCV896 SHA256: " + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(resizedControl)));
    var results = new List<object>();
    foreach (var contract in MobilePanoMainModelContract.ObservedMainModels.Where(c => !c.IsDetector))
    {
        Console.Error.WriteLine("Fresh MAIN classifier: " + contract.Role);
        float[] tensor = contract.Role == MobilePanoMainModelRole.Transition ? inputs.Transition : inputs.Scene;
        using var runner = new MobilePanoMainModelRunner(contract,modelDirectory,4);
        var outputs = runner.RunPreparedTensor(tensor);
        float[] logits = outputs.Single().Value;
        var classification = contract.Role == MobilePanoMainModelRole.Transition
            ? MobilePanoMainClassificationPostprocessor.Transition(logits)
            : MobilePanoMainClassificationPostprocessor.Scene(logits);
        results.Add(new JObject{["role"]=InspectorValue.Wrap(contract.Role.ToString()),["FileName"]=InspectorValue.Wrap(contract.FileName),["modelSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(modelDirectory,contract.FileName))))),["tensorSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(MemoryMarshal.AsBytes(tensor.AsSpan())))),["logits"]=InspectorValue.Wrap(            logits),["classification"]=InspectorValue.Wrap(classification )});
    }
    var report = new JObject{["schemaVersion"]=InspectorValue.Wrap(1),["status"]=InspectorValue.Wrap("fresh-classifiers-only"),["fullMainAnalysisCompleted"]=InspectorValue.Wrap(false),["observerSchedulingReproduced"]=InspectorValue.Wrap(false),["sourceFrameIndex"]=InspectorValue.Wrap(index),["sourceFramesPerSecond"]=InspectorValue.Wrap(source.FramesPerSecond),["PreparationId"]=InspectorValue.Wrap(source.PreparationId),["rgbSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(frame.Pixels))),["openCv896ControlSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(resizedControl))),["preparationReceipt"]=InspectorValue.Wrap(source.LastBatchProvenanceJson),["classifiers"]=InspectorValue.Wrap(results )};
    Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
    using (var output = new FileStream(reportPath,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        await InspectorJson.SerializeAsync(output,report,Formatting.Indented);
    Console.WriteLine(reportPath);
    return 0;
}

// Explicit source indices avoid inventing a sampling policy for Highlight vs APEI.
if (args.Length == 8 && args[0] == "--validate-accepted-input")
{
    string front = Path.GetFullPath(args[1]);
    var bundle = new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front), null,
        [front, Path.GetFullPath(args[2])]);
    int[] indices = File.ReadAllLines(args[3]).Select(line => int.Parse(line, CultureInfo.InvariantCulture)).ToArray();
    var options = MediaSdkOptions.Discover() with { FrameWorkspaceDirectory = Path.GetFullPath(args[7]) };
    var progress = new Progress<MobileApeiFrontendProgress>(value =>
    {
        if (value.ProcessedFrameCount % 32 == 0 || value.ProcessedFrameCount == value.TotalFrameCount)
            Console.Error.WriteLine($"Prepared {value.ProcessedFrameCount}/{value.TotalFrameCount}; source frame {value.SourceFrameIndex}");
    });
    await MobileAcceptedInputValidation.ValidateAsync(bundle,
        new(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.OriginalDefault), options,
        indices, int.Parse(args[5], CultureInfo.InvariantCulture), int.Parse(args[6], CultureInfo.InvariantCulture), args[4], progress);
    Console.WriteLine(Path.GetFullPath(args[4]));
    return 0;
}

if (args.Length == 3 && string.Equals(args[0], "--apei-analyze-prepared", StringComparison.Ordinal))
{
    MobileApeiModelFiles models = MobileApeiModelLocator.FindStandard(AppContext.BaseDirectory)
        ?? throw new FileNotFoundException("APEI Standard model was not found.");
    var progress = new Progress<MobileApeiFrontendProgress>(value =>
        Console.Error.WriteLine($"Analysis {value.ProcessedFrameCount}/{value.TotalFrameCount} ({value.Fraction:P0})"));
    var result = await new MobilePreparedApeiAnalysisService(models).AnalyzeAsync(args[1], args[2], progress);
    Console.WriteLine(InspectorJson.Serialize(new JObject{["ResultPath"]=InspectorValue.Wrap(result.ResultPath),["ProvenancePath"]=InspectorValue.Wrap(result.ProvenancePath),["ResultSha256"]=InspectorValue.Wrap(        result.ResultSha256),["samples"]=InspectorValue.Wrap(result.Result.ResultMap.Entries.Count )}));
    return 0;
}

if (args.Length == 3 && string.Equals(args[0], "--decode-model", StringComparison.Ordinal))
{
    string inputPath = Path.GetFullPath(args[1]);
    string outputPath = Path.GetFullPath(args[2]);
    if (string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase))
        throw new ArgumentException("Decoded output must differ from the source model.");
    byte[] payload = new Insta360ModelDecryptor().DecryptFile(inputPath);
    Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
    await File.WriteAllBytesAsync(outputPath, payload);
    Console.WriteLine(InspectorJson.Serialize(new JObject{["input"]=InspectorValue.Wrap(inputPath),["output"]=InspectorValue.Wrap(outputPath),["bytes"]=InspectorValue.Wrap(payload.Length),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload))),["prefix"]=InspectorValue.Wrap(Convert.ToHexString(payload.AsSpan(0, Math.Min(16, payload.Length)))),["likelyMnn"]=InspectorValue.Wrap(Insta360ModelDecryptor.IsLikelyMnnFlatBuffer(payload)
)}, Formatting.Indented));
    return 0;
}

if ((args.Length is 4 or 5 && string.Equals(args[0], "--apei-compare-rgb-opencl", StringComparison.Ordinal)) ||
    (args.Length is 5 or 6 && string.Equals(args[0], "--apei-compare-rgb-opencl-precision", StringComparison.Ordinal)))
{
    int platform = int.Parse(args[1], CultureInfo.InvariantCulture);
    bool explicitPrecision = args[0].EndsWith("-precision", StringComparison.Ordinal);
    int inputIndex = explicitPrecision ? 3 : 2;
    var precision = explicitPrecision ? Enum.Parse<MnnExecutionPrecision>(args[2], true) : MnnExecutionPrecision.Low;
    if (!Enum.IsDefined(precision)) throw new ArgumentException("Precision must be Normal, High or Low.");
    var info = MobileApeiFrontendResultCodec.Load(Path.GetFullPath(args[inputIndex + 1])).VideoInfo
        ?? throw new InvalidDataException("Reference has no video_info.");
    using var source = new SavedRgbApeiPanoramaSource(Path.GetFullPath(args[inputIndex]), info);
    return await CompareApeiAsync(source, $"Saved RGB; explicit OpenCL {precision} precision, platform{platform}",
        Path.GetFullPath(args[inputIndex + 1]), args.Length > inputIndex + 2 ? Path.GetFullPath(args[inputIndex + 2]) : null,
        new MnnExecutionOptions(MnnExecutionBackend.OpenCl, precision, platform));
}

if (args.Length == 2 && string.Equals(args[0], "--apei-precision", StringComparison.Ordinal))
    return ApeiPrecisionReport.Write(Path.GetFullPath(args[1]));

if (args.Length == 3 && string.Equals(args[0], "--apei-sot-tracks", StringComparison.Ordinal))
{
    var input = MobileApeiFrontendResultCodec.Load(Path.GetFullPath(args[1]));
    int totalFrames = int.Parse(args[2], CultureInfo.InvariantCulture);
    var tracks = MobileApeiOneShotTrackPipeline.Build(input, totalFrames);
    Console.WriteLine(InspectorJson.Serialize(new JObject{["source"]=InspectorValue.Wrap(Path.GetFullPath(args[1])),["declaredTotalFrames"]=InspectorValue.Wrap(totalFrames),["stage"]=InspectorValue.Wrap("Original mobile primary portrait branch through SectionSotBigboom; before polar correction, FrameGraph and smoothing"),["tracks"]=InspectorValue.Wrap(        tracks
)}, Formatting.Indented));
    return 0;
}

if (args.Length == 3 && string.Equals(args[0], "--apei-track-frames", StringComparison.Ordinal))
{
    bool portrait = args[2] switch { "portrait" => true, "landscape" => false,
        _ => throw new ArgumentException("Orientation must be portrait or landscape.") };
    var input = MobileApeiFrontendResultCodec.Load(Path.GetFullPath(args[1]));
    var prepared = MobileApeiTemporalPreparation.PrepareSelectionMore(input, portrait);
    int fps = input.VideoInfo?.VideoFps ?? throw new ArgumentException("Missing video fps.");
    var tracker = new MobileApeiFovByteTracker(fps, prepared.TrackerConfig);
    var frames = prepared.Frames.Select(frame => new JObject{["frameIndex"]=InspectorValue.Wrap(frame.FrameIndex),["originalSlots"]=InspectorValue.Wrap(frame.OriginalSlots),["inputCandidates"]=InspectorValue.Wrap(input.ResultMap.Entries.First(entry => entry.Key == frame.FrameIndex).Value.Select(row => new JObject{["score"]=InspectorValue.Wrap(row.Scores),["viewScore"]=InspectorValue.Wrap(row.ViewScores),["sfovs"]=InspectorValue.Wrap(row.Sfovs.ToArray()),["attrs"]=InspectorValue.Wrap(row.Attrs.ToArray() )}).ToArray()),["candidates"]=InspectorValue.Wrap(frame.Candidates.Select(row => new JObject{["score"]=InspectorValue.Wrap(row.Scores),["viewScore"]=InspectorValue.Wrap(row.ViewScores),["sfovs"]=InspectorValue.Wrap(row.Sfovs.ToArray()),["attrs"]=InspectorValue.Wrap(row.Attrs.ToArray() )}).ToArray()),["output"]=InspectorValue.Wrap(tracker.Update(frame.Candidates, frame.FrameIndex)),["tracked"]=InspectorValue.Wrap(tracker.Tracked),["lost"]=InspectorValue.Wrap(tracker.Lost),["removed"]=InspectorValue.Wrap(tracker.Removed
)}).ToArray();
    Console.WriteLine(InspectorJson.Serialize(new JObject{["source"]=InspectorValue.Wrap(Path.GetFullPath(args[1])),["stage"]=InspectorValue.Wrap("ScreenSpecificAspect -> GetBigboom -> ApeiFovByteTracker.Update; before TrackBigboom postprocessing and OneShot sections"),["videoFps"]=InspectorValue.Wrap(fps),["sampleFps"]=InspectorValue.Wrap(input.VideoInfo.SampleFps),["totalFrameCount"]=InspectorValue.Wrap(input.VideoInfo.TotalFrameCount),["NativeVersionKey"]=InspectorValue.Wrap(        prepared.NativeVersionKey),["Portrait"]=InspectorValue.Wrap(prepared.Portrait),["config"]=InspectorValue.Wrap(prepared.TrackerConfig),["frames"]=InspectorValue.Wrap(frames
)}, Formatting.Indented));
    return 0;
}

if (args.Length is 5 or 6 && string.Equals(args[0], "--apei-nms", StringComparison.Ordinal))
{
    var input = MobileApeiFrontendResultCodec.Load(Path.GetFullPath(args[1]));
    double threshold = double.Parse(args[2], CultureInfo.InvariantCulture);
    double mixing = double.Parse(args[3], CultureInfo.InvariantCulture);
    var sort = args[4] switch {
        "score" => MobileApeiNmsSortField.Score,
        "view" => MobileApeiNmsSortField.ViewScore,
        "combined" => MobileApeiNmsSortField.Combined,
        "geometry" => MobileApeiNmsSortField.Geometry,
        _ => throw new ArgumentException("NMS sort must be score, view, combined or geometry.")
    };
    double? geometryThreshold = args.Length == 6 ? double.Parse(args[5], CultureInfo.InvariantCulture) : null;
    if ((sort is MobileApeiNmsSortField.Geometry or MobileApeiNmsSortField.Combined) != geometryThreshold.HasValue)
        throw new ArgumentException("Combined and geometry sorts require a sixth argument: the native score threshold.");
    Console.WriteLine(InspectorJson.Serialize(new JObject{["source"]=InspectorValue.Wrap(Path.GetFullPath(args[1])),["stage"]=InspectorValue.Wrap("NmsFrameFov (before aspect screening and trajectories)"),["threshold"]=InspectorValue.Wrap(        threshold),["mixingCoefficient"]=InspectorValue.Wrap(mixing),["sort"]=InspectorValue.Wrap((int)sort),["geometryScoreThreshold"]=InspectorValue.Wrap(geometryThreshold),["frames"]=InspectorValue.Wrap((input.ResultMap?.Entries ?? []).OrderBy(frame => frame.Key).Select(frame => {
            var candidates = frame.Value.ToArray();
            int[] slots = MobileApeiFrameNms.SelectIndices(candidates,
                Enumerable.Repeat(64, candidates.Length).ToArray(), threshold, mixing, sort, geometryThreshold);
            return new JObject{["frame"]=InspectorValue.Wrap(frame.Key),["inputCount"]=InspectorValue.Wrap(candidates.Length),["keptSlots"]=InspectorValue.Wrap(slots),["scores"]=InspectorValue.Wrap(slots.Select(slot => candidates[slot].Scores).ToArray()),["viewKinds"]=InspectorValue.Wrap(slots.Select(slot => MobileApeiViewKindClassifier.Classify(candidates[slot]).ToString()).ToArray()),["geometryRanks"]=InspectorValue.Wrap(geometryThreshold.HasValue ? slots.Select(slot =>
                    sort == MobileApeiNmsSortField.Combined
                        ? MobileApeiGeometryRanking.EvaluateCombined(candidates[slot], geometryThreshold.Value)
                        : MobileApeiGeometryRanking.Evaluate(candidates[slot], geometryThreshold.Value)).ToArray() : null )};
        }).ToArray()
)}, Formatting.Indented));
    return 0;
}

// Research integration run. The phone protobuf is deliberately not an input:
// frame indices and video_info must come from the selected local media.
if (args.Length is 4 or 5 && string.Equals(args[0], "--apei-analyze-sdk-lrv-prefix", StringComparison.Ordinal))
{
    string lrv = Path.GetFullPath(args[1]);
    double endMilliseconds = double.Parse(args[2], CultureInfo.InvariantCulture);
    string output = Path.GetFullPath(args[3]);
    string? captureDirectory = args.Length == 5 ? Path.GetFullPath(args[4]) : null;
    if (captureDirectory is not null && (File.Exists(captureDirectory)
        || (Directory.Exists(captureDirectory) && Directory.EnumerateFileSystemEntries(captureDirectory).Any())))
        throw new ArgumentException("Input capture directory must be new or empty.");
    if (captureDirectory is not null) Directory.CreateDirectory(captureDirectory);
    if (string.Equals(lrv, output, StringComparison.OrdinalIgnoreCase))
        throw new ArgumentException("Analysis output must differ from the source video.");
    using var source = new MediaSdkApeiPanoramaSource(
        new Insta360MediaBundle(Path.GetFileNameWithoutExtension(lrv), lrv, []),
        new StitchCalibrationSelection(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.OriginalDefault));
    if (!double.IsFinite(endMilliseconds) || endMilliseconds < 0 || endMilliseconds >= source.Duration.TotalMilliseconds)
        throw new ArgumentOutOfRangeException(nameof(endMilliseconds));
    var models = MobileApeiModelLocator.FindStandard(AppContext.BaseDirectory)
        ?? throw new FileNotFoundException("The Standard APEI model was not found.");
    using var runner = MobileApeiModelRunner.LoadPrimary(models.ModelType, models.PrimaryModelPath,
        Math.Clamp(Environment.ProcessorCount / 2, 1, 4));
    int[] indices = MobileApeiFrameIndexCalculator.BuildDefault(source.FramesPerSecond,
        [new MobileApeiTrimRange(0, endMilliseconds)]);
    source.Prepare(indices);
    var frames = new SortedDictionary<int, IReadOnlyList<MobileApeiModelOutput>>();
    var capturedInputs = new List<object>();
    foreach (int index in indices)
    {
        var frame = await source.ReadAsync(TimeSpan.FromSeconds(index / source.FramesPerSecond),
            MobileApeiFrontendAnalyzer.InputWidth, MobileApeiFrontendAnalyzer.InputHeight);
        frame.Validate();
        if (captureDirectory is not null)
        {
            string capturedPath = Path.Combine(captureDirectory, $"{index}.rgb");
            await File.WriteAllBytesAsync(capturedPath, frame.Pixels.ToArray());
            capturedInputs.Add(new JObject{["frameIndex"]=InspectorValue.Wrap(index),["width"]=InspectorValue.Wrap(frame.Width),["height"]=InspectorValue.Wrap(frame.Height),["format"]=InspectorValue.Wrap("RGB24"),["sourceTimeMilliseconds"]=InspectorValue.Wrap(index * 1000.0 / source.FramesPerSecond),["path"]=InspectorValue.Wrap(capturedPath),["sha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(frame.Pixels)) )});
        }
        frames[index] = runner.AnalyzeRgb24(frame.Pixels, -1f);
        Console.Error.WriteLine($"Analyzed source frame {index}.");
    }
    var info = MobileApeiVideoInfoFactory.FromSource(source.Duration.TotalSeconds, source.FramesPerSecond);
    var result = MobileApeiFrontendResultBuilder.Build(frames, info, models.ModelVersion, isFromCamera: false);
    Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    await File.WriteAllBytesAsync(output, MobileApeiFrontendResultCodec.Serialize(result));
    if (captureDirectory is not null)
        await File.WriteAllTextAsync(Path.Combine(captureDirectory, "paired-inputs.json"),
InspectorJson.Serialize(new JObject{["source"]=InspectorValue.Wrap(lrv),["output"]=InspectorValue.Wrap(output),["outputSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(output)))),["modelSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(models.PrimaryModelPath)))),["referenceUsedAsInput"]=InspectorValue.Wrap(false),["frames"]=InspectorValue.Wrap(capturedInputs )}, Formatting.Indented));
    Console.WriteLine(InspectorJson.Serialize(new JObject{["source"]=InspectorValue.Wrap(lrv),["output"]=InspectorValue.Wrap(output),["Duration"]=InspectorValue.Wrap(source.Duration),["FramesPerSecond"]=InspectorValue.Wrap(source.FramesPerSecond),["prefixEndMilliseconds"]=InspectorValue.Wrap(endMilliseconds),["frameIndices"]=InspectorValue.Wrap(indices),["videoInfo"]=InspectorValue.Wrap(info),["execution"]=InspectorValue.Wrap(runner.ExecutionDescription),["modelPath"]=InspectorValue.Wrap(models.PrimaryModelPath),["modelSha256"]=InspectorValue.Wrap(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            await File.ReadAllBytesAsync(models.PrimaryModelPath)))),["referenceUsedAsInput"]=InspectorValue.Wrap(false),["scope"]=InspectorValue.Wrap("Local SDK source -> sampled prefix -> MNN CPU -> protobuf; full-source video_info retained. " +
            "This does not establish Android decoder, GPU readback or backend parity."
)}, Formatting.Indented));
    return 0;
}

if (args.Length == 2 && string.Equals(args[0], "--apei-frame-index-audit", StringComparison.Ordinal))
{
    var native=StrictJson.Parse(await File.ReadAllTextAsync(args[1]));
    int count = 0;
    foreach (var test in native.Required("cases").ArrayItems())
    {
        var ranges = test.Required("trims").ArrayItems()
            .Select(pair => new MobileApeiTrimRange(pair[0].DoubleValue(), pair[1].DoubleValue())).ToArray();
        int[] actual = MobileApeiFrameIndexCalculator.Build(test.Required("fps").DoubleValue(),
            test.Required("interval").DoubleValue(), ranges);
        int[] expected = test.Required("indices").ArrayItems().Select(item => item.Int32Value()).ToArray();
        if (!actual.SequenceEqual(expected))
            throw new InvalidDataException($"Frame-index audit differs from native case {count}.");
        count++;
    }
    if (count == 0) throw new InvalidDataException("No native frame-index cases.");
    int defaultCount = 0;
    foreach (var test in native.Required("defaultIntervalCases").ArrayItems())
    {
        double actual = MobileApeiFrameIndexCalculator.GetDefaultSampleInterval(test.Required("fps").DoubleValue());
        if (actual != test.Required("interval").DoubleValue())
            throw new InvalidDataException($"Default sampling interval differs from native case {defaultCount}.");
        defaultCount++;
    }
    Console.WriteLine(InspectorJson.Serialize(new JObject{["nativeCases"]=InspectorValue.Wrap(count),["defaultIntervalCases"]=InspectorValue.Wrap(defaultCount),["allExact"]=InspectorValue.Wrap(true),["librarySha256"]=InspectorValue.Wrap(native.Required("librarySha256").StringValue() )}));
    return 0;
}

if (args.Length == 3 && string.Equals(args[0], "--apei-diff", StringComparison.Ordinal))
    return ApeiParityReport.Write(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));

if (args.Length is 3 or 4 && string.Equals(args[0], "--apei-compare-sdk-lrv", StringComparison.Ordinal))
{
    string lrv = Path.GetFullPath(args[1]);
    using var source = new MediaSdkApeiPanoramaSource(new Insta360MediaBundle(Path.GetFileNameWithoutExtension(lrv), lrv, []),
        new StitchCalibrationSelection(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.OriginalDefault));
    return await CompareApeiAsync(source, "MediaSDK LRV + FlowState + mobile 1280 render / OpenCV resize",
        Path.GetFullPath(args[2]), args.Length == 4 ? Path.GetFullPath(args[3]) : null);
}

if (args.Length is 3 or 4 && string.Equals(args[0], "--apei-compare-rgb", StringComparison.Ordinal))
{
    var info = MobileApeiFrontendResultCodec.Load(Path.GetFullPath(args[2])).VideoInfo
        ?? throw new InvalidDataException("Reference has no video_info.");
    using var source = new SavedRgbApeiPanoramaSource(Path.GetFullPath(args[1]), info);
    return await CompareApeiAsync(source, "Saved RGB frames: " + Path.GetFullPath(args[1]),
        Path.GetFullPath(args[2]), args.Length == 4 ? Path.GetFullPath(args[3]) : null);
}

if (args.Length == 2 && string.Equals(args[0], "--pano-proposals", StringComparison.Ordinal))
{
    var panoBuffer = MobilePanoProposalsBufferCodec.Load(Path.GetFullPath(args[1]));
    Console.WriteLine(InspectorJson.Serialize(new JObject{["RootField0"]=InspectorValue.Wrap(        panoBuffer.RootField0),["VersionField1"]=InspectorValue.Wrap(        panoBuffer.VersionField1),["VersionField2"]=InspectorValue.Wrap(        panoBuffer.VersionField2),["proposalCount"]=InspectorValue.Wrap(panoBuffer.Proposals.Count),["nestedTableCount"]=InspectorValue.Wrap(panoBuffer.Proposals.Sum(proposal => proposal.Field7Tables.Count)),["proposals"]=InspectorValue.Wrap(panoBuffer.Proposals.Select(proposal => new JObject{["Offset"]=InspectorValue.Wrap(            proposal.Table.Offset),["Int32Fields0To5"]=InspectorValue.Wrap(            proposal.Int32Fields0To5),["FrameWidth"]=InspectorValue.Wrap(            proposal.FrameWidth),["FrameHeight"]=InspectorValue.Wrap(            proposal.FrameHeight),["ProposalId"]=InspectorValue.Wrap(            proposal.ProposalId),["TrackerId"]=InspectorValue.Wrap(            proposal.TrackerId),["FramesPerSecond"]=InspectorValue.Wrap(            proposal.FramesPerSecond),["StopStatus"]=InspectorValue.Wrap(            proposal.StopStatus),["Field6Text"]=InspectorValue.Wrap(            proposal.Field6Text),["nestedTableCount"]=InspectorValue.Wrap(proposal.Field7Tables.Count)}))}, Formatting.Indented));
    return 0;
}

if (args.Length is 4 or 5 && string.Equals(args[0], "--apei-compare-sdk", StringComparison.Ordinal))
{
    using var source = new SingleFrameMediaSdkApeiPanoramaSource(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));
    return await CompareApeiAsync(source, source.Name, Path.GetFullPath(args[3]),
        args.Length == 5 ? Path.GetFullPath(args[4]) : null);
}

if (args.Length is 4 or 5 && string.Equals(args[0], "--apei-compare-sdk-batch", StringComparison.Ordinal))
{
    string front = Path.GetFullPath(args[1]);
    var bundle = new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front), null, [front, Path.GetFullPath(args[2])]);
    using var source = new MediaSdkApeiPanoramaSource(bundle,
        new StitchCalibrationSelection(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.OriginalDefault));
    return await CompareApeiAsync(source, "MediaSDK batch dual originals + FlowState + mobile 1280 render / OpenCV resize",
        Path.GetFullPath(args[3]), args.Length == 5 ? Path.GetFullPath(args[4]) : null);
}

if (args.Length is 5 or 6 && string.Equals(args[0], "--apei-compare-studio", StringComparison.Ordinal))
{
    using var source = new StudioApeiPanoramaSource(
        Path.GetFullPath(args[1]),
        Path.GetFullPath(args[2]),
        Path.GetFullPath(args[3]));
    return await CompareApeiAsync(
        source,
        string.Join(" + ", source.Bundle.OriginalPaths),
        Path.GetFullPath(args[4]),
        args.Length == 6 ? Path.GetFullPath(args[5]) : null);
}

if (args.Length is 3 or 4 && string.Equals(args[0], "--apei-compare-studio-lrv", StringComparison.Ordinal))
{
    string sourcePath = Path.GetFullPath(args[1]);
    using var source = new StudioLrvApeiPanoramaSource(sourcePath);
    return await CompareApeiAsync(
        source,
        $"Studio thumbnail service: {sourcePath}",
        Path.GetFullPath(args[2]),
        args.Length == 4 ? Path.GetFullPath(args[3]) : null);
}

if (args.Length is 6 or 7 && string.Equals(args[0], "--apei-compare-studio-export", StringComparison.Ordinal))
{
    string configPath = Path.GetFullPath(args[4]);
    var config=StrictJson.Parse(await File.ReadAllBytesAsync(configPath));
    string optimizedOffset = config
        .Required("thumbnailStitchOffset")
        .StringValue() ?? throw new InvalidDataException("front_input.json has no thumbnailStitchOffset.");
    using var source = new StudioExportApeiPanoramaSource(
        Path.GetFullPath(args[1]),
        Path.GetFullPath(args[2]),
        Path.GetFullPath(args[3]),
        optimizedOffset);
    return await CompareApeiAsync(
        source,
        $"Studio screenshot exporter: {string.Join(" + ", source.Bundle.OriginalPaths)}",
        Path.GetFullPath(args[5]),
        args.Length == 7 ? Path.GetFullPath(args[6]) : null);
}

if (args.Length is 3 or 4 && string.Equals(args[0], "--apei-compare", StringComparison.Ordinal))
{
    string sourcePath = Path.GetFullPath(args[1]);
    using var source = new NativeMediaApeiPanoramaSource(sourcePath);
    return await CompareApeiAsync(
        source,
        sourcePath,
        Path.GetFullPath(args[2]),
        args.Length == 4 ? Path.GetFullPath(args[3]) : null);
}

if (args.Length == 2 && string.Equals(args[0], "--apei", StringComparison.Ordinal))
{
    var result = MobileApeiFrontendResultCodec.Load(Path.GetFullPath(args[1]));
    var entries = result.ResultMap?.Entries ?? [];
    var candidates = entries.SelectMany(entry => entry.Value).ToArray();
    Console.WriteLine(InspectorJson.Serialize(
        new JObject{["video"]=InspectorValue.Wrap(new JObject{["totalFrameCount"]=InspectorValue.Wrap(result.VideoInfo?.TotalFrameCount ?? 0),["videoFps"]=InspectorValue.Wrap(result.VideoInfo?.VideoFps ?? 0),["sampleFps"]=InspectorValue.Wrap(result.VideoInfo?.SampleFps ?? 0)}),["modelVersion"]=InspectorValue.Wrap(result.ResultMap?.ModelVersion ?? string.Empty),["comeFrom"]=InspectorValue.Wrap(result.ResultMap?.ComeFrom ?? -1),["analyzedFrames"]=InspectorValue.Wrap(entries.Count),["firstFrame"]=InspectorValue.Wrap(entries.Count == 0 ? -1 : entries.Min(entry => entry.Key)),["lastFrame"]=InspectorValue.Wrap(entries.Count == 0 ? -1 : entries.Max(entry => entry.Key)),["candidateCount"]=InspectorValue.Wrap(candidates.Length),["score"]=InspectorValue.Wrap(candidates.Length == 0 ? null : new JObject{["min"]=InspectorValue.Wrap(candidates.Min(candidate => candidate.Scores)),["max"]=InspectorValue.Wrap(candidates.Max(candidate => candidate.Scores)),["average"]=InspectorValue.Wrap(candidates.Average(candidate => candidate.Scores))}),["viewScore"]=InspectorValue.Wrap(candidates.Length == 0 ? null : new JObject{["min"]=InspectorValue.Wrap(candidates.Min(candidate => candidate.ViewScores)),["max"]=InspectorValue.Wrap(candidates.Max(candidate => candidate.ViewScores)),["average"]=InspectorValue.Wrap(candidates.Average(candidate => candidate.ViewScores))}),["labels"]=InspectorValue.Wrap(candidates
                .GroupBy(candidate => candidate.Labels)
                .OrderBy(group => group.Key)
                .ToDictionary(group => group.Key, group => group.Count())),["sfovValueCount"]=InspectorValue.Wrap(candidates.Sum(candidate => candidate.Sfovs.Count))},
        Formatting.Indented));
    return 0;
}

if (args.Length != 1)
{
    Console.Error.WriteLine(
        "Usage: Insta360.AutoEdit.ModelInspector <model.ins> | --apei <apei.pb> | " +
        "--pano-proposals <editor.bin|forward.bin> | " +
        "--apei-analyze-prepared <input-manifest.json> <new-output.pb> | " +
        "--apei-nms <apei.pb> <threshold> <mixing-coefficient> <score|view|combined|geometry> [ranking-score-threshold] | " +
        "--apei-track-frames <apei.pb> <landscape|portrait> | " +
        "--apei-diff <phone-reference.pb> <actual.pb> | " +
        "--apei-analyze-sdk-lrv-prefix <source.lrv> <end-ms> <generated.pb> [input-rgb-capture-directory] | " +
        "--apei-frame-index-audit <native-frame-index-cases.json> | " +
        "--apei-precision <apei.pb> | " +
        "--apei-compare-rgb-opencl <platform-index> <rgb-directory> <captured.pb> [generated.pb] | " +
        "--apei-compare-rgb-opencl-precision <platform-index> <Normal|High|Low> <rgb-directory> <captured.pb> [generated.pb] | " +
        "--decode-model <source.ins|source.insdsp> <decoded-output> | " +
        "--apei-compare-sdk-lrv <source.lrv> <captured.pb> [generated.pb] | " +
        "--apei-compare-rgb <rgb-directory> <captured.pb> [generated.pb] | " +
        "--apei-compare-sdk-batch <front.insv> <back.insv> <captured.pb> [generated.pb] | " +
        "--apei-compare-sdk <front.insv> <back.insv> <captured.pb> [generated.pb] | " +
        "--apei-compare <panorama.lrv> <captured.pb> [generated.pb] | " +
        "--apei-compare-studio <proxy.lrv> <front.insv> <back.insv> <captured.pb> [generated.pb] | " +
        "--apei-compare-studio-lrv <proxy.lrv> <captured.pb> [generated.pb] | " +
        "--apei-compare-studio-export <proxy.lrv> <front.insv> <back.insv> " +
        "<front_input.json> <captured.pb> [generated.pb]");
    return 2;
}

var modelPath = Path.GetFullPath(args[0]);
if (!File.Exists(modelPath))
{
    Console.Error.WriteLine($"Model not found: {modelPath}");
    return 2;
}

var encoded = await File.ReadAllBytesAsync(modelPath);
var decoded = new Insta360ModelDecryptor().Decrypt(encoded);

var required = NativeMethods.InspectModel(decoded, (nuint)decoded.Length, IntPtr.Zero, 0);
if (required == 0 || required > 16 * 1024 * 1024)
{
    Console.Error.WriteLine($"Native model inspector returned invalid output size: {required}.");
    return 1;
}

var buffer = Marshal.AllocHGlobal(checked((int)required));
try
{
    var written = NativeMethods.InspectModel(decoded, (nuint)decoded.Length, buffer, required);
    if (written != required)
    {
        Console.Error.WriteLine($"Native model inspector returned {written} bytes; expected {required}.");
        return 1;
    }

    var json = Marshal.PtrToStringUTF8(buffer, checked((int)written - 1))
        ?? throw new InvalidOperationException("Native model inspector returned null JSON.");
    var document=StrictJson.Parse(json);
    Console.WriteLine(InspectorJson.Serialize(document, Formatting.Indented));
    return document.Required("ok").BooleanValue() ? 0 : 1;
}
finally
{
    Marshal.FreeHGlobal(buffer);
}

static async Task<int> CompareApeiAsync(
    IMobileApeiPanoramaSource source,
    string sourceDescription,
    string capturedPath,
    string? generatedPath,
    MnnExecutionOptions? execution = null)
{
    if (!File.Exists(capturedPath))
    {
        Console.Error.WriteLine("The captured APEI result was not found.");
        return 2;
    }

    ApeiFrontEndResult captured = MobileApeiFrontendResultCodec.Load(capturedPath);
    VideoInfo videoInfo = captured.VideoInfo ??
        throw new InvalidDataException("Captured APEI result has no video_info.");
    ApeiResultMap resultMap = captured.ResultMap ??
        throw new InvalidDataException("Captured APEI result has no result_map.");
    MobileApeiModelFiles models = MobileApeiModelLocator.FindStandard(AppContext.BaseDirectory) ??
        throw new FileNotFoundException("The Standard APEI model was not found.");

    using var runner = MobileApeiModelRunner.LoadPrimary(
        models.ModelType,
        models.PrimaryModelPath,
        Math.Clamp(Environment.ProcessorCount / 2, 1, 4), execution);
    var generatedFrames = new SortedDictionary<int, IReadOnlyList<MobileApeiModelOutput>>();
    var scores = new NumericErrorAccumulator();
    var viewScores = new NumericErrorAccumulator();
    var attributes = new NumericErrorAccumulator();
    var sfovs = new NumericErrorAccumulator();
    var attributeDimensions = Enumerable.Range(0, MobileApeiModelProfile.AttributeCount)
        .Select(_ => new NumericErrorAccumulator())
        .ToArray();
    var sfovDimensions = Enumerable.Range(0, MobileApeiModelProfile.SfovCount)
        .Select(_ => new NumericErrorAccumulator())
        .ToArray();
    int comparedCandidates = 0;
    int labelMismatches = 0;
    int candidateCountMismatches = 0;

    if (source is IMobileApeiPreparedPanoramaSource prepared)
        prepared.Prepare(resultMap.Entries.Select(entry => entry.Key).Order().ToArray());
    foreach (ApeiResultEntry capturedFrame in resultMap.Entries.OrderBy(entry => entry.Key))
    {
        // Protobuf video_fps is an integer. Sampling/stabilization use the actual
        // source rate (e.g.180/29.97=6.006s), as in Android's primary render thread.
        TimeSpan position = TimeSpan.FromSeconds(capturedFrame.Key / source.FramesPerSecond);
        var frame = await source.ReadAsync(
            position,
            MobileApeiFrontendAnalyzer.InputWidth,
            MobileApeiFrontendAnalyzer.InputHeight);
        MobileApeiModelOutput[] generated = runner.AnalyzeRgb24(frame.Pixels, -1f);
        generatedFrames[capturedFrame.Key] = generated;
        candidateCountMismatches += Math.Abs(generated.Length - capturedFrame.Value.Count);
        int count = Math.Min(generated.Length, capturedFrame.Value.Count);
        for (int index = 0; index < count; index++)
        {
            MobileApeiModelOutput actual = generated[index];
            ApeiModelResult expected = capturedFrame.Value[index];
            comparedCandidates++;
            if (actual.Label != expected.Labels)
            {
                labelMismatches++;
            }

            scores.Add(actual.Score, expected.Scores);
            viewScores.Add(actual.ViewScore, expected.ViewScores);
            AddValues(attributes, actual.Attributes, expected.Attrs);
            AddValues(sfovs, actual.Sfovs, expected.Sfovs);
            AddValuesByDimension(attributeDimensions, actual.Attributes, expected.Attrs);
            AddValuesByDimension(sfovDimensions, actual.Sfovs, expected.Sfovs);
        }

        Console.Error.WriteLine(
            $"Compared frame {capturedFrame.Key} ({generated.Length} generated candidates).");
    }

    ApeiFrontEndResult generatedResult = MobileApeiFrontendResultBuilder.Build(
        generatedFrames,
        new MobileApeiVideoInfo(
            videoInfo.TotalFrameCount,
            videoInfo.VideoFps,
            videoInfo.SampleFps),
        models.ModelVersion,
        isFromCamera: false);
    if (generatedPath is not null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(generatedPath)!);
        await File.WriteAllBytesAsync(
            generatedPath,
            MobileApeiFrontendResultCodec.Serialize(generatedResult));
    }

    Console.WriteLine(InspectorJson.Serialize(
        new JObject{["source"]=InspectorValue.Wrap(sourceDescription),["comparisonScope"]=InspectorValue.Wrap("Per-frame inference replay; frame indices and output video_info are supplied by the reference protobuf."),["referenceSuppliesFrameIndices"]=InspectorValue.Wrap(true),["referenceSuppliesOutputVideoInfo"]=InspectorValue.Wrap(true),["execution"]=InspectorValue.Wrap(runner.ExecutionDescription),["captured"]=InspectorValue.Wrap(capturedPath),["generated"]=InspectorValue.Wrap(generatedPath),["model"]=InspectorValue.Wrap(models.ModelVersion),["frameCount"]=InspectorValue.Wrap(resultMap.Entries.Count),["comparedCandidates"]=InspectorValue.Wrap(            comparedCandidates),["candidateCountMismatches"]=InspectorValue.Wrap(            candidateCountMismatches),["labelMismatches"]=InspectorValue.Wrap(            labelMismatches),["score"]=InspectorValue.Wrap(scores.Snapshot()),["viewScore"]=InspectorValue.Wrap(viewScores.Snapshot()),["attrs"]=InspectorValue.Wrap(attributes.Snapshot()),["attrDimensions"]=InspectorValue.Wrap(attributeDimensions.Select(item => item.Snapshot()).ToArray()),["sfovs"]=InspectorValue.Wrap(sfovs.Snapshot()),["sfovDimensions"]=InspectorValue.Wrap(sfovDimensions.Select(item => item.Snapshot()).ToArray())},
        Formatting.Indented));
    return 0;
}

static void AddValues(
    NumericErrorAccumulator accumulator,
    IReadOnlyList<double> actual,
    IEnumerable<double> expectedValues)
{
    double[] expected = expectedValues.ToArray();
    int count = Math.Min(actual.Count, expected.Length);
    for (int index = 0; index < count; index++)
    {
        accumulator.Add(actual[index], expected[index]);
    }

    accumulator.AddMissing(Math.Abs(actual.Count - expected.Length));
}

static void AddValuesByDimension(
    IReadOnlyList<NumericErrorAccumulator> accumulators,
    IReadOnlyList<double> actual,
    IEnumerable<double> expectedValues)
{
    double[] expected = expectedValues.ToArray();
    int count = Math.Min(Math.Min(actual.Count, expected.Length), accumulators.Count);
    for (int index = 0; index < count; index++)
    {
        accumulators[index].Add(actual[index], expected[index]);
    }

    for (int index = count; index < accumulators.Count; index++)
    {
        accumulators[index].AddMissing(1);
    }
}

internal static class NativeMethods
{
    [DllImport("Insta360MnnBridge", EntryPoint = "insta360_mnn_inspect_model", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nuint InspectModel(
        [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] byte[] data,
        nuint size,
        IntPtr output,
        nuint outputCapacity);
}

internal sealed class NumericErrorAccumulator
{
    private long _count;
    private long _missing;
    private double _signedSum;
    private double _absoluteSum;
    private double _squaredSum;
    private double _maximumAbsolute;

    public void Add(double actual, double expected)
    {
        double error = actual - expected;
        double absolute = Math.Abs(error);
        _count++;
        _signedSum += error;
        _absoluteSum += absolute;
        _squaredSum += error * error;
        _maximumAbsolute = Math.Max(_maximumAbsolute, absolute);
    }

    public void AddMissing(int count) => _missing += count;

    public object Snapshot() => new JObject{["count"]=InspectorValue.Wrap(_count),["missing"]=InspectorValue.Wrap(_missing),["meanSignedError"]=InspectorValue.Wrap(_count == 0 ? 0 : _signedSum / _count),["meanAbsoluteError"]=InspectorValue.Wrap(_count == 0 ? 0 : _absoluteSum / _count),["rootMeanSquareError"]=InspectorValue.Wrap(_count == 0 ? 0 : Math.Sqrt(_squaredSum / _count)),["maximumAbsoluteError"]=InspectorValue.Wrap(_maximumAbsolute)};
}

internal sealed class StudioApeiPanoramaSource : IMobileApeiPanoramaSource
{
    private readonly StudioThumbnailPanoramaProvider _provider = new();

    public StudioApeiPanoramaSource(string proxyPath, string firstOriginal, string secondOriginal)
    {
        if (!File.Exists(proxyPath) || !File.Exists(firstOriginal) || !File.Exists(secondOriginal))
        {
            throw new FileNotFoundException("A Studio APEI source file was not found.");
        }

        using var proxy = Insta360.AutoEdit.MediaRuntime.NativeMediaFile.Open(proxyPath);
        Duration = proxy.Info.Duration;
        FramesPerSecond = proxy.Info.FrameRate;
        Name = Path.GetFileName(proxyPath);
        Bundle = new Insta360MediaBundle(
            Path.GetFileNameWithoutExtension(firstOriginal),
            proxyPath,
            [firstOriginal, secondOriginal]);
    }

    public Insta360MediaBundle Bundle { get; }

    public string Name { get; }

    public TimeSpan Duration { get; }

    public double FramesPerSecond { get; }

    public async ValueTask<RgbFrame> ReadAsync(
        TimeSpan position,
        int width,
        int height,
        CancellationToken cancellationToken = default) =>
        await _provider.ReadAsync(
            new StitchedPanoramaRequest(
                Bundle,
                position,
                width,
                height,
                new StitchCalibrationSelection(
                    StitchCalibrationProfile.Original,
                    StitchCalibrationSelectionSource.OriginalDefault)),
            cancellationToken).ConfigureAwait(false);

    public void Dispose() => _provider.Dispose();
}

internal sealed class StudioLrvApeiPanoramaSource : IMobileApeiPanoramaSource
{
    private readonly StudioThumbnailPanoramaProvider _provider = new();
    private readonly string _sourcePath;

    public StudioLrvApeiPanoramaSource(string sourcePath)
    {
        _sourcePath = Path.GetFullPath(sourcePath);
        if (!File.Exists(_sourcePath))
        {
            throw new FileNotFoundException("The Studio LRV source file was not found.", _sourcePath);
        }

        using var source = Insta360.AutoEdit.MediaRuntime.NativeMediaFile.Open(_sourcePath);
        Duration = source.Info.Duration;
        FramesPerSecond = source.Info.FrameRate;
        Name = Path.GetFileName(_sourcePath);
    }

    public string Name { get; }

    public TimeSpan Duration { get; }

    public double FramesPerSecond { get; }

    public async ValueTask<RgbFrame> ReadAsync(
        TimeSpan position,
        int width,
        int height,
        CancellationToken cancellationToken = default) =>
        await _provider.ReadSourceGroupAsync(
            [_sourcePath],
            position,
            width,
            height,
            cancellationToken).ConfigureAwait(false);

    public void Dispose() => _provider.Dispose();
}

internal sealed class StudioExportApeiPanoramaSource : IMobileApeiPanoramaSource
{
    private readonly StudioExporterServiceClient _exporter = new();
    private readonly string _optimizedOffset;
    private readonly string _temporaryDirectory;

    public StudioExportApeiPanoramaSource(
        string proxyPath,
        string firstOriginal,
        string secondOriginal,
        string optimizedOffset)
    {
        if (!File.Exists(proxyPath) || !File.Exists(firstOriginal) || !File.Exists(secondOriginal))
        {
            throw new FileNotFoundException("A Studio exporter APEI source file was not found.");
        }

        if (string.IsNullOrWhiteSpace(optimizedOffset))
        {
            throw new ArgumentException("The mobile thumbnail stitch offset is required.", nameof(optimizedOffset));
        }

        using var proxy = Insta360.AutoEdit.MediaRuntime.NativeMediaFile.Open(proxyPath);
        Duration = proxy.Info.Duration;
        FramesPerSecond = proxy.Info.FrameRate;
        Name = Path.GetFileName(proxyPath);
        Bundle = new Insta360MediaBundle(
            Path.GetFileNameWithoutExtension(firstOriginal),
            proxyPath,
            [firstOriginal, secondOriginal]);
        _optimizedOffset = optimizedOffset;
        _temporaryDirectory = Path.Combine(Path.GetTempPath(), "Insta360AutoEdit", "ApeiExportProbe");
        Directory.CreateDirectory(_temporaryDirectory);
    }

    public Insta360MediaBundle Bundle { get; }

    public string Name { get; }

    public TimeSpan Duration { get; }

    public double FramesPerSecond { get; }

    public async ValueTask<RgbFrame> ReadAsync(
        TimeSpan position,
        int width,
        int height,
        CancellationToken cancellationToken = default)
    {
        string uuid = Guid.NewGuid().ToString("N");
        string outputPath = Path.Combine(_temporaryDirectory, $"{uuid}.jpg");
        var request = new StudioExportRequestContract
        {
            Uuid = uuid,
            Clip = new StudioExportClipContract
            {
                SourceFiles = Bundle.OriginalPaths,
                FileNames = Bundle.OriginalPaths.Select(Path.GetFileName).ToArray()!,
                SourceGroupType = 1,
                GroupIdentifier = Bundle.ClipId,
                GroupName = Bundle.ClipId,
                GroupStartIndex = 0,
                SourceFileType = 1,
                IsPanoSource = true,
                Timeline = new StudioTimelineContract
                {
                    TrimStartMs = 0,
                    TrimEndMs = Duration.TotalMilliseconds,
                    DurationMs = Duration.TotalMilliseconds,
                    MediaTrimStartMs = 0,
                    MediaTrimEndMs = Duration.TotalMilliseconds
                },
                Stitching = new StudioStitchingContract
                {
                    EnableStabilization = true,
                    EnableDynamicStitching = false,
                    EnableOpticalFlowStitching = false,
                    OptimizedOffset = _optimizedOffset
                }
            },
            Parameters = new StudioExportParametersContract
            {
                Path = outputPath,
                DestinationDirectory = _temporaryDirectory,
                Resolution = new StudioResolutionContract(width, height),
                IsSpherical = true,
                HasAudio = false,
                IsExportPano = true,
                IsScreenshotExport = true,
                ScreenshotTargetTimeMs = Math.Max(0, position.TotalMilliseconds)
            }
        };

        await File.WriteAllBytesAsync(
            Path.Combine(_temporaryDirectory, "last-request.pb"),
            StudioExportContractSerializer.Serialize(request),
            cancellationToken).ConfigureAwait(false);
        _ = await _exporter.ExportAsync(request, cancellationToken).ConfigureAwait(false);
        if (!File.Exists(outputPath))
        {
            throw new FileNotFoundException("Studio screenshot exporter did not create the requested image.", outputPath);
        }

        try
        {
            using var image = Insta360.AutoEdit.MediaRuntime.NativeMediaFile.Open(outputPath);
            byte[] pixels = image.ReadRgb24(TimeSpan.Zero, width, height);
            return new RgbFrame(pixels, width, height);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    public void Dispose() => _exporter.Dispose();
}

internal sealed class SingleFrameMediaSdkApeiPanoramaSource : IMobileApeiPanoramaSource
{
    private readonly MediaSdkPanoramaProvider _provider = new();
    private readonly Insta360MediaBundle _bundle;

    public SingleFrameMediaSdkApeiPanoramaSource(string front, string back)
    {
        _bundle = new Insta360MediaBundle(Path.GetFileNameWithoutExtension(front), null, [front, back]);
        using var source = NativeMediaFile.Open(front);
        Duration = source.Info.Duration;
        FramesPerSecond = source.Info.FrameRate;
        Name = "MediaSDK dual originals + FlowState + accessory auto: " + front;
    }

    public string Name { get; }
    public TimeSpan Duration { get; }
    public double FramesPerSecond { get; }

    public async ValueTask<RgbFrame> ReadAsync(TimeSpan position, int width, int height,
        CancellationToken cancellationToken = default) =>
        await _provider.ReadAsync(new StitchedPanoramaRequest(_bundle, position, width, height,
            new StitchCalibrationSelection(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.OriginalDefault)),
            cancellationToken).ConfigureAwait(false);

    public void Dispose() => _provider.Dispose();
}
