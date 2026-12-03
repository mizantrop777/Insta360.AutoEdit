using Newtonsoft.Json.Linq;
using System.Security.Cryptography;
using Google.Protobuf;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;
using Insta360.AutoEdit.MobileCompat.ApeiProtobuf;
using Insta360.AutoEdit.MobileCompat.Backend;
using Insta360.AutoEdit.MobileCompat.Container;
using Insta360.AutoEdit.MobileCompat.ExtraMetadataProtobuf;
using Insta360.AutoEdit.MobileCompat.Hybrid;
using Insta360.AutoEdit.MobileCompat.HybridProtobuf;
using Insta360.AutoEdit.MobileCompat.OneClick;
using Insta360.AutoEdit.MobileCompat.Serialization;
using Insta360.AutoEdit.MobileCompat.Storage;
using Insta360.AutoEdit.ModelRuntime;
using Insta360.AutoEdit.Stitching;

if (args.Length == 2 && args[0] == "--p0-hybrid-cammov-windows") return P0HybridCammovWindowsCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--p0-hybrid-full-selection") return P0HybridFullSelectionCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--p0-hybrid-pano-sampling") return P0HybridPanoSamplingCheck.Run(args[1]);
if (args.Length == 3 && args[0] == "--p0-main-cache-migration") return await P0MainCacheMigrationCheck.RunAsync(args[1],args[2]);
if (args.Length == 2 && args[0] == "--p0-main-preprocess-oracles")
{
    NativeP0MainWholePreprocessTests.Run(args[1]);
    Console.WriteLine("PASS actual NativeAOT MAIN whole preprocessing: 2 original SDK controls, 2457600 float32 values each; includes2.35.5 ObserverFull shared task15 on saved phone014PNG0. No phone inference tensor capture.");
    return 0;
}
if (args.Length == 2 && args[0] == "--p0-track-stages-oracles") return P0TrackStagesNativeCheck.Run(args[1]);
if (args.Length == 3 && args[0] == "--p0-apei-accepted-input") return await P0ApeiAcceptedInputCheck.RunAsync(args[1],args[2]);
if (args.Length == 3 && args[0] == "--p0-apei-model-alias")
{
    var first = new MobileApeiModelFiles(MobileApeiAlgorithmType.Standard, args[1]);
    var second = new MobileApeiModelFiles(MobileApeiAlgorithmType.Standard, args[2]);
    string firstPath = MobileApeiModelPathIdentity.CanonicalPath(args[1]);
    string secondPath = MobileApeiModelPathIdentity.CanonicalPath(args[2]);
    if (!string.Equals(firstPath, secondPath, StringComparison.OrdinalIgnoreCase) ||
        first.Fingerprint != second.Fingerprint)
        throw new InvalidDataException("Physical model aliases produced different cache identities.");
    Console.WriteLine(new JObject { ["status"]="PASS", ["canonicalPath"]=firstPath,
        ["fingerprint"]=first.Fingerprint, ["scope"]="Actual filesystem aliases and production model identity; no inference or video processing" });
    return 0;
}
if (args.Length == 0)
{
    PrintUsage();
    return 2;
}

