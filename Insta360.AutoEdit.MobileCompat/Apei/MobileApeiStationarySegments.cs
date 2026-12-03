namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current FindStationarySegments4617ec0. Groups are half-open.</summary>
public static class MobileApeiStationarySegments
{
    public static int[][] Select(IReadOnlyList<double> values, int window, int minimum,
        double meanDifference, double deviationDifference, double gradientThreshold, bool flag = false)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(window);
        // The original exported function receives this flag but never reads it.
        _ = flag;
        int n = values.Count;
        if (n == 0) return [];
        var mean = MobileApeiFovSignals.ConvolveSame(values, window);
        var squares = new double[n];
        for (int i = 0; i < n; i++) { mean[i] /= window; squares[i] = values[i] * values[i]; }
        var deviation = MobileApeiFovSignals.ConvolveSame(squares, window);
        for (int i = 0; i < n; i++)
        {
            // The original SIMD prefix uses FMLS; its scalar remainder uses separate operations.
            double variance = i < n / 4 * 4
                ? Math.FusedMultiplyAdd(-mean[i], mean[i], deviation[i] / window)
                : deviation[i] / window - mean[i] * mean[i];
            deviation[i] = Math.Sqrt(variance + .000001);
        }
        var gradient = MobileApeiFovSignals.Gradient(values);
        var groups = new List<int[]>();
        bool active = meanDifference >= 0 && deviationDifference >= 0 && Math.Abs(gradient[0]) < gradientThreshold;
        int first = 0;
        for (int i = 0; i < n - 1; i++)
        {
            bool stable = Math.Abs(mean[i + 1] - mean[i]) <= meanDifference
                && Math.Abs(deviation[i + 1] - deviation[i]) <= deviationDifference
                && Math.Abs(gradient[i + 1]) < gradientThreshold;
            if (stable)
            {
                if (!active) first = i + 1;
                active = true;
            }
            else
            {
                if (active && i - first + 1 >= minimum) groups.Add([first, i + 1]);
                active = false;
            }
        }
        if (active && n - first >= minimum) groups.Add([first, n]);
        return groups.ToArray();
    }
}
