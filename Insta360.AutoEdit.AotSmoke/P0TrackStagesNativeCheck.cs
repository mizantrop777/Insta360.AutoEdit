using Google.Protobuf;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;
using Newtonsoft.Json.Linq;
using static P0TrackNativeAssertions;

internal static class P0TrackStagesNativeCheck
{
    internal static int Run(string directory)
    {
        var panoConfig=MobileApeiOneShotConfigFactory.Create(new ApeiFrontEndResult {
            VideoInfo=new VideoInfo { VideoFps=30,SampleFps=2,TotalFrameCount=300 },
            ResultMap=new ApeiResultMap { ModelVersion="anoMWzVUY5zYCUNVXNm.ins" } },
            (MobileApeiViewAspect)29,false,"");
        var panoJson=StrictJson.Parse(MobileApeiOneShotConfigSerializer.Serialize(panoConfig));
        Equal("",panoJson.Required("bva_model_variant").StringValue());Equal(29,panoConfig.TargetAspect);
        NativeP0ApeiTrackStageTests.Run(directory);
        NativeP0ApeiTrackToSmoothTests.Run(directory);
        NativeP0ApeiMultiSotTests.Run(directory);
        NativeP0ApeiViewGraphScoreTests.Run(directory);
        NativeP0ApeiViewGraphMergeTests.Run(directory);
        NativeP0ApeiViewGraphIntersectionTests.Run(directory);
        NativeP0ApeiTemporalPipelineTests.Run(directory);
        NativeP0ApeiContinuousPositionTests.Run(directory);
        NativeP0ApeiSectionConnectionTests.Run(directory);
        NativeP0ApeiViewGraphRotationTests.Run(directory);
        NativeP0ApeiAlternateTrackTests.Run(directory);
        NativeP0ApeiMissingFrameTests.Run(directory);
        NativeP0ApeiPrimaryMapTests.Run(directory);
        NativeP0ApeiPrimaryBranchTests.Run(directory);
        NativeP0ApeiSecondaryConnectionTests.Run(directory);
        NativeP0ApeiSecondaryBranchTests.Run(directory);
        NativeP0ApeiSectionPriorityTests.Run(directory);
        NativeP0ApeiRidingTests.Run(directory);
        NativeP0ApeiViewGraphPipelineTests.Run(directory);
        NativeP0ApeiRateScoreTests.Run(directory);
        NativeP0ApeiRateScoreMapTests.Run(directory);
        NativeP0ApeiRateBreakpointTests.Run(directory);
        NativeP0ApeiRateIntervalTests.Run(directory);
        NativeP0ApeiRatePackingTests.Run(directory);
        NativeP0ApeiRateSelectionTests.Run(directory);
        NativeP0ApeiRateRunTests.Run(directory);
        NativeP0ApeiTrajectoryInterpolationTests.Run(directory);
        NativeP0ApeiGeometrySignalsTests.Run(directory);
        NativeP0ApeiQuaternionMetricsTests.Run(directory);
        NativeP0ApeiQuaternionAverageTests.Run(directory);
        NativeP0ApeiEulerSmoothingTests.Run(directory);
        NativeP0ApeiAsteroidPostProcessTests.Run(directory);
        NativeP0MainCombinedGateTests.Run(directory);
        NativeP0MainWholePreprocessTests.Run(directory);
        NativeP0PanoApeiFrontendContractTests.Run(directory);
        NativeP0ApeiOneShotProtobufTests.Run(directory);
        NativeP0ApeiSectionAccumulatorTests.Run(directory);
        NativeP0ApeiSectionFinalizerTests.Run(directory);
        NativeP0ApeiChunkConnectionTests.Run(directory);
        NativeP0ApeiSeekChunkSmoothingTests.Run(directory);
        NativeP0ApeiSmoothToOneShotTests.Run(directory);
        NativeP0ApeiOneShotBranchTests.Run(directory);
        NativeP0ApeiConnectionProfileTests.Run(directory);
        NativeP0ApeiMultiTracksSmoothingTests.Run(directory);
        NativeP0ApeiZeroSmoothingTests.Run(directory);
        NativeP0ApeiSmoothingDefaultsTests.Run(directory);
        NativeP0ApeiTrajectorySimilarityTests.Run(directory);
        NativeP0ApeiTrajectoryPreprocessTests.Run(directory);
        NativeP0ApeiPreprocessRotationTests.Run(directory);
        NativeP0ApeiTracksSmoothingTests.Run(directory);
        NativeP0ApeiSmoothingProfileTests.Run(directory);
        NativeP0ApeiTrajectorySmoothingTests.Run(directory);
        NativeP0ApeiMultiYawPeakTests.Run(directory);
        NativeP0ApeiEulerPipelineTests.Run(directory);
        NativeP0ApeiYawPeakTests.Run(directory);
        NativeP0ApeiPeakDetectionTests.Run(directory);
        NativeP0ApeiEulerRegionTests.Run(directory);
        NativeP0ApeiFovPipelineTests.Run(directory);
        NativeP0ApeiFovHelperTests.Run(directory);
        Console.WriteLine("PASS actual NativeAOT current TrackBigboom clocks2, track-to-smooth36, whole MultiSot50 and ViewGraph score96/merge96/intersection144 and temporal pipeline9/continuous positions144/section connections52/rotation64/alternate tracks115/prepared missing frames234/primary map70/whole primary branch175/secondary preprocessing64/whole secondary79/section priority80/prepared branch chaining3/Riding128/whole MultiTrajToOne96/MultiConnect4incl model-row wave/rate scores96+2 callerchains/variance64/score normalization96/cumulative96/NewBreak96+9836/FindBreak96+15360/argsort96/intersection96/caller input chain/ordering-dedup-pack128/whole GetSelection96/reverse scores64/reverse merge128/whole Run48/caller wave inclusive groups/Riding unequal36-40 inclusive groups/600sample30FPS caller chain/QuaternionInterpolation128/PostProcess96+actual normal-riding-30FPS calls/GeometrySignals96/QuaternionMetrics96+504nested/Average192+1008nested/SmoothForEuler64/MultiAsteroidPost96/FovConversions96/Derivative138/ConstantsScalarAndVector96/FovSignalsStationary128/wholeFov52defined+13actual/safeShortPaddingExtension/EulerRegions128+allnested/floatFindPeaks160allfields/YawPeaks96+42/Pearson96/QualifiedMultiYaw146A23B28/wholeEuler21+Bak35inclpitchguard3andB24/wholeTraj32+13actual/Profile320+3actualToOwnTrajectory11/ConvertEuler182exact/wholeTracks31defined+1unsafe/rotation96+acos96/case21ownStageChain/wholePreprocess128+4actual/CalTraj96/Defaults26/zero26/wholeMultiSmooth26inclAsteroidAndRepeatedSourceAndMissingPrimary/Connect80+4/SmoothToOneShot96/TargetResolution96/WholeOneShot129normal-riding-30FPS-fourAspects controls (portable Eigen rotation tolerance1e-12 components, Euler1e-10degrees); whole original OneShot and MAIN tensor numeric controls; actual GUI runs checked separately");
        return 0;
    }
}

internal static class P0TrackNativeAssertions
{
    internal static void Equal(object? expected, object? actual)
    {
        bool equal = expected is System.Collections.IEnumerable a && actual is System.Collections.IEnumerable b
            && expected is not string && actual is not string
            ? a.Cast<object>().SequenceEqual(b.Cast<object>()) : Equals(expected, actual);
        if (!equal) throw new InvalidDataException($"Native track stage differs: expected {expected}, actual {actual}");
    }
    internal static void Throws<T>(Action action) where T:Exception
    {
        try { action(); } catch(T) { return; }
        throw new InvalidDataException("Expected "+typeof(T).Name);
    }
    internal static void All<T>(IEnumerable<T> values,Action<T> assertion) { foreach(var v in values) assertion(v); }
    internal static void False(bool value) => True(!value);
    internal static void True(bool value,string? message=null) { if(!value)throw new InvalidDataException(message ?? "Native fixture differs."); }
    internal static void Null(object? value) { if(value is not null)throw new InvalidDataException("Expected null."); }
    internal static void NotNull([System.Diagnostics.CodeAnalysis.NotNull] object? value) { if(value is null)throw new InvalidDataException("Unexpected null."); }
    internal static void Single<T>(IEnumerable<T> values) => Equal(1, values.Count());
    internal static void NotEmpty<T>(IEnumerable<T> values) => True(values.Any());
    internal static void Empty<T>(IEnumerable<T> values) => Equal(0, values.Count());
    internal static void NotSame(object a, object b)
    {
        if (ReferenceEquals(a,b)) throw new InvalidDataException("Converter must own its arrays.");
    }
}
internal static class NativeP0ApeiTrackStageTests
{
    
    internal static void Run(string directory)
    {
        foreach (int fps in new[] { 2, 30 })
        {
            var root = StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
                $"pano-time-domain-{fps}fps-ranges-native.json")));
            var front = new ApeiFrontEndResult { ResultMap = new ApeiResultMap() };
            foreach (var row in root.Required("inputModelRows").ArrayItems())
            {
                var model = new ApeiModelResult { Labels = row.Required("labels").Int32Value(),
                    Scores = row.Required("score").DoubleValue(), ViewScores = row.Required("viewScore").DoubleValue() };
                model.Sfovs.Add(row.Required("sfovs").ArrayItems().Select(x => x.DoubleValue()));
                model.Attrs.Add(row.Required("attrs").ArrayItems().Select(x => x.DoubleValue()));
                var value = new ApeiResultEntry { Key = row.Required("key").Int32Value() }; value.Value.Add(model);
                front.ResultMap.Entries.Add(value);
            }
            var prepared = MobileApeiTemporalPreparation.PrepareOneShotMore(front, true, "");
            var actual = MobileApeiTrackPostprocessor.Build(prepared, fps, 2, 20);
            var passes = root.Required("nativeTrackBigboomOutputs").ArrayItems().ToArray();
            Single(passes);
            var expected = passes[0].ArrayItems().ToArray();
            Equal(expected.Length, actual.Length);
            for (int i = 0; i < actual.Length; i++)
            {
                Equal(expected[i].Required("id").Int32Value(), actual[i].Id);
                var views = expected[i].Required("views").ArrayItems().ToArray();
                Equal(views.Length, actual[i].Views.Length);
                for (int j = 0; j < views.Length; j++)
                {
                    var v = views[j]; var a = actual[i].Views[j];
                    Equal(v.Required("frame").Int32Value(), a.FrameIndex);
                    Equal(v.Required("score").DoubleValue(), a.Score);
                    Equal(v.Required("viewScore").DoubleValue(), a.ViewScore);
                    Equal(v.Required("asteroid").BooleanValue(), a.IsAsteroid);
                    Equal(v.Required("sfovs").ArrayItems().Select(x => x.DoubleValue()), a.Sfovs);
                    Equal(v.Required("attributeIndices").ArrayItems().Select(x => x.Int32Value()), a.AttributeIndices);
                    Equal(v.Required("attributes").ArrayItems().Select(x => x.DoubleValue()), a.Attributes);
                    Equal(v.Required("nativeFields88to100").ArrayItem(1).Int32Value(), a.OriginalSlot);
                }
            }
        }
    }
}


internal static class NativeP0ApeiTrackToSmoothTests
{
    
    internal static void Run(string directory)
    {
        var root = StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
            "track-to-smooth-native.json")));
        int count = 0;
        foreach (var row in root.Required("rows").ArrayItems())
        {
            var input = row.Required("input").ArrayItems().Select(v => new MobileApeiSotView(
                I(v,"frame"), I(v,"trackId"), I(v,"detectionIndex"), I(v,"kind"), D(v,"score"),
                D(v,"viewScore"), v.Required("asteroid").BooleanValue(),
                v.Required("sfovs").ArrayItems().Select(x => x.DoubleValue()).ToArray(),
                v.Required("attributeIndices").ArrayItems().Select(x => x.Int32Value()).ToArray(), [.9],
                I(v,"nativeTag"), v.Required("nativeLabel").StringValue()!, I(v,"nativeAuxiliary"))).ToArray();
            var actual = MobileApeiTrackToSmoothConverter.Convert(input);
            var expected = row.Required("output").ArrayItems().ToArray();
            Equal(expected.Length, actual.Length);
            for (int i = 0; i < actual.Length; i++)
            {
                var a=actual[i]; var v=expected[i];
                Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()), a.Sfovs);
                Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()), a.AttributeIndices);
                Equal(D(v,"score"),a.Score); Equal(D(v,"viewScore"),a.ViewScore);
                Equal(D(v,"nativeValue64"),a.NativeValue64);
                Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);
                Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);
                Equal(I(v,"detectionIndex"),a.DetectionIndex); Equal(I(v,"frame"),a.FrameIndex);
                Equal(I(v,"nativeAuxiliary"),a.NativeAuxiliary); Equal(I(v,"nativeTag"),a.NativeTag);
                Equal(I(v,"trackId"),a.TrackId); Equal(I(v,"kind"),a.Kind);
                Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
                NotSame(input[i].Sfovs,a.Sfovs); NotSame(input[i].AttributeIndices,a.AttributeIndices);
            }
            count++;
        }
        Equal(36,count);
    }
    private static int I(JToken v,string name)=>v.Required(name).Int32Value();
    private static double D(JToken v,string name)=>v.Required(name).DoubleValue();
}

internal static class NativeP0ApeiMultiSotTests
{
    
    internal static void Run(string directory)
    {
        foreach (string pattern in new[] { "gaps", "holes", "whole" })
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
                pattern=="whole" ? "multisot-whole-native.json" : $"pano-time-domain-2fps-{pattern}-native.json")));
            var rows=root.Required(pattern=="whole" ? "rows" : "nativeMultiSotOutputs").ArrayItems().ToArray(); Equal(pattern=="whole" ? 48 : 1, rows.Length);
            foreach (var row in rows)
            {
                var profile=MobileApeiOneShotStageProfiles.ForPanoFilter(row.Required("portrait").BooleanValue());
                var tracker=new MobileApeiFovByteTracker(2,profile.Tracker);
                MobileApeiSotFrame[] Frames(string key)=>row.Required(key).ArrayItems().Select(f=>
                    new MobileApeiSotFrame(I(f,"frame"),f.Required("views").ArrayItems().Select(Read).ToArray())).ToArray();
                var seeds=row.Required("initialTracks").ArrayItems().Select(t=>new MobileApeiSotTrack(
                    I(t,"id"),t.Required("views").ArrayItems().Select(Read).ToArray())).ToArray();
                var c=row.Required("config").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
                var config=new MobileApeiSotConfig(c[0],c[1],c[2],c[3],c[4],row.Required("videoFps").SingleValue());
                var actual=MobileApeiMultiSot.Build(tracker,Frames("allFrames"),Frames("preferredFrames"),seeds,row.Required("portrait").BooleanValue(),config);
                var expected=row.Required("output").ArrayItems().ToArray(); Equal(expected.Length,actual.Length);
                for (int t=0;t<actual.Length;t++)
                {
                    Equal(I(expected[t],"id"),actual[t].Id);
                    var views=expected[t].Required("views").ArrayItems().ToArray(); Equal(views.Length,actual[t].Views.Length);
                    for(int i=0;i<views.Length;i++)
                    {
                        var v=views[i];var a=actual[t].Views[i];
                        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);
                        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
                        Equal(D(v,"score"),a.Score);Equal(D(v,"viewScore"),a.ViewScore);
                        Equal(D(v,"nativeValue64"),a.NativeValue64);Equal(I(v,"frame"),a.FrameIndex);
                        Equal(I(v,"trackId"),a.TrackId);Equal(I(v,"kind"),a.Kind);
                        Equal(I(v,"detectionIndex"),a.DetectionIndex);Equal(I(v,"nativeTag"),a.NativeTag);
                        Equal(I(v,"nativeAuxiliary"),a.NativeAuxiliary);
                        Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
                        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);
                        Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);
                    }
                }
                Empty(tracker.Tracked);Empty(tracker.Lost);
            }
        }
    }
    private static MobileApeiSotView Read(JToken v)=>new(I(v,"frame"),I(v,"trackId"),I(v,"detectionIndex"),I(v,"kind"),
        D(v,"score"),D(v,"viewScore"),v.Required("asteroid").BooleanValue(),
        v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),
        v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),
        v.Required("attributes").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),
        I(v,"nativeTag"),v.Required("nativeLabel").StringValue()!,I(v,"nativeAuxiliary"));
    private static int I(JToken v,string key)=>v.Required(key).Int32Value();
    private static double D(JToken v,string key)=>v.Required(key).DoubleValue();
}





internal static class NativeP0ApeiViewGraphScoreTests
{
    
    internal static void Run(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
            "viewgraph-track-scores-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var input=row.Required("input").ArrayItems().Select((v,i)=>new MobileApeiSmoothView(
                v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(), [],
                v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),-10000,
                v.Required("storedAsteroid").BooleanValue(),false,0,i,0,"",-1,7,0)).ToArray();
            var tracks=new Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> {{7,input}};
            var actual=MobileApeiViewGraphTrackScores.Calculate(tracks,row.Required("policy").StringValue()!,
                row.Required("confidenceThreshold").DoubleValue(),row.Required("asteroidWeight").DoubleValue());
            Single(actual.Scores);
            Equal(row.Required("output").ArrayItem(0).Required("scores").ArrayItems().Select(x=>x.DoubleValue()),actual.Scores[7]);
            Equal(row.Required("asteroidFlagsAfter").ArrayItems().Select(x=>x.BooleanValue()),actual.Tracks[7].Select(v=>v.IsAsteroid));
            Equal(row.Required("input").ArrayItems().Select(v=>v.Required("storedAsteroid").BooleanValue()),input.Select(v=>v.IsAsteroid));
                        tracks.Add(9,[]);
            var mapActual=MobileApeiViewGraphTrackScores.Calculate(tracks,row.Required("policy").StringValue()!,
                row.Required("confidenceThreshold").DoubleValue(),row.Required("asteroidWeight").DoubleValue());
            Equal(2,mapActual.Scores.Count);
            foreach(var expected in row.Required("mapOutput").ArrayItems())
                Equal(expected.Required("scores").ArrayItems().Select(x=>x.DoubleValue()),mapActual.Scores[expected.Required("id").Int32Value()]);
            Equal(row.Required("mapAsteroidFlagsAfter").ArrayItems().Select(x=>x.BooleanValue()),mapActual.Tracks[7].Select(v=>v.IsAsteroid));
            count++;
        }
        Equal(48,count);
    }
}



internal static class NativeP0ApeiViewGraphMergeTests
{
    
    internal static void Run(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
            "viewgraph-merge-sections-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var tracks=row.Required("tracks").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>
                (IReadOnlyList<MobileApeiSmoothView>)t.Required("flags").ArrayItems().Select((f,i)=>
                    new MobileApeiSmoothView([],[],.9,70,-10000,f.BooleanValue(),false,0,i,0,"",-1,0,0)).ToArray());
            var actual=MobileApeiViewGraphSectionMerge.Merge(row.Required("input").ArrayItems().Select(Read).ToArray(),tracks,
                row.Required("maxGap").Int32Value(),row.Required("maxTotalSpan").Int32Value(),row.Required("scoreDelta").DoubleValue());
            var expected=row.Required("output").ArrayItems().Select(Read).ToArray();
            Equal(expected.Length,actual.Length);
            for(int i=0;i<actual.Length;i++)
            {
                Equal(expected[i].TrackId,actual[i].TrackId);Equal(expected[i].First,actual[i].First);
                Equal(expected[i].Last,actual[i].Last);Equal(expected[i].Score,actual[i].Score);
            }
            count++;
        }
        Equal(96,count);
    }
    private static MobileApeiTrajectorySection Read(JToken v)=>new(v.Required("id").Int32Value(),
        v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value());
}



internal static class NativeP0ApeiViewGraphIntersectionTests
{
    internal static void Run(string directory)
    {
        foreach(string fixture in new[]{"viewgraph-intersection-native.json","viewgraph-intersection-opposite-modes-native.json"})
        {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
            $"{fixture}")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var input=row.Required("input").ArrayItems().Select(t=>new MobileApeiViewGraphIntersectionTrack(
                t.Required("id").Int32Value(),t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),
                t.Required("asteroidFlags").ArrayItems().Select(x=>x.BooleanValue()).ToArray())).ToArray();
            var c=row.Required("config");
            var config=new MobileApeiViewGraphIntersectionConfig(c.Required("minimumSamples").Int32Value(),
                c.Required("maximumSamples").Int32Value(),c.Required("asteroidMinimumSamples").Int32Value(),
                c.Required("asteroidMaximumSamples").Int32Value(),c.Required("scoreThreshold").Int32Value(),
                c.Required("percentile").Int32Value(),c.Required("minimumAverage").Int32Value(),
                c.Required("thresholdCap").Int32Value(),c.Required("mode").StringValue()!);
            var actual=MobileApeiViewGraphIntersection.Select(input,config);
            var expected=row.Required("output").ArrayItems().ToArray();
            True(expected.Length==actual.Length,$"case {count}: count expected {expected.Length}, actual {actual.Length}");
            for(int i=0;i<actual.Length;i++)
            {
                Equal(expected[i].Required("id").Int32Value(),actual[i].TrackId);
                Equal(expected[i].Required("first").Int32Value(),actual[i].First);
                Equal(expected[i].Required("last").Int32Value(),actual[i].Last);
                Equal(expected[i].Required("score").DoubleValue(),actual[i].Score);
            }
            count++;
        }
        Equal(72,count);
        }
    }
}



internal static class NativeP0ApeiContinuousPositionTests
{
    
    internal static void Run(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
            "viewgraph-continuous-positions-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var actual=MobileApeiViewGraphOccupancy.FindContinuousPositions(
                row.Required("mask").ArrayItems().Select(v=>v.Int32Value()).ToArray(),
                row.Required("first").Int32Value(),row.Required("last").Int32Value(),row.Required("minimum").Int32Value());
            var expected=row.Required("output").ArrayItems().Select(v=>new MobileApeiSampleRange(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())).ToArray();
            Equal(expected,actual);count++;
        }
        Equal(144,count);
    }
}


internal static class NativeP0ApeiSectionConnectionTests
{
    internal static void Run(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
            "viewgraph-connect-sections-native.json")));int count=0;
        IEnumerable<JToken> rows=root.Required("rows").ArrayItems().Where(r=>!r.Required("nativeFlag").BooleanValue());
        foreach(string fixture in new[]{"pano-time-domain-2fps-multi-native.json","pano-time-domain-2fps-scene0-multi-native.json"})
        {
            var run=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
            rows=rows.Concat(run.Required("nativeSectionConnectionCalls").ArrayItems());
        }
        foreach(var row in rows)
        {
            Equal(false,row.Required("nativeFlag").BooleanValue());
            var flags=row.Required("tracks").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),
                t=>(IReadOnlyList<bool>)t.Required("flags").ArrayItems().Select(f=>f.BooleanValue()).ToArray());
            var sections=row.Required("sections").ArrayItems().Select(Read).ToArray();
            var actual=MobileApeiViewGraphSectionConnections.ConnectForMergeFrameToDets(sections,
                row.Required("frameCount").Int32Value(),flags,row.Required("minimumContinuousSamples").Int32Value(),
                row.Required("nativeParameter5").Int32Value(),row.Required("asteroidLimit").Int32Value(),row.Required("maximumSpan").Int32Value());
            var connections=row.Required("connections").ArrayItems().Select(v=>new MobileApeiTrajectoryLink(
                v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value(),v.ArrayItem(2).Int32Value())).ToArray();
            True(connections.Length==actual.Connections.Length,$"case {count}: connection count expected{connections.Length},actual{actual.Connections.Length}");
            Equal(connections,actual.Connections);
            Equal(row.Required("missing").ArrayItems().Select(Read),actual.Missing);count++;
        }
        Equal(52,count);
    }
    private static MobileApeiTrajectorySection Read(JToken v)=>new(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),
        v.Required("first").Int32Value(),v.Required("last").Int32Value());
}

