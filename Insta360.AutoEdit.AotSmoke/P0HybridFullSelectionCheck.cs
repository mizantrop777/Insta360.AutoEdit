using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Apei;

using static P0TrackNativeAssertions;

internal static class P0HybridFullSelectionCheck
{
    internal static int Run(string directory)
    {
        CurrentSelectionPreprocessingMatchesObservedOriginalCaller(directory);
        RestoredTypedCacheMatchesOriginalSignedOffsetsAndPreservesScoreDomain(directory);
        FullSelectionCacheMatchesOriginalTypedSerializer(directory);
        Console.WriteLine("PASS actual NativeAOT full APEI selection: 599 SectionViews / 1797 ratio views / 15 source-offset / current FrameGraph caller + 24 preprocessing controls; original decoder compatibility.");
        return 0;
    }

    private static void CurrentSelectionPreprocessingMatchesObservedOriginalCaller(string directory)
    {
        var fixture = StrictJson.Parse(File.ReadAllText(Path.Combine(directory, "hybrid-selection-framegraph-native-20261122.json")));
        var stages = fixture.Required("graphObservations").ArrayItems().ToArray();
        var arguments = stages[0].Required("arguments");
        False(arguments.Required("moreTracks").BooleanValue());
        var actual = MobileApeiFrameGraphPreprocessor.Prepare(Read(stages[0].Required("tracks")),
            new(arguments.Required("videoFps").DoubleValue(), arguments.Required("finalFrame").Int32Value(),
                arguments.Required("portrait").BooleanValue(), arguments.Required("moreTracks").BooleanValue(),
                ShortVideoSeconds: arguments.Required("shortVideoSeconds").Int32Value()));
        var expected = Read(stages[2].Required("tracks"));
        CompareTracks(expected, actual);

        var matrix = StrictJson.Parse(File.ReadAllText(Path.Combine(directory, "hybrid-framegraph-preprocess-matrix-native-20261122.json")));
        int count = 0;
        foreach (var row in matrix.Required("rows").ArrayItems())
        {
            var prepared = MobileApeiFrameGraphPreprocessor.Prepare(Read(row.Required("tracks")),
                new(row.Required("videoFps").DoubleValue(), row.Required("finalFrame").Int32Value(),
                    row.Required("portrait").BooleanValue(), row.Required("moreTracks").BooleanValue()));
            CompareTracks(Read(row.Required("output")), prepared);
            count++;
        }
        Equal(24, count);

        var selectionStages = StrictJson.Parse(File.ReadAllText(Path.Combine(directory, "hybrid-selection-section-stages-native-20261122.json"))).Required("sectionObservations").ArrayItems().ToArray();
        var raw = Read(stages[0].Required("tracks")).ToDictionary(t => t.Id, t => t.Views.Select(v => v.ViewScore).ToArray());
        var selected = MobileApeiSectionSelection.Select(Read(stages[2].Required("tracks")), raw,
            new(arguments.Required("videoFps").DoubleValue(), arguments.Required("finalFrame").Int32Value(),
                SampleFps: selectionStages[0].Required("sampleFps").Int32Value(),
                SplitWindowSeconds: selectionStages[0].Required("windowSeconds").Int32Value()));
        var expectedGroups = selectionStages[1].Required("groups").ArrayItems().ToArray();
        Equal(expectedGroups.Length, selected.Length);
        for (int g = 0; g < selected.Length; g++)
        {
            var expectedSections = expectedGroups[g].ArrayItems().ToArray();
            Equal(expectedSections.Length, selected[g].Length);
            for (int i = 0; i < selected[g].Length; i++)
            {
                var e = expectedSections[i]; var a = selected[g][i];
                Equal(e.Required("trackId").Int32Value(), a.TrackId);
                Equal(e.Required("score").DoubleValue(), a.Score);
                Equal(e.Required("relativeScore").DoubleValue(), a.RelativeScore);
                Equal(e.Required("frameFields").ArrayItems().Select(v => v.Int32Value()),
                    new[] { a.StartSample, a.EndSample, a.StartFrame, a.EndFrame });
                Equal(e.Required("scores").ArrayItems().Select(v => v.Required("frame").Int32Value()), a.ViewScores.Keys);
                Equal(e.Required("scores").ArrayItems().Select(v => v.Required("score").DoubleValue()), a.ViewScores.Values);
            }
        }

        static void CompareTracks(MobileApeiSotTrack[] expected, MobileApeiSotTrack[] actual)
        {
            Equal(expected.Length, actual.Length);
            for (int t = 0; t < expected.Length; t++)
            {
                Equal(expected[t].Id, actual[t].Id);
                Equal(expected[t].Views.Length, actual[t].Views.Length);
                for (int i = 0; i < expected[t].Views.Length; i++)
                {
                    var e = expected[t].Views[i]; var a = actual[t].Views[i];
                    Equal(e.FrameIndex, a.FrameIndex);
                    Equal(e.TrackId, a.TrackId);
                    Equal(e.DetectionIndex, a.DetectionIndex);
                    Equal(e.Kind, a.Kind);
                    Equal(e.Score, a.Score);
                    Equal(e.ViewScore, a.ViewScore);
                    Equal(e.IsAsteroid, a.IsAsteroid);
                    Equal(e.NativeTag, a.NativeTag);
                    Equal(e.NativeLabel, a.NativeLabel);
                    Equal(e.NativeAuxiliary, a.NativeAuxiliary);
                    Equal(e.AttributeIndices, a.AttributeIndices);
                    Equal(e.Sfovs.Select(BitConverter.DoubleToInt64Bits), a.Sfovs.Select(BitConverter.DoubleToInt64Bits));
                }
            }
        }

        static MobileApeiSotTrack[] Read(Newtonsoft.Json.Linq.JToken tracks) => tracks.ArrayItems().Select(t =>
            new MobileApeiSotTrack(t.Required("id").Int32Value(), t.Required("views").ArrayItems().Select(v =>
                new MobileApeiSotView(v.Required("frame").Int32Value(), v.Required("trackId").Int32Value(),
                    v.Required("detectionIndex").Int32Value(), v.Required("kind").Int32Value(),
                    v.Required("score").DoubleValue(), v.Required("viewScore").DoubleValue(),
                    v.Required("asteroid").BooleanValue(), v.Required("sfovs").ArrayItems().Select(n => n.DoubleValue()).ToArray(),
                    v.Required("attributeIndices").ArrayItems().Select(n => n.Int32Value()).ToArray(), [],
                    v.Required("nativeTag").Int32Value(), v.Required("nativeLabel").StringValue() ?? throw new InvalidDataException("Missing native label."),
                    v.Required("nativeAuxiliary").Int32Value())).ToArray())).ToArray();
    }

