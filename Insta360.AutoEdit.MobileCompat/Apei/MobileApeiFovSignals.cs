namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current UniformFilter1d45fa2cc, ConvolveSame4616fc8 and ComputeGradient461713c.</summary>
public static class MobileApeiFovSignals
{
    /// <summary>Repeating symmetric reflection. Matches native one-reflection padding when window/2 &lt;= N.
    /// For shorter inputs this deliberately extends the reflection periodically instead of reproducing
    /// the native out-of-bounds read. Numerical parity is asserted only within the defined native domain.</summary>
    public static double[] UniformFilter(IReadOnlyList<double> values, int window)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0) return [];
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(window);
        int n = values.Count, padding = window / 2;
        var result = new double[n];
        for (int i = 0; i < n; i++)
        {
            double sum = 0;
            for (int j = 0; j < window; j++)
            {
                long index = ((long)i + j - padding) % (2L * n);
                if (index < 0) index += 2L * n;
                if (index >= n) index = 2L * n - 1 - index;
                sum += values[(int)index];
            }
            result[i] = sum / window;
        }
        return result;
    }

    /// <summary>Original zero-padded SUM, with 2*(window/2)+1 taps even for an even window.</summary>
    public static double[] ConvolveSame(IReadOnlyList<double> values, int window)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfNegative(window);
        var result = new double[values.Count];
        int half = window / 2;
        for (int i = 0; i < result.Length; i++)
        {
            double sum = 0;
            for (long j = (long)i - half; j <= (long)i + half; j++)
                if (j >= 0 && j < values.Count) sum += values[(int)j];
            result[i] = sum;
        }
        return result;
    }

    public static double[] Gradient(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var result = new double[values.Count];
        if (result.Length < 2) return result;
        result[0] = values[1] - values[0];
        for (int i = 1; i < result.Length - 1; i++) result[i] = (values[i + 1] - values[i - 1]) * .5;
        result[^1] = values[^1] - values[^2];
        return result;
    }
}