internal static class NativeP0ApeiViewGraphRotationTests
{
    internal static void Run(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-rotation-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var angles=row.Required("angles").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
            var matrices=angles.Select(v=>MobileApeiViewGraphRotation.FromEuler(v[0],v[1],v[2])).ToArray();
            var expected=row.Required("matrices").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
            for(int i=0;i<2;i++)for(int j=0;j<9;j++)Near(expected[i][j],matrices[i][j]);
            Near(row.Required("relative").DoubleValue(),MobileApeiViewGraphRotation.RelativeAngle(matrices[0],matrices[1],
                row.Required("epsilon").DoubleValue(),row.Required("returnCosine").BooleanValue()));count++;
        }
        Equal(64,count);
    }
    // Cross-libm floating point rotations; this tolerance is not used for graph scores or decisions.
    private static void Near(double expected,double actual)=>True(Math.Abs(expected-actual)<=1e-12,$"Rotation expected {expected:R}, actual {actual:R}");
}

internal static class NativeP0ApeiAlternateTrackTests
{
    internal static void Run(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-find-best-track-native.json")));int count=0;
        var coverage=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-connect-missing-native.json")));
        var controls=root.Required("rows").ArrayItems().Concat(coverage.Required("rows").ArrayItems().SelectMany(r=>r.Required("findBestCalls").ArrayItems()));
        var merge=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-merge-frame-whole-native.json")));
        controls=controls.Concat(merge.Required("rows").ArrayItems().SelectMany(r=>r.Required("findBestCalls").ArrayItems()));
        foreach(var row in controls)
        {
            var g=row.Required("graphBefore");var args=row.Required("integerArguments").ArrayItems().Select(x=>x.Int32Value()).ToArray();
            var nativeEuler=row.TryProperty("nativeEulerInputs",out var capturedEuler)?capturedEuler.ArrayItems().FirstOrDefault():null;
            if(nativeEuler is not null)
            {
                var refs=ReadTracks(g.Required("trackFrameMap"));var frameIds=g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray();
                var assignment=g.Required("assignment").ArrayItems().Select(x=>x.Int32Value()).ToArray();
                int position=args[0];
                while(position<args[1])
                {
                    int end=position+1;while(end<args[1] && assignment[end]==assignment[position])end++;
                    if(end-position>=args[3])break;
                    position=end;
                }
                var sfovs=refs[frameIds[position]][0].Sfovs;
                var angles=nativeEuler.ArrayItem(0).ArrayItems().Select(x=>x.DoubleValue()).ToArray();
                Equal(sfovs[0]*Math.PI/180.0,angles[0]);Equal(sfovs[1]*Math.PI/180.0,angles[1]);Equal(sfovs[5]*Math.PI/180.0,angles[2]);
            }
            var actual=MobileApeiViewGraphAlternateTracks.FindBest(
                g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),
                g.Required("assignment").ArrayItems().Select(x=>x.Int32Value()).ToArray(),ReadTracks(g.Required("trackFrameMap")),ReadTracks(g.Required("tracks")),
                g.Required("trackIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),
                g.Required("scoreMap").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double>)t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray()),
                args[0],args[1],args[3],g.Required("angularThreshold").Int32Value(),ReadMap(row.Required("outputMapBefore")));
            var expected=ReadMap(row.Required("outputMapAfter"));
            True(expected.OrderBy(p=>p.Key).SequenceEqual(actual.FrameTracks.OrderBy(p=>p.Key)),$"FindBest case {count}: expected{expected.Count}, actual{actual.FrameTracks.Count}");
            Equal(row.Required("firstOutput").Int32Value(),actual.First);Equal(row.Required("lastOutput").Int32Value(),actual.Last);count++;
        }
        Equal(115,count);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),[],v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiMissingFrameTests
{
    internal static void Run(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-connect-missing-native.json")));
        var merge=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-merge-frame-whole-native.json")));
        var controls=root.Required("rows").ArrayItems().Concat(merge.Required("rows").ArrayItems().SelectMany(r=>r.Required("connectMissCalls").ArrayItems()));int count=0;
        var expanded=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-connect-missing-expanded-native.json")));
        controls=controls.Concat(expanded.Required("rows").ArrayItems());
        foreach(var row in controls)
        {
            var g=row.Required("graphBefore");var ids=g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray();
            var existing=ReadMap(row.Required("outputMapBefore"));
            if(!existing.ContainsKey(ids[0]) || !existing.ContainsKey(ids[^1]))continue;
            var actual=MobileApeiViewGraphMissingFrames.ConnectPreparedGraph(ids,
                g.Required("assignment").ArrayItems().Select(x=>x.Int32Value()).ToArray(),ReadTracks(g.Required("trackFrameMap")),ReadTracks(g.Required("tracks")),
                g.Required("trackIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),
                g.Required("scoreMap").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double>)t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray()),
                existing,row.Required("integerArgument").Int32Value(),g.Required("angularThreshold").Int32Value());
            var expected=ReadMap(row.Required("outputMapAfter"));
            True(expected.OrderBy(p=>p.Key).SequenceEqual(actual.OrderBy(p=>p.Key)),$"ConnectMiss case {count}: expected{expected.Count},actual{actual.Count}");count++;
        }
        Equal(234,count);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),[],v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiPrimaryMapTests
{
    internal static void Run(string directory)
    {
        int count=0;
        foreach(string fixture in new[]{"viewgraph-merge-frame-whole-native.json","viewgraph-primary-map-expanded-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
            foreach(var row in root.Required("rows").ArrayItems().Where(r=>r.Required("stackIntegers").ArrayItem(2).Int32Value()==0))
            {
                var g=row.Required("graphBefore");var config=row.Required("integerArguments").ArrayItems().Select(x=>x.Int32Value()).ToArray();
                var tracks=ReadTracks(g.Required("tracks"));
                var actual=MobileApeiViewGraphPrimaryMap.Build(g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),tracks,
                    row.Required("sections").ArrayItems().Select(ReadSection).ToArray(),config[0],config[1],row.Required("stackIntegers").ArrayItem(1).Int32Value(),config[2],
                    row.Required("finalFrameIndex").Int32Value(),row.Required("selectedBefore").ArrayItems().Select(x=>x.Int32Value()).ToArray());
                Equal(row.Required("selectedAfter").ArrayItems().Select(x=>x.Int32Value()),actual.SelectedTrackIds);
                Equal(row.Required("graphAfter").Required("assignment").ArrayItems().Select(x=>x.Int32Value()),actual.Assignments);
                var expected=row.Required("outputFrameMapAfter").ArrayItems().ToArray();Equal(expected.Length,actual.FrameViews.Count);
                foreach(var frame in expected)
                {
                    var views=frame.Required("views").ArrayItems().ToArray();var output=actual.FrameViews[frame.Required("id").Int32Value()];Equal(views.Length,output.Length);
                    for(int i=0;i<views.Length;i++)View(views[i],output[i]);
                }
                var connection=row.Required("connectionCalls").ArrayItem(0);
                Equal(connection.Required("missing").ArrayItems().Select(ReadSection),actual.UnfilteredMissingSections);count++;
            }
        }
        Equal(70,count);
    }
    private static MobileApeiTrajectorySection ReadSection(JToken v)=>new(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value());
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}


internal static class NativeP0ApeiPrimaryBranchTests
{
    internal static void Run(string directory)
    {
        WholeOriginalPrimaryBranchMapAndResidualSectionsMatch(directory);
        PreparedPrimaryOutputFeedsSecondaryExactlyLikeOriginalPanoCaller(directory);
    }
    private static void WholeOriginalPrimaryBranchMapAndResidualSectionsMatch(string directory)
    {
        int count=0;
        foreach(string fixture in new[]{"viewgraph-merge-frame-whole-native.json","viewgraph-merge-frame-sparse-clock-native.json","viewgraph-primary-map-expanded-native.json","viewgraph-primary-residuals-native.json","pano-time-domain-30fps-multi-coverage-mergecaller-native.json","pano-time-domain-2fps-multi-coverage-mergecaller-native.json","pano-time-domain-2fps-turns-scene0-multi-coverage-mergecaller-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
            foreach(var row in (root["rows"]??root.Required("nativeViewGraphMergeCalls")).ArrayItems().Where(r=>r.Required("stackIntegers").ArrayItem(2).Int32Value()==0))
            {
                var g=row.Required("graphBefore");var config=row.Required("integerArguments").ArrayItems().Select(x=>x.Int32Value()).ToArray();
                var tracks=ReadTracks(g.Required("tracks"));
                var branch=MobileApeiViewGraphPrimaryBranch.Build(g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),tracks,
                    g.Required("scoreMap").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double>)t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray()),
                    row.Required("sections").ArrayItems().Select(ReadSection).ToArray(),config[0],config[1],row.Required("stackIntegers").ArrayItem(1).Int32Value(),config[2],
                    row.Required("finalFrameIndex").Int32Value(),g.Required("angularThreshold").Int32Value(),row.Required("selectedBefore").ArrayItems().Select(x=>x.Int32Value()).ToArray());
                var actual=branch.Primary;
                Equal(row.Required("missingAfter").ArrayItems().Select(ReadSection),branch.MissingSections);
                Equal(row.Required("selectedAfter").ArrayItems().Select(x=>x.Int32Value()),actual.SelectedTrackIds);
                Equal(row.Required("graphAfter").Required("assignment").ArrayItems().Select(x=>x.Int32Value()),actual.Assignments);
                var expected=row.Required("outputFrameMapAfter").ArrayItems().ToArray();Equal(expected.Length,actual.FrameViews.Count);
                foreach(var frame in expected)
                {
                    var views=frame.Required("views").ArrayItems().ToArray();var output=actual.FrameViews[frame.Required("id").Int32Value()];Equal(views.Length,output.Length);
                    for(int i=0;i<views.Length;i++)View(views[i],output[i]);
                }
                var connection=row.Required("connectionCalls").ArrayItem(0);
                Equal(connection.Required("missing").ArrayItems().Select(ReadSection),actual.UnfilteredMissingSections);count++;
            }
        }
        Equal(175,count);
    }
    private static void PreparedPrimaryOutputFeedsSecondaryExactlyLikeOriginalPanoCaller(string directory)
    {
        int count=0;
        foreach(string fixture in new[]{"pano-time-domain-2fps-multi-coverage-mergecaller-native.json","pano-time-domain-2fps-turns-scene0-multi-coverage-mergecaller-native.json","pano-time-domain-30fps-multi-coverage-mergecaller-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
            var calls=root.Required("nativeViewGraphMergeCalls").ArrayItems().ToArray();Equal(2,calls.Length);
            var row=calls[0];var g=row.Required("graphBefore");var config=row.Required("integerArguments").ArrayItems().Select(x=>x.Int32Value()).ToArray();
            var frameIds=g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray();var tracks=ReadTracks(g.Required("tracks"));
            var scores=g.Required("scoreMap").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double>)t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray());
            foreach(bool secondary in new[]{false,true})
            {
                var actual=MobileApeiViewGraphPreparedBranches.Build(frameIds,tracks,g.Required("trackIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),scores,
                    row.Required("sections").ArrayItems().Select(ReadSection).Reverse().ToArray(),config[0],config[1],row.Required("stackIntegers").ArrayItem(1).Int32Value(),config[2],
                    row.Required("finalFrameIndex").Int32Value(),row.Required("stackIntegers").ArrayItem(0).Int32Value(),g.Required("angularThreshold").Int32Value(),
                    g.Required("configuration").Required("flags").ArrayItem(0).Int32Value()!=0,secondary,row.Required("selectedBefore").ArrayItems().Select(x=>x.Int32Value()).ToArray());
                Equal(calls[0].Required("graphAfter").Required("assignment").ArrayItems().Select(x=>x.Int32Value()),actual.Primary.Primary.Assignments);
                CompareFrames(calls[0].Required("outputFrameMapAfter"),actual.Primary.Primary.FrameViews);
                if(!secondary){Null(actual.Secondary);Empty(actual.SecondaryCandidates);continue;}
                NotNull(actual.Secondary);
                Equal(calls[1].Required("sections").ArrayItems().Select(ReadSection),actual.SecondaryCandidates);
                Equal(calls[1].Required("graphAfter").Required("assignment").ArrayItems().Select(x=>x.Int32Value()),actual.Secondary.Assignments);
                Equal(calls[1].Required("selectedAfter").ArrayItems().Select(x=>x.Int32Value()),actual.Secondary.SelectedTrackIds);
                Equal(calls[1].Required("missingAfter").ArrayItems().Select(ReadSection),actual.Secondary.MissingSections);
                CompareFrames(calls[1].Required("outputFrameMapAfter"),actual.Secondary.FrameViews);
            }
            count++;
        }
        Equal(3,count);
    }
    private static void CompareFrames(JToken frames,IReadOnlyDictionary<int,MobileApeiSmoothView[]> actual)
    {
        Equal(frames.ArrayCount(),actual.Count);
        foreach(var frame in frames.ArrayItems())
        {
            var expected=frame.Required("views").ArrayItems().ToArray();var output=actual[frame.Required("id").Int32Value()];Equal(expected.Length,output.Length);
            for(int i=0;i<expected.Length;i++)View(expected[i],output[i]);
        }
    }
    private static MobileApeiTrajectorySection ReadSection(JToken v)=>new(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value());
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiSecondaryConnectionTests
{
    internal static void Run(string directory)
    {
        OriginalShortConnectionAndScoreRejectionPassesMatchWholeSecondaryCalls(directory);
    }
    private static void OriginalShortConnectionAndScoreRejectionPassesMatchWholeSecondaryCalls(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-secondary-preconnections-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var g=row.Required("graphBefore");var tracks=ReadTracks(g.Required("tracks"));
            var c=row.Required("connectionCalls").ArrayItem(0);
            var linked=MobileApeiViewGraphSectionConnections.ConnectForMergeFrameToDets(
                row.Required("sections").ArrayItems().Select(v=>new MobileApeiTrajectorySection(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value())).ToArray(),
                g.Required("frameIds").ArrayCount(),tracks.ToDictionary(p=>p.Key,p=>(IReadOnlyList<bool>)p.Value.Select(v=>v.IsAsteroid).ToArray()),
                c.Required("minimumContinuousSamples").Int32Value(),c.Required("nativeParameter5").Int32Value(),c.Required("asteroidLimit").Int32Value(),c.Required("maximumSpan").Int32Value());
            var actual=MobileApeiViewGraphSecondaryConnections.Filter(linked.Connections,
                g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),tracks,ReadTracks(g.Required("trackFrameMap")),
                g.Required("scoreMap").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double>)t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray()),
                row.Required("stackIntegers").ArrayItem(0).Int32Value(),g.Required("angularThreshold").Int32Value());
            if(count==1)
            {
                var eulers=row.Required("preprocessingEulerCalls").ArrayItems().Take(2).ToArray();
                var a=eulers[0].Required("nativeMatrices").ArrayItems().ToArray();var b=eulers[1].Required("nativeMatrices").ArrayItems().ToArray();
                var originalAngles=row.Required("preprocessingSo3Calls").ArrayItem(0).Required("values").ArrayItems().ToArray();
                for(int i=0;i<originalAngles.Length;i++)Equal(originalAngles[i].DoubleValue(),MobileApeiViewGraphRotation.RelativeAngle(
                    a[i].ArrayItems().Select(x=>x.DoubleValue()).ToArray(),b[i].ArrayItems().Select(x=>x.DoubleValue()).ToArray()));
            }
            var phase2=row.Required("preprocessingEulerCalls").ArrayItems().FirstOrDefault(v=>v.Required("callerReturn").StringValue()=="0x45cf764");
            var expectedShort=phase2 is null?ReadLinks(row.Required("connectionsAfterPreprocessing")):ReadLinks(phase2.Required("connections"));
            Equal(ReadLinks(row.Required("connectionsBeforePreprocessing")),actual.Ordered);
            True(expectedShort.SequenceEqual(actual.AfterShortSections),$"Short connections case {count}: expected {string.Join(";",expectedShort)}, actual {string.Join(";",actual.AfterShortSections)}");
            True(ReadLinks(row.Required("connectionsAfterPreprocessing")).SequenceEqual(actual.Connections),$"Secondary connections case {count}");count++;
        }
        Equal(64,count);
    }
    private static MobileApeiTrajectoryLink[] ReadLinks(JToken rows)=>rows.ArrayItems().Select(v=>new MobileApeiTrajectoryLink(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value(),v.ArrayItem(2).Int32Value())).ToArray();
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),[],v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiSecondaryBranchTests
{
    internal static void Run(string directory)
    {
        WholePreparedSecondaryMapMatchesOriginalAllFields(directory);
    }
    private static void WholePreparedSecondaryMapMatchesOriginalAllFields(string directory)
    {
        int count=0;
        foreach(string fixture in new[]{"viewgraph-merge-frame-whole-native.json","viewgraph-merge-frame-sparse-clock-native.json","viewgraph-secondary-preconnections-native.json","pano-time-domain-30fps-multi-coverage-mergecaller-native.json","pano-time-domain-2fps-multi-coverage-mergecaller-native.json","pano-time-domain-2fps-turns-scene0-multi-coverage-mergecaller-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
            foreach(var row in (root["rows"]??root.Required("nativeViewGraphMergeCalls")).ArrayItems().Where(r=>r.Required("stackIntegers").ArrayItem(2).Int32Value()==-1))
            {
                var g=row.Required("graphBefore");var config=row.Required("integerArguments").ArrayItems().Select(x=>x.Int32Value()).ToArray();
                var actual=MobileApeiViewGraphSecondaryBranch.Build(g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),
                    g.Required("assignment").ArrayItems().Select(x=>x.Int32Value()).ToArray(),ReadTracks(g.Required("trackFrameMap")),ReadTracks(g.Required("tracks")),
                    g.Required("trackIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),
                    g.Required("scoreMap").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double>)t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray()),
                    row.Required("sections").ArrayItems().Select(ReadSection).ToArray(),config[0],config[1],row.Required("stackIntegers").ArrayItem(1).Int32Value(),config[2],
                    row.Required("finalFrameIndex").Int32Value(),row.Required("stackIntegers").ArrayItem(0).Int32Value(),g.Required("angularThreshold").Int32Value(),
                    g.Required("configuration").Required("flags").ArrayItem(0).Int32Value()!=0,
                    row.Required("selectedBefore").ArrayItems().Select(x=>x.Int32Value()).ToArray(),row.Required("missingBefore").ArrayItems().Select(ReadSection).ToArray());
                Equal(row.Required("selectedAfter").ArrayItems().Select(x=>x.Int32Value()),actual.SelectedTrackIds);
                Equal(row.Required("graphAfter").Required("assignment").ArrayItems().Select(x=>x.Int32Value()),actual.Assignments);
                Equal(row.Required("missingAfter").ArrayItems().Select(ReadSection),actual.MissingSections);
                var expected=row.Required("outputFrameMapAfter").ArrayItems().ToArray();
                True(expected.Length==actual.FrameViews.Count,$"Secondary case {count}: expected{expected.Length},actual{actual.FrameViews.Count}");
                foreach(var frame in expected)
                {
                    var views=frame.Required("views").ArrayItems().ToArray();var output=actual.FrameViews[frame.Required("id").Int32Value()];Equal(views.Length,output.Length);
                    for(int i=0;i<views.Length;i++)View(views[i],output[i]);
                }
                count++;
            }
        }
        Equal(79,count);
    }
    private static MobileApeiTrajectorySection ReadSection(JToken v)=>new(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value());
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiSectionPriorityTests
{
    internal static void Run(string directory)
    {
        PrimaryAndResidualPriorityMatchOriginalIncludingTies(directory);
    }
    private static void PrimaryAndResidualPriorityMatchOriginalIncludingTies(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-section-priority-sort-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            Equal(row.Required("output").ArrayItems().Select(Read),MobileApeiViewGraphPriority.Sort(row.Required("input").ArrayItems().Select(Read).ToArray()));count++;
        }
        Equal(80,count);
    }
    private static MobileApeiTrajectorySection Read(JToken v)=>new(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value());
}

internal static class NativeP0ApeiRidingTests
{
    internal static void Run(string directory)
    {
        WholeOriginalRidingScoreAndViewMutationsMatch(directory);
    }
    private static void WholeOriginalRidingScoreAndViewMutationsMatch(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"viewgraph-scene-riding-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var g=row.Required("graphBefore");var expected=row.Required("graphAfter");
            var actual=MobileApeiViewGraphRiding.Apply(ReadTracks(g.Required("tracks")),
                g.Required("scoreMap").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double>)t.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).ToArray()),
                g.Required("configuration").Required("doubles").ArrayItem(5).DoubleValue());
            Equal(row.Required("returnStatus").Int32Value(),actual.PreferredTrackId);
            foreach(var pair in expected.Required("scoreMap").ArrayItems())
                True(pair.Required("scores").ArrayItems().Select(x=>x.DoubleValue()).SequenceEqual(actual.Scores[pair.Required("id").Int32Value()]),$"Riding score map case {count}, track {pair.Required("id").Int32Value()}");
            foreach(var pair in expected.Required("tracks").ArrayItems())
            {
                var views=pair.Required("views").ArrayItems().ToArray();var output=actual.Tracks[pair.Required("id").Int32Value()];Equal(views.Length,output.Length);
                for(int i=0;i<views.Length;i++)View(views[i],output[i]);
            }
            count++;
        }
        Equal(128,count);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}


internal static class NativeP0ApeiTemporalPipelineTests
{
    internal static void Run(string directory)
    {
        FrontendRowsThroughMultiSotMatchEveryCapturedBoundary(directory);
    }
    private static void FrontendRowsThroughMultiSotMatchEveryCapturedBoundary(string directory)
    {
        int passes=0;
        foreach(string suffix in new[]{"2fps","30fps","2fps-multi","2fps-emptyattrs","2fps-gaps","2fps-holes","2fps-multi-aspect29-landscape","2fps-multi3-scene2-wave-finaltrace"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,
                $"pano-time-domain-{suffix}-native.json")));
            int fps=root.Required("backendFps").Int32Value(),total=root.Required("totalBackendFrames").Int32Value();
            var front=new ApeiFrontEndResult { VideoInfo=new VideoInfo { VideoFps=fps,SampleFps=2,TotalFrameCount=total },
                ResultMap=new ApeiResultMap { ModelVersion="anoMWzVUY5zYCUNVXNm.ins" } };
            foreach(var group in root.Required("inputModelRows").ArrayItems().GroupBy(r=>r.Required("key").Int32Value()))
            {
                var entry=new ApeiResultEntry { Key=group.Key };
                foreach(var r in group)
                {
                    var m=new ApeiModelResult { Labels=r.Required("labels").Int32Value(),Scores=r.Required("score").DoubleValue(),ViewScores=r.Required("viewScore").DoubleValue() };
                    m.Sfovs.Add(r.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()));
                    m.Attrs.Add(r.Required("attrs").ArrayItems().Select(x=>x.DoubleValue()));entry.Value.Add(m);
                }
                front.ResultMap.Entries.Add(entry);
            }
            foreach(var expected in root.Required("nativeMultiSotOutputs").ArrayItems())
            {
            var actual=MobileApeiOneShotTemporalPipeline.Build(front,total,expected.Required("portrait").BooleanValue(),"");passes++;
            Frames(expected.Required("allFrames"),actual.AllFrames);
            Frames(expected.Required("preferredFrames"),actual.PreferredFrames);
            var seeds=expected.Required("initialTracks").ArrayItems().ToArray();Equal(seeds.Length,actual.SeedTracks.Length);
            for(int i=0;i<seeds.Length;i++)
            {
                Equal(I(seeds[i],"id"),actual.SeedTracks[i].Id);
                var views=seeds[i].Required("views").ArrayItems().ToArray();Equal(views.Length,actual.SeedTracks[i].Views.Length);
                for(int j=0;j<views.Length;j++)View(views[j],actual.SeedTracks[i].Views[j]);
            }
            var tracks=expected.Required("output").ArrayItems().ToArray();Equal(tracks.Length,actual.Tracks.Length);
            for(int i=0;i<tracks.Length;i++)
            {
                Equal(I(tracks[i],"id"),actual.Tracks[i].Id);
                var views=tracks[i].Required("views").ArrayItems().ToArray();Equal(views.Length,actual.Tracks[i].Views.Length);
                for(int j=0;j<views.Length;j++)
                {
                    var v=views[j];var a=actual.Tracks[i].Views[j];
                    Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);
                    Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
                    Equal(D(v,"score"),a.Score);Equal(D(v,"viewScore"),a.ViewScore);
                    Equal(I(v,"frame"),a.FrameIndex);Equal(I(v,"trackId"),a.TrackId);Equal(I(v,"kind"),a.Kind);
                    Equal(I(v,"detectionIndex"),a.DetectionIndex);Equal(I(v,"nativeTag"),a.NativeTag);
                    Equal(I(v,"nativeAuxiliary"),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
                    Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);
                    Equal(D(v,"nativeValue64"),a.NativeValue64);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);
                }
            }
            }
        }
        Equal(9,passes);
    }
    private static void Frames(JToken expected,MobileApeiSotFrame[] actual)
    {
        var frames=expected.ArrayItems().ToArray();Equal(frames.Length,actual.Length);
        for(int i=0;i<frames.Length;i++)
        {
            Equal(I(frames[i],"frame"),actual[i].FrameIndex);
            var views=frames[i].Required("views").ArrayItems().ToArray();Equal(views.Length,actual[i].Candidates.Length);
            for(int j=0;j<views.Length;j++)View(views[j],actual[i].Candidates[j]);
        }
    }
    private static void View(JToken v,MobileApeiSotView a)
    {
        Equal(I(v,"frame"),a.FrameIndex);Equal(I(v,"trackId"),a.TrackId);Equal(I(v,"detectionIndex"),a.DetectionIndex);
        Equal(I(v,"kind"),a.Kind);Equal(D(v,"score"),a.Score);Equal(D(v,"viewScore"),a.ViewScore);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("attributes").ArrayItems().Select(x=>x.DoubleValue()),a.Attributes);
        Equal(I(v,"nativeTag"),a.NativeTag);Equal(I(v,"nativeAuxiliary"),a.NativeAuxiliary);
        Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
    }
    private static int I(JToken v,string k)=>v.Required(k).Int32Value();
    private static double D(JToken v,string k)=>v.Required(k).DoubleValue();
}


