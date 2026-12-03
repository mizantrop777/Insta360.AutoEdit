namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiBakEulerConfiguration(MobileApeiEulerConfiguration Euler,
    int MaximumPeakWidth, int MinimumSide, int PeakProminence, int MinimumAmplitude,
    int MaximumSecondaryVariation, double MinimumRate);

/// <summary>Whole current BakSmoothEulerPipelineLowFps466dffc /16x9466fee0.
/// Original ABI is void and replaces both angles and FOVs. This API returns both replacements.</summary>
public static class MobileApeiBakEulerPipeline
{
    public static MobileApeiEulerPipelineResult Smooth(IReadOnlyList<double[]> angles, IReadOnlyList<double[]> fovs,
        MobileApeiBakEulerConfiguration config, string method, bool wide = false)
    {
        if (angles.Count == 0) throw new ArgumentException("Original Bak MultiYaw requires a nonempty sequence.", nameof(angles));
        if (angles.Count != fovs.Count) throw new ArgumentException("Euler and FOV sample counts must agree.");
        var c = config.Euler;
        var unwrapped = angles.Select(v => (double[])v.Clone()).ToArray();
        var yaw = MobileApeiGeometrySignals.Unwrap(angles.Select(v => v[0]).ToArray());
        for (int i = 0; i < yaw.Length; i++) unwrapped[i][0] = yaw[i];
        var initial = MobileApeiEulerSmoothing.Smooth(unwrapped, checked(2 * c.Window), checked(3 * c.Sigma1), c.Sigma2, "bilateral");
        var yawGroups = MobileApeiDerivativeRegions.Select(initial.Select(v => v[0]).ToArray(), c.StableMinimum, c.YawThreshold, c.Merge, c.MergeParameter);
        var pitchGroups = MobileApeiDerivativeRegions.Select(initial.Select(v => v[1]).ToArray(), c.StableMinimum, c.PitchThreshold, c.Merge, c.MergeParameter);
        var stable = MobileApeiEulerRegions.IntersectStable(yawGroups, pitchGroups, c.StableMinimum);
        if (wide)
        {
            // Bak16x9 rejects stable regions whose ORIGINAL pitch span exceeds 45 degrees.
            stable = stable.Where(group =>
            {
                double maximum = double.NegativeInfinity, minimum = double.PositiveInfinity;
                for (int i = group[0]; i < group[1]; i++)
                {
                    double value = unwrapped[i][1];
                    if (value >= maximum) maximum = value;
                    if (minimum >= value) minimum = value;
                }
                return !(maximum - minimum > 45);
            }).ToArray();
        }
        var result = MobileApeiEulerSegmentInterpolation.Apply(unwrapped, stable, method);
        var currentFovs = MobileApeiConstantIntervals.ApplyVectors(fovs, stable);
        int sigma1 = wide ? c.Sigma1 : 5, sigma2 = wide ? c.Sigma2 : 5;
        result = MobileApeiEulerSmoothing.Smooth(result, c.Window, sigma1, sigma2, "mean");
        yaw = MobileApeiGeometrySignals.Unwrap(result.Select(v => v[0]).ToArray());
        var pitch = result.Select(v => v[1]).ToArray();
        var positive = MobileApeiMultiYawPeakDetection.Find(yaw, pitch, currentFovs, config.MaximumPeakWidth,
            config.MinimumSide, config.PeakProminence, config.MinimumAmplitude, config.MaximumSecondaryVariation, config.MinimumRate);
        var negative = MobileApeiMultiYawPeakDetection.Find(yaw.Select(v => -v).ToArray(), pitch, currentFovs, config.MaximumPeakWidth,
            config.MinimumSide, config.PeakProminence, config.MinimumAmplitude, config.MaximumSecondaryVariation, config.MinimumRate);
        var ranges = positive.Concat(negative).Select(v => new[] { v.First, v.Last }).ToArray();
        if (ranges.Length != 0)
        {
            var merged = MobileApeiEulerRegions.Merge(ranges, 30);
            result = MobileApeiEulerSegmentInterpolation.Apply(result, merged, "slerp");
            currentFovs = MobileApeiConstantIntervals.ApplyVectors(currentFovs, merged);
        }
        result = MobileApeiEulerSmoothing.Smooth(result, c.Window, sigma1, sigma2, "mean");
        return new(result, result.Select(v => (double[])v.Clone()).ToArray(), currentFovs);
    }
}