if (args.Length == 2 && args[0] == "--apei-whole-transitions-oracle") return ApeiWholeTransitionNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--proposal-weight8-oracle") return ApeiRankingNativeCheck.RunAverage(args[1]);
if (args.Length == 2 && args[0] == "--apei-forward-association-oracle") return ApeiAssociationNativeCheck.Run(args[1],false,true);
if (args.Length == 2 && args[0] == "--native-category-map-erase-oracle") return CategoryMapOrderNativeCheck.RunErase(args[1]);
if (args.Length == 2 && args[0] == "--apei-motion-oracle") return ApeiMotionNativeCheck.Run(args[1]);
if (args.Length == 4 && args[0] == "--apei-playback-oracle") return ApeiPlaybackNativeCheck.Run(args[1],int.Parse(args[2],System.Globalization.CultureInfo.InvariantCulture),int.Parse(args[3],System.Globalization.CultureInfo.InvariantCulture));
if (args.Length == 3 && args[0] == "--apei-playback-oracle") return ApeiPlaybackNativeCheck.Run(args[1],int.Parse(args[2],System.Globalization.CultureInfo.InvariantCulture));
if (args.Length == 2 && args[0] == "--p0-multisot-candidates-oracle") return P0ApeiMultiSotCandidateNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--p0-pano-backend-glue-oracles") return P0PanoBackendGlueNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--p0-oneshot-caller-oracle") return P0ApeiOneShotProfileNativeCheck.RunConstructor(args[1]);
if (args.Length == 2 && args[0] == "--p0-oneshot-profile-oracle") return P0ApeiOneShotProfileNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--p0-view2apei-oracle") return P0ApeiViewConverterNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--music-highlight-oracle") return MusicHighlightNativeCheck.Run(args[1]);
if (args.Length == 4 && args[0] == "--initial-music-check") return await InitialMusicNativeCheck.Run(args[1],args[2],args[3]);
if (args.Length == 3 && args[0] == "--audio-repeated-check") return RepeatedAudioNativeCheck.Run(args[1],args[2]);
if (args.Length == 2 && args[0] == "--apei-music-update-oracle") return ApeiMusicEditorNativeCheck.RunEdges(args[1]);
if (args.Length == 3 && args[0] == "--apei-music-editor-oracle") return ApeiMusicEditorNativeCheck.Run(args[1],int.Parse(args[2],System.Globalization.CultureInfo.InvariantCulture));
if (args.Length == 2 && args[0] == "--apei-music-editor-oracle") return ApeiMusicEditorNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--music-recommendation-envelope") return await MusicRecommendationNativeCheck.Run(args[1]);
if (args.Length == 5 && args[0] == "--apei-render-check") return await ApeiRenderNativeCheck.Run(args[1],args[2],args[3],args[4]);
if (args.Length == 5 && args[0] == "--template-music-offset-check") return await TemplateMusicOffsetNativeCheck.Run(args[1],args[2],args[3],args[4]);
if (args.Length == 2 && args[0] == "--apei-finished-oracle") return ApeiFinishedNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-through-unitrans-oracle") return ApeiThroughUniTransNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-through-fine-oracle") return ApeiThroughFineNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-before-fine-oracle") return ApeiBeforeFineNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-montage-oracles") return ApeiMontageNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-montage-prefix-oracle") return ApeiMontagePrefixNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-project-sort-oracle") return ApeiProjectSortNativeCheck.Run(args[1]);
if (args.Length == 3 && args[0] == "--apei-project-oracle") return ApeiProjectNativeCheck.Run(args[1],int.Parse(args[2],System.Globalization.CultureInfo.InvariantCulture));
if (args.Length == 2 && args[0] == "--apei-core-caller-oracle") return ApeiCoreCallerNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-display-oracle") return ApeiDisplayNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-whole-processing-oracle") return ApeiWholeProcessingNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-empty-initialization-oracle") return ApeiEmptyInitializationNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--native-category-map-oracle") return CategoryMapOrderNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-focus-ranking-oracle") return ApeiRankingNativeCheck.Run(args[1],true);
if (args.Length == 2 && args[0] == "--apei-ranking-oracle") return ApeiRankingNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-single-transitions-oracle") return ApeiSingleTransitionNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--fine-apei-onchest-whole-oracle") return FineWholeSceneNativeCheck.Run(args[1],48);
if (args.Length == 2 && args[0] == "--fine-apei-whole-oracle") return FineWholeSceneNativeCheck.Run(args[1],144);
if (args.Length == 2 && args[0] == "--apei-select-clips-oracle") return FineSelectApeiNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-source-oracle") return SourceApeiNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--target-stored-view-oracle") return TargetStoredViewNativeCheck.Run(args[1]);
if (args.Length == 2 && args[0] == "--apei-association-predicates")
{
    ApeiAssociationNativeCheck.Run(Path.Combine(args[1],"apei-processing-hero-association-native.json"),true);
    return ApeiAssociationNativeCheck.Run(Path.Combine(args[1],"apei-processing-doing-boundary-native.json"),false);
}
if (args.Length == 2 && args[0] == "--apei-iou-status-oracle") return ApeiSfovNativeCheck.Run(args[1], true);
if (args.Length == 2 && args[0] == "--apei-sfov-oracle") return ApeiSfovNativeCheck.Run(args[1]);
else if (args.Length == 2 && args[0] == "--apei-view-oracles")
{
    ApeiViewMeanNativeCheck.Run(Path.Combine(args[1],"apei-mean-fov-native.json"));
    return ApeiViewStorageNativeCheck.Run(args[1]);
}
else if (args.Length == 2 && args[0] == "--apei-segment-oracle") return ApeiSegmentsNativeCheck.Run(args[1]);
else if (args.Length == 2 && args[0] == "--onchest-oracles")
{
    string root=args[1];
    ChestNormalizationNativeCheck.Run(Path.Combine(root,"onchest-normalization-native.json"));
    FineWholeSceneNativeCheck.Run(Path.Combine(root,"onchest-fine-whole-native.json"),32);
    return ChestTransitionNativeCheck.Run(Path.Combine(root,"onchest-unitrans-plan-8-native-oracle.json"));
}
else if (args.Length == 2 && args[0] == "--fine-whole-scene-oracle") return FineWholeSceneNativeCheck.Run(args[1]);
else if (args.Length == 2 && args[0] == "--fine-scene-oracles") return FineSceneNativeCheck.Run(args[1]);
else if (args.Length == 3 && args[0] == "--frozen-json-contracts") return FrozenJsonContractCheck.Run(args[1],args[2]);
else if (args.Length is 5 or 6 && args[0] is "--verify-export" or "--verify-preview")
{
    string video = Path.GetFullPath(args[1]), destination = Path.GetFullPath(args[3]);
    if (Directory.Exists(destination)) throw new IOException("Validation cache already exists.");
    var resolver = new Insta360MediaBundleResolver();
    var bundle = resolver.ResolveFiles(resolver.ExpandRecordingFiles([args[4]])).Single();
    var calibration = new StitchCalibrationSelection(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.OriginalDefault);
    var saved = await DesktopMontagePreviewCache.TryLoadAsync(args[2], bundle, calibration, string.Empty)
        ?? throw new InvalidDataException("Input project fixture failed validation.");
    using var media = NativeMediaFile.Open(video);
    var info = media.Info;
    double intro = saved.Template?.StartVideo?.DurationSeconds ?? 0;
    double duration = saved.Timeline.DurationSeconds + intro;
    bool export = args[0] == "--verify-export";
    if (info.Width != (export ? 1080 : 720) || info.Height != (export ? 1920 : 1280) || !info.HasAudio || Math.Abs(info.FrameRate - 30) > .001 || Math.Abs(info.Duration.TotalSeconds - duration) > .1)
        throw new InvalidDataException("Export dimensions, cadence, duration or audio differ from the requested settings.");
    int frames = checked((int)media.ReadVideoTrackTiming().FrameCount), checkedFrames = 0, darkSamples = 0;
    if (frames != (int)Math.Ceiling(saved.Timeline.DurationSeconds * 30) + (int)Math.Round(intro * 30))
        throw new InvalidDataException("Export frame count differs from the montage.");
    int stride = args.Length == 6 ? int.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture) : 15;
    if (stride is < 1 or > 60) throw new ArgumentOutOfRangeException(nameof(stride));
    using var prior = NativeMediaFile.Open(saved.PreviewPath);
    for (int i = 0; i < frames; i += stride)
    {
        var time = TimeSpan.FromSeconds(i / 30d);
        if (media.ReadRgb24(time, 80, 142).Average(v => (double)v) < 2)
        {
            darkSamples++;
            if (export && prior.ReadRgb24(time, 80, 142).Average(v => (double)v) >= 2)
                throw new InvalidDataException($"Unexpected dark export sample at frame {i}.");
        }
        checkedFrames++;
    }
    if (darkSamples == checkedFrames) throw new InvalidDataException("All checked video samples are dark.");
    var music = MobileMontageSoundtracks.Read(saved.Timeline.Movie) ?? throw new InvalidDataException("Missing project soundtrack.");
    var audio = NativeAudioPcm.ReadMono22050(video).Samples;
    var reference = NativeAudioPcm.ReadMono22050(music.Path).Samples;
    int sourceStart = (int)Math.Round((music.StartSeconds + 1) * 22050), outputStart = (int)Math.Round((intro + 1) * 22050);
    double aa = 0, bb = 0, ab = 0;
    for (int i = 0; i < 22050; i++) { double a = audio[outputStart+i], b = reference[sourceStart+i]; aa += a*a; bb += b*b; ab += a*b; }
    double correlation = ab / Math.Sqrt(aa*bb);
    if (!double.IsFinite(correlation) || correlation < .98) throw new InvalidDataException("Export audio differs from the linked template music.");
    Directory.CreateDirectory(destination);
    string preview = Path.Combine(destination, "native-export-preview.mp4");
    File.Copy(video, preview);
    await DesktopMontagePreviewCache.SaveAsync(destination,bundle,calibration,saved.Timeline,preview,template:saved.Template);
    var loaded = await DesktopMontagePreviewCache.TryLoadAsync(destination,bundle,calibration,music.Path)
        ?? throw new InvalidDataException("Native saved project failed reloading.");
    if (loaded.Timeline.Clips.Count != saved.Timeline.Clips.Count) throw new InvalidDataException("Native project changed scene count.");
    var report = new JObject { ["status"]="PASS", ["width"]=info.Width, ["height"]=info.Height, ["fps"]=info.FrameRate,
        ["durationSeconds"]=info.Duration.TotalSeconds, ["frames"]=frames, ["sampleStrideFrames"]=stride, ["checkedFrameSamples"]=checkedFrames,
        ["darkSamples"]=darkSamples, ["unexpectedDarkSamples"]=export?new JValue(0):JValue.CreateNull(), ["audio"]=true, ["musicCorrelation"]=correlation, ["scenes"]=loaded.Timeline.Clips.Count,
        ["nativeProjectSavedAndReloaded"]=true, ["exportPath"]=video, ["kind"]=export?"export":"preview",
        ["templateId"]=saved.Template?.TemplateId, ["musicPath"]=music.Path, ["musicSha256"]=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(music.Path))), ["scope"]="Native export/media/music/persistence control, not mobile algorithm parity" };
    File.WriteAllText(Path.Combine(destination,export?"native-export-validation.json":"native-preview-validation.json"),report.ToString());
    Console.WriteLine(report.ToString());
    return 0;
}
else if (args.Length == 3 && args[0] == "--saved-preview")
{
    var resolver = new Insta360MediaBundleResolver();
    var bundle = resolver.ResolveFiles(resolver.ExpandRecordingFiles([args[2]])).Single();
    var calibration = new StitchCalibrationSelection(StitchCalibrationProfile.Original, StitchCalibrationSelectionSource.OriginalDefault);
    var preview = await DesktopMontagePreviewCache.TryLoadAsync(args[1], bundle, calibration, string.Empty);
    if (preview is null) { Console.Error.WriteLine("Saved preview failed cache validation."); return 1; }
    Console.WriteLine($"Saved preview: {preview.Timeline.Clips.Count} clips, {preview.Timeline.DurationSeconds:R}s, {preview.PreviewPath}");
    return 0;
}
else if (string.Equals(args[0], "--contracts", StringComparison.Ordinal) && args.Length == 1)
{
    var cacheRoot = Path.Combine(Path.GetTempPath(), "insta360-aot-smoke", Guid.NewGuid().ToString("N"));
    try
    {
        var source = new FrontendSourceIdentity(
            Path.Combine(cacheRoot, "VID_001.insv"),
            100,
            200,
            300,
            30,
            5760,
            2880,
            "aot-smoke");
        var cache = new FrontendResultCache(cacheRoot);
        await cache.SavePartialResultAsync(source, new MobilePartialFrontendResult(12, 3, [1, 2, 3]));
        MobilePartialFrontendResult? restored = await cache.TryLoadPartialResultAsync(source);
        if (restored is null || !restored.Buffer.AsSpan().SequenceEqual(new byte[] { 1, 2, 3 }))
        {
            Console.Error.WriteLine("Frontend cache roundtrip failed.");
            return 1;
        }

        MobileScoreSeries emptyScores = MobileScoreSeries.Empty;
        var frontend = new MobileFrontendBuffer(
            new MobilePackedVideoInfo(30, 1.5, 2.5f),
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            emptyScores,
            MobileFeatureSeries.Empty,
            true,
            false,
            true);
        MobileFrontendBuffer frontendRoundTrip = MobileFrontendBufferCodec.Deserialize(
            MobileFrontendBufferCodec.Serialize(frontend));
        if (frontendRoundTrip.VideoInfo != frontend.VideoInfo || !frontendRoundTrip.Flag0 || !frontendRoundTrip.Flag2)
        {
            Console.Error.WriteLine("Mobile frontend buffer roundtrip failed.");
            return 1;
        }

        var hybridProtobuf = new HybridEditBackendResultPb
        {
            SceneResult = new HybridEditBackendSceneResult
            {
                VideoGroupScene = "cycling",
                CurrOutputDurationMs = 20_000
            },
            MusicResult = new HybridEditBackendMusicResult
            {
                MusicID = "aot-music",
                SelectedMode = "highlight"
            }
        };
        MobileHybridEditResult hybridResult = MobileHybridResultConverter.Parse(
            hybridProtobuf.ToByteArray(),
            MobileHybridTaskType.First,
            new Dictionary<string, object>());
        if (hybridResult.VideoGroupScene != "cycling" ||
            hybridResult.MusicId != "aot-music" ||
            hybridResult.DefaultDurationMs != 20_000)
        {
            Console.Error.WriteLine("Hybrid Edit protobuf conversion failed.");
            return 1;
        }

        string hybridConfigJson = MobileHybridConfigSerializer.Serialize(
            new MobileHybridAnalyzeConfig
            {
                Business = (int)MobileHybridBusiness.Editing,
                NeedRunSceneAnalyze = true
            });
        if (!hybridConfigJson.Contains("\"business\":2", StringComparison.Ordinal) ||
            !hybridConfigJson.Contains("\"needRunSceneAnalyze\":true", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Hybrid Edit config serialization failed.");
            return 1;
        }

        MobileHybridTaskOptions addOptions = MobileHybridTaskOptionsFactory.Create(
            MobileHybridTaskType.Add,
            MobileHybridBusiness.Gallery,
            needRunSceneAnalyze: false,
            hybridEditMusicJson: "ignored",
            hasCacheMaterialsChanged: true,
            previousFinalMusicStartTimeMs: 1500);
        if (addOptions.Business != MobileHybridBusiness.Editing ||
            !addOptions.UseLastSelectedResult ||
            addOptions.ReturnMaxDuration ||
            addOptions.LastStartTimeMs != 1500 ||
            addOptions.HybridEditMusicJson.Length != 0)
        {
            Console.Error.WriteLine("Hybrid Edit task option mapping failed.");
            return 1;
        }

        string musicRequestJson = MobileHybridMusicRequest.CreateAnalyzeRequest(
            "{\"beats\":[1]}",
            "ignored.wav",
            "editing",
            "beat",
            "42");
        if (!musicRequestJson.Contains("\"order_music_json\"", StringComparison.Ordinal) ||
            musicRequestJson.Contains("order_music_path", StringComparison.Ordinal) ||
            !musicRequestJson.Contains("\"template_type\":1", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Hybrid Edit music request mapping failed.");
            return 1;
        }

        IReadOnlyList<MobileHybridModelPath> apeiModelPaths =
            MobileApeiAndroidModelCatalog.CreateModelPaths("models", MobileApeiAlgorithmType.Standard);
        MobileApeiModelSet apeiModelSet = MobileApeiModelSetResolver.Resolve(
            MobileApeiAlgorithmType.Standard,
            apeiModelPaths);
        if (apeiModelSet.PrimaryModelId != 124 ||
            apeiModelSet.BackboneModelId != 125 ||
            apeiModelSet.TransformerModelId != 126 ||
            !apeiModelSet.ModelPath!.EndsWith(
                MobileApeiAndroidModelCatalog.StandardPrimaryModelFileName,
                StringComparison.Ordinal) ||
            !apeiModelSet.ModelPathSnpe!.EndsWith(
                MobileApeiAndroidModelCatalog.StandardPrimarySnpeModelFileName,
                StringComparison.Ordinal))
        {
            Console.Error.WriteLine("APEI Android model catalog mapping failed.");
            return 1;
        }

        string apeiModelRuntimeJson = MobileApeiModelRuntimeConfigSerializer.Serialize(
            MobileApeiModelRuntimeConfigFactory.Create(new MobileApeiModelRuntimeInput
            {
                ModelType = MobileApeiAlgorithmType.Standard,
                ModelSet = apeiModelSet,
                OpenClTuningCachePath = "opencl",
                NnapiCachePath = "nnapi",
                TrimStartMs = 0,
                TrimEndMs = 12_000,
                VideoRootDirectory = "apei",
                ExtractionInterval = 6,
                UrlsCount = 1
            }));
        if (!apeiModelRuntimeJson.Contains("\"variant\":\"STANDARD\"", StringComparison.Ordinal) ||
            !apeiModelRuntimeJson.Contains("\"model_path\":", StringComparison.Ordinal) ||
            !apeiModelRuntimeJson.Contains("\"backbone_model_path\":", StringComparison.Ordinal) ||
            !apeiModelRuntimeJson.Contains("\"transformer_model_path\":", StringComparison.Ordinal) ||
            !apeiModelRuntimeJson.Contains("\"interval\":6", StringComparison.Ordinal) ||
            !apeiModelRuntimeJson.Contains("\"urls_count\":1", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("APEI model runtime config mapping failed.");
            return 1;
        }

        int[] apeiFrameIndices = MobileApeiFrameIndexCalculator.Build(
            30,
            6,
            [new MobileApeiTrimRange(100, 500)]);
        if (!apeiFrameIndices.AsSpan().SequenceEqual([0, 6, 12, 18]))
        {
            Console.Error.WriteLine("APEI native frame-index calculation failed.");
            return 1;
        }

        int[] cyclingFrameIndices = MobileApeiCyclingFrameIndexCalculator.Build(90);
        var cyclingClassifier = new MobileApeiCyclingClassifier();
        cyclingClassifier.Feed(["Rider", "Bicycle"]);
        cyclingClassifier.Feed(["Rider", "Motorcycle"]);
        if (!cyclingFrameIndices.AsSpan().SequenceEqual([25, 35, 45, 55, 65]) ||
            !cyclingClassifier.GetIsRiding())
        {
            Console.Error.WriteLine("APEI cycling contract failed.");
            return 1;
        }

        string oneShotConfigJson = MobileApeiOneShotConfigSerializer.Serialize(
            MobileApeiOneShotConfigFactory.Create(
                new Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf.ApeiFrontEndResult
                {
                    VideoInfo = new Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf.VideoInfo
                    {
                        TotalFrameCount = 90,
                        VideoFps = 30,
                        SampleFps = 5,
                    },
                    ResultMap = new Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf.ApeiResultMap
                    {
                        ModelVersion = "apei-mobile-v1",
                    },
                },
                MobileApeiViewAspect.Wide16By9,
                true,
                "STANDARD"));
        if (!oneShotConfigJson.Contains("\"finial_frame_id\":89", StringComparison.Ordinal) ||
            !oneShotConfigJson.Contains("\"scene\":0", StringComparison.Ordinal) ||
            MobileApeiProgressMapper.Map(MobileApeiAnalysisStage.OneShot, 1).OverallProgress != 1 ||
            MobileApeiLoadingPresentation.GetStep(79) != MobileApeiLoadingStep.AdjustMovement ||
            MobileApeiLoadingPresentation.GetStep(80) != MobileApeiLoadingStep.OptimizeEffect)
        {
            Console.Error.WriteLine("APEI one-shot contract failed.");
            return 1;
        }

        int apeiPixelCount = MobileApeiModelProfile.InputWidth * MobileApeiModelProfile.InputHeight;
        var apeiRgb = new byte[apeiPixelCount * MobileApeiModelProfile.InputChannels];
        apeiRgb[0] = 255;
        apeiRgb[1] = 127;
        float[] apeiTensor = MobileApeiTensorPreprocessor.ToNchwRgb24(apeiRgb);
        if (apeiTensor.Length != apeiRgb.Length ||
            !float.IsFinite(apeiTensor[0]) ||
            !float.IsFinite(apeiTensor[apeiPixelCount]))
        {
            Console.Error.WriteLine("APEI tensor preprocessing failed.");
            return 1;
        }

        var apeiSfovs = new float[MobileApeiModelProfile.CandidateCount * MobileApeiModelProfile.SfovCount];
        var apeiLogits = new float[MobileApeiModelProfile.CandidateCount * 2];
        var apeiAttributes = new float[MobileApeiModelProfile.CandidateCount * MobileApeiModelProfile.AttributeCount];
        var apeiViewScores = new float[MobileApeiModelProfile.CandidateCount];
        for (int candidate = 0; candidate < MobileApeiModelProfile.CandidateCount; candidate++)
        {
            apeiLogits[(candidate * 2) + 1] = 2;
        }

        apeiLogits[0] = 2;
        apeiLogits[1] = 0;
        apeiViewScores[0] = 0.25f;
        MobileApeiModelOutput[] apeiOutputs = MobileApeiPostprocessor.Process(
            MobileApeiAlgorithmType.Light,
            apeiSfovs,
            apeiLogits,
            apeiAttributes,
            apeiViewScores);
        if (apeiOutputs.Length != 1 ||
            apeiOutputs[0].Label != 1 ||
            Math.Abs(apeiOutputs[0].ViewScore - 30) > 0.0001)
        {
            Console.Error.WriteLine("APEI native postprocessing failed.");
            return 1;
        }

        string apeiConfigJson = MobileApeiFrontendConfigSerializer.Serialize(
            MobileApeiFrontendConfigFactory.Create(new MobileApeiFrontendInput
            {
                Urls = ["VID_001.insv"],
                ModelPaths = apeiModelPaths,
                ModelType = MobileApeiAlgorithmType.Standard,
                IsStitchedImage = false,
                OpenClTuningCachePath = "opencl",
                NnapiCachePath = "nnapi",
                RootDirectory = "apei",
                EnableTrim = false,
                DurationMs = 12_000,
                TrimStartMs = 0,
                TrimEndMs = 12_000,
                TriggerSource = "aot-smoke"
            }));
        if (!apeiConfigJson.Contains("\"modelVariant\":0", StringComparison.Ordinal) ||
            !apeiConfigJson.Contains("\"parallel\":true", StringComparison.Ordinal) ||
            StrictJson.Parse(apeiConfigJson).Required("trimEndInMsArray").ArrayItem(0).DoubleValue() != 12000d)
        {
            Console.Error.WriteLine("APEI frontend config mapping failed.");
            return 1;
        }

        var apeiSelection = new VideoSectionResult
        {
            ModelVersion = "aot-smoke",
            VideoFps = 30,
            SampleFps = 5,
            VideoName = "VID_001.insv",
            TotalFrames = 360,
        };
        apeiSelection.Sections.Add(new Section
        {
            Id = 1,
            StFrame = 0,
            EdFrame = 359,
            MoveType = MoveType.Normal,
            SectionRank = SectionRank.NormalRank,
        });
        VideoSectionResult restoredSelection = MobileApeiSelectionCodec.Parse(
            MobileApeiSelectionCodec.Serialize(apeiSelection));
        if (restoredSelection.Sections.Count != 1 || restoredSelection.TotalFrames != 360)
        {
            Console.Error.WriteLine("APEI selection protobuf roundtrip failed.");
            return 1;
        }

        var apeiFrontend = new ApeiFrontEndResult
        {
            VideoInfo = new VideoInfo
            {
                TotalFrameCount = 360,
                VideoFps = 30,
                SampleFps = 5,
            },
            ResultMap = new ApeiResultMap
            {
                ModelVersion = "aot-smoke",
                ComeFrom = 1,
            },
        };
        var apeiEntry = new ApeiResultEntry { Key = 0 };
        apeiEntry.Value.Add(new ApeiModelResult
        {
            Labels = 2,
            Scores = 0.75,
            ViewScores = 0.5,
        });
        apeiFrontend.ResultMap.Entries.Add(apeiEntry);
        ApeiFrontEndResult restoredFrontend = MobileApeiFrontendResultCodec.Parse(
            MobileApeiFrontendResultCodec.Serialize(apeiFrontend));
        if (restoredFrontend.ResultMap.Entries[0].Value[0].Labels != 2)
        {
            Console.Error.WriteLine("APEI frontend protobuf roundtrip failed.");
            return 1;
        }

        var oneShot = new Insta360.AutoEdit.MobileCompat.ApeiOneShotProtobuf.ApeiOneShotResult
        {
            ApeiFrontPbPath = "apei.pb"
        };
        var oneShotRatio = new Insta360.AutoEdit.MobileCompat.ApeiOneShotProtobuf.ApeiOneShotRatio
        {
            Ratio = 169
        };
        oneShotRatio.Tracks.Add(new Insta360.AutoEdit.MobileCompat.ApeiOneShotProtobuf.Track
        {
            TrackId = 4
        });
        oneShot.Ratios.Add(oneShotRatio);
        Insta360.AutoEdit.MobileCompat.ApeiOneShotProtobuf.ApeiOneShotResult restoredOneShot =
            MobileApeiOneShotResultCodec.Parse(MobileApeiOneShotResultCodec.Serialize(oneShot));
        if (restoredOneShot.Ratios[0].Tracks[0].TrackId != 4)
        {
            Console.Error.WriteLine("APEI one-shot protobuf roundtrip failed.");
            return 1;
        }

        var cameraMetadata = new ExtraMetadata
        {
            AutoClipPara = new ExtraMetadata.Types.AutoClipParam
            {
                Fps = 30,
                ApeiFps = 5,
                Version = new ExtraMetadata.Types.AutoClipVersion
                {
                    Algorithm = ExtraMetadata.Types.AiAlgorithm.Single,
                },
            }
        };
        ExtraMetadata restoredCameraMetadata = MobileCameraAutoClipMetadataCodec.Parse(
            MobileCameraAutoClipMetadataCodec.Serialize(cameraMetadata));
        if (restoredCameraMetadata.AutoClipPara.Fps != 30 ||
            restoredCameraMetadata.AutoClipPara.ApeiFps != 5)
        {
            Console.Error.WriteLine("Camera Auto Clip metadata protobuf roundtrip failed.");
            return 1;
        }

        var fileLayout = new MobileFileManLayout(cacheRoot, MobileApeiCacheLayout.StandardTag, 0, 12_000);
        string expectedApeiResult = Path.Combine(
            cacheRoot,
            "apei",
            "seg_0_12000",
            "output",
            MobileApeiCacheLayout.FrontendResultFileName);
        if (!string.Equals(
                fileLayout.OutputFile(MobileApeiCacheLayout.FrontendResultFileName),
                expectedApeiResult,
                StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Mobile FileMan layout mapping failed.");
            return 1;
        }

        MobileOneClickExecutionPlan oneClickPlan = MobileOneClickExecutionRules.BuildPlan(
        [
            new MobileOneClickMediaState("VID_001.insv", SupportsApei: true, HasApeiCache: false),
            new MobileOneClickMediaState("VID_002.insv", SupportsApei: true, HasApeiCache: true),
            new MobileOneClickMediaState("VID_003.mp4", SupportsApei: false, HasApeiCache: false)
        ]);
        if (oneClickPlan.ApeiWorkNames.Count != 1 ||
            oneClickPlan.ApeiProgressWeight != 0.5f ||
            oneClickPlan.ApeiProgressWeightPerItem != 0.5f ||
            oneClickPlan.HybridProgressWeight != 0.5f ||
            !MobileOneClickExecutionRules.CanSkipApeiFailure(3, 0, -30006) ||
            MobileOneClickExecutionRules.CanSkipApeiFailure(3, 1, -30006))
        {
            Console.Error.WriteLine("One Click execution rule mapping failed.");
            return 1;
        }

        IReadOnlyList<string> apeiCacheCandidates = MobileApeiCacheLayout.GetOneClickCacheCandidates(
            cacheRoot,
            hasApeiDataInCamera: false,
            durationMs: 12_000,
            trimStartMs: 1_000,
            trimEndMs: 11_000);
        if (!apeiCacheCandidates[0].Contains("seg_1000_11000", StringComparison.Ordinal) ||
            !apeiCacheCandidates[1].Contains("seg_-1_-1", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("One Click APEI cache lookup mapping failed.");
            return 1;
        }

        var coordinator = new MobileOneClickCoordinator<string, int, string>(
            (media, itemProgress, _) =>
            {
                itemProgress?.Report(1d);
                return Task.FromResult(MobileOneClickTaskResult<bool>.Success(true));
            },
            (media, hybridProgress, _) =>
            {
                hybridProgress?.Report(1d);
                return Task.FromResult(MobileOneClickTaskResult<string>.Success(media[0].Name));
            });
        MobileOneClickRunResult<string> coordinated = await coordinator.RunAsync(
        [
            new MobileOneClickMedia<string, int>("VID_001.insv", "work", 1, true, false)
        ]);
        if (!coordinated.IsSuccess || coordinated.HybridResult != "VID_001.insv")
        {
            Console.Error.WriteLine("One Click coordinator failed.");
            return 1;
        }

        using var panoramaProvider = new StudioThumbnailPanoramaProvider();
        if (panoramaProvider.SupportsCalibration(new StitchCalibrationSelection(
                StitchCalibrationProfile.ProtectorA,
                StitchCalibrationSelectionSource.User)) ||
            MediaSdkCalibrationMap.Resolve(new StitchCalibrationSelection(
                StitchCalibrationProfile.ProtectorS,
                StitchCalibrationSelectionSource.User)) != MediaSdkCameraAccessoryType.LensGuardS)
        {
            Console.Error.WriteLine("Stitching backend contract failed.");
            return 1;
        }

        byte[] studioExportRequest = StudioExportContractSerializer.Serialize(
            new StudioExportRequestContract
            {
                Uuid = "aot-export",
                Clip = new StudioExportClipContract
                {
                    SourceFiles = ["VID_00.insv", "VID_10.insv"],
                    IsPanoSource = true,
                    Stitching = new StudioStitchingContract
                    {
                        OptimizedOffset = "confirmed-offset",
                        ShellType = 8
                    }
                },
                Parameters = new StudioExportParametersContract
                {
                    Path = "frame.jpg",
                    IsScreenshotExport = true,
                    ScreenshotTargetTimeMs = 1_000
                }
            });
        if (studioExportRequest.Length == 0)
        {
            Console.Error.WriteLine("Studio Export protobuf contract failed.");
            return 1;
        }

        Console.WriteLine($"contracts ok, sampled={string.Join(',', MobileFrameSampler.BuildFrameIndices(20, 30))}");
    }
    finally
    {
        if (Directory.Exists(cacheRoot))
        {
            Directory.Delete(cacheRoot, true);
        }
    }
}
else if (string.Equals(args[0], "--extra-info", StringComparison.Ordinal) && args.Length == 2)
{
    using Insta360ExtraInfoReader reader = Insta360ExtraInfoReader.Open(args[1]);
    byte[] metadataPayload = reader.ReadFrame(1);
    ExtraMetadata metadata = MobileCameraAutoClipMetadataCodec.Parse(metadataPayload);
    ExtraMetadata.Types.AutoClipParam? autoClip = metadata.AutoClipPara;
    Console.WriteLine(
        $"extra-info v{reader.Version}, start={reader.StartPosition}, size={reader.TotalSize}, " +
        $"frames={reader.Frames.Count}, metadata={metadataPayload.Length}");
    if (autoClip is null)
    {
        Console.WriteLine("auto-clip: absent");
    }
    else
    {
        Console.WriteLine(
            $"auto-clip: {autoClip.ImgW}x{autoClip.ImgH}, pitch={autoClip.ImgPitch}, " +
            $"fps={autoClip.Fps}, apei-fps={autoClip.ApeiFps}, sample-rate={autoClip.SampleRate}, " +
            $"frames={autoClip.TotalFrame}, storage={autoClip.AutoclipDataStorage}, " +
            $"last-frame-ids=[{string.Join(',', autoClip.LastFrameId)}]");
        if (autoClip.Version is not null)
        {
            Console.WriteLine(
                $"auto-clip-version: platform={autoClip.Version.Platform}, " +
                $"algorithm={autoClip.Version.Algorithm}, model={FormatVersion(autoClip.Version.ModelVer)}, " +
                $"svc={FormatVersion(autoClip.Version.SvcVer)}");
        }
    }
}
else if (string.Equals(args[0], "--frontend-probe", StringComparison.Ordinal) && args.Length is 3 or 4)
{
    string videoPath = args[1];
    string modelDirectory = args[2];
    using NativeMediaFile media = NativeMediaFile.Open(videoPath);
    TimeSpan position = args.Length == 4
        ? TimeSpan.FromSeconds(double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture))
        : TimeSpan.FromTicks(media.Info.Duration.Ticks / 2);
    byte[] rgb24 = media.ReadRgb24(
        position,
        MobileClassificationProfile.Occlusion.InputWidth,
        MobileClassificationProfile.Occlusion.InputHeight);

    Console.WriteLine($"frame={position.TotalSeconds:0.###}s sha256={Convert.ToHexString(SHA256.HashData(rgb24))}");
    ProbeClassifier(
        MobileClassificationProfile.Occlusion,
        Path.Combine(modelDirectory, "cls_occlusion_67e_e8419b78.FP16.ins"),
        rgb24);
    ProbeClassifier(
        MobileClassificationProfile.Places,
        Path.Combine(modelDirectory, "cls_places_45688f84.FP16.ins"),
        rgb24);
    ProbeClassifier(
        MobileClassificationProfile.Pov,
        Path.Combine(modelDirectory, "pov_138e_20230317-f9606520.FP16.ins"),
        rgb24);
}
else if (string.Equals(args[0], "--highlight-probe", StringComparison.Ordinal) && args.Length is 3 or 4)
{
    string videoPath = args[1];
    string modelPath = args[2];
    using NativeMediaFile media = NativeMediaFile.Open(videoPath);
    TimeSpan center = args.Length == 4
        ? TimeSpan.FromSeconds(double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture))
        : TimeSpan.FromTicks(media.Info.Duration.Ticks / 2);
    TimeSpan[] positions = BuildHighlightWindow(center, media.Info.Duration);
    var frames = new byte[positions.Length][];
    for (int index = 0; index < positions.Length; index++)
    {
        frames[index] = media.ReadRgb24CenterCrop(
            positions[index],
            MobileHighlightTensorPreprocessor.Width,
            MobileHighlightTensorPreprocessor.Height);
        Console.WriteLine(
            $"highlight-frame[{index}]={positions[index].TotalSeconds:0.###}s " +
            $"sha256={Convert.ToHexString(SHA256.HashData(frames[index]))}");
    }

    using MobileHighlightClassifier classifier = MobileHighlightClassifier.Load(modelPath);
    MobileClassificationResult[] results = classifier.ClassifyRgb24Frames(frames);
    Console.WriteLine(
        "Highlight: " +
        string.Join(", ", results.Select(result =>
            $"{result.ClassName}={result.Score:0.000000}{(result.IsTopClass ? "*" : string.Empty)}")));
    Console.WriteLine(
        $"Highlight frontend-signal={MobileFrontendSignalExtractor.ExtractHighlightScore(results):0.######}");
}
else if (string.Equals(args[0], "--encode-smoke", StringComparison.Ordinal) && args.Length is 3 or 4)
{
    try
    {
        const int width = 640;
        const int height = 360;
        const int frameRate = 30;
        string inputPath = args[1];
        string outputPath = args[2];
        double seconds = args.Length == 4
            ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture)
            : 2;
        using NativeMediaFile media = NativeMediaFile.Open(inputPath);
        using var writer = new NativeVideoWriter(outputPath, width, height, frameRate, 3_000_000);
        int frames = Math.Max(1, (int)Math.Round(seconds * frameRate));
        for (int index = 0; index < frames; index++)
        {
            byte[] rgb = media.ReadRgb24Fit(TimeSpan.FromSeconds(index / (double)frameRate), width, height);
            writer.WriteRgb24(rgb);
        }
        writer.Finish();
        Console.WriteLine($"encoded {frames} frames to {outputPath}");
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 1;
    }
}
else if (string.Equals(args[0], "--frame", StringComparison.Ordinal) && args.Length is 3 or 4)
{
    string inputPath = args[1];
    string outputPath = Path.GetFullPath(args[2]);
    double seconds = args.Length == 4
        ? double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture)
        : 1;
    const int width = 1024;
    const int height = 512;
    using NativeMediaFile media = NativeMediaFile.Open(inputPath);
    byte[] rgb = media.ReadRgb24(TimeSpan.FromSeconds(seconds), width, height);
    WriteRgb24Bitmap(outputPath, rgb, width, height);
    Console.WriteLine(outputPath);
}
else if (string.Equals(args[0], "--auto-edit", StringComparison.Ordinal) && args.Length >= 4)
{
    try
    {
        string outputPath = args[1];
        double targetSeconds = double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture);
        string[] inputPaths = args[3..];
        var settings = new AutoEditSettings
        {
            TargetDuration = TimeSpan.FromSeconds(targetSeconds),
            Aspect = OutputAspect.Landscape16x9,
            Pace = EditPace.Balanced,
            OutputWidth = 1280,
            OutputHeight = 720,
            KeepOriginalAudio = false,
            PreferHardwareEncoding = true
        };
        var engine = new AutoEditEngine(
            new MediaProbeService(),
            new VideoAnalysisService(),
            new EditPlanner());
        var progress = new Progress<AutoEditProgress>(item =>
            Console.WriteLine($"[{item.Stage}] {item.Fraction:P0} {item.Message}"));
        var result = await engine.AnalyzeAsync(inputPaths, settings, progress);
        Console.WriteLine($"plan: {result.Plan.Clips.Count} clips, {result.Plan.Duration}");
        await new NativeVideoRenderService().RenderAsync(
            result.Plan,
            result.Sources,
            settings,
            outputPath,
            progress);
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine(exception);
        return 1;
    }
}
else if (string.Equals(Path.GetExtension(args[0]), ".ins", StringComparison.OrdinalIgnoreCase))
{
    using MnnModel model = MnnModel.LoadInsta360Model(args[0]);
    MnnTensorInfo input = model.Description.Inputs.Single();
    model.SetInput(new float[input.ElementCount], input.Name);
    model.Run();

    foreach (MnnTensorInfo output in model.Description.Outputs)
    {
        float[] values = model.GetOutput(output.Name);
        Console.WriteLine($"{output.Name}: [{string.Join(", ", values.Take(16))}]");
    }
}
else if (args.Length == 1)
{
    using NativeMediaFile media = NativeMediaFile.Open(args[0]);
    Console.WriteLine(
        $"{media.Info.Width}x{media.Info.Height}, {media.Info.FrameRate:0.###} fps, " +
        $"{media.Info.Duration}, audio={media.Info.HasAudio}");

    TimeSpan position = media.Info.Duration > TimeSpan.FromSeconds(1)
        ? TimeSpan.FromSeconds(1)
        : TimeSpan.Zero;
    byte[] pixels = media.ReadRgb24(position, 224, 224);
    Console.WriteLine($"rgb24 sha256: {Convert.ToHexString(SHA256.HashData(pixels))}");
}
else
{
    PrintUsage();
    return 2;
}

