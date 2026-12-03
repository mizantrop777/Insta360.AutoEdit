using System.Globalization;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Hybrid;
using Newtonsoft.Json.Linq;

using static P0TrackNativeAssertions;

internal static class P0HybridPanoSamplingCheck
{
    internal static int Run(string directory)
    {
        FrontendFrameItemUsesSectionRelativeSourceIndex(directory);
        RefactFrameListsMatchBothOriginalLibraries(directory);
        NativeConstructorAndFlatteningKeepOrderDuplicatesAndTwoIndexDomains(directory);
        BoundariesMatchNativeEqualityWildcardsAndUnchangedFalseOutput(directory);
        PositionLookupMatchesNativeSignedBoundaries(directory);
        Console.WriteLine("PASS NativeAOT Hybrid Pano sampling: both original libraries; 168 frame-list / 12 constructor-flat / 3240 boundary / 242 lookup / 72 FrameItem controls.");
        return 0;
    }

    private static void FrontendFrameItemUsesSectionRelativeSourceIndex(string directory)
    {
        int count = 0;
        foreach (var row in Rows(directory,"hybrid-panovideo-frame-item"))
        {
            Equal(row.Required("frameItemIndex").Int32Value(),
                MobileHybrid2347PanoSampling.GetSectionRelativeFrameIndex(
                    row.Required("sourceFrame").Int32Value(), row.Required("sectionStart").Int32Value()));
            count++;
        }
        Equal(72, count);
    }

    private static IEnumerable<JToken> Rows(string directory, string name)
    {
        foreach (string version in new[] { "", "2355" })
        {
            string path = Path.Combine(directory, $"{name}-native{version}-20261121.json");
            var data = StrictJson.Parse(File.ReadAllText(path));
            Equal(version.Length == 0
                ? "d0bd071f9ad6eb390a6263d58b7db5c1c374a06a5a534b22d71ccf2404341734"
                : "f42960417aab195edf4dba0797ebac7b6909dd9e86883c2d917e1cdc6eb9dbae", data.Required("librarySha256").StringValue());
            foreach (var row in data.Required("rows").ArrayItems()) yield return row;
        }
    }

    private static void RefactFrameListsMatchBothOriginalLibraries(string directory)
    {
        int count = 0;
        foreach (var row in Rows(directory,"hybrid-panovideo-frame-lists"))
        {
            var sections = row.Required("sections").ArrayItems().Select(s =>
                new MobileHybridPanoSection(s[0]!.Int32Value(), s[1]!.Int32Value(), s[2]!.Int32Value()));
            var actual = MobileHybrid2347PanoSampling.CreateFrameLists((float)row.Required("sourceFps").DoubleValue(), sections);
            var expected = row.Required("framesBySection").ObjectProperties().ToArray();
            Equal(expected.Length, actual.Count);
            foreach (var property in expected)
                Equal(property.Value.ArrayItems().Select(v => v.Int32Value()), actual[int.Parse(property.Name, CultureInfo.InvariantCulture)]);
            count++;
        }
        Equal(168, count);
    }

    private static void NativeConstructorAndFlatteningKeepOrderDuplicatesAndTwoIndexDomains(string directory)
    {
        int count = 0;
        foreach (var row in Rows(directory,"hybrid-section-constructor"))
        {
            var input = row.Required("entries").ArrayItems().ToDictionary(e => e[0]!.Int32Value(),
                e => (IReadOnlyList<int>)e[1]!.ArrayItems().Select(v => v.Int32Value()).ToArray());
            var boundaries = MobileHybrid2347PanoSampling.CreateBoundaries(input);
            var expected = row.Required("triples").ArrayItems().Select(t => new MobileHybridSectionBoundary(
                t[0]!.Int32Value(), t[1]!.Int32Value(), t[2]!.Int32Value())).ToArray();
            Equal(expected, boundaries);
            var flat = MobileHybrid2347PanoSampling.Flatten(input);
            Equal(row.Required("flatSamples").ArrayItems().Select(v => v.Int32Value()), flat.SourceFrameIndices);
            var positions = row.Required("offsetSections").ObjectProperties().ToArray();
            Equal(positions.Length, flat.SectionIdsBySamplePosition.Count);
            foreach (var property in positions)
                Equal(property.Value.Int32Value(), flat.SectionIdsBySamplePosition[int.Parse(property.Name, CultureInfo.InvariantCulture)]);
            count++;
        }
        Equal(12, count);
    }

    private static void BoundariesMatchNativeEqualityWildcardsAndUnchangedFalseOutput(string directory)
    {
        int count = 0;
        foreach (var row in Rows(directory,"hybrid-section-boundaries"))
        {
            var boundaries = row.Required("triples").ArrayItems().Select(t => new MobileHybridSectionBoundary(
                t[0]!.Int32Value(), t[1]!.Int32Value(), t[2]!.Int32Value())).ToArray();
            int? id = row.Required("section").Type == JTokenType.Null ? null : row.Required("section").Int32Value();
            var range = new MobileHybridFrameRange(123456789, -123456789);
            int query = row.Required("query").Int32Value();
            bool actual = row.Required("kind").StringValue() == "start"
                ? MobileHybrid2347PanoSampling.TrySectionStart(boundaries, query, ref range, id ?? 0)
                : MobileHybrid2347PanoSampling.TrySectionEnd(boundaries, query, ref range, id);
            Equal(row.Required("result").Int32Value() != 0, actual);
            Equal(row.Required("pair")[0]!.Int32Value(), range.StartFrame);
            Equal(row.Required("pair")[1]!.Int32Value(), range.EndFrame);
            count++;
        }
        Equal(3240, count);
    }

    private static void PositionLookupMatchesNativeSignedBoundaries(string directory)
    {
        int count = 0;
        foreach (var row in Rows(directory,"hybrid-pano-section-lookup"))
        {
            var map = row.Required("entries").ArrayItems().ToDictionary(e => e[0]!.Int32Value(), e => e[1]!.Int32Value());
            Equal(row.Required("sectionId").Int32Value(),
                MobileHybrid2347PanoSampling.GetSectionId(map, row.Required("query").Int32Value()));
            count++;
        }
        Equal(242, count);
    }
}