    private static void RestoredTypedCacheMatchesOriginalSignedOffsetsAndPreservesScoreDomain(string directory)
    {
        string folder = directory;
        var input = MobileApeiSelectionCodec.Parse(File.ReadAllBytes(Path.Combine(folder,
            "hybrid-selection-restore-input-20261121.pb")));
        var fixture = StrictJson.Parse(File.ReadAllText(Path.Combine(folder,
            "hybrid-selection-restore-native-20261121.json")));
        int count = 0;
        foreach (var row in fixture.Required("rows").ArrayItems())
        {
            var source = input.Clone();
            source.Sections[0].StMoveFrame = -1;
            source.Sections[0].EdMoveFrame = 17;
            source.Sections[0].MoveType = (Insta360.AutoEdit.MobileCompat.ApeiProtobuf.MoveType)row.Required("moveType").Int32Value();
            var original = source.Clone();
            var actual = MobileApei2347SelectionFrameRestorer.Restore(source, row.Required("offset").Int32Value());
            Equal(original, source);
            var expected = row.Required("after")[0]!;
            var section = actual.Sections.Single();
            Equal(expected.Required("start").Int32Value(), section.StFrame);
            Equal(expected.Required("end").Int32Value(), section.EdFrame);
            Equal(expected.Required("startMove").Int32Value(), section.StMoveFrame);
            Equal(expected.Required("endMove").Int32Value(), section.EdMoveFrame);
            Equal(expected.Required("views").ArrayItems().Select(v => v.Required("frame").Int32Value()), section.ViewList.Keys);
            foreach (var expectedView in expected.Required("views").ArrayItems())
            {
                var view = section.ViewList[expectedView.Required("frame").Int32Value()];
                Equal(expectedView.Required("viewScore").DoubleValue(), view.ViewScore);
                Equal(expectedView.Required("confidence").DoubleValue(), view.Confidence);
                foreach (var ratio in expectedView.Required("ratioViews").ArrayItems())
                {
                    var actualRatio = view.RatioViews[ratio.Required("aspect").Int32Value()];
                    Equal(ratio.Required("frame").Int32Value(), actualRatio.FrameId);
                    Equal(ratio.Required("geometry").ArrayItems().Select(v => BitConverter.DoubleToInt64Bits(v.DoubleValue())), actualRatio.Data.Select(BitConverter.DoubleToInt64Bits));
                }
            }
            // Undo only the fields demonstrated to change, then compare the
            // entire message to catch unintended changes to metadata/scores.
            var preserved = actual.Clone();
            preserved.Sections[0].StFrame = original.Sections[0].StFrame;
            preserved.Sections[0].EdFrame = original.Sections[0].EdFrame;
            preserved.Sections[0].StMoveFrame = original.Sections[0].StMoveFrame;
            preserved.Sections[0].EdMoveFrame = original.Sections[0].EdMoveFrame;
            preserved.Sections[0].ViewList.Clear();
            preserved.Sections[0].ViewList.Add(original.Sections[0].ViewList);
            Equal(original, preserved);
            count++;
        }
        Equal(15, count);
    }

