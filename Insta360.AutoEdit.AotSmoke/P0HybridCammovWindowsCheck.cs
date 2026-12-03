using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Apei;

using static P0TrackNativeAssertions;

internal static class P0HybridCammovWindowsCheck
{
    internal static int Run(string directory)
    {
        WindowLengthsMatchBothOriginalWrappersIncludingNearHalfFps(directory);
        WindowSumSelectionMatchesBothOriginalLibrariesBitForBit(directory);
        Console.WriteLine("PASS actual NativeAOT Cammov windows: 52 original wrapper controls / 480 bit-exact window sum controls; both libraries.");
        return 0;
    }

    private static void WindowLengthsMatchBothOriginalWrappersIncludingNearHalfFps(string directory)
    {
        int count = 0;
        foreach (var row in Rows(directory,"hybrid-cammov-windows"))
        {
            int actual = MobileApei2347CammovWindows.TwoSecondWindow(row.Required("videoFps").DoubleValue());
            Equal(row.Required("childWindows").ArrayItems().Select(v => v.Int32Value()), new[] { actual, actual, actual });
            count++;
        }
        Equal(52, count);
    }

    private static void WindowSumSelectionMatchesBothOriginalLibrariesBitForBit(string directory)
    {
        int count = 0;
        foreach (var row in Rows(directory,"hybrid-cammov-window-sums"))
        {
            var first = row.Required("firstScores").ArrayItems().Select(v => v.DoubleValue()).ToArray();
            var second = row.Required("secondScores").ArrayItems().Select(v => v.DoubleValue()).ToArray();
            var arguments = row.Required("arguments").ArrayItems().Select(v => v.Int32Value()).ToArray();
            var actual = MobileApei2347CammovWindows.Select(first, second, arguments[0], arguments[1], arguments[2],
                arguments[3], arguments[4], arguments[5], arguments[6]);
            Equal(row.Required("indices").ArrayItems().Select(v => v.Int32Value()),
                new[] { actual.FirstStart, actual.FirstEnd, actual.SecondStart, actual.SecondEnd });
            Equal(row.Required("scoreBits").StringValue(),
                Convert.ToHexStringLower(BitConverter.GetBytes(actual.Score)));
            Equal(row.Required("firstScores").ArrayItems().Select(v => v.DoubleValue()), first);
            Equal(row.Required("secondScores").ArrayItems().Select(v => v.DoubleValue()), second);
            count++;
        }
        Equal(480, count);
    }

    private static IEnumerable<Newtonsoft.Json.Linq.JToken> Rows(string directory, string name)
    {
        foreach (string version in new[] { "", "2355" })
        {
            var root = StrictJson.Parse(File.ReadAllText(Path.Combine(directory, name + "-native" + version + "-20261122.json")));
            foreach (var row in root.Required("rows").ArrayItems()) yield return row;
        }
    }
}
