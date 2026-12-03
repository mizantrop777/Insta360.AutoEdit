using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Apei;
using Newtonsoft.Json.Linq;

internal static class P0ApeiMultiSotCandidateNativeCheck
{
    internal static int Run(string fixture)
    {
        var root = StrictJson.Parse(File.ReadAllBytes(fixture));
        Equal("d0bd071f9ad6eb390a6263d58b7db5c1c374a06a5a534b22d71ccf2404341734",
            root.Required("librarySha256").StringValue());
        int count = 0;
        foreach (var row in root.Required("rows").ArrayItems())
        {
            var actual = MobileApeiMultiSotCandidateSelector.Select(
                row.Required("candidates").ArrayItems().Select(Read).ToArray(),
                row.Required("threshold").DoubleValue(), Read(row.Required("seed")),
                row.Required("asteroid").BooleanValue(), row.Required("portrait").BooleanValue());
            Equal(row.Required("selected").ArrayItems().Select(x => x.Int32Value()), actual);
            count++;
        }
        Equal(96, count);
        Console.WriteLine("PASS actual NativeAOT whole original MultiSot candidate filters: 96 controls");
        return 0;
    }
    private static MobileApeiSotView Read(JToken row) => new(0, 0, 0, 0,
        row.Required("score").DoubleValue(), 0, false,
        row.Required("sfovs").ArrayItems().Select(x => x.DoubleValue()).ToArray(),
        row.Required("attributeIndices").ArrayItems().Select(x => x.Int32Value()).ToArray(), []);
    private static void Equal<T>(T expected, T actual)
    {
        bool equal = expected is IEnumerable<int> a && actual is IEnumerable<int> b
            ? a.SequenceEqual(b) : EqualityComparer<T>.Default.Equals(expected, actual);
        if (!equal) throw new InvalidDataException("Original MultiSot candidates differ.");
    }
}
