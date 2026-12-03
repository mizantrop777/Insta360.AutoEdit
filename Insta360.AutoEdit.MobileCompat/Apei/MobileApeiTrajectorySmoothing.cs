namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Whole current SmoothOneTraj467394c / MultiSmoothOneTraj46733f0.
/// The native TBB jobs gather/scatter Euler[0,1,5] and FOV[2,3,4]; all other view fields are retained.</summary>
public static class MobileApeiTrajectorySmoothing
{
    public static MobileApeiSmoothView[] Smooth(IReadOnlyList<MobileApeiSmoothView> views,
        MobileApeiFovConfiguration fov, MobileApeiEulerConfiguration euler, bool wide = false) =>
        Apply(views, fov, euler, null, wide);

    public static MobileApeiSmoothView[] SmoothWithBak(IReadOnlyList<MobileApeiSmoothView> views,
        MobileApeiFovConfiguration fov, MobileApeiBakEulerConfiguration euler, bool wide = false) =>
        Apply(views, fov, euler.Euler, euler, wide);

    private static MobileApeiSmoothView[] Apply(IReadOnlyList<MobileApeiSmoothView> views,
        MobileApeiFovConfiguration fov, MobileApeiEulerConfiguration euler, MobileApeiBakEulerConfiguration? bak, bool wide)
    {
        if (views.Any(v => v.Sfovs.Length != 6)) throw new ArgumentException("Trajectory smoothing requires six Sfovs components.", nameof(views));
        var angles = views.Select(v => new[] { v.Sfovs[0], v.Sfovs[1], v.Sfovs[5] }).ToArray();
        var fovs = views.Select(v => new[] { v.Sfovs[2], v.Sfovs[3], v.Sfovs[4] }).ToArray();
        var result = bak is null ? MobileApeiEulerPipeline.Smooth(angles, fovs, euler, "mean", wide)
            : MobileApeiBakEulerPipeline.Smooth(angles, fovs, bak, "mean", wide);
        var smoothedFovs = MobileApeiFovPipeline.Smooth(result.FovsAfter, fov, wide);
        var output = new MobileApeiSmoothView[views.Count];
        for (int i = 0; i < output.Length; i++)
        {
            var a = result.Output[i]; var f = smoothedFovs[i];
            output[i] = views[i] with { Sfovs = [a[0], a[1], f[0], f[1], f[2], a[2]], AttributeIndices = (int[])views[i].AttributeIndices.Clone() };
        }
        return output;
    }
}
