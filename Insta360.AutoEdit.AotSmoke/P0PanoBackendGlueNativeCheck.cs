using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Newtonsoft.Json.Linq;

internal static class P0PanoBackendGlueNativeCheck
{
    internal static int Run(string directory)
    {
        ValidateGroups(directory); ValidatePano(directory);
        Console.WriteLine("PASS actual NativeAOT Pano glue: interval association12 and original backend/source clock fixtures2, including complete proposal view fields; backend output is native fixture, not a portable full backend");
        return 0;
    }
    private static void ValidateGroups(string directory)
    {
        var root = Open(directory, "view2apei-group-association-native.json"); int count = 0;
        foreach (var row in root.Required("rows").ArrayItems())
        {
            var views = Enumerable.Range(0, 360).Select(i => new MobilePanoApeiExpandedView(
                i, [10 + i * .01, -5, 60, .7, 2, .25], .9, false, [])).ToArray();
            var tracks = MobilePanoApeiSourceFrameExpansion.ExpandForFilter(
                [new(row.Required("trackId").Int32Value(), views, [], [])], Groups(row.Required("groups")), 30, 30);
            var actual = MobilePanoApeiViewConverter.Convert(tracks, 30, 1280, 640, 360, "controlled.insv", 30);
            var expected = row.Required("output").ArrayItems().ToArray(); Equal(expected.Length, actual.Count);
            for (int i = 0; i < actual.Count; i++)
            {
                Equal(expected[i].Required("id").Int32Value(), actual[i].Proposal.Id);
                Equal(expected[i].Required("first").Int32Value(), actual[i].Proposal.Positions[0].FrameIndex);
                Equal(expected[i].Required("last").Int32Value(), actual[i].Proposal.Positions[^1].FrameIndex);
                Equal(expected[i].Required("isLowScore").BooleanValue(), actual[i].IsLowScore);
            }
            count++;
        }
        Equal(12, count);
    }

    private static void ValidatePano(string directory)
    {
        foreach (int fps in new[] { 2, 30 })
        {
            var root = Open(directory, $"pano-time-domain-{fps}fps-ranges-native.json");
            var before = root.Required("backendBeforeExpansion");
            True(root.Required("controlledIntervalInjectionForExpansionOnly").BooleanValue());
            Empty(before.Required("originalIntervalGroups").ArrayItems());
            var tracks = before.Required("output").ArrayItem(0).Required("tracks").ArrayItems().Select(t =>
                new MobilePanoApeiExpandedTrack(t.Required("id").Int32Value(),
                    t.Required("views").ArrayItems().Select(ReadView).ToArray(), [], [])).ToArray();
            Equal(new[] { -1, 0 }, tracks.Select(t => t.Id));
            var expanded = MobilePanoApeiSourceFrameExpansion.ExpandForFilter(tracks,
                Groups(before.Required("intervalGroupsForExpansion")), 30, fps);
            Single(expanded); Equal(0, expanded[0].Id);
            var actual = MobilePanoApeiViewConverter.Convert(expanded, 30, 1280, 640, 600,
                "controlled-pano.insv", root.Required("converterSpanFps").SingleValue());
            var expected = root.Required("filterProposals").ArrayItems().ToArray();
            Equal(fps == 2 ? 9 : 6, expected.Length); Equal(expected.Length, actual.Count);
            for (int i = 0; i < actual.Count; i++)
            {
                var n = expected[i]; var a = actual[i];
                Equal(n.Required("id").Int32Value(), a.Proposal.Id);
                Equal(n.Required("category").StringValue(), a.Category);
                Equal(n.Required("isAsteroid").BooleanValue(), a.IsAsteroid);
                Equal(n.Required("isLowScore").BooleanValue(), a.IsLowScore);
                var positions = n.Required("positions").ArrayItems().ToArray();
                Equal(positions.Length, a.Proposal.Positions.Count);
                for (int j = 0; j < positions.Length; j++)
                {
                    var p = a.Proposal.Positions[j]; var v = positions[j].Required("storedView");
                    Equal(positions[j].Required("frame").Int32Value(), p.FrameIndex);
                    Equal(positions[j].Required("weight").SingleValue(), p.Weight);
                    Equal(v.ArrayItem(0).Int32Value(), p.StoredRenderView!.Int32Field0);
                    Equal(v.ArrayItems().Skip(1).Select(x => x.SingleValue()), p.StoredRenderView.FloatFields1To7);
                }
            }
        }
    }

    private static JToken Open(string directory, string name) => StrictJson.Parse(File.ReadAllBytes(Path.Combine(
        directory, name)));
    private static MobilePanoApeiExpandedView ReadView(JToken row) => new(row.Required("frame").Int32Value(),
        row.Required("geometry").ArrayItems().Select(x => x.DoubleValue()).ToArray(), row.Required("weight").DoubleValue(),
        row.Required("asteroid").BooleanValue(), row.Required("attributeIndices").ArrayItems().Select(x => x.Int32Value()).ToArray());
    private static IReadOnlyDictionary<int, IReadOnlyList<MobilePanoApeiFrameRange>> Groups(JToken groups) =>
        groups.ArrayItems().ToDictionary(x => x.Required("key").Int32Value(), x =>
            (IReadOnlyList<MobilePanoApeiFrameRange>)x.Required("ranges").ArrayItems().Select(r =>
                new MobilePanoApeiFrameRange(r.ArrayItem(0).Int32Value(), r.ArrayItem(1).Int32Value())).ToArray());
    private static void True(bool value) { if (!value) throw new InvalidDataException("Native fixture boundary differs."); }
    private static void Empty<T>(IEnumerable<T> values) => True(!values.Any());
    private static void Single<T>(IEnumerable<T> values) => True(values.Count() == 1);
    private static void Equal<T>(T expected, T actual)
    {
        bool equal = expected is IEnumerable<int> ai && actual is IEnumerable<int> bi ? ai.SequenceEqual(bi)
            : expected is IEnumerable<float> af && actual is IEnumerable<float> bf ? af.SequenceEqual(bf)
            : EqualityComparer<T>.Default.Equals(expected, actual);
        if (!equal) throw new InvalidDataException("Native Pano glue differs: expected " + expected + ", actual " + actual);
    }
}