internal static class NativeP0ApeiViewGraphPipelineTests
{
    internal static void Run(string directory)
    {
        WholeOriginalMultiTrajScoringRidingIntersectionsAndBothMapsMatch(directory);
        ActualMultiConnectBoundaryPreservesInputsAndAppendsPrimaryAndSecondary(directory);
    }
    private static void WholeOriginalMultiTrajScoringRidingIntersectionsAndBothMapsMatch(string directory)
    {
        int count=0;
        foreach(string fixture in new[]{"viewgraph-multi-traj-whole-native.json","viewgraph-multi-traj-whole-single-native.json","viewgraph-multi-traj-whole-low-native.json"})
        {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var g=row.Required("graphBefore");var c=g.Required("configuration");var ints=c.Required("integers").ArrayItems().Select(x=>x.Int32Value()).ToArray();
            var ds=c.Required("doubles").ArrayItems().Select(x=>x.DoubleValue()).ToArray();var policies=c.Required("policies").ArrayItems().Select(x=>x.StringValue()!).ToArray();
            var config=new MobileApeiViewGraphParameters(ints[0],ints[1],ints[2],ints[3],ints[4],ints[5],ints[6],ints[7],ints[8],ints[9],
                policies[0],policies[1],ds[0],ds[4],ds[5],c.Required("flags").ArrayItem(0).Int32Value()!=0,
                c.Required("auxiliaryFrameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),c.Required("confidence").DoubleValue());
            var args=row.Required("integerArguments").ArrayItems().ToArray();
            var actual=MobileApeiViewGraphPipeline.Run(g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),ReadTracks(g.Required("tracks")),
                g.Required("trackIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),config,row.Required("scene").Int32Value(),args[2].Int32Value(),c.Required("finalFrameId").Int32Value(),
                row.Required("secondaryEnabled").BooleanValue(),unchecked((int)args[0].Int64Value()),args[1].Int32Value());
            var merge=row.Required("mergeCalls").ArrayItem(0);
            Equal(merge.Required("sections").ArrayItems().Select(ReadSection),MobileApeiViewGraphPriority.Sort(actual.MergedSections));
            foreach(var pair in row.Required("graphAfter").Required("scoreMap").ArrayItems())Equal(pair.Required("scores").ArrayItems().Select(x=>x.DoubleValue()),actual.Scores[pair.Required("id").Int32Value()]);
            foreach(var pair in row.Required("graphAfter").Required("tracks").ArrayItems())
            {
                var views=pair.Required("views").ArrayItems().ToArray();var output=actual.Tracks[pair.Required("id").Int32Value()];Equal(views.Length,output.Count);
                for(int i=0;i<views.Length;i++)View(views[i],output[i]);
            }
            CompareFrames(row.Required("primary"),actual.Branches.Primary.Primary.FrameViews);
            if(row.Required("secondary").ArrayCount()==0)Null(actual.Branches.Secondary);
            else {NotNull(actual.Branches.Secondary);CompareFrames(row.Required("secondary"),actual.Branches.Secondary.FrameViews);}
            Equal(row.Required("graphAfter").Required("assignment").ArrayItems().Select(x=>x.Int32Value()),actual.Branches.Primary.Primary.Assignments);
            Equal(row.Required("selected").ArrayItems().Select(x=>x.Int32Value()),actual.Branches.Secondary?.SelectedTrackIds??actual.Branches.Primary.Primary.SelectedTrackIds);count++;
        }
        }
        Equal(96,count);
    }
    private static void ActualMultiConnectBoundaryPreservesInputsAndAppendsPrimaryAndSecondary(string directory)
    {
        int count=0;
        foreach(string fixture in new[]{"final-stage-boundaries-scene2-2fps-native.json","final-stage-boundaries-scene0-2fps-native.json","final-stage-boundaries-scene2-30fps-native.json","final-stage-boundaries-scene2-2fps-wave-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));var row=root.Required("finalCalls").ArrayItem(0);
            var g=root.Required("graphContext");var c=g.Required("configuration");var boundary=root.Required("graphStageBoundary");
            var ints=boundary.Required("integerConfig").ArrayItems().Select(x=>x.Int32Value()).ToArray();var ds=boundary.Required("doubleConfig").ArrayItems().Select(x=>x.DoubleValue()).ToArray();var policies=boundary.Required("policies").ArrayItems().Select(x=>x.StringValue()!).ToArray();
            var config=new MobileApeiViewGraphParameters(ints[0],ints[1],ints[2],ints[3],ints[4],ints[5],ints[6],ints[7],ints[8],ints[9],policies[0],policies[1],ds[0],ds[4],ds[5],
                c.Required("flags").ArrayItem(0).Int32Value()!=0,c.Required("auxiliaryFrameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),boundary.Required("confidenceThreshold").DoubleValue());
            var args=boundary.Required("integerArguments").ArrayItems().ToArray();
            var tracks=ReadTracks(row.Required("input")).Select(p=>new MobileApeiSmoothTrack(p.Key,p.Value.ToArray())).ToArray();
            if(fixture.EndsWith("-wave-native.json",StringComparison.Ordinal))
            {
                var pano=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,root.Required("graphContextSource").StringValue()!)));
                int videoFps=pano.Required("backendFps").Int32Value(),total=pano.Required("totalBackendFrames").Int32Value();
                var front=new ApeiFrontEndResult { VideoInfo=new VideoInfo {VideoFps=videoFps,SampleFps=2,TotalFrameCount=total},ResultMap=new ApeiResultMap {ModelVersion="anoMWzVUY5zYCUNVXNm.ins"} };
                foreach(var group in pano.Required("inputModelRows").ArrayItems().GroupBy(v=>v.Required("key").Int32Value()))
                {
                    var entry=new ApeiResultEntry {Key=group.Key};
                    foreach(var v in group)
                    {
                        var model=new ApeiModelResult {Labels=v.Required("labels").Int32Value(),Scores=v.Required("score").DoubleValue(),ViewScores=v.Required("viewScore").DoubleValue()};
                        model.Sfovs.Add(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()));model.Attrs.Add(v.Required("attrs").ArrayItems().Select(x=>x.DoubleValue()));entry.Value.Add(model);
                    }
                    front.ResultMap.Entries.Add(entry);
                }
                // This control starts from the original model rows, rather than captured intermediate trajectories.
                tracks=MobileApeiOneShotTemporalPipeline.Build(front,total,true,"").Tracks;
            }
            var actual=MobileApeiViewGraphConnector.Connect(tracks,g.Required("frameIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),g.Required("trackIds").ArrayItems().Select(x=>x.Int32Value()).ToArray(),
                config,boundary.Required("scene").Int32Value(),args[2].Int32Value(),boundary.Required("finalFrameIndex").Int32Value(),boundary.Required("stackFlag").Int32Value()!=0,true,
                unchecked((int)args[0].Int64Value()),args[1].Int32Value());
            var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Tracks.Length);
            for(int i=0;i<expected.Length;i++)
            {
                Equal(expected[i].Required("id").Int32Value(),actual.Tracks[i].Id);var views=expected[i].Required("views").ArrayItems().ToArray();Equal(views.Length,actual.Tracks[i].Views.Length);
                for(int j=0;j<views.Length;j++)View(views[j],actual.Tracks[i].Views[j]);
            }
            count++;
        }
        Equal(4,count);
    }
    private static void CompareFrames(JToken frames,IReadOnlyDictionary<int,MobileApeiSmoothView[]> actual)
    {
        Equal(frames.ArrayCount(),actual.Count);
        foreach(var frame in frames.ArrayItems())
        {
            var expected=frame.Required("views").ArrayItems().ToArray();var output=actual[frame.Required("id").Int32Value()];Equal(expected.Length,output.Length);
            for(int i=0;i<expected.Length;i++)View(expected[i],output[i]);
        }
    }
    private static MobileApeiTrajectorySection ReadSection(JToken v)=>new(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value());
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiRateScoreTests
{
    internal static void Run(string directory)
    {
        WholeOriginalRateConfidencePolicyAndSmoothingMatch(directory);
        RealRateCallerAppliesBothFiltersAndSelectedTrackPenalty(directory);
        ActualWaveRateInputPreparationThroughIntersectionMatchesOriginal(directory);
        ActualRidingUnequalTrajectoryLengthsReachOriginalInclusiveGroups(directory);
        ActualThirtyFpsRateInputThroughInclusiveGroupsMatchesOriginal(directory);
    }

    private static void WholeOriginalRateConfidencePolicyAndSmoothingMatch(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-scores-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var wrapped=new JArray(new JObject { ["id"]=0,["views"]=row.Required("views").DeepClone() });var tracks=ReadTracks(wrapped);
            var actual=MobileApeiRateScores.Calculate(tracks[0],row.Required("policy").StringValue()!,row.Required("confidenceThreshold").DoubleValue(),row.Required("fps").Int32Value(),row.Required("smooth").BooleanValue());
            True(row.Required("output").ArrayItems().Select(v=>v.DoubleValue()).SequenceEqual(actual),$"Rate score case {count}");count++;
        }
        Equal(96,count);
    }
    private static void RealRateCallerAppliesBothFiltersAndSelectedTrackPenalty(string directory)
    {
        foreach(string fixture in new[]{"final-stage-boundaries-scene2-2fps-native.json","final-stage-boundaries-scene2-2fps-wave-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
            int fps=root.Required("rateCalls").ArrayItems().First(r=>r.Required("entry").StringValue()=="0x4689c4c").Required("configIntegers").ArrayItem(0).Int32Value();
            foreach(var row in root.Required("rateCalls").ArrayItems().Where(r=>r.Required("entry").StringValue()=="0x4688e5c"))
            {
                var tracks=ReadTracks(row.Required("tracks"));var track=tracks.Single();
                var actual=MobileApeiRateScores.PrepareSelectedTrack(track.Key,track.Value,fps);
                if(track.Key>0){Empty(actual);continue;}
                var expected=row.Required("rawScoresAfter").ArrayItems().Single(r=>r.Required("id").Int32Value()==track.Key).Required("scores");
                Equal(expected.ArrayItems().Select(v=>v.DoubleValue()),actual);
            }
        }
    }
    private static void ActualWaveRateInputPreparationThroughIntersectionMatchesOriginal(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"final-stage-boundaries-scene2-2fps-wave-native.json")));
        var calls=root.Required("rateCalls").ArrayItems().ToArray();
        var tracks=calls.Where(r=>r.Required("entry").StringValue()=="0x4688e5c").SelectMany(r=>ReadTracks(r.Required("tracks"))).ToArray();
        var actual=MobileApeiRateInputPreparation.Prepare(tracks,2);
        var run=calls.Single(r=>r.Required("entry").StringValue()=="0x4689c4c");
        Equal(run.Required("minimumMaximum").ArrayItem(0).DoubleValue(),actual.Maximum);
        Equal(run.Required("minimumMaximum").ArrayItem(1).DoubleValue(),actual.Minimum);
        var expectedRaw=run.Required("rawScores").ArrayItems().ToArray();
        Equal(expectedRaw.Select(v=>v.Required("id").Int32Value()),actual.RawScores.Select(v=>v.TrackId));
        for(int i=0;i<actual.RawScores.Length;i++)Equal(expectedRaw[i].Required("scores").ArrayItems().Select(v=>v.DoubleValue()),actual.RawScores[i].Scores);
        var metadata=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-selection-native.json"))).Required("metadata");
        foreach(var row in metadata.Required("geometries").ArrayItems())
            Equal(row.Required("values").ArrayItems().SelectMany(v=>v.ArrayItems().Select(x=>x.DoubleValue())),actual.Metadata.Geometries[row.Required("id").Int32Value()].SelectMany(v=>v));
        foreach(var row in metadata.Required("detections").ArrayItems())Equal(row.Required("values").ArrayItems().Select(v=>v.Int32Value()),actual.Metadata.Detections[row.Required("id").Int32Value()]);
        foreach(var row in metadata.Required("asteroid").ArrayItems())Equal(row.Required("values").ArrayItems().Select(v=>v.BooleanValue()),actual.Metadata.Asteroid[row.Required("id").Int32Value()]);
        foreach(var row in metadata.Required("auxiliary").ArrayItems())Equal(row.Required("values").ArrayItems().Select(v=>v.Int32Value()),actual.Auxiliary[row.Required("id").Int32Value()]);
        var prepared=MobileApeiRateScoreMaps.Prepare(actual.RawScores,actual.Maximum,actual.Minimum,150,false);
        var sections=MobileApeiRateIntervalSelection.Select(prepared.Selected,actual.Metadata,new(6,40,6));
        var expected=calls.Single(r=>r.Required("entry").StringValue()=="0x4685e6c").Required("sections").ArrayItems().Select(v=>new MobileApeiTrajectorySection(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value()));
        Equal(expected,sections);
        var completed=MobileApeiRateRun.Run(actual,new(2),false);
        var expectedGroups=root.Required("finalCalls").ArrayItems().Single(v=>v.Required("entry").StringValue()=="0x467956c").Required("groupsAfter").ArrayItems().ToArray();
        Equal(expectedGroups.Select(g=>g.Required("key").Int32Value()).Order(),completed.InclusiveGroups.Select(g=>g.TrackId).Order());
        foreach(var group in expectedGroups)Equal(group.Required("ranges").ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())),completed.InclusiveGroups.Single(g=>g.TrackId==group.Required("key").Int32Value()).Ranges);

    }
    private static void ActualRidingUnequalTrajectoryLengthsReachOriginalInclusiveGroups(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"final-stage-rate-metadata-scene0-2fps-wave-native.json")));
        var calls=root.Required("rateCalls").ArrayItems().ToArray();var run=calls.Single(r=>r.Required("entry").StringValue()=="0x4689c4c");
        var tracks=calls.Where(r=>r.Required("entry").StringValue()=="0x4688e5c").SelectMany(r=>ReadTracks(r.Required("tracks"))).ToArray();
        Equal(40,tracks.Single(t=>t.Key==0).Value.Count);Equal(36,tracks.Single(t=>t.Key==-1).Value.Count);
        var actual=MobileApeiRateInputPreparation.Prepare(tracks,2);
        foreach(var row in run.Required("metadata").Required("detections").ArrayItems())Equal(row.Required("values").ArrayItems().Select(v=>v.Int32Value()),actual.Metadata.Detections[row.Required("id").Int32Value()]);
        var config=run.Required("configIntegers");
        var completed=MobileApeiRateRun.Run(actual,new(config.ArrayItem(0).Int32Value(),config.ArrayItem(2).Int32Value(),config.ArrayItem(3).Int32Value()),config.ArrayItem(1).Int32Value()!=0);
        var expectedGroups=root.Required("finalCalls").ArrayItems().Single(v=>v.Required("entry").StringValue()=="0x467956c").Required("groupsAfter").ArrayItems().ToArray();
        Equal(expectedGroups.Select(g=>g.Required("key").Int32Value()).Order(),completed.InclusiveGroups.Select(g=>g.TrackId).Order());
        foreach(var group in expectedGroups)Equal(group.Required("ranges").ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())),completed.InclusiveGroups.Single(g=>g.TrackId==group.Required("key").Int32Value()).Ranges);
    }
    private static void ActualThirtyFpsRateInputThroughInclusiveGroupsMatchesOriginal(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"final-smoothing-stages-scene2-30fps-wave-native.json")));
        var calls=root.Required("rateCalls").ArrayItems().ToArray();var run=calls.Single(r=>r.Required("entry").StringValue()=="0x4689c4c");
        var tracks=calls.Where(r=>r.Required("entry").StringValue()=="0x4688e5c").SelectMany(r=>ReadTracks(r.Required("tracks"))).ToArray();
        Equal(600,tracks.Single(t=>t.Key==0).Value.Count);
        var config=run.Required("configIntegers");int fps=config.ArrayItem(0).Int32Value();Equal(30,fps);
        var prepared=MobileApeiRateInputPreparation.Prepare(tracks,fps);
        var actual=MobileApeiRateRun.Run(prepared,new(fps,config.ArrayItem(2).Int32Value(),config.ArrayItem(3).Int32Value()),config.ArrayItem(1).Int32Value()!=0);
        var expected=root.Required("finalCalls").ArrayItems().Single(v=>v.Required("entry").StringValue()=="0x467956c").Required("groupsAfter").ArrayItems().ToArray();
        Equal(expected.Select(g=>g.Required("key").Int32Value()).Order(),actual.InclusiveGroups.Select(g=>g.TrackId).Order());
        foreach(var group in expected)Equal(group.Required("ranges").ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())),actual.InclusiveGroups.Single(g=>g.TrackId==group.Required("key").Int32Value()).Ranges);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}


internal static class NativeP0ApeiRateScoreMapTests
{
    internal static void Run(string directory)
    {
        RateCumulativeRangeLimitAndContinuingSumsMatchOriginal(directory);
        PopulationVarianceMatchesOriginalIncludingOddFmaTail(directory);
        VarianceGateNormalizationAndMapOrderingMatchOriginalSelection(directory);
    }

    private static void RateCumulativeRangeLimitAndContinuingSumsMatchOriginal(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-cumulative-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var actual=MobileApeiRateCumulative.Calculate(row.Required("values").ArrayItems().Select(v=>v.DoubleValue()).ToArray(),row.Required("limit").Int32Value());
            Equal(row.Required("sums").ArrayItems().Select(v=>v.DoubleValue()),actual.Sums);
            Equal(row.Required("means").ArrayItems().Select(v=>v.DoubleValue()),actual.Means);
            Equal(row.Required("ranges").ArrayItems().Select(v=>new MobileApeiSampleRange(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())),actual.Ranges);count++;
        }
        Equal(96,count);
    }
    private static void PopulationVarianceMatchesOriginalIncludingOddFmaTail(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-variance-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {Equal(row.Required("variance").DoubleValue(),MobileApeiRateScoreMaps.Variance(row.Required("values").ArrayItems().Select(v=>v.DoubleValue()).ToArray()));count++;}
        Equal(64,count);
    }
    private static void VarianceGateNormalizationAndMapOrderingMatchOriginalSelection(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-selection-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var actual=MobileApeiRateScoreMaps.Prepare(row.Required("rawScores").ArrayItems().Select(t=>new MobileApeiRateTrackScores(t.Required("id").Int32Value(),t.Required("scores").ArrayItems().Select(v=>v.DoubleValue()).ToArray())).ToArray(),
                row.Required("minimumMaximum").ArrayItem(0).DoubleValue(),row.Required("minimumMaximum").ArrayItem(1).DoubleValue(),row.Required("varianceGate").Int32Value(),row.Required("reverse").BooleanValue());
            var expected=row.Required("selectedScores").ArrayItems().ToArray();Equal(expected.Select(t=>t.Required("id").Int32Value()),actual.Selected.Select(t=>t.TrackId));
            for(int i=0;i<expected.Length;i++)Equal(expected[i].Required("scores").ArrayItems().Select(v=>v.DoubleValue()),actual.Selected[i].Scores);count++;
        }
        Equal(96,count);
    }
}


internal static class NativeP0ApeiRateBreakpointTests
{
    internal static void Run(string directory)
    {
        IndependentAndActualCallerNewBreakpointsMatch(directory);
        FullThreeAxisAndActualCallerBoundaryDetectionMatch(directory);
    }

    private static void IndependentAndActualCallerNewBreakpointsMatch(string directory)
    {
        var root=Read(directory,"apei-rate-new-break-native.json");int count=0;
        foreach(var row in root.Required("rows").ArrayItems()){CompareNew(row);count++;}Equal(96,count);count=0;
        root=Read(directory,"apei-rate-selection-native.json");
        foreach(var row in root.Required("rows").ArrayItems())foreach(var call in row.Required("newBreakCalls").ArrayItems()){CompareNew(call);count++;}
        Equal(9836,count);
    }
    private static void FullThreeAxisAndActualCallerBoundaryDetectionMatch(string directory)
    {
        var root=Read(directory,"apei-rate-find-break-native.json");int count=0;
        foreach(var row in root.Required("rows").ArrayItems()){CompareFind(row,Metadata(row.Required("metadata")));count++;}Equal(96,count);count=0;
        root=Read(directory,"apei-rate-selection-native.json");var metadata=Metadata(root.Required("metadata"));
        foreach(var row in root.Required("rows").ArrayItems())foreach(var call in row.Required("findBreakCalls").ArrayItems()){CompareFind(call,metadata);count++;}
        Equal(15360,count);
    }
    private static void CompareNew(JToken row)=>Equal(row.Required("result").Int32Value(),MobileApeiRateBreakpoints.Refine(
        row.Required("values").ArrayItems().Select(v=>v.DoubleValue()).ToArray(),row.Required("similarities").ArrayItems().Select(v=>v.DoubleValue()).ToArray(),row.Required("threshold").DoubleValue()));
    private static void CompareFind(JToken row,MobileApeiRateMetadata metadata)
    {
        var expected=new MobileApeiRateBreakResult(row.Required("flag").BooleanValue(),row.Required("index").Int32Value());
        var actual=MobileApeiRateBreakpoints.Find(row.Required("trackId").Int32Value(),row.Required("position").Int32Value(),metadata,row.Required("window").Int32Value(),row.Required("threshold").DoubleValue());
        True(expected==actual,$"Find boundary track{row.Required("trackId").Int32Value()} pos{row.Required("position").Int32Value()} window{row.Required("window").Int32Value()} threshold{row.Required("threshold").DoubleValue()}: expected{expected}, actual{actual}");
    }
    private static MobileApeiRateMetadata Metadata(JToken root)=>new(
        root.Required("geometries").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double[]>)t.Required("values").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray()),
        root.Required("detections").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<int>)t.Required("values").ArrayItems().Select(v=>v.Int32Value()).ToArray()),
        root.Required("asteroid").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<bool>)t.Required("values").ArrayItems().Select(v=>v.BooleanValue()).ToArray()));
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}


internal static class NativeP0ApeiRateIntervalTests
{
    internal static void Run(string directory)
    {
        CurrentRateArgsortMatchesVerifiedEpsilonAndReverseTieRanking(directory);
        WholeOriginalRateIntersectionMatchesAllControlledSelectionCalls(directory);
    }

