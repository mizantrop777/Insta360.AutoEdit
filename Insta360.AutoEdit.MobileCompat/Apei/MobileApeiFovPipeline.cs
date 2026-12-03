namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Fields of the original 80-byte FOV configuration; method string at +8 is unused here.</summary>
public sealed record MobileApeiFovConfiguration(int Window, int StationaryWindow, int Minimum,
    double Parameter1, double Parameter2, double Parameter3, double Parameter4, bool Merge);

/// <summary>Complete current FOV46720a8 / FOV16x94672a48 callbacks.
/// Returns a deep copy; native mutates its input and returns a second deep copy.</summary>
public static class MobileApeiFovPipeline
{
    public static double[][] Smooth(IReadOnlyList<double[]> values, MobileApeiFovConfiguration config, bool wide = false)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.Window);
        int n = values.Count;
        var horizontal = new double[n]; var real = new double[n]; var distance = new double[n];
        for (int i = 0; i < n; i++)
        {
            if (values[i].Length < 3) throw new ArgumentException("FOV samples require three components.", nameof(values));
            horizontal[i] = values[i][0]; distance[i] = values[i][2];
            real[i] = MobileApeiFovConversions.ToReal(distance[i], values[i][1] * Math.PI / 180) * 180 / Math.PI;
        }
        int window = config.Window;
        real = Twice(real, checked(2 * window), window);
        distance = Twice(distance, checked(2 * window), window);
        horizontal = Twice(horizontal, checked(2 * window), window);
        bool active = false; int first = 0;
        for (int i = 0; i < n; i++)
        {
            if (real[i] > 185) { if (!active) first = i; active = true; }
            if (real[i] < 185 && active)
            {
                for (int j = first; j < i; j++) distance[j] = 1;
                active = false;
            }
        }
        // Original does not flush an open >185-degree run at the end.
        int[][] groups = wide
            ? MobileApeiStationarySegments.Select(real, config.StationaryWindow, config.Minimum,
                config.Parameter1, config.Parameter2, config.Parameter3, false)
            : MobileApeiDerivativeRegions.Select(real, config.Minimum, config.Parameter3, config.Merge, config.Parameter4);
        real = Twice(MobileApeiConstantIntervals.Apply(real, groups), window, window);
        distance = Twice(MobileApeiConstantIntervals.Apply(distance, groups), window, window);
        horizontal = Twice(MobileApeiConstantIntervals.Apply(horizontal, groups), window, window);
        var result = values.Select(v => (double[])v.Clone()).ToArray();
        for (int i = 0; i < n; i++)
        {
            result[i][0] = horizontal[i];
            result[i][1] = MobileApeiFovConversions.ToCamera(distance[i], real[i] * Math.PI / 180) * 180 / Math.PI;
            result[i][2] = distance[i];
        }
        return result;
    }
    private static double[] Twice(double[] values, int first, int second) =>
        MobileApeiFovSignals.UniformFilter(MobileApeiFovSignals.UniformFilter(values, first), second);
}