return 0;

static TimeSpan[] BuildHighlightWindow(TimeSpan center, TimeSpan duration)
{
    const double samplePeriodSeconds = 1.0 / MobileSamplingProfile.InputSamplesPerSecond;
    double spanSeconds = samplePeriodSeconds * (MobileHighlightTensorPreprocessor.FrameCount - 1);
    double maximumStart = Math.Max(0, duration.TotalSeconds - spanSeconds);
    double start = Math.Clamp(center.TotalSeconds - (spanSeconds / 2), 0, maximumStart);
    return Enumerable.Range(0, MobileHighlightTensorPreprocessor.FrameCount)
        .Select(index => TimeSpan.FromSeconds(start + (index * samplePeriodSeconds)))
        .ToArray();
}

static void ProbeClassifier(
    MobileClassificationProfile profile,
    string modelPath,
    ReadOnlySpan<byte> rgb24)
{
    using MobileImageClassifier classifier = MobileImageClassifier.Load(profile, modelPath);
    MobileClassificationResult[] results = classifier.ClassifyRgb24(rgb24);
    Console.WriteLine(
        $"{profile.Task}: " +
        string.Join(", ", results.Select(result =>
            $"{result.ClassName}={result.Score:0.000000}{(result.IsTopClass ? "*" : string.Empty)}")));
    float? signal = profile.Task switch
    {
        MobileClassificationTask.Occlusion =>
            MobileFrontendSignalExtractor.ExtractOcclusionCleanSignal(results),
        MobileClassificationTask.Places =>
            MobileFrontendSignalExtractor.ExtractOutdoorSignal(results),
        MobileClassificationTask.Pov =>
            MobileFrontendSignalExtractor.ExtractPovSignal(results),
        MobileClassificationTask.Highlight =>
            MobileFrontendSignalExtractor.ExtractHighlightScore(results),
        _ => null
    };
    if (signal is not null)
    {
        Console.WriteLine($"{profile.Task} frontend-signal={signal:0.######}");
    }
}