    private static void CurrentRateArgsortMatchesVerifiedEpsilonAndReverseTieRanking(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-ranking-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {Equal(row.Required("order").ArrayItems().Select(v=>v.Int32Value()),MobileApeiSectionRanking.DescendingIndices(row.Required("values").ArrayItems().Select(v=>v.DoubleValue()).ToArray()));count++;}
        Equal(96,count);
    }
    private static void WholeOriginalRateIntersectionMatchesAllControlledSelectionCalls(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-selection-native.json")));var metadata=Metadata(root.Required("metadata"));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            int fps=row.Required("fps").Int32Value();
            var tracks=row.Required("selectedScores").ArrayItems().Select(t=>new MobileApeiRateTrackScores(t.Required("id").Int32Value(),t.Required("scores").ArrayItems().Select(v=>v.DoubleValue()).ToArray())).ToArray();
            var actual=MobileApeiRateIntervalSelection.Select(tracks,metadata,new(3*fps,20*fps,3*fps,row.Required("percentile").Int32Value()));
            var expected=row.Required("intersections").ArrayItem(0).ArrayItems().Select(v=>new MobileApeiTrajectorySection(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value())).ToArray();
            True(expected.SequenceEqual(actual),$"Rate intersection case {count}: expected {string.Join(";",expected.Select(v=>v.ToString()))}, actual {string.Join(";",actual.Select(v=>v.ToString()))}");count++;
        }
        Equal(96,count);
    }
    private static MobileApeiRateMetadata Metadata(JToken root)=>new(
        root.Required("geometries").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double[]>)t.Required("values").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray()),
        root.Required("detections").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<int>)t.Required("values").ArrayItems().Select(v=>v.Int32Value()).ToArray()),
        root.Required("asteroid").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<bool>)t.Required("values").ArrayItems().Select(v=>v.BooleanValue()).ToArray()));
}


internal static class NativeP0ApeiRatePackingTests
{
    internal static void Run(string directory)
    {
        WholeOriginalOrderingDeduplicationAndPackMatchIncludingNonzeroLabels(directory);
    }

    private static void WholeOriginalOrderingDeduplicationAndPackMatchIncludingNonzeroLabels(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-packing-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var input=Sections(row.Required("input"));var ordered=MobileApeiRateSectionPacking.Order(input);
            True(Sections(row.Required("ordered")).SequenceEqual(ordered),$"Ordering {count}");
            var labels=row.Required("labels").ArrayItems().ToDictionary(v=>v.Required("id").Int32Value(),v=>(IReadOnlyList<int>)v.Required("values").ArrayItems().Select(x=>x.Int32Value()).ToArray());
            int minimum=row.Required("minimum").Int32Value();var dedup=MobileApeiRateSectionPacking.Deduplicate(ordered,labels,minimum);
            True(Sections(row.Required("deduplicated")).SequenceEqual(dedup),$"Deduplication {count}: expected {string.Join(";",Sections(row.Required("deduplicated")))}, actual {string.Join(";",dedup)}");
            var packed=MobileApeiRateSectionPacking.Pack(dedup,minimum);var expected=row.Required("groups").ArrayItems().ToArray();
            Equal(expected.Select(g=>g.Required("key").Int32Value()),packed.Select(g=>g.TrackId));
            for(int i=0;i<expected.Length;i++)Equal(expected[i].Required("ranges").ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())),packed[i].Ranges);
            count++;
        }
        Equal(128,count);
    }
    private static MobileApeiTrajectorySection[] Sections(JToken rows)=>rows.ArrayItems().Select(v=>new MobileApeiTrajectorySection(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value())).ToArray();
}


internal static class NativeP0ApeiRateSelectionTests
{
    internal static void Run(string directory)
    {
        WholeOriginalGetSelectionMatchesEveryIntermediateAndFinalGroup(directory);
    }

    private static void WholeOriginalGetSelectionMatchesEveryIntermediateAndFinalGroup(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-rate-selection-native.json")));var metadata=root.Required("metadata");
        var geometry=metadata.Required("geometries").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double[]>)t.Required("values").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray());
        var detections=Integers(metadata.Required("detections"));var auxiliary=Integers(metadata.Required("auxiliary"));
        var asteroid=metadata.Required("asteroid").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<bool>)t.Required("values").ArrayItems().Select(v=>v.BooleanValue()).ToArray());int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var raw=row.Required("rawScores").ArrayItems().Select(t=>new MobileApeiRateTrackScores(t.Required("id").Int32Value(),t.Required("scores").ArrayItems().Select(v=>v.DoubleValue()).ToArray())).ToArray();
            var input=new MobileApeiRateInput(new(geometry,detections,asteroid),auxiliary,raw,row.Required("minimumMaximum").ArrayItem(0).DoubleValue(),row.Required("minimumMaximum").ArrayItem(1).DoubleValue());
            var config=new MobileApeiRateSelectionConfig(row.Required("fps").Int32Value(),row.Required("percentile").Int32Value(),row.Required("varianceGate").Int32Value());
            var actual=MobileApeiRateSelection.Select(input,config,row.Required("reverse").BooleanValue());
            Equal(Sections(row.Required("intersections").ArrayItem(0)),actual.Intersections);
            var dedup=row.Required("packingCalls").ArrayItems().Single(v=>v.Required("entry").StringValue()=="0x4687af4");
            Equal(Sections(dedup.Required("sectionsBefore")),actual.Ordered);Equal(Sections(dedup.Required("sectionsAfter")),actual.Deduplicated);
            var expected=row.Required("groups").ArrayItems().ToArray();Equal(expected.Select(g=>g.Required("key").Int32Value()),actual.Groups.Select(g=>g.TrackId));
            for(int i=0;i<expected.Length;i++)Equal(expected[i].Required("ranges").ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())),actual.Groups[i].Ranges);
            count++;
        }
        Equal(96,count);
    }
    private static Dictionary<int,IReadOnlyList<int>> Integers(JToken rows)=>rows.ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<int>)t.Required("values").ArrayItems().Select(v=>v.Int32Value()).ToArray());
    private static MobileApeiTrajectorySection[] Sections(JToken rows)=>rows.ArrayItems().Select(v=>new MobileApeiTrajectorySection(v.Required("id").Int32Value(),v.Required("score").DoubleValue(),v.Required("first").Int32Value(),v.Required("last").Int32Value())).ToArray();
}


internal static class NativeP0ApeiRateRunTests
{
    internal static void Run(string directory)
    {
        OriginalReverseScoresMatchIncludingAuxiliaryPenaltyAndExtremaReset(directory);
        OriginalReverseMergeMatchesStrictGapsAndMissingTrackKeys(directory);
        WholeOriginalRunMatchesOwnSelectionReverseAndInclusiveGroups(directory);
    }

    private static void OriginalReverseScoresMatchIncludingAuxiliaryPenaltyAndExtremaReset(string directory)
    {
        var root=Read(directory,"apei-rate-reverse-scores-native.json");int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var input=new MobileApeiRateInput(new(new Dictionary<int,IReadOnlyList<double[]>>(),new Dictionary<int,IReadOnlyList<int>>(),new Dictionary<int,IReadOnlyList<bool>>()),Integers(row.Required("labels")),Scores(row.Required("input")),10000,-10000);
            var actual=MobileApeiRateRun.ReverseScores(input);var expected=Scores(row.Required("output"));
            Equal(expected.Select(t=>t.TrackId),actual.RawScores.Select(t=>t.TrackId));
            for(int i=0;i<expected.Length;i++)Equal(expected[i].Scores,actual.RawScores[i].Scores);
            Equal(row.Required("minimumMaximum").ArrayItem(0).DoubleValue(),actual.Maximum);Equal(row.Required("minimumMaximum").ArrayItem(1).DoubleValue(),actual.Minimum);count++;
        }
        Equal(64,count);
    }
    private static void OriginalReverseMergeMatchesStrictGapsAndMissingTrackKeys(string directory)
    {
        var root=Read(directory,"apei-rate-reverse-merge-native.json");int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var actual=MobileApeiRateRun.MergeReverse(Groups(row.Required("forward")),Groups(row.Required("reverse")),3*row.Required("fps").Int32Value());
            CompareGroups(Groups(row.Required("remaining")),actual);count++;
        }
        Equal(128,count);
    }
    private static void WholeOriginalRunMatchesOwnSelectionReverseAndInclusiveGroups(string directory)
    {
        var root=Read(directory,"apei-rate-run-native.json");var m=root.Required("metadata");
        var metadata=new MobileApeiRateMetadata(m.Required("geometries").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<double[]>)t.Required("values").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray()),Integers(m.Required("detections")),m.Required("asteroid").ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<bool>)t.Required("values").ArrayItems().Select(v=>v.BooleanValue()).ToArray()));
        var auxiliary=Integers(m.Required("auxiliary"));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var raw=Scores(row.Required("rawScores"));double maximum=raw.SelectMany(t=>t.Scores).Max(),minimum=raw.SelectMany(t=>t.Scores).Min();
            var input=new MobileApeiRateInput(metadata,auxiliary,raw,maximum,minimum);
            var config=new MobileApeiRateSelectionConfig(row.Required("fps").Int32Value(),row.Required("percentile").Int32Value(),row.Required("varianceGate").Int32Value());
            var actual=MobileApeiRateRun.Run(input,config,row.Required("reverse").BooleanValue());
            var packs=row.Required("packingCalls").ArrayItems().Where(v=>v.Required("entry").StringValue()=="0x4688a90").ToArray();
            CompareGroups(Groups(packs[0].Required("groups")),actual.Forward.Groups);
            if(row.Required("reverse").BooleanValue()) { NotNull(actual.Reverse);CompareGroups(Groups(packs[1].Required("groups")),actual.Reverse.Groups); }
            CompareGroups(Groups(row.Required("groups")),actual.InclusiveGroups);count++;
        }
        Equal(48,count);
    }
    private static void CompareGroups(MobileApeiRateIntervalGroup[] expected,MobileApeiRateIntervalGroup[] actual)
    {
        // Native return is an unordered map; compare key membership and the ordered ranges per key.
        Equal(expected.Select(g=>g.TrackId).Order(),actual.Select(g=>g.TrackId).Order());
        foreach(var group in expected)Equal(group.Ranges,actual.Single(g=>g.TrackId==group.TrackId).Ranges);
    }
    private static Dictionary<int,IReadOnlyList<int>> Integers(JToken rows)=>rows.ArrayItems().ToDictionary(t=>t.Required("id").Int32Value(),t=>(IReadOnlyList<int>)t.Required("values").ArrayItems().Select(v=>v.Int32Value()).ToArray());
    private static MobileApeiRateTrackScores[] Scores(JToken rows)=>rows.ArrayItems().Select(t=>new MobileApeiRateTrackScores(t.Required("id").Int32Value(),t.Required("scores").ArrayItems().Select(v=>v.DoubleValue()).ToArray())).ToArray();
    private static MobileApeiRateIntervalGroup[] Groups(JToken rows)=>rows.ArrayItems().Select(g=>new MobileApeiRateIntervalGroup(g.Required("key").Int32Value(),g.Required("ranges").ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())).ToArray())).ToArray();
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}


internal static class NativeP0ApeiTrajectoryInterpolationTests
{
    internal static void Run(string directory)
    {
        WholeOriginalQuaternionInterpolationMatchesAllGeometryAndMetadata(directory);
        WholeOriginalTrajectoryPostProcessMatchesPaddingAndConditionalGapInterpolation(directory);
        ActualNormalRidingAndThirtyFpsPostProcessCallsMatchOriginal(directory);
    }

    private static void WholeOriginalQuaternionInterpolationMatchesAllGeometryAndMetadata(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-interpolate-fov-quat-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var wrapper=new JArray(new JObject{["id"]=0,["views"]=new JArray(row.Required("left").DeepClone(),row.Required("right").DeepClone())});
            var views=ReadTracks(wrapper)[0];var actual=MobileApeiTrajectoryInterpolation.Interpolate(views[0],views[1]);var expected=row.Required("output").ArrayItems().ToArray();
            Equal(expected.Length,actual.Length);for(int i=0;i<expected.Length;i++)View(expected[i],actual[i]);count++;
        }
        Equal(128,count);
    }
    private static void WholeOriginalTrajectoryPostProcessMatchesPaddingAndConditionalGapInterpolation(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-postprocess-tracks-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var wrapper=new JArray(new JObject{["id"]=0,["views"]=row.Required("input").DeepClone()});var views=ReadTracks(wrapper)[0];
            var actual=MobileApeiTrajectoryPostProcess.Process(views,row.Required("fovMode").StringValue()!,row.Required("rotationMode").StringValue()!,row.Required("maximumFrame").Int32Value());
            var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Length);for(int i=0;i<expected.Length;i++)View(expected[i],actual[i]);count++;
        }
        Equal(96,count);
    }
    private static void ActualNormalRidingAndThirtyFpsPostProcessCallsMatchOriginal(string directory)
    {
        int count=0;
        foreach(string fixture in new[]{"final-smoothing-stages-scene2-2fps-wave-native.json","final-smoothing-stages-scene0-2fps-wave-native.json","final-smoothing-stages-scene2-30fps-wave-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
            foreach(var row in root.Required("smoothingCalls").ArrayItems().Where(v=>v.Required("entry").StringValue()=="0x460d844"))
            {
                var wrapper=new JArray(new JObject{["id"]=0,["views"]=row.Required("viewsBefore").DeepClone()});
                var actual=MobileApeiTrajectoryPostProcess.Process(ReadTracks(wrapper)[0],row.Required("fovMode").StringValue()!,row.Required("rotationMode").StringValue()!,row.Required("fps").Int32Value());
                var expected=row.Required("viewsAfter").ArrayItems().ToArray();Equal(expected.Length,actual.Length);for(int i=0;i<expected.Length;i++)View(expected[i],actual[i]);count++;
            }
        }
        True(count>=20);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()),a.Sfovs);Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}


internal static class NativeP0ApeiGeometrySignalsTests
{
    internal static void Run(string directory)
    {
        OriginalAngleUnwrapAndContinuousGroupsMatchIncludingWrapAndEpsilonBoundaries(directory);
    }

    private static void OriginalAngleUnwrapAndContinuousGroupsMatchIncludingWrapAndEpsilonBoundaries(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-geometry-signals-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            Equal(row.Required("unwrapped").ArrayItems().Select(v=>v.DoubleValue()),MobileApeiGeometrySignals.Unwrap(row.Required("values").ArrayItems().Select(v=>v.DoubleValue()).ToArray()));
            Equal(row.Required("groups").ArrayItems().Select(v=>(v.ArrayItem(0).Int32Value(),v.ArrayItem(1).Int32Value())),MobileApeiGeometrySignals.Continuous(row.Required("marks").ArrayItems().Select(v=>v.DoubleValue()).ToArray(),row.Required("target").DoubleValue()));count++;
        }
        Equal(96,count);
    }
}


internal static class NativeP0ApeiQuaternionMetricsTests
{
    internal static void Run(string directory)
    {
        WholeOriginalSignedQuaternionDistancesAndBilateralWeightsMatch(directory);
    }

    private static void WholeOriginalSignedQuaternionDistancesAndBilateralWeightsMatch(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-quaternion-metrics-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var values=row.Required("values").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
            Equal(row.Required("distances").ArrayItems().Select(v=>v.DoubleValue()),MobileApeiQuaternionMetrics.Distances(values,row.Required("reference").ArrayItems().Select(v=>v.DoubleValue()).ToArray(),row.Required("degrees").BooleanValue()));
            Equal(row.Required("weights").ArrayItems().Select(v=>v.DoubleValue()),MobileApeiQuaternionMetrics.BilateralWeights(values,row.Required("sigma1").DoubleValue(),row.Required("sigma2").DoubleValue()));count++;
        }
        Equal(96,count);count=0;
        root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-euler-smoothing-native.json")));
        foreach(var row in root.Required("rows").ArrayItems())foreach(var call in row.Required("children").ArrayItems().Where(v=>v.Required("entry").StringValue()=="0x461472c"))
        {
            var values=call.Required("values").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
            Equal(call.Required("output").ArrayItems().Select(v=>v.DoubleValue()),MobileApeiQuaternionMetrics.BilateralWeights(values,call.Required("sigmas").ArrayItem(0).DoubleValue(),call.Required("sigmas").ArrayItem(1).DoubleValue()));count++;
        }
        Equal(504,count);
    }
}


internal static class NativeP0ApeiQuaternionAverageTests
{
    internal static void Run(string directory)
    {
        WholeOriginalQuaternionAveragesMatchCovarianceExactlyAndDominantRotationsWithinMachinePrecision(directory);
        ActualMeanAndBilateralSmootherAverageCallsMatchOriginalRotations(directory);
    }

    private static void WholeOriginalQuaternionAveragesMatchCovarianceExactlyAndDominantRotationsWithinMachinePrecision(string directory)
    {
        var root=Read(directory,"apei-quaternion-average-native.json");int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var values=Vectors(row.Required("values"));
            foreach(bool weighted in new[]{true,false})
            {
                var actual=MobileApeiQuaternionAverage.Analyze(values,weighted?Doubles(row.Required("weights")):null);
                var stages=row.Required(weighted?"weightedStages":"unweightedStages").ArrayItems().ToArray();
                Equal(Doubles(stages.Single(s=>s.Required("entry").StringValue()=="0x46106b4").Required("matrixBefore")),actual.Covariance);
                Compare(Doubles(row.Required(weighted?"weighted":"unweighted")),actual.Quaternion);Equal(0,actual.Status);
                var eigenvalues=Doubles(stages.Single(s=>s.Required("entry").StringValue()=="0x46100e0").Required("diagonalAfter"));
                for(int i=0;i<4;i++)True(Math.Abs(eigenvalues[i]-actual.Eigenvalues[i])<=1e-12);count++;
            }
        }
        Equal(192,count);
    }
    private static void ActualMeanAndBilateralSmootherAverageCallsMatchOriginalRotations(string directory)
    {
        var root=Read(directory,"apei-euler-smoothing-native.json");int count=0;
        foreach(var row in root.Required("rows").ArrayItems())foreach(var call in row.Required("children").ArrayItems())
        {
            string entry=call.Required("entry").StringValue()!;if(entry is not ("0x46141bc" or "0x460b374"))continue;
            var actual=MobileApeiQuaternionAverage.Average(Vectors(call.Required("quaternions")),entry=="0x46141bc"?Doubles(call.Required("weights")):null);
            Compare(Doubles(call.Required("output")),actual);count++;
        }
        Equal(1008,count);
    }
    private static void Compare(double[] expected,double[] actual)
    {
        // q and -q encode the same rotation. Native Eigen's null-space basis and last bits
        // vary with SIMD accumulation; compare the dominant rotation explicitly.
        double error=Math.Min(expected.Zip(actual,(a,b)=>Math.Abs(a-b)).Max(),expected.Zip(actual,(a,b)=>Math.Abs(a+b)).Max());
        True(error<=1e-12,$"Quaternion average component error {error:R}");
    }
    private static double[] Doubles(JToken row)=>row.ArrayItems().Select(v=>v.DoubleValue()).ToArray();
    private static double[][] Vectors(JToken row)=>row.ArrayItems().Select(Doubles).ToArray();
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}


internal static class NativeP0ApeiEulerSmoothingTests
{
    internal static void Run(string directory)
    {
        ConvertWorkerMatchesAllExactNativeInputsBeforeAveraging(directory);
        WholeOriginalMeanAndBilateralQuaternionEulerSmoothingMatches(directory);
    }

    private static void ConvertWorkerMatchesAllExactNativeInputsBeforeAveraging(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-euler-convert-worker-diagnostic.json")));
        var source=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-euler-quaternion-conversion-case21-native.json")));
        var angles=source.Required("rows").ArrayItems().Select(r=>r.Required("angles").ArrayItems().Select(v=>v.DoubleValue()).ToArray()).ToArray();
        int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            bool degrees=row.Required("flag").BooleanValue();var expected=row.Required("output").ArrayItems().ToArray();
            Equal(0,row.Required("exportedEulerCallCount").Int32Value());Equal(91,expected.Length);
            for(int i=0;i<angles.Length;i++)
            {
                var actual=MobileApeiEulerSmoothing.ConvertQuaternion(angles[i],degrees);
                Equal(expected[i].ArrayItems().Select(v=>v.DoubleValue()).ToArray(),actual);count++;
            }
        }
        Equal(182,count);
    }
    private static void WholeOriginalMeanAndBilateralQuaternionEulerSmoothingMatches(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-euler-smoothing-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var values=row.Required("values").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
            var actual=MobileApeiEulerSmoothing.Smooth(values,row.Required("window").Int32Value(),row.Required("sigma1").Int32Value(),row.Required("sigma2").Int32Value(),row.Required("method").StringValue()!,row.Required("rotationMode").StringValue()!);
            var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Length);
            for(int i=0;i<expected.Length;i++)for(int j=0;j<3;j++)
            {
                double error=Math.Abs(Math.IEEERemainder(expected[i].ArrayItem(j).DoubleValue()-actual[i][j],360));
                True(error<=1e-10,$"Euler smoothing case{count} frame{i} axis{j}: error{error:R}");
            }
            count++;
        }
        Equal(64,count);
    }
}

internal static class NativeP0ApeiAsteroidPostProcessTests
{
    internal static void Run(string directory)
    {
        WholeOriginalMultiAsteroidPostProcessMatchesBothSignedRunsAndRetainedMetadata(directory);
    }

    private static void WholeOriginalMultiAsteroidPostProcessMatchesBothSignedRunsAndRetainedMetadata(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-asteroid-postprocess-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var wrapper=new JArray(new JObject{["id"]=0,["views"]=row.Required("input").DeepClone()});
            var actual=MobileApeiAsteroidPostProcess.Process(ReadTracks(wrapper)[0]);var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Length);
            for(int i=0;i<expected.Length;i++)
            {
                var sfovs=expected[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
                for(int j=0;j<6;j++)
                {
                    if(j is 0 or 1 or 5)
                    {
                        double error=Math.Abs(Math.IEEERemainder(sfovs[j]-actual[i].Sfovs[j],360));
                        True(error<=1e-10,$"Asteroid case{count} view{i} axis{j}: error{error:R}");
                    }
                    else Equal(sfovs[j],actual[i].Sfovs[j]);
                }
                View(expected[i],actual[i]);
            }
            count++;
        }
        Equal(96,count);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}


internal static class NativeP0ApeiFovHelperTests
{
    internal static void Run(string directory)
    {
        WholeOriginalRealAndCameraFovConversionsMatchExactly(directory);
        WholeOriginalDerivativeGroupsMatchIndependentAndActualCallerCases(directory);
        WholeOriginalScalarAndVectorConstantsMatchOverlapsAndInvalidIntervals(directory);
    }

    private static void WholeOriginalRealAndCameraFovConversionsMatchExactly(string directory)
    {
        var root=Read(directory,"apei-fov-helpers-native.json");int count=0;
        foreach(var row in root.Required("fov").ArrayItems())
        {
            double distance=row.Required("distance").DoubleValue();
            Equal(row.Required("realFov").DoubleValue(),MobileApeiFovConversions.ToReal(distance,row.Required("cameraFov").DoubleValue(),row.Required("aspect").DoubleValue()));
            Equal(row.Required("recoveredCameraFov").DoubleValue(),MobileApeiFovConversions.ToCamera(distance,row.Required("realFov").DoubleValue()));count++;
        }
        Equal(96,count);
    }
    private static void WholeOriginalDerivativeGroupsMatchIndependentAndActualCallerCases(string directory)
    {
        var root=Read(directory,"apei-fov-helpers-native.json");int count=0;
        foreach(var row in root.Required("derivative").ArrayItems())
        {
            CompareGroups(row.Required("groups"),MobileApeiDerivativeRegions.Select(Doubles(row.Required("values")),row.Required("window").Int32Value(),row.Required("threshold").DoubleValue(),row.Required("merge").BooleanValue(),row.Required("parameter").DoubleValue()));count++;
        }
        Equal(96,count);root=Read(directory,"apei-fov-pipelines-native.json");count=0;
        foreach(var row in root.Required("rows").ArrayItems())foreach(var call in row.Required("children").ArrayItems().Where(v=>v.Required("entry").StringValue()=="0x46185d4"))
        {
            CompareGroups(call.Required("output"),MobileApeiDerivativeRegions.Select(Doubles(call.Required("values")),call.Required("window").Int32Value(),call.Required("threshold").DoubleValue(),call.Required("flag").BooleanValue(),call.Required("parameter").DoubleValue()));count++;
        }
        Equal(42,count);
    }
    private static void WholeOriginalScalarAndVectorConstantsMatchOverlapsAndInvalidIntervals(string directory)
    {
        var root=Read(directory,"apei-fov-helpers-native.json");int count=0;
        foreach(var row in root.Required("constants").ArrayItems())
        {
            var groups=row.Required("groups").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.Int32Value()).ToArray()).ToArray();bool scalarError=false,vectorError=false;double[]? scalar=null;double[][]? vectors=null;
            try { scalar=MobileApeiConstantIntervals.Apply(Doubles(row.Required("values")),groups); } catch(ArgumentException){scalarError=true;}
            try { vectors=MobileApeiConstantIntervals.ApplyVectors(row.Required("vectors").ArrayItems().Select(Doubles).ToArray(),groups); } catch(ArgumentException){vectorError=true;}
            Equal(row.Required("errors").ArrayItem(0).Type!=JTokenType.Null,scalarError);Equal(row.Required("errors").ArrayItem(1).Type!=JTokenType.Null,vectorError);
            if(!scalarError){NotNull(scalar);Equal(Doubles(row.Required("scalarOutput")),scalar);}
            if(!vectorError)
            {
                NotNull(vectors);var expected=row.Required("vectorOutput").ArrayItems().Select(Doubles).ToArray();Equal(expected.Length,vectors.Length);for(int i=0;i<expected.Length;i++)Equal(expected[i],vectors[i]);
            }
            count++;
        }
        Equal(96,count);
    }
    private static void CompareGroups(JToken expected,int[][] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);for(int i=0;i<rows.Length;i++)Equal(rows[i].ArrayItems().Select(v=>v.Int32Value()),actual[i]);
    }
    private static double[] Doubles(JToken row)=>row.ArrayItems().Select(v=>v.DoubleValue()).ToArray();
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}

