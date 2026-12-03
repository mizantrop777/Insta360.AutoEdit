namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiSampleRange(int Start, int End);
public sealed record MobileApeiCumulativeSections(double[] Sums, MobileApeiSampleRange[] Ranges, double[] Means);

/// <summary>Signal primitives used by original FrameGraph::GetIntersection.</summary>
public static class MobileApeiSectionSignals
{
    public static double? Percentile(IReadOnlyList<double> values, double percentile)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!(percentile >= 0 && percentile <= 100) || values.Count == 0) return null;
        double[] sorted = values.ToArray();
        Array.Sort(sorted);
        if (sorted.Length == 1) return sorted[0];
        double position = percentile / 100 * (sorted.Length - 1);
        int index = (int)Math.Floor(position);
        if (index >= sorted.Length - 1) return sorted[^1];
        // Native FMADD0x3af5970 performs a single rounding for interpolation.
        return Math.FusedMultiplyAdd(position - index, sorted[index + 1] - sorted[index], sorted[index]);
    }

    public static MobileApeiCumulativeSections MaxCumulativeSum(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0) throw new ArgumentException("Native MaxCumSum requires a nonempty signal.", nameof(values));
        var sums = new double[values.Count];
        var ranges = new MobileApeiSampleRange[values.Count];
        var means = new double[values.Count];
        sums[0] = values[0]; ranges[0] = new(0, 1); means[0] = values[0];
        for (int i = 1; i < values.Count; i++)
        {
            double extended = values[i] + sums[i - 1];
            sums[i] = values[i] < extended ? extended : values[i];
            ranges[i] = new(values[i] <= extended ? ranges[i - 1].Start : i, i + 1);
            means[i] = sums[i] / (ranges[i].End - ranges[i].Start);
        }
        return new(sums, ranges, means);
    }

    public static double[] UniformFilter(IReadOnlyList<double> values, int windowSize)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0) return [];
        int padding = windowSize / 2;
        if (windowSize <= 0 || padding > values.Count) throw new ArgumentOutOfRangeException(nameof(windowSize));
        var padded = new double[checked(values.Count + 2 * padding)];
        for (int i = 0; i < values.Count; i++) padded[i + padding] = values[i];
        // ReflectPad repeats each boundary sample (symmetric padding).
        for (int i = 0; i < padding; i++)
        {
            padded[padding - 1 - i] = values[i];
            padded[padding + values.Count + i] = values[values.Count - 1 - i];
        }
        var result = new double[values.Count];
        for (int i = 0; i < result.Length; i++)
        {
            double sum = 0;
            for (int j = 0; j < windowSize; j++) sum += padded[i + j];
            result[i] = sum / windowSize;
        }
        return result;
    }

    public static MobileApeiSampleRange[] ContinuousOnes(IReadOnlyList<double> values, double target = 1)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!double.IsFinite(target) || values.Any(value => !double.IsFinite(value)))
            throw new ArgumentException("Continuous-run input must be finite.", nameof(values));
        var ranges = new List<MobileApeiSampleRange>();
        for (int i = 0; i < values.Count;)
        {
            if (Math.Abs(values[i] - target) >= .000001) { i++; continue; }
            int start = i++;
            while (i < values.Count && Math.Abs(values[i] - target) < .000001) i++;
            ranges.Add(new(start, i));
        }
        return ranges.ToArray();
    }
}
