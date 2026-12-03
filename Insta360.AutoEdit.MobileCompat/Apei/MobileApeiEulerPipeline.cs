namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Fields consumed by current non-Bak Euler callbacks, from the original 152-byte configuration.</summary>
public sealed record MobileApeiEulerConfiguration(int Window, int Sigma1, int Sigma2, double MaximumPeakProminence,
    bool RequireStationaryEndpoint, int StableMinimum, double YawThreshold, double PitchThreshold,
    double MergeParameter, bool Merge);
public sealed record MobileApeiEulerPipelineResult(double[][] Output, double[][] InputAfter, double[][] FovsAfter);

/// <summary>Whole SmoothEulerPipelineLowFps466f0d4 and LowFps16x94671100.
/// Bak callbacks have separate peak qualification and FOV mutation and must not use this path.</summary>
public static class MobileApeiEulerPipeline
{
    public static MobileApeiEulerPipelineResult Smooth(IReadOnlyList<double[]> angles, IReadOnlyList<double[]> fovs,
        MobileApeiEulerConfiguration config, string method, bool wide = false)
    {
        if (angles.Count != fovs.Count) throw new ArgumentException("Euler and FOV sample counts must agree.");
        var unwrapped = angles.Select(v => (double[])v.Clone()).ToArray();
        var yaw = MobileApeiGeometrySignals.Unwrap(angles.Select(v => v[0]).ToArray());
        for (int i = 0; i < yaw.Length; i++) unwrapped[i][0] = yaw[i];
        var initial = MobileApeiEulerSmoothing.Smooth(unwrapped, checked(2 * config.Window), checked(3 * config.Sigma1), config.Sigma2, "bilateral");
        int[][] yawGroups = MobileApeiDerivativeRegions.Select(initial.Select(v => v[0]).ToArray(), config.StableMinimum, config.YawThreshold, config.Merge, config.MergeParameter);
        int[][] pitchGroups = MobileApeiDerivativeRegions.Select(initial.Select(v => v[1]).ToArray(), config.StableMinimum, config.PitchThreshold, config.Merge, config.MergeParameter);
        int[][] stable = MobileApeiEulerRegions.IntersectStable(yawGroups, pitchGroups, config.StableMinimum);
        var result = MobileApeiEulerSegmentInterpolation.Apply(unwrapped, stable, method);
        int sigma1 = wide ? config.Sigma1 : 5, sigma2 = wide ? config.Sigma2 : 5;
        result = MobileApeiEulerSmoothing.Smooth(result, config.Window, sigma1, sigma2, "mean");
        yaw = MobileApeiGeometrySignals.Unwrap(result.Select(v => v[0]).ToArray());
        var positive = MobileApeiYawPeakDetection.Find(yaw, fovs, 121, 10, 25, config.MaximumPeakProminence, config.RequireStationaryEndpoint);
        var negative = MobileApeiYawPeakDetection.Find(yaw.Select(v => -v).ToArray(), fovs, 121, 10, 25, config.MaximumPeakProminence, config.RequireStationaryEndpoint);
        var ranges = positive.Concat(negative).Select(v => new[] { v.First, v.Last }).ToArray();
        if (wide || ranges.Length != 0)
        {
            var merged = MobileApeiEulerRegions.Merge(ranges, 30);
            if (merged.Length != 0) result = MobileApeiEulerSegmentInterpolation.Apply(result, merged, "slerp");
        }
        result = MobileApeiEulerSmoothing.Smooth(result, config.Window, sigma1, sigma2, "mean");
        return new(result, unwrapped, fovs.Select(v => (double[])v.Clone()).ToArray());
    }
}