internal static class NativeP0ApeiFovPipelineTests
{
    internal static void Run(string directory)
    {
        OriginalSignalsAndStationarySegmentsMatchIndependentControls(directory);
        BothWholeOriginalFovPipelinesMatchWithinDefinedNativePaddingDomain(directory);
        WholeFovMatchesActualSavedCallerInputsWithoutCapturedIntermediateSubstitution(directory);
        ShortInputExtensionUsesPeriodicSymmetricReflectionWithoutNativeOutOfBoundsReads(directory);
    }

    private static void OriginalSignalsAndStationarySegmentsMatchIndependentControls(string directory)
    {
        var rows=Read(directory,"apei-fov-signals-native.json").Required("rows").ArrayItems().ToArray();
        Equal(128,rows.Length);
        foreach(var row in rows)
        {
            var values=Doubles(row.Required("values"));int window=row.Required("window").Int32Value();
            Equal(Doubles(row.Required("convolution")),MobileApeiFovSignals.ConvolveSame(values,window));
            Equal(Doubles(row.Required("gradient")),MobileApeiFovSignals.Gradient(values));
            if(row.Required("uniform").Type!=JTokenType.Null)Equal(Doubles(row.Required("uniform")),MobileApeiFovSignals.UniformFilter(values,window));
            var actual=MobileApeiStationarySegments.Select(values,window,row.Required("minimum").Int32Value(),row.Required("parameter1").DoubleValue(),row.Required("parameter2").DoubleValue(),row.Required("parameter3").DoubleValue(),row.Required("flag").BooleanValue());
            CompareGroups(row.Required("groups"),actual);
        }
    }
    private static void BothWholeOriginalFovPipelinesMatchWithinDefinedNativePaddingDomain(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-fov-pipelines-native.json").Required("rows").ArrayItems())
        {
            if(!row.Required("definedReflectDomain").BooleanValue())continue;
            var input=Matrix(row.Required("input"));var saved=input.Select(v=>(double[])v.Clone()).ToArray();
            var output=MobileApeiFovPipeline.Smooth(input,Configuration(row),row.Required("entry").StringValue()=="0x4672a48");
            Compare(row.Required("output"),output);Compare(row.Required("inputAfter"),output);
            for(int i=0;i<input.Length;i++)Equal(saved[i],input[i]);count++;
        }
        Equal(52,count);
    }
    private static void WholeFovMatchesActualSavedCallerInputsWithoutCapturedIntermediateSubstitution(string directory)
    {
        int count=0,unsafeCount=0;
        foreach(var row in Read(directory,"final-smoothing-pipelines-scene2-2fps-wave-native.json").Required("pipelineCalls").ArrayItems())
        {
            if(row.Required("entry").StringValue()!="0x46720a8")continue;
            var config=Configuration(row);var input=Matrix(row.Required("inputBefore"));
            if(input.Length!=0&&input.Length<config.Window){unsafeCount++;continue;}
            Compare(row.Required("output"),MobileApeiFovPipeline.Smooth(input,config));count++;
        }
        Equal(13,count);Equal(1,unsafeCount);
    }
    private static void ShortInputExtensionUsesPeriodicSymmetricReflectionWithoutNativeOutOfBoundsReads(string directory)
    {
        Equal(new[]{4.0,3.5},MobileApeiFovSignals.UniformFilter(new[]{2.0,5.0},6));
        Equal(Enumerable.Repeat(7.0,16),MobileApeiFovSignals.UniformFilter(Enumerable.Repeat(7.0,16).ToArray(),50));
        var root=Read(directory,"apei-fov-pipelines-native.json");int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            if(row.Required("definedReflectDomain").BooleanValue())continue;
            var input=Matrix(row.Required("input"));if(input.Length<=2)continue;
            var actual=MobileApeiFovPipeline.Smooth(input,Configuration(row),row.Required("entry").StringValue()=="0x4672a48");
            Equal(input.Length,actual.Length);True(actual.All(v=>v.All(double.IsFinite)));count++;
        }
        True(count>0);
    }
    private static MobileApeiFovConfiguration Configuration(JToken row)
    {
        var c=Convert.FromHexString(row.Required("configBytes").StringValue() ?? throw new InvalidDataException("Missing config bytes"));
        return new(BitConverter.ToInt32(c,0),BitConverter.ToInt32(c,32),BitConverter.ToInt32(c,36),BitConverter.ToDouble(c,40),BitConverter.ToDouble(c,48),BitConverter.ToDouble(c,56),BitConverter.ToDouble(c,64),c[72]!=0);
    }
    private static void Compare(JToken expected,double[][] actual)
    {
        var rows=Matrix(expected);Equal(rows.Length,actual.Length);for(int i=0;i<rows.Length;i++)Equal(rows[i],actual[i]);
    }
    private static void CompareGroups(JToken expected,int[][] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);for(int i=0;i<rows.Length;i++)Equal(rows[i].ArrayItems().Select(v=>v.Int32Value()),actual[i]);
    }
    private static double[] Doubles(JToken row)=>row.ArrayItems().Select(v=>v.DoubleValue()).ToArray();
    private static double[][] Matrix(JToken row)=>row.ArrayItems().Select(Doubles).ToArray();
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}



internal static class NativeP0ApeiEulerRegionTests
{
    internal static void Run(string directory)
    {
        OriginalStableIntersectionAndPeakRangeMergingMatchIndependentControls(directory);
        OriginalMeanSlerpAndDiscardedRotationMeanMatchClampedAndOverlappingRegions(directory);
        RegionStagesMatchNestedOriginalCallsAcrossAllFourEulerPipelines(directory);
    }

    private static void OriginalStableIntersectionAndPeakRangeMergingMatchIndependentControls(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-euler-regions-native.json").Required("rows").ArrayItems())
        {
            CompareGroups(row.Required("stableOutput"),MobileApeiEulerRegions.IntersectStable(Groups(row.Required("first")),Groups(row.Required("second")),row.Required("window").Int32Value()));
            CompareGroups(row.Required("mergedOutput"),MobileApeiEulerRegions.Merge(Groups(row.Required("incoming")),row.Required("window").Int32Value()));count++;
        }
        Equal(128,count);
    }
    private static void OriginalMeanSlerpAndDiscardedRotationMeanMatchClampedAndOverlappingRegions(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-euler-regions-native.json").Required("rows").ArrayItems())
        {
            var input=Matrix(row.Required("angles"));
            Compare(row.Required("output"),MobileApeiEulerSegmentInterpolation.Apply(input,Groups(row.Required("groups")),row.Required("method").StringValue() ?? throw new InvalidDataException()));
            Compare(row.Required("inputAfter"),input);count++;
        }
        Equal(128,count);
    }
    private static void RegionStagesMatchNestedOriginalCallsAcrossAllFourEulerPipelines(string directory)
    {
        int mergeCount=0,segmentCount=0;
        foreach(var row in Read(directory,"apei-euler-pipelines-native.json").Required("rows").ArrayItems())foreach(var call in row.Required("children").ArrayItems())
        {
            string? entry=call.Required("entry").StringValue();
            if(entry=="0x4618c70")
            {
                CompareGroups(call.Required("output"),MobileApeiEulerRegions.IntersectStable(Groups(call.Required("first")),Groups(call.Required("second")),call.Required("window").Int32Value()));mergeCount++;
            }
            else if(entry=="0x466db08")
            {
                CompareGroups(call.Required("output"),MobileApeiEulerRegions.Merge(Groups(call.Required("groups")),call.Required("window").Int32Value()));mergeCount++;
            }
            else if(entry=="0x4615d54")
            {
                Compare(call.Required("output"),MobileApeiEulerSegmentInterpolation.Apply(Matrix(call.Required("values")),Groups(call.Required("groups")),call.Required("method").StringValue() ?? throw new InvalidDataException()));segmentCount++;
            }
        }
        True(mergeCount>=46);True(segmentCount>=46);
    }
    private static void Compare(JToken expected,double[][] actual)
    {
        var rows=Matrix(expected);Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++){Equal(rows[i].Length,actual[i].Length);for(int j=0;j<rows[i].Length;j++)True(Math.Abs(rows[i][j]-actual[i][j])<1e-10,$"Euler region [{i},{j}] expected{rows[i][j]:R} actual{actual[i][j]:R}");}
    }
    private static void CompareGroups(JToken expected,int[][] actual)
    {
        var rows=Groups(expected);Equal(rows.Length,actual.Length);for(int i=0;i<rows.Length;i++)Equal(rows[i],actual[i]);
    }
    private static int[][] Groups(JToken row)=>row.ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.Int32Value()).ToArray()).ToArray();
    private static double[][] Matrix(JToken row)=>row.ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}

internal static class NativeP0ApeiPeakDetectionTests
{
    internal static void Run(string directory)
    {
        WholeOriginalFindPeaksMatchesAllFloatFieldsWithoutCapturedIntermediates(directory);
        OriginalLocalMaximaProminenceWidthsAndFiltersMatchEveryNestedCall(directory);
    }

    private static void WholeOriginalFindPeaksMatchesAllFloatFieldsWithoutCapturedIntermediates(string directory)
    {
        int count=0,peaks=0;
        foreach(var row in Read(directory).Required("rows").ArrayItems())
        {
            var actual=MobileApeiPeakDetection.Find(Floats(row.Required("values")),(float)row.Required("prominence").DoubleValue(),(float)row.Required("minimumWidth").DoubleValue());
            var expected=row.Required("peaks").ArrayItems().ToArray();Equal(expected.Length,actual.Length);
            for(int i=0;i<actual.Length;i++)
            {
                var p=actual[i];var x=expected[i];Equal(x.ArrayItem(0).Int32Value(),p.Index);Equal((float)x.ArrayItem(1).DoubleValue(),p.Prominence);Equal(x.ArrayItem(2).Int32Value(),p.LeftBase);Equal(x.ArrayItem(3).Int32Value(),p.RightBase);
                Equal((float)x.ArrayItem(4).DoubleValue(),p.Width);Equal((float)x.ArrayItem(5).DoubleValue(),p.Height);Equal((float)x.ArrayItem(6).DoubleValue(),p.Left);Equal((float)x.ArrayItem(7).DoubleValue(),p.Right);
            }
            Equal(Ints(row.Required("indices")),actual.Select(v=>v.Index));count++;peaks+=actual.Length;
        }
        Equal(160,count);Equal(207,peaks);
    }
    private static void OriginalLocalMaximaProminenceWidthsAndFiltersMatchEveryNestedCall(string directory)
    {
        int count=0;
        foreach(var row in Read(directory).Required("rows").ArrayItems())foreach(var call in row.Required("children").ArrayItems())
        {
            string? entry=call.Required("entry").StringValue();var expected=call.Required("output");
            if(entry=="0x466abfc")
            {
                var actual=MobileApeiPeakDetection.LocalMaxima(Floats(call.Required("values")));Equal(expected.ArrayItems().Count(),actual.Length);for(int i=0;i<actual.Length;i++)Equal(Ints(expected.ArrayItem(i)),actual[i]);
            }
            else if(entry=="0x466a3e8")
            {
                var actual=MobileApeiPeakDetection.Prominences(Floats(call.Required("values")),Ints(call.Required("peaks")),call.Required("window").Int32Value());Equal(Prominences(expected),actual);
            }
            else if(entry=="0x466a7d4")
            {
                var actual=MobileApeiPeakDetection.Widths(Floats(call.Required("values")),Ints(call.Required("peaks")),Prominences(call.Required("prominences")),(float)call.Required("relativeHeight").DoubleValue());Equal(Widths(expected),actual);
            }
            else if(entry=="0x466a650")Equal(Ints(expected),MobileApeiPeakDetection.FilterProminence(Ints(call.Required("peaks")),Prominences(call.Required("data")),(float)call.Required("threshold").DoubleValue()));
            else if(entry=="0x466aa78")Equal(Ints(expected),MobileApeiPeakDetection.FilterWidth(Ints(call.Required("peaks")),Widths(call.Required("data")),(float)call.Required("threshold").DoubleValue()));
            else throw new InvalidDataException("Unknown original peak stage");count++;
        }
        True(count>=480);
    }
    private static MobileApeiProminence[] Prominences(JToken row)=>row.ArrayItems().Select(v=>new MobileApeiProminence((float)v.ArrayItem(0).DoubleValue(),v.ArrayItem(1).Int32Value(),v.ArrayItem(2).Int32Value())).ToArray();
    private static MobileApeiPeakWidth[] Widths(JToken row)=>row.ArrayItems().Select(v=>new MobileApeiPeakWidth((float)v.ArrayItem(0).DoubleValue(),(float)v.ArrayItem(1).DoubleValue(),(float)v.ArrayItem(2).DoubleValue(),(float)v.ArrayItem(3).DoubleValue())).ToArray();
    private static float[] Floats(JToken row)=>row.ArrayItems().Select(v=>(float)v.DoubleValue()).ToArray();
    private static int[] Ints(JToken row)=>row.ArrayItems().Select(v=>v.Int32Value()).ToArray();
    private static JToken Read(string directory)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-find-peaks-native.json")));
}

internal static class NativeP0ApeiYawPeakTests
{
    internal static void Run(string directory)
    {
        OriginalPearsonAndPeakFovCorrelationMatchAllIndependentControls(directory);
        WholeOriginalYawPeakDetectionMatchesIndependentControlsAndCallerCases(directory);
        OriginalYawChildCorrelationMatchesActualIntervalsExactly(directory);
    }

    private static void OriginalPearsonAndPeakFovCorrelationMatchAllIndependentControls(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-yaw-peaks-native.json").Required("correlations").ArrayItems())
        {
            Equal(row.Required("pearson").DoubleValue(),MobileApeiPeakFovCorrelation.Pearson(Doubles(row.Required("first")),Doubles(row.Required("second"))));
            Equal(row.Required("check").DoubleValue(),MobileApeiPeakFovCorrelation.Check(Matrix(row.Required("fovs")),Doubles(row.Required("first"))));count++;
        }
        Equal(96,count);
    }
    private static void WholeOriginalYawPeakDetectionMatchesIndependentControlsAndCallerCases(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-yaw-peaks-native.json").Required("rows").ArrayItems())
        {
            Compare(row.Required("output"),MobileApeiYawPeakDetection.Find(Doubles(row.Required("yaw")),Matrix(row.Required("fovs")),row.Required("maximumWidth").Int32Value(),row.Required("prominence").DoubleValue(),row.Required("maximumDelta").DoubleValue(),row.Required("maximumProminence").DoubleValue(),row.Required("flag").BooleanValue()));count++;
        }
        Equal(96,count);count=0;
        foreach(var row in Read(directory,"apei-euler-pipelines-native.json").Required("rows").ArrayItems())foreach(var call in row.Required("children").ArrayItems())
        {
            if(call.Required("entry").StringValue()!="0x466ba8c")continue;
            var p=Doubles(call.Required("floats"));Compare(call.Required("output"),MobileApeiYawPeakDetection.Find(Doubles(call.Required("yaw")),Matrix(call.Required("fovs")),call.Required("parameter").Int32Value(),p[0],p[1],p[2],call.Required("flag").BooleanValue()));count++;
        }
        Equal(42,count);
    }
    private static void OriginalYawChildCorrelationMatchesActualIntervalsExactly(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-yaw-peaks-native.json").Required("rows").ArrayItems())foreach(var call in row.Required("children").ArrayItems())
        {
            if(call.Required("entry").StringValue()!="0x4618e4c")continue;
            Equal(call.Required("output").DoubleValue(),MobileApeiPeakFovCorrelation.Check(Matrix(call.Required("fovs")),Doubles(call.Required("yaw"))));count++;
        }
        True(count>0);
    }
    private static void Compare(JToken expected,MobileApeiYawPeak[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<actual.Length;i++)
        {
            Equal(rows[i].Required("indices").ArrayItems().Select(v=>v.Int32Value()),new[]{actual[i].Index,actual[i].First,actual[i].Last});
            Equal(Doubles(rows[i].Required("metrics")),new[]{actual[i].Prominence,actual[i].Rate});
        }
    }
    private static double[] Doubles(JToken row)=>row.ArrayItems().Select(v=>v.DoubleValue()).ToArray();
    private static double[][] Matrix(JToken row)=>row.ArrayItems().Select(Doubles).ToArray();
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}

internal static class NativeP0ApeiEulerPipelineTests
{
    internal static void Run(string directory)
    {
        BothWholeNonBakEulerPipelinesMatchOriginalOutputsAndMutations(directory);
        BothWholeOriginalVoidBakPipelinesMatchAnglesAndFovReplacements(directory);
        DiagnoseCase21EulerStagesFromOwnInputsWithoutIntermediateSubstitution(directory);
        DiagnoseCase21AveragesOnExactNativeQuaternionsAndWeights(directory);
    }

    private static void BothWholeNonBakEulerPipelinesMatchOriginalOutputsAndMutations(string directory)
    {
        int count=0;
        foreach(var row in Read(directory).Required("rows").ArrayItems())
        {
            string? entry=row.Required("entry").StringValue();if(entry is not ("0x466f0d4" or "0x4671100"))continue;
            var actual=MobileApeiEulerPipeline.Smooth(Matrix(row.Required("input")),Matrix(row.Required("fovs")),Configuration(row),row.Required("method").StringValue() ?? throw new InvalidDataException(),entry=="0x4671100");
            Compare(row.Required("output"),actual.Output);Compare(row.Required("inputAfter"),actual.InputAfter);Compare(row.Required("fovsAfter"),actual.FovsAfter);count++;
        }
        Equal(21,count);
    }
    private static void BothWholeOriginalVoidBakPipelinesMatchAnglesAndFovReplacements(string directory)
    {
        int count=0,filtered=0,qualifiedB=0;
        foreach(var row in Read(directory).Required("rows").ArrayItems())
        {
            string? entry=row.Required("entry").StringValue();if(entry is not ("0x466dffc" or "0x466fee0"))continue;
            var children=row.Required("children").ArrayItems().ToArray();
            var merged=children.First(v=>v.Required("entry").StringValue()=="0x4618c70").Required("output");
            var used=children.First(v=>v.Required("entry").StringValue()=="0x4615d54").Required("groups");
            if(merged.ArrayItems().Count()!=used.ArrayItems().Count())filtered++;
            qualifiedB+=children.Where(v=>v.Required("entry").StringValue()=="0x466c660").Sum(v=>v.Required("output").ArrayItems().Count(x=>x.Required("qualification").StringValue()=="B"));
            var c=Convert.FromHexString(row.Required("configBytes").StringValue() ?? throw new InvalidDataException());
            var config=new MobileApeiBakEulerConfiguration(Configuration(row),BitConverter.ToInt32(c,56),BitConverter.ToInt32(c,72),BitConverter.ToInt32(c,68),BitConverter.ToInt32(c,60),BitConverter.ToInt32(c,64),BitConverter.ToDouble(c,80));
            var actual=MobileApeiBakEulerPipeline.Smooth(Matrix(row.Required("input")),Matrix(row.Required("fovs")),config,row.Required("method").StringValue() ?? throw new InvalidDataException(),entry=="0x466fee0");
            Compare(row.Required("inputAfter"),actual.Output);Compare(row.Required("inputAfter"),actual.InputAfter);Compare(row.Required("fovsAfter"),actual.FovsAfter);count++;
        }
        Equal(35,count);Equal(3,filtered);Equal(24,qualifiedB);
    }
    private static void DiagnoseCase21EulerStagesFromOwnInputsWithoutIntermediateSubstitution(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-euler-case21-native.json")));int t=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var c=Configuration(row);var input=Matrix(row.Required("input"));var unwrapped=MobileApeiGeometrySignals.Unwrap(input.Select(v=>v[0]).ToArray());for(int i=0;i<input.Length;i++)input[i][0]=unwrapped[i];
            var children=row.Required("children").ArrayItems().ToArray();var smooth=children.Where(v=>v.Required("entry").StringValue()=="0x4614c80").ToArray();var derivative=children.Where(v=>v.Required("entry").StringValue()=="0x46185d4").ToArray();
            var first=MobileApeiEulerSmoothing.Smooth(input,2*c.Window,3*c.Sigma1,c.Sigma2,"bilateral");CompareDiagnosticRotation(smooth[0].Required("output"),first);
            var yaw=MobileApeiDerivativeRegions.Select(first.Select(v=>v[0]).ToArray(),c.StableMinimum,c.YawThreshold,c.Merge,c.MergeParameter);
            var pitch=MobileApeiDerivativeRegions.Select(first.Select(v=>v[1]).ToArray(),c.StableMinimum,c.PitchThreshold,c.Merge,c.MergeParameter);
            CheckGroups(derivative[0].Required("output"),yaw,$"track{t} yaw derivative");CheckGroups(derivative[1].Required("output"),pitch,$"track{t} pitch derivative");
            var stable=MobileApeiEulerRegions.IntersectStable(yaw,pitch,c.StableMinimum);CheckGroups(children.First(v=>v.Required("entry").StringValue()=="0x4618c70").Required("output"),stable,$"track{t} stable intersection");
            var segments=children.Where(v=>v.Required("entry").StringValue()=="0x4615d54").ToArray();var result=MobileApeiEulerSegmentInterpolation.Apply(input,stable,"mean");Compare(segments[0].Required("output"),result);
            result=MobileApeiEulerSmoothing.Smooth(result,c.Window,c.Sigma1,c.Sigma2,"mean");Compare(smooth[1].Required("output"),result);
            var fovs=Matrix(row.Required("fovs"));var pyaw=MobileApeiGeometrySignals.Unwrap(result.Select(v=>v[0]).ToArray());
            var positive=MobileApeiYawPeakDetection.Find(pyaw,fovs,121,10,25,c.MaximumPeakProminence,c.RequireStationaryEndpoint);var negative=MobileApeiYawPeakDetection.Find(pyaw.Select(v=>-v).ToArray(),fovs,121,10,25,c.MaximumPeakProminence,c.RequireStationaryEndpoint);
            var ranges=positive.Concat(negative).Select(v=>new[]{v.First,v.Last}).ToArray();var merged=MobileApeiEulerRegions.Merge(ranges,30);CheckGroups(children.First(v=>v.Required("entry").StringValue()=="0x466db08").Required("output"),merged,$"track{t} peak merged groups");
            if(merged.Length!=0){result=MobileApeiEulerSegmentInterpolation.Apply(result,merged,"slerp");Compare(segments[1].Required("output"),result);}
            result=MobileApeiEulerSmoothing.Smooth(result,c.Window,c.Sigma1,c.Sigma2,"mean");Compare(row.Required("output"),result);t++;
        }
        Equal(3,t);
    }
    private static void DiagnoseCase21AveragesOnExactNativeQuaternionsAndWeights(string directory)
    {
        var row=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-euler-smoothing-case21-native.json"))).Required("rows").ArrayItem(0);
        var stages=row.Required("eigenStages").ArrayItems().ToArray();var means=row.Required("children").ArrayItems().Where(v=>v.Required("entry").StringValue()=="0x46141bc").ToArray();var yaws=new double[means.Length];
        for(int i=0;i<means.Length;i++)
        {
            var input=Matrix(means[i].Required("quaternions"));var weights=means[i].Required("weights").ArrayItems().Select(v=>v.DoubleValue()).ToArray();var actual=MobileApeiQuaternionAverage.Analyze(input,weights);
            var expected=stages.First(v=>v.Required("entry").StringValue()=="0x46106b4"&&v.Required("averageIndex").Int32Value()==i).Required("matrixBefore").ArrayItems().Select(v=>v.DoubleValue()).ToArray();Equal(expected,actual.Covariance);
            yaws[i]=MobileApeiEulerSmoothing.ToEuler(actual.Quaternion)[0];
        }
        var groups=MobileApeiDerivativeRegions.Select(yaws,25,.15,false,0);
        string own=string.Join(";",groups.Select(v=>string.Join(",",v)));Equal("34,78",own);
    }
    private static void CompareDiagnosticRotation(JToken expected,double[][] actual)
    {
        var rows=Matrix(expected);Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)for(int j=0;j<3;j++)True(Math.Abs(Math.IEEERemainder(rows[i][j]-actual[i][j],360))<1e-10,$"Initial Euler rotation frame{i} axis{j}: expected{rows[i][j]:R} actual{actual[i][j]:R}");
    }
    private static void CheckGroups(JToken expected,int[][] actual,string stage)
    {
        string a=string.Join(";",expected.ArrayItems().Select(g=>string.Join(",",g.ArrayItems().Select(v=>v.Int32Value())))),b=string.Join(";",actual.Select(g=>string.Join(",",g)));
        if(a!=b)throw new InvalidDataException($"{stage}: original [{a}], own [{b}]");
    }
    private static MobileApeiEulerConfiguration Configuration(JToken row)
    {
        var c=Convert.FromHexString(row.Required("configBytes").StringValue() ?? throw new InvalidDataException());
        return new(BitConverter.ToInt32(c,0),BitConverter.ToInt32(c,32),BitConverter.ToInt32(c,36),BitConverter.ToDouble(c,40),c[48]!=0,BitConverter.ToInt32(c,96),BitConverter.ToDouble(c,120),BitConverter.ToDouble(c,128),BitConverter.ToDouble(c,136),c[144]!=0);
    }
    private static void Compare(JToken expected,double[][] actual)
    {
        var rows=Matrix(expected);Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++){Equal(rows[i].Length,actual[i].Length);for(int j=0;j<rows[i].Length;j++)True(Math.Abs(rows[i][j]-actual[i][j])<1e-10,$"Whole Euler [{i},{j}] expected{rows[i][j]:R} actual{actual[i][j]:R}");}
    }
    private static double[][] Matrix(JToken row)=>row.ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
    private static JToken Read(string directory)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-euler-pipelines-native.json")));
}

