using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Apei;

namespace Insta360.AutoEdit.Tests;

public sealed class MobileApei2347CammovWindowsTests
{
    [Fact]
    public void WindowLengthsMatchBothOriginalWrappersIncludingNearHalfFps()
    {
        int count = 0;
        foreach (var row in Rows("hybrid-cammov-windows"))
        {
            int actual = MobileApei2347CammovWindows.TwoSecondWindow(row.Required("videoFps").DoubleValue());
            Assert.Equal(row.Required("childWindows").ArrayItems().Select(v => v.Int32Value()), new[] { actual, actual, actual });
            count++;
        }
        Assert.Equal(52, count);
    }

    [Fact]
    public void WindowSumSelectionMatchesBothOriginalLibrariesBitForBit()
    {
        int count = 0;
        foreach (var row in Rows("hybrid-cammov-window-sums"))
        {
            var first = row.Required("firstScores").ArrayItems().Select(v => v.DoubleValue()).ToArray();
            var second = row.Required("secondScores").ArrayItems().Select(v => v.DoubleValue()).ToArray();
            var arguments = row.Required("arguments").ArrayItems().Select(v => v.Int32Value()).ToArray();
            var actual = MobileApei2347CammovWindows.Select(first, second, arguments[0], arguments[1], arguments[2],
                arguments[3], arguments[4], arguments[5], arguments[6]);
            Assert.Equal(row.Required("indices").ArrayItems().Select(v => v.Int32Value()),
                new[] { actual.FirstStart, actual.FirstEnd, actual.SecondStart, actual.SecondEnd });
            Assert.Equal(row.Required("scoreBits").StringValue(),
                Convert.ToHexStringLower(BitConverter.GetBytes(actual.Score)));
            Assert.Equal(row.Required("firstScores").ArrayItems().Select(v => v.DoubleValue()), first);
            Assert.Equal(row.Required("secondScores").ArrayItems().Select(v => v.DoubleValue()), second);
            count++;
        }
        Assert.Equal(480, count);
    }

    private static IEnumerable<Newtonsoft.Json.Linq.JToken> Rows(string name)
    {
        foreach (string version in new[] { "", "2355" })
        {
            var root = StrictJson.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
                "Fixtures", "Hybrid", name + "-native" + version + "-20261122.json")));
            foreach (var row in root.Required("rows").ArrayItems()) yield return row;
        }
    }
}