    private static void FullSelectionCacheMatchesOriginalTypedSerializer(string directory)
    {
        string folder = directory;
        string name = "hybrid-oneshot-selection-whole-native-20261121";
        var source = StrictJson.Parse(File.ReadAllText(Path.Combine(folder, name + ".json")));
        var bytes = File.ReadAllBytes(Path.Combine(folder, name + ".pb"));
        Equal(source.Required("protobufSha256").StringValue(),
            Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes)));
        var result = MobileApeiSelectionCodec.Parse(bytes);
        Equal(source.Required("videoFps").DoubleValue(), result.VideoFps);
        Equal(source.Required("sampleFps").DoubleValue(), result.SampleFps);
        Equal(source.Required("totalFrames").Int32Value(), result.TotalFrames);
        Equal(source.Required("sections").ArrayCount(), result.Sections.Count);
        Equal("", result.ModelVersion);
        Equal("", result.VideoName);
        int views = 0;
        foreach (var expected in source.Required("sections").ArrayItems())
        {
            var section = result.Sections.Single(s => s.Id == expected.Required("id").Int32Value());
            Equal(expected.Required("start").Int32Value(), section.StFrame);
            Equal(expected.Required("end").Int32Value(), section.EdFrame);
            Equal(expected.Required("startMove").Int32Value(), section.StMoveFrame);
            Equal(expected.Required("endMove").Int32Value(), section.EdMoveFrame);
            Equal(expected.Required("trackIds").ArrayItems().Select(v => v.Int32Value()), section.TrackIdList);
            Empty(section.FrameSectionIdList);
            Equal(expected.Required("moveType").Int32Value(), (int)section.MoveType);
            Equal(expected.Required("sectionRank").Int32Value(), (int)section.SectionRank);
            Equal(expected.Required("sectionTypes").ArrayItems().Select(v => v.Int32Value()), section.SectionTypes.Select(v => (int)v));
            Equal((float)expected.Required("proceedSectionAvgScore").DoubleValue(), section.ProceedSectionAvgScore);
            Equal(expected.Required("idx2viewScore").ArrayCount(), section.Idx2ViewScore.Count);
            foreach (var score in expected.Required("idx2viewScore").ArrayItems())
                Equal(score.Required("score").DoubleValue(), section.Idx2ViewScore[score.Required("frame").Int32Value()]);
            Equal(expected.Required("views").ArrayCount(), section.ViewList.Count);
            foreach (var expectedView in expected.Required("views").ArrayItems())
            {
                var view = section.ViewList[expectedView.Required("frame").Int32Value()];
                Equal(expectedView.Required("viewScore").DoubleValue(), view.ViewScore);
                Equal(expectedView.Required("confidence").DoubleValue(), view.Confidence);
                Equal(expectedView.Required("ratioViews").ArrayCount(), view.RatioViews.Count);
                foreach (var expectedRatio in expectedView.Required("ratioViews").ArrayItems())
                {
                    var ratio = view.RatioViews[expectedRatio.Required("aspect").Int32Value()];
                    Equal(expectedRatio.Required("frame").Int32Value(), ratio.FrameId);
                    Equal(expectedRatio.Required("isAsteroid").BooleanValue(), ratio.IsAsteroid);
                    Equal(expectedRatio.Required("mulScore").DoubleValue(), ratio.MulScore);
                    Equal(expectedRatio.Required("attrsIndex").ArrayItems().Select(v => v.Int32Value()), ratio.AttrsIndex);
                    Equal(expectedRatio.Required("geometry").ArrayItems().Select(v => BitConverter.DoubleToInt64Bits(v.DoubleValue())),
                        ratio.Data.Select(BitConverter.DoubleToInt64Bits));
                }
                views++;
            }
        }
        Equal(599, views);
        var managedBytes = MobileApeiSelectionCodec.Serialize(result);
        // C++ emits explicit zero map keys; C# omits their default values.
        // Both encodings were parsed and converted by the actual original
        // Hybrid decoder with identical 599 SectionViews / 1797 ratio views.
        Equal(result, MobileApeiSelectionCodec.Parse(managedBytes));
        var compatibility = StrictJson.Parse(File.ReadAllText(Path.Combine(folder,
            "hybrid-selection-wire-native-decode-20261121.json")));
        True(compatibility.Required("identicalNativeHybridDecodedData").BooleanValue());
        var input = compatibility.Required("inputs")[1]!;
        Equal(input.Required("inputBytes").Int32Value(), managedBytes.Length);
        Equal(input.Required("inputSha256").StringValue(),
            Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(managedBytes)));
    }
}
