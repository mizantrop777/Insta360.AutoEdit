using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiQualifiedYawPeak(int Index, int First, int Last,
    double LeftAmplitude, double RightAmplitude, string Qualification);

/// <summary>Whole current MultiFindYawPeaks466c660. Uses monotonic/noise-limited outer anchors,
/// separate stillness anchors, FOV correlation and the original A/B qualification policies.</summary>
public static class MobileApeiMultiYawPeakDetection
{
    public static MobileApeiQualifiedYawPeak[] Find(IReadOnlyList<double> yaw, IReadOnlyList<double> secondaryAngles,
        IReadOnlyList<double[]> fovs, int maximumWidth, int minimumSide, double prominence,
        double minimumAmplitude, double maximumSecondaryVariation, double minimumRate)
    {
        if (yaw.Count == 0) throw new ArgumentException("Original MultiFindYawPeaks requires a nonempty sequence.", nameof(yaw));
        if (secondaryAngles.Count != yaw.Count || fovs.Count != yaw.Count) throw new ArgumentException("MultiYaw sample counts must agree.");
        const double epsilon = .000001;
        int n = yaw.Count;
        var diff = new double[n - 1];
        for (int i = 0; i < diff.Length; i++) diff[i] = Math.Abs(yaw[i + 1] - yaw[i]);
        var peaks = MobileApeiPeakDetection.Find(yaw.Select(v => (float)v).ToArray(), (float)prominence, 1);
        var result = new List<MobileApeiQualifiedYawPeak>();
        foreach (var p in peaks)
        {
            int peak = p.Index, left = peak, right = peak;
            while (left > 0 && yaw[left - 1] - yaw[left] <= epsilon)
            {
                if (left < MobilePanoViewTransformer.OriginalRound(p.Left)
                    && .02 - diff[left - 1] > epsilon && diff[left] - .02 > epsilon) break;
                left--;
            }
            while (right < n - 1 && yaw[right + 1] - yaw[right] <= epsilon)
            {
                if (right > MobilePanoViewTransformer.OriginalRound(p.Right) && right < n - 2
                    && .02 - diff[right + 1] > epsilon && diff[right] - .02 > epsilon) break;
                right++;
            }
            if (Math.Abs(yaw[right] - yaw[left]) - 20 > epsilon
                && !(right - peak >= minimumSide && peak - left >= minimumSide))
            {
                if (yaw[left] - yaw[right] > epsilon)
                {
                    right = peak;
                    while (right < n - 1 && yaw[right] - yaw[left] > epsilon) right++;
                }
                if (yaw[right] - yaw[left] > epsilon)
                {
                    left = peak;
                    while (left > 0 && yaw[left] - yaw[right] > epsilon) left--;
                }
            }
            int innerLeft = Math.Min(left, peak - 1), innerRight = Math.Max(right, peak + 1);
            for (int i = peak - 1; i > left; i--) if (diff[i] - .1 > epsilon) { innerLeft = i; break; }
            for (int i = peak + 1; i < right; i++) if (diff[i] - .1 > epsilon) { innerRight = i; break; }
            double a = Math.Abs(yaw[innerLeft] - yaw[left]), b = Math.Abs(yaw[innerRight] - yaw[right]);
            int length = right - left;
            if (length < 2) continue;
            double correlation = MobileApeiPeakFovCorrelation.Check(fovs.Skip(left).Take(length).ToArray(), yaw.Skip(left).Take(length).ToArray());
            double sum = 0;
            for (int i = left; i < right - 1; i++) sum += Math.Abs(fovs[i + 1][0] - fovs[i][0]);
            if (correlation - .85 > epsilon && sum / (length - 1) - 1 > epsilon) continue;
            if (Math.Min(a, b) < 3) continue;
            double maximum = double.NegativeInfinity, minimum = double.PositiveInfinity;
            for (int i = left; i < right; i++)
            {
                double value = secondaryAngles[i];
                if (value >= maximum) maximum = value;
                if (minimum >= value) minimum = value;
            }
            if (maximum - minimum - maximumSecondaryVariation > epsilon || innerRight - innerLeft > 60 || length > maximumWidth) continue;
            string qualification = "A";
            if (minimumAmplitude - (a + b) * .5 <= epsilon)
            {
                if (innerLeft - left < 1 || right - innerRight < 1
                    || (a / (innerLeft - left) + b / (right - innerRight)) * .5 - minimumRate <= epsilon) continue;
                qualification = "B";
            }
            result.Add(new(peak, left, right, a, b, qualification));
        }
        return result.ToArray();
    }
}