static void PrintUsage() => Console.Error.WriteLine(
    "Usage: Insta360.AutoEdit.AotSmoke <--contracts|--verify-export video fixture-cache new-cache source-insv|--saved-preview cache-directory video|--extra-info video|model.ins|video|" +
    "--frontend-probe video model-directory [seconds]|" +
    "--highlight-probe video tsm-model.ins [seconds]|" +
    "--frame input output.bmp [seconds]|" +
    "--encode-smoke input output [seconds]|" +
    "--auto-edit output seconds input [input ...]>");

static void WriteRgb24Bitmap(string path, ReadOnlySpan<byte> rgb, int width, int height)
{
    int rowBytes = ((width * 3) + 3) & ~3;
    int imageBytes = checked(rowBytes * height);
    int fileBytes = checked(14 + 40 + imageBytes);
    Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
    using var stream = File.Create(path);
    using var writer = new BinaryWriter(stream);
    writer.Write((byte)'B');
    writer.Write((byte)'M');
    writer.Write(fileBytes);
    writer.Write(0);
    writer.Write(54);
    writer.Write(40);
    writer.Write(width);
    writer.Write(height);
    writer.Write((short)1);
    writer.Write((short)24);
    writer.Write(0);
    writer.Write(imageBytes);
    writer.Write(2835);
    writer.Write(2835);
    writer.Write(0);
    writer.Write(0);

    Span<byte> padding = stackalloc byte[3];
    for (int y = height - 1; y >= 0; y--)
    {
        int rowStart = y * width * 3;
        for (int x = 0; x < width; x++)
        {
            int pixel = rowStart + (x * 3);
            writer.Write(rgb[pixel + 2]);
            writer.Write(rgb[pixel + 1]);
            writer.Write(rgb[pixel]);
        }
        writer.Write(padding[..(rowBytes - (width * 3))]);
    }
}

static string FormatVersion(ExtraMetadata.Types.AiLibVersion? version)
{
    return version is null ? "none" : $"{version.Major}.{version.Minor}.{version.Patch}";
}

