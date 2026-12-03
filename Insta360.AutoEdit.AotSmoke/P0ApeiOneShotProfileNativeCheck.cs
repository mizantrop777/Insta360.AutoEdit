using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.Apei;

internal static class P0ApeiOneShotProfileNativeCheck
{
    internal static int Run(string fixture)
    {
        var root = StrictJson.Parse(File.ReadAllBytes(fixture));
        Equal("d0bd071f9ad6eb390a6263d58b7db5c1c374a06a5a534b22d71ccf2404341734",
            root.Required("librarySha256").StringValue());
        int count = 0;
        foreach (var row in root.Required("rows").ArrayItems())
        {
            var actual = MobileApeiOneShotStageProfiles.Create(row.Required("nativeVersionKey").StringValue()!,
                row.Required("portrait").BooleanValue(), row.Required("nativeTaskType").Int32Value());
            var expected = row.Required("viewing"); var config = actual.Viewing.Config;
            Equal(expected.Required("scoreThreshold").DoubleValue(), config.ScoreThreshold);
            Equal(expected.Required("asteroidScoreThreshold").DoubleValue(), config.AsteroidScoreThreshold);
            Equal(expected.Required("mixingCoefficient").DoubleValue(), config.MixingCoefficient);
            Equal(expected.Required("nmsThreshold").DoubleValue(), config.NmsThreshold);
            Equal(expected.Required("nmsSort").Int32Value(), (int)actual.Viewing.NmsSortField);
            Equal(expected.Required("geometryScoreThreshold").DoubleValue(), config.GeometryScoreThreshold);
            Equal(expected.Required("nativeScoreScale").DoubleValue(), actual.Viewing.NativeScoreScale);
            Equal(expected.Required("retries").ArrayItems().Select(x => x.DoubleValue()), config.RetryThresholds);
            Equal(expected.Required("panoSort").StringValue() == "view_score"
                ? MobileApeiNmsSortField.ViewScore : MobileApeiNmsSortField.Score, config.PanoSortField);
            expected = row.Required("tracker"); var t = actual.Tracker;
            Equal(expected.Required("maxLostTime").Int32Value(), t.MaxLostTimeInSecond);
            Equal(expected.Required("flag72").BooleanValue(), t.NativeFlag72);
            Equal(expected.Required("values").ArrayItems().Select(x => x.DoubleValue()),
                new[] { t.HighScoreThreshold, t.LowScoreThreshold, t.MinimumViewScore, t.NewTrackScoreThreshold,
                    t.FirstMatchThreshold, t.SecondMatchThreshold, t.MixingCoefficient, t.KindMismatchPenalty });
            var s = actual.Sot; expected = row.Required("sot");
            Equal(expected.Required("values").ArrayItems().Select(x => x.DoubleValue()),
                new[] { s.SuppressionThreshold, s.MissingViewScore, s.AsteroidCandidateScore,
                    s.PreferredMatchThreshold, s.FallbackMatchThreshold });
            Equal(expected.Required("videoFps").SingleValue(), s.VideoFps);
            count++;
        }
        Equal(20, count);
        Console.WriteLine("PASS actual NativeAOT current OneShot profiles: 20 original selectors, both task types/orientations");
        return 0;
    }
    internal static int RunConstructor(string fixture)
    {
        var root = StrictJson.Parse(File.ReadAllBytes(fixture));
        int count = 0;
        foreach (var row in root.Required("rows").ArrayItems())
        {
            Equal(row.Required("algorithmKey").StringValue(),
                MobileApeiOneShotModelVariant.Normalize(row.Required("inputVariant").StringValue()!));
            count++;
        }
        Equal(20, count);
        foreach (bool portrait in new[] { false, true })
        {
            Equal("", MobileApeiOneShotStageProfiles.ForPanoFilter(portrait).NativeVersionKey);
            Equal("50361d62", MobileApeiOneShotStageProfiles.ForStandaloneBackend("anoMWzVUY5zYCUNVXNm.ins", portrait).NativeVersionKey);
        }
        Console.WriteLine("PASS actual NativeAOT OneShot constructor variants20 and explicit backend caller profiles");
        return 0;
    }

    private static void Equal<T>(T expected, T actual)
    {
        bool equal = expected is IEnumerable<double> a && actual is IEnumerable<double> b
            ? a.SequenceEqual(b) : EqualityComparer<T>.Default.Equals(expected, actual);
        if (!equal) throw new InvalidDataException("Original OneShot profile differs: expected " + expected + ", actual " + actual);
    }
}
