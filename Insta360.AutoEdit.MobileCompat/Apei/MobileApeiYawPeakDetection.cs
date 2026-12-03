namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current PearsonCorrelation45ff74c and CheckPeakFov4618e4c.</summary>
public static class MobileApeiPeakFovCorrelation
{
    public static double Pearson(IReadOnlyList<double> first, IReadOnlyList<double> second)
    {
        int n = first.Count;
        if (n == 0 || second.Count != n) return 0;
        double a = 0, b = 0;
        for (int i = 0; i < n; i++) a += first[i];
        for (int i = 0; i < n; i++) b += second[i];
        a /= n; b /= n;
        double aa = 0, ab = 0, bb = 0;
        int paired = n / 2 * 2;
        for (int i = 0; i < paired; i++)
        {
            double x = first[i] - a, y = second[i] - b;
            aa += x * x; ab += x * y; bb += y * y;
        }
        if (paired < n)
        {
            double x = first[paired] - a, y = second[paired] - b;
            aa = Math.FusedMultiplyAdd(x, x, aa); ab = Math.FusedMultiplyAdd(x, y, ab); bb = Math.FusedMultiplyAdd(y, y, bb);
        }
        double denominator = Math.Sqrt(aa * bb);
        return denominator == 0 ? 0 : ab / denominator;
    }
    public static double Check(IReadOnlyList<double[]> fovs, IReadOnlyList<double> yaw)
    {
        if (fovs.Count == 0) return 0;
        var real = new double[fovs.Count];
        for (int i = 0; i < real.Length; i++)
            real[i] = MobileApeiFovConversions.ToReal(fovs[i][2], fovs[i][1] * Math.PI / 180) * 57.29577951308232;
        return Math.Abs(Pearson(yaw, real));
    }
}

public readonly record struct MobileApeiYawPeak(int Index, int First, int Last, double Prominence, double Rate);

/// <summary>Whole current FindYawPeaks466ba8c, with original float peak detection and double FOV correlation.
/// This is distinct from MultiFindYawPeaks and its qualification rules.</summary>
public static class MobileApeiYawPeakDetection
{
    public static MobileApeiYawPeak[] Find(IReadOnlyList<double> yaw, IReadOnlyList<double[]> fovs,
        int maximumWidth, double prominence, double maximumDelta, double maximumProminence, bool flag)
    {
        if (yaw.Count != fovs.Count) throw new ArgumentException("Yaw and FOV sample counts must agree.");
        var peaks = MobileApeiPeakDetection.Find(yaw.Select(v => (float)v).ToArray(), (float)prominence, 1);
        var gradient = flag ? MobileApeiFovSignals.Gradient(yaw) : [];
        var result = new List<MobileApeiYawPeak>();
        foreach (var peak in peaks)
        {
            int first = Math.Clamp((int)Math.Floor(peak.Left), 0, yaw.Count - 1);
            int last = Math.Clamp((int)Math.Floor(peak.Right), 0, yaw.Count - 1);
            double correlation = MobileApeiPeakFovCorrelation.Check(fovs.Skip(first).Take(last - first).ToArray(), yaw.Skip(first).Take(last - first).ToArray());
            if (flag && !(Math.Abs(gradient[first]) <= .1) && !(Math.Abs(gradient[last]) <= .1)) continue;
            double value = peak.Prominence, width = peak.Width, delta = Math.Abs(yaw[last] - yaw[first]);
            if ((width <= maximumWidth && delta <= maximumDelta && value <= maximumProminence)
                || (correlation < .85 && Math.Abs(width - 90) + (delta - 1.5) * 30 <= 0))
                result.Add(new(peak.Index, first, last, value, width == 0 ? 0 : value / width));
        }
        return result.ToArray();
    }
}