internal static class NativeP0ApeiMultiYawPeakTests
{
    internal static void Run(string directory)
    {
        WholeQualifiedPeakDetectionMatchesOriginalAAndBWithoutCapturedStageInputs(directory);
    }

    private static void WholeQualifiedPeakDetectionMatchesOriginalAAndBWithoutCapturedStageInputs(string directory)
    {
        int count=0,a=0,b=0;
        foreach(var row in Read(directory).Required("rows").ArrayItems())
        {
            var p=Doubles(row.Required("parameters"));
            var actual=MobileApeiMultiYawPeakDetection.Find(Doubles(row.Required("yaw")),Doubles(row.Required("horizontal")),row.Required("fovs").ArrayItems().Select(Doubles).ToArray(),row.Required("maximumWidth").Int32Value(),row.Required("minimumSide").Int32Value(),p[0],p[1],p[2],p[3]);
            var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Length);
            for(int i=0;i<actual.Length;i++)
            {
                Equal(expected[i].Required("indices").ArrayItems().Select(v=>v.Int32Value()),new[]{actual[i].Index,actual[i].First,actual[i].Last});
                Equal(Doubles(expected[i].Required("metrics")),new[]{actual[i].LeftAmplitude,actual[i].RightAmplitude});
                Equal(expected[i].Required("qualification").StringValue(),actual[i].Qualification);
                if(actual[i].Qualification=="A")a++;else if(actual[i].Qualification=="B")b++;else throw new InvalidDataException();
            }
            count++;
        }
        Equal(146,count);Equal(23,a);Equal(28,b);
    }
    private static double[] Doubles(JToken row)=>row.ArrayItems().Select(v=>v.DoubleValue()).ToArray();
    private static JToken Read(string directory)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-multi-yaw-peaks-native.json")));
}

internal static class NativeP0ApeiTrajectorySmoothingTests
{
    internal static void Run(string directory)
    {
        BothWholeOriginalTrajectoryWrappersMatchGeometryAndEveryMetadataField(directory);
        WholeTrajectoryWrappersMatchSavedActualCallerInputsWithinDefinedFovDomain(directory);
        OriginalCallerProfilesFeedOwnWholeTrajectoryWithoutCapturedConfigurationOutputs(directory);
    }

    private static void BothWholeOriginalTrajectoryWrappersMatchGeometryAndEveryMetadataField(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-smooth-one-trajectory-native.json").Required("rows").ArrayItems())
        {
            Compare(row.Required("output"),Run(row,row.Required("input"),row.Required("wide").BooleanValue()));count++;
        }
        Equal(32,count);
    }
    private static void WholeTrajectoryWrappersMatchSavedActualCallerInputsWithinDefinedFovDomain(string directory)
    {
        int count=0,unsafeCount=0;
        foreach(var row in Read(directory,"final-smoothing-pipelines-scene2-2fps-wave-native.json").Required("smoothingCalls").ArrayItems())
        {
            if(row.Required("entry").StringValue() is not ("0x46733f0" or "0x467394c"))continue;
            var c=Convert.FromHexString(row.Required("fovBytes").StringValue() ?? throw new InvalidDataException());
            int n=row.Required("viewsBefore").ArrayItems().Count();
            if(n!=0&&n<BitConverter.ToInt32(c,0)){unsafeCount++;continue;}
            Compare(row.Required("viewsAfter"),Run(row,row.Required("viewsBefore"),false));count++;
        }
        Equal(13,count);Equal(1,unsafeCount);
    }
    private static void OriginalCallerProfilesFeedOwnWholeTrajectoryWithoutCapturedConfigurationOutputs(string directory)
    {
        var calls=Read(directory,"final-smoothing-pipelines-scene2-2fps-wave-native.json").Required("smoothingCalls").ArrayItems().ToArray();
        var profiles=new List<(JToken Native,MobileApeiSmoothingParameters Own)>();
        foreach(var row in calls.Where(v=>v.Required("entry").StringValue()=="0x4669830"))
        {
            var flags=row.Required("flags");var own=MobileApeiSmoothingProfiles.Apply(Parameters(row,"Before"),row.Required("mode").StringValue() ?? throw new InvalidDataException(),row.Required("taskType").Int32Value(),flags.ArrayItem(0).BooleanValue(),flags.ArrayItem(1).BooleanValue(),flags.ArrayItem(2).BooleanValue());
            Equal(Parameters(row,"After"),own);profiles.Add((row,own));
        }
        Equal(3,profiles.Count);int count=0;
        foreach(var row in calls.Where(v=>v.Required("entry").StringValue() is "0x467394c" or "0x46733f0"))
        {
            var found=profiles.Where(p=>p.Native.Required("eulerAfter").StringValue()==row.Required("eulerBytes").StringValue()&&p.Native.Required("fovAfter").StringValue()==row.Required("fovBytes").StringValue()).ToArray();
            if(found.Length==0)continue;
            var c=found[0].Own;var wrapper=new JArray(new JObject{["id"]=0,["views"]=row.Required("viewsBefore").DeepClone()});var views=ReadTracks(wrapper)[0];
            if(views.Count!=0&&views.Count<c.Fov.Window)continue;
            var actual=row.Required("entry").StringValue()=="0x467394c"?MobileApeiTrajectorySmoothing.Smooth(views,c.Fov,c.Euler.Core):MobileApeiTrajectorySmoothing.SmoothWithBak(views,c.Fov,c.Euler.ToBak());
            Compare(row.Required("viewsAfter"),actual);count++;
        }
        Equal(11,count);
    }
    private static MobileApeiSmoothView[] Run(JToken row,JToken input,bool wide)
    {
        var wrapper=new JArray(new JObject{["id"]=0,["views"]=input.DeepClone()});var views=ReadTracks(wrapper)[0];
        var e=Convert.FromHexString(row.Required("eulerBytes").StringValue() ?? throw new InvalidDataException());
        var f=Convert.FromHexString(row.Required("fovBytes").StringValue() ?? throw new InvalidDataException());
        var ec=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var fc=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        if(row.Required("entry").StringValue()=="0x467394c")return MobileApeiTrajectorySmoothing.Smooth(views,fc,ec,wide);
        var bak=new MobileApeiBakEulerConfiguration(ec,BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,72),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToDouble(e,80));
        return MobileApeiTrajectorySmoothing.SmoothWithBak(views,fc,bak,wide);
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiSmoothingProfileTests
{
    internal static void Run(string directory)
    {
        WholeOriginalProfileUpdatesMatchAllModesTasksFlagsAndUntouchedSentinels(directory);
    }

    private static void WholeOriginalProfileUpdatesMatchAllModesTasksFlagsAndUntouchedSentinels(string directory)
    {
        int count=0;
        foreach(var row in Read(directory).Required("rows").ArrayItems())
        {
            var current=Parameters(row,"Before");var expected=Parameters(row,"After");var flags=row.Required("flags");
            var actual=MobileApeiSmoothingProfiles.Apply(current,row.Required("mode").StringValue() ?? throw new InvalidDataException(),row.Required("taskType").Int32Value(),flags.ArrayItem(0).BooleanValue(),flags.ArrayItem(1).BooleanValue(),flags.ArrayItem(2).BooleanValue());
            Equal(expected,actual);count++;
        }
        Equal(320,count);
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static JToken Read(string directory)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-smoothing-profiles-native.json")));
}

internal static class NativeP0ApeiTracksSmoothingTests
{
    internal static void Run(string directory)
    {
        WholeOriginalSmoothForTracksMatchesPaddingAsteroidAndAspectCallbacksForAllIds(directory);
        DiagnoseFirstDefinedCase21StageDivergenceWithoutChangingTolerance(directory);
    }

    private static void WholeOriginalSmoothForTracksMatchesPaddingAsteroidAndAspectCallbacksForAllIds(string directory)
    {
        int count=0,unsafeCount=0;
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-smooth-for-tracks-native.json")));
        foreach(var row in root.Required("rows").ArrayItems())
        {
            if(!row.Required("definedReflectDomain").BooleanValue()){int invalid=row.Required("fovDomains").ArrayItems().Count(d=>d.Required("count").Int32Value()<d.Required("window").Int32Value());True(invalid>0);unsafeCount++;continue;}
            var map=ReadTracks(row.Required("input"));
            var tracks=row.Required("input").ArrayItems().Select(v=>new MobileApeiSmoothTrack(v.Required("id").Int32Value(),map[v.Required("id").Int32Value()].ToArray())).ToArray();
            var proxy=new JObject{["eulerBefore"]=row.Required("eulerBytes").DeepClone(),["fovBefore"]=row.Required("fovBytes").DeepClone()};
            var actual=MobileApeiTracksSmoothing.Smooth(tracks,row.Required("maximumFrame").Int32Value(),Parameters(proxy,"Before"),row.Required("wide").BooleanValue());
            var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Length);
            for(int i=0;i<actual.Length;i++){Equal(expected[i].Required("id").Int32Value(),actual[i].Id);Compare(expected[i].Required("views"),actual[i].Views);}
            count++;
        }
        Equal(31,count);Equal(1,unsafeCount);
    }
    private static void DiagnoseFirstDefinedCase21StageDivergenceWithoutChangingTolerance(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-smooth-for-tracks-case21-stages-native.json"))).Required("rows").ArrayItem(0);
        var stages=root.Required("stages").ArrayItems().ToArray();
        var post=stages.Where(v=>v.Required("entry").StringValue()=="0x460d844").ToArray();var asteroid=stages.Where(v=>v.Required("entry").StringValue()=="0x460ef40").ToArray();var euler=stages.Where(v=>v.Required("entry").StringValue()=="0x4671100").ToArray();
        var proxy=new JObject{["eulerBefore"]=root.Required("eulerBytes").DeepClone(),["fovBefore"]=root.Required("fovBytes").DeepClone()};var settings=Parameters(proxy,"Before");
        for(int t=0;t<post.Length;t++)
        {
            var wrapper=new JArray(new JObject{["id"]=0,["views"]=post[t].Required("input").DeepClone()});
            var ownPost=MobileApeiTrajectoryPostProcess.Process(ReadTracks(wrapper)[0],"fov","quat",root.Required("maximumFrame").Int32Value());
            Compare(post[t].Required("output"),ownPost);
            var ownAsteroid=MobileApeiAsteroidPostProcess.Process(ownPost);Compare(asteroid[t].Required("output"),ownAsteroid);
            var nativeAngles=euler[t].Required("input").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();var nativeFovs=euler[t].Required("fovs").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
            var direct=MobileApeiEulerPipeline.Smooth(nativeAngles,nativeFovs,settings.Euler.Core,"mean",true).Output;
            var chained=MobileApeiEulerPipeline.Smooth(ownAsteroid.Select(v=>new[]{v.Sfovs[0],v.Sfovs[1],v.Sfovs[5]}).ToArray(),ownAsteroid.Select(v=>new[]{v.Sfovs[2],v.Sfovs[3],v.Sfovs[4]}).ToArray(),settings.Euler.Core,"mean",true).Output;
            var expected=euler[t].Required("output").ArrayItems().Select(v=>v.ArrayItems().Select(x=>x.DoubleValue()).ToArray()).ToArray();
            for(int i=0;i<expected.Length;i++)for(int j=0;j<3;j++)True(Math.Abs(expected[i][j]-direct[i][j])<1e-10,$"Direct original-input Euler track{t} frame{i} axis{j}: expected{expected[i][j]:R} actual{direct[i][j]:R}");
            for(int i=0;i<expected.Length;i++)for(int j=0;j<3;j++)True(Math.Abs(expected[i][j]-chained[i][j])<1e-10,$"Chained own-input Euler track{t} frame{i} axis{j}: expected{expected[i][j]:R} actual{chained[i][j]:R}");
        }
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,int> ReadMap(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("key").Int32Value(),r=>r.Required("value").Int32Value());
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}



internal static class NativeP0ApeiPreprocessRotationTests
{
    internal static void Run(string directory)
    {
        WholeOriginalAxisEulerAndSo3MatchAllMatrixEntriesAndOwnChainedResultsExactly(directory);
        WholeOriginalAcosExtrapolationMatchesBoundsAndOutsideDomainInputsExactly(directory);
    }

    private static void WholeOriginalAxisEulerAndSo3MatchAllMatrixEntriesAndOwnChainedResultsExactly(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-preprocess-rotation-native.json").Required("rows").ArrayItems())
        {
            var angles=Matrix(row.Required("angles"));var other=Matrix(row.Required("otherAngles"));
            string order=row.Required("order").StringValue() ?? throw new InvalidDataException();
            var first=MobileApeiPreprocessRotation.EulerMatrices(angles,order);var second=MobileApeiPreprocessRotation.EulerMatrices(other,order);
            Compare(row.Required("firstMatrices"),first);Compare(row.Required("secondMatrices"),second);
            Compare(row.Required("axisMatrices"),MobileApeiPreprocessRotation.AxisMatrices(angles.Select(v=>v[0]).ToArray(),(row.Required("axis").StringValue() ?? throw new InvalidDataException())[0]));
            Equal(Doubles(row.Required("relative")),MobileApeiPreprocessRotation.RelativeAngles(first,second,row.Required("cosineOnly").BooleanValue(),row.Required("epsilon1").DoubleValue(),row.Required("epsilon2").DoubleValue()));count++;
        }
        Equal(96,count);
    }
    private static void WholeOriginalAcosExtrapolationMatchesBoundsAndOutsideDomainInputsExactly(string directory)
    {
        int count=0;
        foreach(var row in Read(directory,"apei-acos-extrapolation-native.json").Required("rows").ArrayItems())
        {
            Equal(Doubles(row.Required("output")),MobileApeiPreprocessRotation.AcosExtrapolation(Doubles(row.Required("values")),row.Required("lower").DoubleValue(),row.Required("upper").DoubleValue()));count++;
        }
        Equal(96,count);
    }
    private static void Compare(JToken expected,double[][] actual)
    {
        var rows=Matrix(expected);Equal(rows.Length,actual.Length);for(int i=0;i<rows.Length;i++)Equal(rows[i],actual[i]);
    }
    private static double[] Doubles(JToken row)=>row.ArrayItems().Select(v=>v.DoubleValue()).ToArray();
    private static double[][] Matrix(JToken row)=>row.ArrayItems().Select(Doubles).ToArray();
    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}

internal static class NativeP0ApeiTrajectoryPreprocessTests
{
    internal static void Run(string directory)
    {
        WholeOriginalPreprocessMatchesOrderedCandidateSelectionAndEveryReplacementField(directory);
        ActualCallerPreprocessInputsMatchBothScenesAndThirtyFpsWithoutCapturedChildren(directory);
    }

    private static void WholeOriginalPreprocessMatchesOrderedCandidateSelectionAndEveryReplacementField(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-preprocess-trajectories-native.json")));int count=0,changed=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var map=ReadTracks(row.Required("input"));var tracks=row.Required("input").ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),map[r.Required("id").Int32Value()].ToArray())).ToArray();
            var config=new MobileApeiPreprocessConfiguration(row.Required("duration").Int32Value(),row.Required("scoreThreshold").DoubleValue(),row.Required("viewScoreThreshold").DoubleValue());
            var actual=MobileApeiTrajectoryPreprocessor.Process(tracks,config,row.Required("paddingSeconds").Int32Value(),row.Required("maximumFrame").Int32Value(),row.Required("fps").DoubleValue());
            var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Length);
            try{for(int i=0;i<actual.Length;i++){Equal(expected[i].Required("id").Int32Value(),actual[i].Id);Compare(expected[i].Required("views"),actual[i].Views);}}
            catch(Exception e){throw new InvalidDataException($"Whole Preprocess case{count} failed",e);}
            if(!JToken.DeepEquals(row.Required("input"),row.Required("output")))changed++;
            for(int i=0;i<tracks.Length;i++)Compare(row.Required("input").ArrayItem(i).Required("views"),tracks[i].Views);
            count++;
        }
        Equal(128,count);Equal(31,changed);
    }
    private static void ActualCallerPreprocessInputsMatchBothScenesAndThirtyFpsWithoutCapturedChildren(string directory)
    {
        int count=0;
        foreach(string name in new[]{"final-smoothing-pipelines-scene2-2fps-wave-native.json","final-smoothing-stages-scene0-2fps-wave-native.json","final-smoothing-stages-scene2-2fps-wave-native.json","final-smoothing-stages-scene2-30fps-wave-native.json"})
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name))).Required("smoothingCalls").ArrayItems().Where(r=>r.Required("entry").StringValue()=="0x467fbf4"))
        {
            var map=ReadTracks(row.Required("tracksBefore"));var tracks=row.Required("tracksBefore").ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),map[r.Required("id").Int32Value()].ToArray())).ToArray();
            var bytes=Convert.FromHexString(row.Required("rawConfigBytes").StringValue()!);var c=new MobileApeiPreprocessConfiguration(BitConverter.ToInt32(bytes,0),BitConverter.ToDouble(bytes,8),BitConverter.ToDouble(bytes,16));
            var args=row.Required("integerArguments");var actual=MobileApeiTrajectoryPreprocessor.Process(tracks,c,args.ArrayItem(0).Int32Value(),args.ArrayItem(1).Int32Value(),row.Required("doubleArgument").DoubleValue());
            var expected=row.Required("tracksAfter").ArrayItems().ToArray();Equal(expected.Length,actual.Length);
            for(int i=0;i<actual.Length;i++){Equal(expected[i].Required("id").Int32Value(),actual[i].Id);Compare(expected[i].Required("views"),actual[i].Views);}count++;
        }
        Equal(4,count);
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiTrajectorySimilarityTests
{
    internal static void Run(string directory)
    {
        WholeOriginalSimilarityMatchesRatioFlagsAndMissingPrimaryFallbackMetadata(directory);
    }

    private static void WholeOriginalSimilarityMatchesRatioFlagsAndMissingPrimaryFallbackMetadata(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-trajectory-similarity-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var map=ReadTracks(row.Required("input"));var tracks=row.Required("input").ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),map[r.Required("id").Int32Value()].ToArray())).ToArray();
            var actual=MobileApeiTrajectorySimilarity.Evaluate(tracks,row.Required("step").Int32Value(),row.Required("threshold").DoubleValue());var expected=row.Required("output").ArrayItems().ToArray();
            Equal(row.Required("similarity").DoubleValue(),actual.Similarity);Equal(expected.Length,actual.Tracks.Length);
            try{for(int i=0;i<expected.Length;i++){Equal(expected[i].Required("id").Int32Value(),actual.Tracks[i].Id);Compare(expected[i].Required("views"),actual.Tracks[i].Views);}}
            catch(Exception e){throw new InvalidDataException($"Whole CalTrajSimilarity case{count}",e);}
            for(int i=0;i<tracks.Length;i++)Compare(row.Required("input").ArrayItem(i).Required("views"),tracks[i].Views);count++;
        }
        Equal(96,count);
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiSmoothingDefaultsTests
{
    internal static void Run(string directory)
    {
        OriginalInlineDefaultsMatchEveryControlledWholeCallerBeforeFirstSetCfg(directory);
        OwnDefaultsFeedOwnSetCfgForAllControlledCallerProfilesWithoutCapturedInitialConfiguration(directory);
    }

    private static void OriginalInlineDefaultsMatchEveryControlledWholeCallerBeforeFirstSetCfg(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-multismooth-controls-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var c=row.Required("children").ArrayItems().First(v=>v.Required("entry").StringValue()=="0x4669830");
            Equal(Parameters(c,"Before"),MobileApeiSmoothingProfiles.CreateDefaults());count++;
        }
        Equal(26,count);
    }
    private static void OwnDefaultsFeedOwnSetCfgForAllControlledCallerProfilesWithoutCapturedInitialConfiguration(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-multismooth-controls-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        foreach(var c in row.Required("children").ArrayItems().Where(v=>v.Required("entry").StringValue()=="0x4669830"))
        {
            var flags=c.Required("flags");var actual=MobileApeiSmoothingProfiles.Apply(MobileApeiSmoothingProfiles.CreateDefaults(),c.Required("mode").StringValue()!,c.Required("taskType").Int32Value(),flags.ArrayItem(0).BooleanValue(),flags.ArrayItem(1).BooleanValue(),flags.ArrayItem(2).BooleanValue());
            Equal(Parameters(c,"After"),actual);count++;
        }
        True(count>=16);
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
}

internal static class NativeP0ApeiZeroSmoothingTests
{
    internal static void Run(string directory)
    {
        OriginalPrimaryDetectionGroupsMatchOwnHalfOpenRuns(directory);
        OwnZeroBranchMatchesWholeOriginalGeometryAndMetadataBeforeSeparateSimilarityFlags(directory);
    }

    private static void OriginalPrimaryDetectionGroupsMatchOwnHalfOpenRuns(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-multismooth-detection-groups-native.json")));var views=ReadTracks(root.Required("before").Required("tracks"))[-1];
        var groups=MobileApeiZeroTrajectorySmoothing.Runs(views).GroupBy(v=>v.DetectionIndex).OrderBy(v=>v.Key).Select(v=>new{Key=v.Key,Ranges=v.Select(r=>new[]{r.First,r.Last}).ToArray()}).ToArray();
        var expected=root.Required("detectionGroupMaps").ArrayItem(0).Required("groups").ArrayItems().ToArray();Equal(expected.Length,groups.Length);
        for(int i=0;i<groups.Length;i++){Equal(expected[i].Required("key").Int32Value(),groups[i].Key);Equal(string.Join(";",expected[i].Required("ranges").ArrayItems().Select(v=>string.Join(",",v.ArrayItems().Select(x=>x.Int32Value())))),string.Join(";",groups[i].Ranges.Select(v=>string.Join(",",v))));}
    }
    private static void OwnZeroBranchMatchesWholeOriginalGeometryAndMetadataBeforeSeparateSimilarityFlags(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-multismooth-controls-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            True(row.Required("definedReflectDomain").BooleanValue());var before=row.Required("before");string direction=before.Required("direction").StringValue()!;
            var proxy=new JObject{["eulerBefore"]=before.Required("eulerBytes").DeepClone(),["fovBefore"]=before.Required("fovBytes").DeepClone()};var p=Parameters(proxy,"Before");
            var actual=MobileApeiZeroTrajectorySmoothing.Process(ReadTracks(before.Required("tracks"))[0],before.Required("maximumFrame").Int32Value(),before.Required("nativeInteger5").Int32Value(),direction,before.Required("nativeFlag8").BooleanValue(),p,!before.Required("portrait").BooleanValue());
            var expected=row.Required("output").ArrayItems().First(v=>v.Required("id").Int32Value()==0).Required("views");
            // CalTrajSimilarity later overwrites only NativeAuxiliary; tested separately on all 96 controls.
            var values=expected.ArrayItems().ToArray();Equal(values.Length,actual.Views.Length);
            var geometryStage=actual.Views.Select((v,i)=>v with { NativeAuxiliary=values[i].Required("nativeAuxiliary").Int32Value() }).ToArray();
            try{Compare(expected,geometryStage);}catch(Exception e){throw new InvalidDataException($"Zero branch whole caller case{count}",e);}
            var after=row.Required("after");proxy=new JObject{["eulerAfter"]=after.Required("eulerBytes").DeepClone(),["fovAfter"]=after.Required("fovBytes").DeepClone()};Equal(Parameters(proxy,"After"),actual.Parameters);count++;
        }
        Equal(26,count);
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiMultiTracksSmoothingTests
{
    internal static void Run(string directory)
    {
        WholeOriginalMultiSmoothMatchesAllGeometryMetadataSimilarityRangesAndCallerMutations(directory);
    }

    private static void WholeOriginalMultiSmoothMatchesAllGeometryMetadataSimilarityRangesAndCallerMutations(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-multismooth-controls-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            True(row.Required("definedReflectDomain").BooleanValue());var before=row.Required("before");var map=ReadTracks(before.Required("tracks"));
            var tracks=before.Required("tracks").ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),map[r.Required("id").Int32Value()].ToArray())).ToArray();
            var proxy=new JObject{["eulerBefore"]=before.Required("eulerBytes").DeepClone(),["fovBefore"]=before.Required("fovBytes").DeepClone()};
            var progress=new List<int>();
            try
            {
                var actual=MobileApeiMultiTracksSmoothing.Process(tracks,Groups(before.Required("groups")),before.Required("similarity").DoubleValue(),before.Required("fps").Int32Value(),before.Required("maximumFrame").Int32Value(),before.Required("nativeInteger5").Int32Value(),before.Required("direction").StringValue()!,before.Required("portrait").BooleanValue(),before.Required("nativeFlag8").BooleanValue(),before.Required("taskType").Int32Value(),Parameters(proxy,"Before"),before.Required("mode").StringValue()!,before.Required("preprocessAndRerate").BooleanValue(),progress.Add,before.Required("progressStart").Int32Value(),before.Required("progressLength").Int32Value());
                var expected=row.Required("output").ArrayItems().ToArray();Equal(expected.Length,actual.Tracks.Length);
                for(int i=0;i<expected.Length;i++){Equal(expected[i].Required("id").Int32Value(),actual.Tracks[i].Id);Compare(expected[i].Required("views"),actual.Tracks[i].Views);}
                var after=row.Required("after");Equal(after.Required("similarity").DoubleValue(),actual.Similarity);Equal(Describe(Groups(after.Required("groups"))),Describe(actual.Groups));
                proxy=new JObject{["eulerAfter"]=after.Required("eulerBytes").DeepClone(),["fovAfter"]=after.Required("fovBytes").DeepClone()};Equal(Parameters(proxy,"After"),actual.Parameters);
                for(int i=0;i<tracks.Length;i++)Compare(before.Required("tracks").ArrayItem(i).Required("views"),tracks[i].Views);
            }
            catch(Exception e){throw new InvalidDataException($"Whole MultiSmooth case{count}; progress {string.Join(',',progress)}",e);}
            count++;
        }
        Equal(26,count);
    }
    private static MobileApeiRateIntervalGroup[] Groups(JToken values)=>values.ArrayItems().Select(v=>new MobileApeiRateIntervalGroup(v.Required("key").Int32Value(),v.Required("ranges").ArrayItems().Select(r=>(r.ArrayItem(0).Int32Value(),r.ArrayItem(1).Int32Value())).ToArray())).ToArray();
    private static string Describe(IEnumerable<MobileApeiRateIntervalGroup> groups)=>string.Join(";",groups.OrderBy(g=>g.TrackId).Select(g=>$"{g.TrackId}:"+string.Join("|",g.Ranges.Select(r=>$"{r.First},{r.Last}"))));
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiConnectionProfileTests
{
    internal static void Run(string directory)
    {
        OwnDefaultsAndWholeSelectorsMatchEveryNativeConfigurationFieldExactly(directory);
        OwnPanoCallerProfileMatchesBothScenesAndThirtyFpsWithoutCapturedSettings(directory);
    }

    private static void OwnDefaultsAndWholeSelectorsMatchEveryNativeConfigurationFieldExactly(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-connect-profiles-native.json")));
        Compare(root.Required("defaults"),MobileApeiConnectionProfiles.CreateDefaults());int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var input=Read(row.Required("before"));var actual=MobileApeiConnectionProfiles.Apply(input,row.Required("mode").StringValue()!,row.Required("portrait").BooleanValue(),row.Required("taskType").Int32Value());
            Compare(row.Required("after"),actual);count++;
        }
        Equal(80,count);
    }
    private static void OwnPanoCallerProfileMatchesBothScenesAndThirtyFpsWithoutCapturedSettings(string directory)
    {
        int count=0;
        foreach(string name in new[]{"final-stage-boundaries-scene2-2fps-native.json","final-stage-boundaries-scene0-2fps-native.json","final-stage-boundaries-scene2-30fps-native.json","final-stage-boundaries-scene2-2fps-wave-native.json"})
        {
            var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));var boundary=root.Required("graphStageBoundary");var c=root.Required("graphContext").Required("configuration");
            var expected=new JObject{["integers"]=boundary.Required("integerConfig").DeepClone(),["doubles"]=boundary.Required("doubleConfig").DeepClone(),["policies"]=boundary.Required("policies").DeepClone(),["flags"]=c.Required("flags").DeepClone()};
            var actual=MobileApeiConnectionProfiles.ForPanoFilter(true);Compare(expected,actual);
            Equal(boundary.Required("confidenceThreshold").DoubleValue(),actual.Graph.ConfidenceThreshold);Equal(c.Required("auxiliaryFrameIds").ArrayItems().Select(v=>v.Int32Value()),actual.Graph.ReducedAsteroidPenaltyScenes);count++;
        }
        Equal(4,count);
    }
    private static MobileApeiConnectionParameters Read(JToken row)
    {
        var i=row.Required("integers").ArrayItems().Select(v=>v.Int32Value()).ToArray();var d=row.Required("doubles").ArrayItems().Select(v=>v.DoubleValue()).ToArray();var p=row.Required("policies").ArrayItems().Select(v=>v.StringValue()!).ToArray();var f=row.Required("flags").ArrayItems().Select(v=>v.Int32Value()).ToArray();
        return new(new(i[0],i[1],i[2],i[3],i[4],i[5],i[6],i[7],i[8],i[9],p[0],p[1],d[0],d[4],d[5],f[0]!=0,new[]{0},d[1]),p[2],d[2],d[3],f[1]!=0);
    }
    private static void Compare(JToken row,MobileApeiConnectionParameters p)
    {
        var g=p.Graph;
        Equal(row.Required("integers").ArrayItems().Select(v=>v.Int32Value()),new[]{g.MinimumSeconds,g.MaximumSeconds,g.Percentile,g.AngularThreshold,g.ShortSectionSeconds,g.MaximumGap,g.AsteroidMinimumSeconds,g.AsteroidMaximumSeconds,g.AsteroidLimit,g.ThresholdCap});
        Equal(row.Required("policies").ArrayItems().Select(v=>v.StringValue()!),new[]{g.RankingPolicy,g.ScorePolicy,p.RotationMode});
        Equal(row.Required("doubles").ArrayItems().Select(v=>v.DoubleValue()),new[]{g.AsteroidWeight,g.ConfidenceThreshold,p.Native128,p.Native136,g.MaximumScoreDelta,g.MinimumRidingBoostDifference});
        Equal(row.Required("flags").ArrayItems().Select(v=>v.Int32Value()),new[]{g.ConnectMissingFrames?1:0,p.NativeFlag161?1:0});
    }
}

internal static class NativeP0ApeiSmoothToOneShotTests
{
    internal static void Run(string directory)
    {
        WholeTargetResolutionMatches96NativeCallsWithoutChangingMetadata(directory);
        WholeConversionMatchesAll96OriginalCallsIncludingMergeDuplicatesAndPlatforms(directory);
        EmptyInputIsAnErrorAndReturnedBuffersDoNotAliasInputs(directory);
    }

    private static void WholeTargetResolutionMatches96NativeCallsWithoutChangingMetadata(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-target-resolution-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var source=ReadTracks(row.Required("input"));var scale=row.Required("scales").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            var actual=MobileApeiTargetResolution.Transform(source,row.Required("aspect").Int32Value(),scale[0],scale[1],scale[2]);
            var expected=ReadTracks(row.Required("output"));Equal(expected.Length,actual.Length);
            for(int t=0;t<expected.Length;t++)
            {
                Equal(expected[t].Id,actual[t].Id);Equal(expected[t].Views.Length,actual[t].Views.Length);
                for(int i=0;i<expected[t].Views.Length;i++)
                {
                    var e=expected[t].Views[i];var a=actual[t].Views[i];Equal(e.AttributeIndices,a.AttributeIndices);
                    for(int axis=0;axis<6;axis++)True(Math.Abs(e.Sfovs[axis]-a.Sfovs[axis])<1e-12,$"Target case{count} view{i} axis{axis} expected{e.Sfovs[axis]:R} actual{a.Sfovs[axis]:R}");
                    Equal(e with {Sfovs=a.Sfovs,AttributeIndices=a.AttributeIndices},a);
                    Equal(source[t].Views[i].Sfovs,row.Required("input").ArrayItem(t).Required("views").ArrayItem(i).Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()));
                }
            }
            count++;
        }
        Equal(96,count);
    }
    private static void WholeConversionMatchesAll96OriginalCallsIncludingMergeDuplicatesAndPlatforms(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-smooth-to-oneshot-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var input=ReadTracks(row.Required("input"));var before=ReadOutput(row.Required("before"));
            Equal(0,row.Required("status").Int32Value());
            var actual=MobileApeiSmoothToOneShotConverter.Convert(input,row.Required("aspect").Int32Value(),row.Required("includeSecondary").BooleanValue(),row.Required("platform").Int32Value(),before);
            Compare(row.Required("output"),actual);
            Compare(row.Required("before"),before);
            var unchanged=ReadTracks(row.Required("inputAfter"));
            Equal(input.Length,unchanged.Length);
            for(int i=0;i<input.Length;i++)
            {
                Equal(input[i].Id,unchanged[i].Id);Equal(input[i].Views.Length,unchanged[i].Views.Length);
                for(int j=0;j<input[i].Views.Length;j++)
                {
                    Equal(unchanged[i].Views[j].Sfovs,input[i].Views[j].Sfovs);
                    Equal(unchanged[i].Views[j].AttributeIndices,input[i].Views[j].AttributeIndices);
                    Equal(unchanged[i].Views[j] with {Sfovs=input[i].Views[j].Sfovs,AttributeIndices=input[i].Views[j].AttributeIndices},input[i].Views[j]);
                }
            }
            count++;
        }
        Equal(96,count);
    }
    private static void EmptyInputIsAnErrorAndReturnedBuffersDoNotAliasInputs(string directory)
    {
        Throws<ArgumentException>(()=>MobileApeiSmoothToOneShotConverter.Convert([],8,true,0));
        var v=new MobileApeiSmoothView([1,2,3,4,5,6],[2,4],.5,60,0,false,false,7,8,0,"",0,0,0);
        var result=MobileApeiSmoothToOneShotConverter.Convert([new(0,[v])],8,true,0);
        result[0].Tracks[0].Views[0].Geometry[0]=999;result[0].Tracks[0].Views[0].AttributeIndices[0]=999;
        Equal(1d,v.Sfovs[0]);Equal(2,v.AttributeIndices[0]);
        var merged=MobileApeiSmoothToOneShotConverter.Convert([new(2,[])],8,false,0,result);
        merged[0].Tracks[0].Views[0].Geometry[1]=999;
        Equal(2d,result[0].Tracks[0].Views[0].Geometry[1]);
    }
    private static MobileApeiOneShotAspectViews[] ReadOutput(JToken rows)=>rows.ArrayItems().Select(a=>new MobileApeiOneShotAspectViews(a.Required("aspect").Int32Value(),a.Required("tracks").ArrayItems().Select(t=>new MobileApeiOneShotViewTrack(t.Required("id").Int32Value(),t.Required("views").ArrayItems().Select(v=>new MobileApeiOneShotView(v.Required("frame").Int32Value(),v.Required("geometry").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("asteroid").BooleanValue(),v.Required("weight").DoubleValue(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),(float)v.Required("confidence").DoubleValue(),v.Required("detectionIndex").Int32Value(),v.Required("attributeValues").ArrayItems().Select(x=>x.DoubleValue()).ToArray())).ToArray())).ToArray())).ToArray();
    private static void Compare(JToken expected,MobileApeiOneShotAspectViews[] actual)
    {
        var want=ReadOutput(expected);Equal(want.Length,actual.Length);
        for(int a=0;a<want.Length;a++)
        {
            Equal(want[a].Aspect,actual[a].Aspect);Equal(want[a].Tracks.Length,actual[a].Tracks.Length);
            for(int t=0;t<want[a].Tracks.Length;t++)
            {
                var e=want[a].Tracks[t];var g=actual[a].Tracks[t];Equal(e.Id,g.Id);Equal(e.Views.Length,g.Views.Length);
                for(int i=0;i<e.Views.Length;i++)
                {
                    var v=e.Views[i];var w=g.Views[i];Equal(v.Geometry,w.Geometry);Equal(v.AttributeIndices,w.AttributeIndices);Equal(v.AttributeValues,w.AttributeValues);
                    Equal(v with {Geometry=w.Geometry,AttributeIndices=w.AttributeIndices,AttributeValues=w.AttributeValues},w);
                }
            }
        }
    }
    private static MobileApeiSmoothTrack[] ReadTracks(JToken rows)=>rows.ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray())).ToArray();
}

internal static class NativeP0ApeiOneShotBranchTests
{
    internal static void Run(string directory)
    {
        ModelRowsThroughOwnBackendAndSourceExpansionMatchWholeOriginal129FrameRun(directory,"pano-time-domain-2fps-whole129-trace-native.json","apei-whole129-stage-boundaries-native.json",5);
        ModelRowsThroughOwnBackendAndSourceExpansionMatchWholeOriginal129FrameRun(directory,"pano-time-domain-2fps-scene0-whole129-riding-native.json","apei-whole129-stage-boundaries-riding-native.json",9);
        ModelRowsThroughOwnBackendAndSourceExpansionMatchWholeOriginal129FrameRun(directory,"pano-time-domain-30fps-whole129-30fps-native.json","apei-whole129-stage-boundaries-30fps-native.json",4);
        ModelRowsThroughOwnBackendAndSourceExpansionMatchWholeOriginal129FrameRun(directory,"pano-time-domain-2fps-multi3-aspect29-landscape-whole129-both-aspects-native.json","apei-whole129-stage-boundaries-both-aspects-native.json",0);
        ModelRowsThroughOwnBackendAndSourceExpansionMatchWholeOriginal129FrameRun(directory,"pano-time-domain-2fps-multi3-aspect29-landscape-whole257-widewave64-native.json","apei-whole257-widewave-stage-boundaries-native.json",4);
        LongRecordingMatchesWholeOriginalSectionAssembly(directory);
    }

    private static void ModelRowsThroughOwnBackendAndSourceExpansionMatchWholeOriginal129FrameRun(string directory,string fixture,string boundaryFixture,int expectedProposals)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,fixture)));
        False(root.Required("controlledIntervalInjectionForExpansionOnly").BooleanValue());
        var boundary=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,boundaryFixture)));
        All(boundary.Required("fovDomains").ArrayItems(),r=>True(r.Required("defined").BooleanValue()));
        var front=new ApeiFrontEndResult {VideoInfo=new VideoInfo {VideoFps=root.Required("backendFps").Int32Value(),SampleFps=2,TotalFrameCount=root.Required("totalBackendFrames").Int32Value()},ResultMap=new ApeiResultMap {ModelVersion="anoMWzVUY5zYCUNVXNm.ins"}};
        foreach(var group in root.Required("inputModelRows").ArrayItems().GroupBy(v=>v.Required("key").Int32Value()))
        {
            var entry=new ApeiResultEntry {Key=group.Key};
            foreach(var r in group)
            {
                var m=new ApeiModelResult {Labels=r.Required("labels").Int32Value(),Scores=r.Required("score").DoubleValue(),ViewScores=r.Required("viewScore").DoubleValue()};
                m.Sfovs.Add(r.Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()));m.Attrs.Add(r.Required("attrs").ArrayItems().Select(v=>v.DoubleValue()));entry.Value.Add(m);
            }
            front.ResultMap.Entries.Add(entry);
        }
        int sourceFrames=front.VideoInfo.TotalFrameCount*30/front.VideoInfo.VideoFps;
        var backendResult=MobilePanoApeiBackend.Build(front,new(30,1280,640,sourceFrames,"controlled-pano.insv"),"input-front.pb",root.Required("oneShotScene").Int32Value()==0,root.Required("targetAspect").Int32Value());
        var actual=backendResult.OneShot;
        var expected=root.Required("backendBeforeExpansion");CompareViews(expected.Required("output"),actual.Views);
        var groups=expected.Required("originalIntervalGroups").ArrayItems().OrderBy(r=>r.Required("key").Int32Value()).ToArray();
        var ownGroups=actual.Groups.OrderBy(g=>g.TrackId).ToArray();Equal(groups.Length,ownGroups.Length);
        for(int i=0;i<groups.Length;i++)
        {
            Equal(groups[i].Required("key").Int32Value(),ownGroups[i].TrackId);
            Equal(groups[i].Required("ranges").ArrayItems().Select(r=>(r.ArrayItem(0).Int32Value(),r.ArrayItem(1).Int32Value())),ownGroups[i].Ranges);
        }
        var proposals=backendResult.Segments;
        var want=root.Required("filterProposals").ArrayItems().ToArray();Equal(expectedProposals,want.Length);Equal(want.Length,proposals.Count);
        for(int i=0;i<want.Length;i++)
        {
            var w=want[i];var a=proposals[i];Equal(w.Required("id").Int32Value(),a.Proposal.Id);Equal(w.Required("category").StringValue(),a.Category);
            Equal(w.Required("isAsteroid").BooleanValue(),a.IsAsteroid);Equal(w.Required("isLowScore").BooleanValue(),a.IsLowScore);
            var positions=w.Required("positions").ArrayItems().ToArray();Equal(positions.Length,a.Proposal.Positions.Count);
            for(int j=0;j<positions.Length;j++)
            {
                var p=a.Proposal.Positions[j];var e=positions[j];Equal(e.Required("frame").Int32Value(),p.FrameIndex);Equal(e.Required("weight").SingleValue(),p.Weight);
                var stored=e.Required("storedView").ArrayItems().ToArray();Equal(stored[0].Int32Value(),p.StoredRenderView!.Int32Field0);
                for(int k=0;k<7;k++)True(Math.Abs(stored[k+1].SingleValue()-p.StoredRenderView.FloatFields1To7[k])<1e-6,$"Proposal{i} position{j} axis{k}");
            }
        }
    }
    private static void LongRecordingMatchesWholeOriginalSectionAssembly(string directory)
    {
        const int count=7201;
        var native=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-whole-long-section-recycling-native.json")));
        Equal(0,native.Required("status").Int32Value());
        All(native.Required("fovDomains").ArrayItems(),d=>True(d.Required("defined").BooleanValue()));
        Equal(count,native.Required("inputModelRows").ArrayCount());
        var front=new ApeiFrontEndResult {VideoInfo=new VideoInfo {VideoFps=2,SampleFps=2,TotalFrameCount=count},ResultMap=new ApeiResultMap {ModelVersion="anoMWzVUY5zYCUNVXNm.ins"}};
        foreach(var row in native.Required("inputModelRows").ArrayItems())
        {
            var model=new ApeiModelResult {Labels=row.Required("labels").Int32Value(),Scores=row.Required("score").DoubleValue(),ViewScores=row.Required("viewScore").DoubleValue()};
            model.Sfovs.Add(row.Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()));model.Attrs.Add(row.Required("attrs").ArrayItems().Select(v=>v.DoubleValue()));
            var entry=new ApeiResultEntry {Key=row.Required("key").Int32Value()};entry.Value.Add(model);front.ResultMap.Entries.Add(entry);
        }
        var result=MobileApeiOneShotSectionPipeline.Build(front,8,2,"",0);
        CompareViews(native.Required("output"),result.Views);
        var expectedGroups=native.Required("groups").ArrayItems().OrderBy(g=>g.Required("key").Int32Value()).ToArray();
        Equal(expectedGroups.Length,result.Groups.Length);
        for(int i=0;i<expectedGroups.Length;i++)
        {
            Equal(expectedGroups[i].Required("key").Int32Value(),result.Groups[i].TrackId);
            Equal(expectedGroups[i].Required("ranges").ArrayItems().Select(r=>(r.ArrayItem(0).Int32Value(),r.ArrayItem(1).Int32Value())),result.Groups[i].Ranges);
        }
        Equal(2,result.Sections.Length);Equal(3600,result.Sections[1].StartFrame);
        NotEmpty(result.Views);All(result.Views.SelectMany(a=>a.Tracks).SelectMany(t=>t.Views),v=>All(v.Geometry,g=>True(double.IsFinite(g))));
        Equal(count,front.ResultMap.Entries.Count);Equal(3600,front.ResultMap.Entries[3600].Key);
        var views=new JArray(result.Views.Select(a=>new JObject { ["aspect"]=a.Aspect,["tracks"]=new JArray(a.Tracks.Select(t=>new JObject {["id"]=t.Id,["views"]=new JArray(t.Views.Select(v=>new JObject {["frame"]=v.FrameIndex,["geometry"]=new JArray(v.Geometry),["weight"]=v.Weight,["asteroid"]=v.IsAsteroid,["attributeIndices"]=new JArray(v.AttributeIndices),["attributeValues"]=new JArray(v.AttributeValues)}))}))}));
        var report=new JObject {["stage"]="Own long section compared with whole original root7201: all captured fields, geometry1e-10 and interval groups",["output"]=views,["groups"]=new JArray(result.Groups.Select(g=>new JObject {["key"]=g.TrackId,["ranges"]=new JArray(g.Ranges.Select(r=>new JArray(r.First,r.Last)))}))};
        string file=Path.GetFullPath(Path.Combine(directory,"../../work/apei-independent-audit/own-long-section-smoke-20261121.json"));Directory.CreateDirectory(Path.GetDirectoryName(file)!);File.WriteAllText(file,report.ToString(Newtonsoft.Json.Formatting.None));
    }
    private static void CompareViews(JToken expected,MobileApeiOneShotAspectViews[] actual)
    {
        Equal(expected.ArrayCount(),actual.Length);
        for(int a=0;a<actual.Length;a++)
        {
            var e=expected.ArrayItem(a);Equal(e.Required("aspect").Int32Value(),actual[a].Aspect);Equal(e.Required("tracks").ArrayCount(),actual[a].Tracks.Length);
            for(int t=0;t<actual[a].Tracks.Length;t++)
            {
                var et=e.Required("tracks").ArrayItem(t);var at=actual[a].Tracks[t];Equal(et.Required("id").Int32Value(),at.Id);var vs=et.Required("views").ArrayItems().ToArray();Equal(vs.Length,at.Views.Length);
                for(int i=0;i<vs.Length;i++)
                {
                    var v=vs[i];var av=at.Views[i];Equal(v.Required("frame").Int32Value(),av.FrameIndex);Equal(v.Required("weight").DoubleValue(),av.Weight);Equal(v.Required("asteroid").BooleanValue(),av.IsAsteroid);
                    Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),av.AttributeIndices);Equal(v.Required("attributeValues").ArrayItems().Select(x=>x.DoubleValue()),av.AttributeValues);
                    var geometry=v.Required("geometry").ArrayItems().Select(x=>x.DoubleValue()).ToArray();for(int k=0;k<6;k++)True(Math.Abs(geometry[k]-av.Geometry[k])<1e-10,$"Track{at.Id} view{i} axis{k} expected{geometry[k]:R} actual{av.Geometry[k]:R}");
                }
            }
        }
    }
}

internal static class NativeP0ApeiSeekChunkSmoothingTests
{
    internal static void Run(string directory)
    {
        WholeSeekSmoothingMatchesAll32OriginalCallsAndRetainsCallerState(directory);
    }

    private static void WholeSeekSmoothingMatchesAll32OriginalCallsAndRetainsCallerState(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-smooth-seek-chunk-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var before=row.Required("before");var proxy=new JObject {["eulerBefore"]=before.Required("eulerBytes").DeepClone(),["fovBefore"]=before.Required("fovBytes").DeepClone()};
            var trackRow=new JObject {["id"]=0,["views"]=before.Required("views").DeepClone()};
            var input=ReadTracks(new JArray(trackRow))[0];var p=Parameters(proxy,"Before");
            var actual=MobileApeiTrajectorySmoothing.Smooth(input,p.Fov,p.Euler.Core,!before.Required("portrait").BooleanValue());
            Compare(row.Required("output"),actual);Compare(before.Required("views"),input.ToArray());
            Equal(before.Required("eulerBytes").StringValue(),row.Required("eulerAfter").StringValue());Equal(before.Required("fovBytes").StringValue(),row.Required("fovAfter").StringValue());
            Equal(before.Required("portrait").BooleanValue(),row.Required("portraitAfter").BooleanValue());
            foreach(var d in row.Required("fovDomains").ArrayItems())True(d.Required("defined").BooleanValue());count++;
        }
        Equal(32,count);
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static Dictionary<int,IReadOnlyList<MobileApeiSmoothView>> ReadTracks(JToken rows)=>rows.ArrayItems().ToDictionary(r=>r.Required("id").Int32Value(),
        r=>(IReadOnlyList<MobileApeiSmoothView>)r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray());
}

internal static class NativeP0ApeiChunkConnectionTests
{
    internal static void Run(string directory)
    {
        WholeChunkJoinMatchesOriginalGeometryMetadataAndRenumbering(directory);
    }

    private static void WholeChunkJoinMatchesOriginalGeometryMetadataAndRenumbering(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-connect-chunks-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var b=row.Required("before");var input=ReadTracks(b.Required("tracks"));var p=Parameters(new JObject {["eulerBefore"]=b.Required("eulerBytes").DeepClone(),["fovBefore"]=b.Required("fovBytes").DeepClone()},"Before");
            var actual=MobileApeiChunkConnector.Connect(input,p,b.Required("portrait").BooleanValue(),b.Required("buffer").Int32Value());
            foreach(var d in row.Required("fovDomains").ArrayItems())True(d.Required("defined").BooleanValue());
            Check(row.Required("output"),actual.Tracks);Check(row.Required("inputAfter"),actual.RenumberedInput);Check(b.Required("tracks"),input);count++;
        }
        Equal(16,count);
    }
    private static void Check(JToken rows,MobileApeiSmoothTrack[] actual)
    {
        Equal(rows.ArrayCount(),actual.Length);
        for(int i=0;i<actual.Length;i++){Equal(rows.ArrayItem(i).Required("id").Int32Value(),actual[i].Id);Compare(rows.ArrayItem(i).Required("views"),actual[i].Views);}
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static MobileApeiSmoothTrack[] ReadTracks(JToken rows)=>rows.ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray())).ToArray();
}

internal static class NativeP0ApeiSectionFinalizerTests
{
    internal static void Run(string directory)
    {
        WholeOriginalFinalizerMatches16CallsIncludingExtraWideAspects(directory);
    }

    private static void WholeOriginalFinalizerMatches16CallsIncludingExtraWideAspects(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-section-finalize-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var b=row.Required("before");var input=ReadTracks(b.Required("tracks"));
            foreach(var d in row.Required("fovDomains").ArrayItems())True(d.Required("defined").BooleanValue());
            var actual=MobileApeiSectionFinalizer.Finalize(input,row.Required("aspect").Int32Value(),b.Required("buffer").Int32Value(),"",true,0);
            Compare(row.Required("output"),actual);count++;
        }
        Equal(16,count);
    }
    private static MobileApeiOneShotAspectViews[] ReadOutput(JToken rows)=>rows.ArrayItems().Select(a=>new MobileApeiOneShotAspectViews(a.Required("aspect").Int32Value(),a.Required("tracks").ArrayItems().Select(t=>new MobileApeiOneShotViewTrack(t.Required("id").Int32Value(),t.Required("views").ArrayItems().Select(v=>new MobileApeiOneShotView(v.Required("frame").Int32Value(),v.Required("geometry").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("asteroid").BooleanValue(),v.Required("weight").DoubleValue(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),(float)v.Required("confidence").DoubleValue(),v.Required("detectionIndex").Int32Value(),v.Required("attributeValues").ArrayItems().Select(x=>x.DoubleValue()).ToArray())).ToArray())).ToArray())).ToArray();
    private static void Compare(JToken expected,MobileApeiOneShotAspectViews[] actual)
    {
        var want=ReadOutput(expected);Equal(want.Length,actual.Length);
        for(int a=0;a<want.Length;a++)
        {
            Equal(want[a].Aspect,actual[a].Aspect);Equal(want[a].Tracks.Length,actual[a].Tracks.Length);
            for(int t=0;t<want[a].Tracks.Length;t++)
            {
                var e=want[a].Tracks[t];var g=actual[a].Tracks[t];Equal(e.Id,g.Id);Equal(e.Views.Length,g.Views.Length);
                for(int i=0;i<e.Views.Length;i++)
                {
                    var v=e.Views[i];var w=g.Views[i];for(int axis=0;axis<6;axis++)True(Math.Abs(v.Geometry[axis]-w.Geometry[axis])<1e-10,$"Section view{i} axis{axis}");Equal(v.AttributeIndices,w.AttributeIndices);Equal(v.AttributeValues,w.AttributeValues);
                    Equal(v with {Geometry=w.Geometry,AttributeIndices=w.AttributeIndices,AttributeValues=w.AttributeValues},w);
                }
            }
        }
    }
    private static MobileApeiSmoothTrack[] ReadTracks(JToken rows)=>rows.ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray())).ToArray();
}

internal static class NativeP0ApeiSectionAccumulatorTests
{
    internal static void Run(string directory)
    {
        WholeRawAppendMatches32OriginalCallsIncludingDuplicatesAndMissingAspects(directory);
    }

    private static void WholeRawAppendMatches32OriginalCallsIncludingDuplicatesAndMissingAspects(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-section-append-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var tracks=ReadTracks(row.Required("input"));var map=new Dictionary<int,IReadOnlyList<MobileApeiSmoothTrack>> {[row.Required("storedAspect").Int32Value()]=tracks};
            var actual=MobileApeiSectionAccumulator.Append(new([],[]),map,row.Required("requestedAspect").Int32Value());
            Check(row.Required("zero"),actual.Zero);Check(row.Required("secondary"),actual.Secondary);Check(row.Required("input"),tracks);count++;
        }
        Equal(32,count);
    }
    private static void Check(JToken rows,MobileApeiSmoothTrack[] actual)
    {
        Equal(rows.ArrayCount(),actual.Length);
        for(int i=0;i<actual.Length;i++){Equal(rows.ArrayItem(i).Required("id").Int32Value(),actual[i].Id);Compare(rows.ArrayItem(i).Required("views"),actual[i].Views);}
    }
    private static void Compare(JToken expected,MobileApeiSmoothView[] actual)
    {
        var rows=expected.ArrayItems().ToArray();Equal(rows.Length,actual.Length);
        for(int i=0;i<rows.Length;i++)
        {
            var f=rows[i].Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray();
            for(int j=0;j<6;j++)if(j is 0 or 1 or 5)True(Math.Abs(f[j]-actual[i].Sfovs[j])<1e-10,$"Whole trajectory view{i} axis{j} expected{f[j]:R} actual{actual[i].Sfovs[j]:R}");else Equal(f[j],actual[i].Sfovs[j]);
            View(rows[i],actual[i]);
        }
    }
    private static MobileApeiSmoothingParameters Parameters(JToken row,string suffix)
    {
        var e=Convert.FromHexString(row.Required("euler"+suffix).StringValue() ?? throw new InvalidDataException());var f=Convert.FromHexString(row.Required("fov"+suffix).StringValue() ?? throw new InvalidDataException());
        var core=new MobileApeiEulerConfiguration(BitConverter.ToInt32(e,0),BitConverter.ToInt32(e,32),BitConverter.ToInt32(e,36),BitConverter.ToDouble(e,40),e[48]!=0,BitConverter.ToInt32(e,96),BitConverter.ToDouble(e,120),BitConverter.ToDouble(e,128),BitConverter.ToDouble(e,136),e[144]!=0);
        var ep=new MobileApeiEulerParameters(core,InlineString(e,8),BitConverter.ToInt32(e,56),BitConverter.ToInt32(e,60),BitConverter.ToInt32(e,64),BitConverter.ToInt32(e,68),BitConverter.ToInt32(e,72),BitConverter.ToDouble(e,80),BitConverter.ToInt32(e,88),BitConverter.ToInt32(e,92),BitConverter.ToInt32(e,100),BitConverter.ToInt32(e,104),BitConverter.ToInt32(e,108),BitConverter.ToInt32(e,112),BitConverter.ToInt32(e,116));
        var fp=new MobileApeiFovConfiguration(BitConverter.ToInt32(f,0),BitConverter.ToInt32(f,32),BitConverter.ToInt32(f,36),BitConverter.ToDouble(f,40),BitConverter.ToDouble(f,48),BitConverter.ToDouble(f,56),BitConverter.ToDouble(f,64),f[72]!=0);
        return new(ep,fp,InlineString(f,8));
    }
    private static string InlineString(byte[] bytes,int offset)
    {
        Equal(0,bytes[offset]&1);return System.Text.Encoding.UTF8.GetString(bytes,offset+1,bytes[offset]>>1);
    }
    private static void View(JToken v,MobileApeiSmoothView a)
    {
        Equal(v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()),a.AttributeIndices);
        Equal(v.Required("score").DoubleValue(),a.Score);Equal(v.Required("viewScore").DoubleValue(),a.ViewScore);Equal(v.Required("nativeValue64").DoubleValue(),a.NativeValue64);
        Equal(v.Required("asteroid").BooleanValue(),a.IsAsteroid);Equal(v.Required("nativeFlag73").BooleanValue(),a.NativeFlag73);Equal(v.Required("detectionIndex").Int32Value(),a.DetectionIndex);
        Equal(v.Required("frame").Int32Value(),a.FrameIndex);Equal(v.Required("nativeAuxiliary").Int32Value(),a.NativeAuxiliary);Equal(v.Required("nativeLabel").StringValue(),a.NativeLabel);
        Equal(v.Required("nativeTag").Int32Value(),a.NativeTag);Equal(v.Required("trackId").Int32Value(),a.TrackId);Equal(v.Required("kind").Int32Value(),a.Kind);
    }
    private static MobileApeiSmoothTrack[] ReadTracks(JToken rows)=>rows.ArrayItems().Select(r=>new MobileApeiSmoothTrack(r.Required("id").Int32Value(),r.Required("views").ArrayItems().Select(v=>new MobileApeiSmoothView(
            v.Required("sfovs").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),v.Required("score").DoubleValue(),v.Required("viewScore").DoubleValue(),
            v.Required("nativeValue64").DoubleValue(),v.Required("asteroid").BooleanValue(),v.Required("nativeFlag73").BooleanValue(),v.Required("detectionIndex").Int32Value(),
            v.Required("frame").Int32Value(),v.Required("nativeAuxiliary").Int32Value(),v.Required("nativeLabel").StringValue()!,v.Required("nativeTag").Int32Value(),v.Required("trackId").Int32Value(),v.Required("kind").Int32Value())).ToArray())).ToArray();
}

internal static class NativeP0ApeiOneShotProtobufTests
{
    internal static void Run(string directory)
    {
        OwnWireBytesMatch16OriginalNativeConversionsAndSerializations(directory);
    }

    private static void OwnWireBytesMatch16OriginalNativeConversionsAndSerializations(string directory)
    {
        var root=StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"apei-oneshot-protobuf-native.json")));int count=0;
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var input=ReadOutput(row.Required("input"));var expected=Convert.FromBase64String(row.Required("protobufBase64").StringValue()!);
            var actual=MobileApeiOneShotResultCodec.Create(input,row.Required("frontPath").StringValue()!);
            Equal(MobileApeiOneShotResultCodec.Parse(expected),actual);
            Equal(expected,MobileApeiOneShotResultCodec.Serialize(actual));count++;
        }
        Equal(16,count);
    }
    private static MobileApeiOneShotAspectViews[] ReadOutput(JToken rows)=>rows.ArrayItems().Select(a=>new MobileApeiOneShotAspectViews(a.Required("aspect").Int32Value(),a.Required("tracks").ArrayItems().Select(t=>new MobileApeiOneShotViewTrack(t.Required("id").Int32Value(),t.Required("views").ArrayItems().Select(v=>new MobileApeiOneShotView(v.Required("frame").Int32Value(),v.Required("geometry").ArrayItems().Select(x=>x.DoubleValue()).ToArray(),v.Required("asteroid").BooleanValue(),v.Required("weight").DoubleValue(),v.Required("attributeIndices").ArrayItems().Select(x=>x.Int32Value()).ToArray(),(float)v.Required("confidence").DoubleValue(),v.Required("detectionIndex").Int32Value(),v.Required("attributeValues").ArrayItems().Select(x=>x.DoubleValue()).ToArray())).ToArray())).ToArray())).ToArray();

}

internal static class NativeP0PanoApeiFrontendContractTests
{
    internal static void Run(string directory)
    {
        PanoSamplingMatchesOriginalIngressGatesIncludingOddFrameRates(directory);
        PanoMetadataMatchesOriginalFloatArgumentsAndSaveApeiArithmetic(directory);
        FrontendBuilderMatchesWholeOriginal2347SerializerBytes(directory);
        VerifiedCacheAdaptationPreservesEveryModelEntryAndRejectsDifferentInputs(directory);
    }

    private static void PanoSamplingMatchesOriginalIngressGatesIncludingOddFrameRates(string directory)
    {
        foreach(var row in Read(directory,"pano-highlight-feed-gates-native.json").Required("rows").ArrayItems())
        {
            if(!row.Required("apeiEnabled").BooleanValue())continue;
            double fps=row.Required("fps").DoubleValue();int count=row.Required("frameCount").Int32Value();
            var sampling=MobileApeiAnalysisSampling.Create(TimeSpan.FromSeconds(count/fps),fps,MobileApeiFrontendRoute.PanoHighlight2347);
            Equal(row.Required("apeiFrames").ArrayItems().Select(v=>v.Int32Value()),sampling.FrameIndices);
        }
    }

    private static void PanoMetadataMatchesOriginalFloatArgumentsAndSaveApeiArithmetic(string directory)
    {
        foreach(var row in Read(directory,"pano-highlight-save-metadata-native.json").Required("rows").ArrayItems())
        {
            var info=MobilePanoApeiFrontendContract.VideoInfo(row.Required("durationSeconds").DoubleValue(),row.Required("fps").DoubleValue());
            Equal(row.Required("totalFrames").Int32Value(),info.TotalFrameCount);
            Equal(row.Required("videoFps").Int32Value(),info.VideoFps);
            Equal(row.Required("sampleFps").Int32Value(),info.SampleFps);
        }
    }

    private static void FrontendBuilderMatchesWholeOriginal2347SerializerBytes(string directory)
    {
        var root=Read(directory,"pano-front-protobuf-native.json");
        var inputs=root.Required("inputModelRows").ArrayItems().GroupBy(r=>r.Required("key").Int32Value())
            .ToDictionary(g=>g.Key,g=>(IReadOnlyList<MobileApeiModelOutput>)g.Select(r=>new MobileApeiModelOutput(
                r.Required("labels").Int32Value(),r.Required("score").DoubleValue(),r.Required("viewScore").DoubleValue(),
                r.Required("attrs").ArrayItems().Select(v=>v.DoubleValue()).ToArray(),r.Required("sfovs").ArrayItems().Select(v=>v.DoubleValue()).ToArray())).ToArray());
        foreach(var row in root.Required("rows").ArrayItems())
        {
            var info=row.Required("videoInfo");
            var actual=MobileApeiFrontendResultBuilder.Build(inputs,new(info.Required("totalFrames").Int32Value(),info.Required("videoFps").Int32Value(),info.Required("sampleFps").Int32Value()),
                row.Required("modelVersion").StringValue()!,row.Required("isFromCamera").BooleanValue());
            byte[] bytes=Convert.FromBase64String(row.Required("protobufBase64").StringValue()!);
            Equal(bytes,MobileApeiFrontendResultCodec.Serialize(actual));
        }
    }

    private static void VerifiedCacheAdaptationPreservesEveryModelEntryAndRejectsDifferentInputs(string directory)
    {
        const string model="actual-model.ins";
        var oldSampling=MobileApeiAnalysisSampling.Create(TimeSpan.FromSeconds(6),30);
        var current=MobilePanoApeiFrontendContract.Sampling(oldSampling.Duration,30);
        var inputs=oldSampling.FrameIndices.ToDictionary(i=>i,i=>(IReadOnlyList<MobileApeiModelOutput>)new[]{new MobileApeiModelOutput(0,.9,70,[.9,0,0,0,0,0,0,0],[i*.15,0,40,70,.7,-4])});
        var old=MobileApeiFrontendResultBuilder.Build(inputs,oldSampling.VideoInfo,model,false);
        byte[] before=MobileApeiFrontendResultCodec.Serialize(old);
        var adapted=MobilePanoApeiFrontendContract.AdaptVerifiedLegacyCache(old,oldSampling,current,model);
        True(adapted is not null);False(ReferenceEquals(old,adapted));True(current.IsComplete(adapted!,model));
        Equal(string.Empty,adapted!.ResultMap.ModelVersion);Equal(0,adapted.ResultMap.ComeFrom);
        Equal(old.ResultMap.Entries.Select(e=>Convert.ToHexString(e.ToByteArray())),adapted.ResultMap.Entries.Select(e=>Convert.ToHexString(e.ToByteArray())));
        Equal(before,MobileApeiFrontendResultCodec.Serialize(old));
        True(MobilePanoApeiFrontendContract.AdaptVerifiedLegacyCache(old,oldSampling,current,"different-model.ins") is null);
        var odd=MobileApeiAnalysisSampling.Create(TimeSpan.FromSeconds(6),25);
        True(MobilePanoApeiFrontendContract.AdaptVerifiedLegacyCache(old,oldSampling,MobilePanoApeiFrontendContract.Sampling(odd.Duration,25),model) is null);
        var partial=old.Clone();partial.ResultMap.Entries.RemoveAt(0);
        True(MobilePanoApeiFrontendContract.AdaptVerifiedLegacyCache(partial,oldSampling,current,model) is null);
    }

    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,name)));
}

internal static class NativeP0MainWholePreprocessTests
{
    internal static void Run(string directory)
    {
        MatchesWholeOriginalMainColorConversionAndNormalization(directory);
    }

    private static void MatchesWholeOriginalMainColorConversionAndNormalization(string directory)
    {
        // Original DataProcess::PreProcess, including real OpenCV BGR->RGB,
        // followed by GeneralModelPreprocess. The second fixture uses the actual
        // 2.35.5 ObserverFull shared task15/factory profile and saved phone PNG0.
        // These are preprocessing controls; no phone inference tensor capture.
        foreach (string prefix in new[] { "main-dataprocess-whole-native", "main-dataprocess-phone014-frame0-2355-shared-native" })
        {
            byte[] rgb = Read(directory,prefix + "-1280x640-rgb-20261121.bin.gz");
            byte[] expected = Read(directory,prefix + "-1280x640-f32-20261121.bin.gz");
            Equal(1280 * 640 * 3, rgb.Length);
            Equal(1280 * 640 * 3 * sizeof(float), expected.Length);
            float[] actual = MobilePanoMainTensorPreprocessor.FromRgb24(rgb, 1280, 640);
            True(System.Runtime.InteropServices.MemoryMarshal.AsBytes(actual.AsSpan()).SequenceEqual(expected),
                "MAIN tensor differs from the whole original task30 preprocessing result: " + prefix);
        }
    }

    private static byte[] Read(string directory,string name)
    {
        using var file = File.OpenRead(Path.Combine(directory,name));
        using var gzip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return output.ToArray();
    }
}

internal static class NativeP0MainCombinedGateTests
{
    internal static void Run(string directory)
    {
        ObserverFramesMatchOriginalCombinedHighlightAndFrontGates(directory);
        LegacyFrameReuseRequiresTheEntireOriginalObserverSequence(directory);
    }

    private static void ObserverFramesMatchOriginalCombinedHighlightAndFrontGates(string directory)
    {
        var document=Read(directory,"pano-main-combined-caller-gates-native-20261121.json");
        int checkedCases=0;
        foreach(var row in document.Required("rows").ArrayItems())
        {
            var sampling=new MobilePanoMainSampling(row.Required("sourceFps").DoubleValue());
            int frames=row.Required("frameCount").Int32Value();
            bool apei=row.Required("apeiEnabled").BooleanValue();
            Equal(row.Required("configIntegerFps").Int32Value(),sampling.ConfigFramesPerSecond);
            Equal(row.Required("sourceIndices").ArrayItems().Select(v=>v.Int32Value()),
                Enumerable.Range(0,frames).Where(i=>sampling.NeedsSourceFrame(i,true,apei)));
            Equal(row.Required("observerIndices").ArrayItems().Select(v=>v.Int32Value()),
                sampling.EditorSourceIndices(frames,apei));
            Equal(row.Required("apeiIndices").ArrayItems().Select(v=>v.Int32Value()),
                Enumerable.Range(0,frames).Where(i=>apei&&sampling.NeedsSourceFrame(i,true,apei)&&sampling.FeedsApei(i)));
            checkedCases++;
        }
        Equal(34,checkedCases);
    }

    private static void LegacyFrameReuseRequiresTheEntireOriginalObserverSequence(string directory)
    {
        var document=Read(directory,"pano-main-combined-caller-gates-native-20261121.json");
        int reused=0,rejected=0;
        foreach(var row in document.Required("rows").ArrayItems())
        {
            double fps=row.Required("sourceFps").DoubleValue();
            int frameCount=row.Required("frameCount").Int32Value();
            int[] legacyIndices=new MobilePanoMainFrontTiming(fps).SourceIndices(frameCount);
            int[] nativeIndices=row.Required("observerIndices").ArrayItems().Select(v=>v.Int32Value()).ToArray();
            var cached=new MobilePanoMainAnalysisRunResult(2,MobilePanoMainAnalysisService.PipelineId,"old","recipe",true,
                fps,frameCount/fps,frameCount,legacyIndices.Length,legacyIndices.Length/5,legacyIndices.Length%5,[],[],[],[],"old.json",true);
            bool expected=legacyIndices.Length>0&&legacyIndices.SequenceEqual(nativeIndices);
            bool actual=MobilePanoMainPanoCacheReuse.HasIdenticalObserverFrames(cached,row.Required("apeiEnabled").BooleanValue());
            Equal(expected,actual);
            False(MobilePanoMainPanoCacheReuse.HasIdenticalObserverFrames(cached with{FullRecordingAnalysisCompleted=false},true));
            False(MobilePanoMainPanoCacheReuse.HasIdenticalObserverFrames(cached with{ProcessedSamples=cached.ProcessedSamples+1},true));
            False(MobilePanoMainPanoCacheReuse.HasIdenticalObserverFrames(cached with{CompletedWindows=cached.CompletedWindows+1},true));
            if(actual)reused++;else rejected++;
        }
        True(reused>0&&rejected>0);
    }

    private static JToken Read(string directory,string name)=>StrictJson.Parse(File.ReadAllText(Path.Combine(directory,name)));
}
