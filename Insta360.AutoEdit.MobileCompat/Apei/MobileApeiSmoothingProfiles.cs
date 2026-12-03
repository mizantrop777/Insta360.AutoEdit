namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Typed current EulerSmoothParams. Native fields retain offset names until caller semantics are proven.</summary>
public sealed record MobileApeiEulerParameters(MobileApeiEulerConfiguration Core, string RotationMode,
    int MaximumPeakWidth, int MinimumAmplitude, int MaximumSecondaryVariation, int PeakProminence,
    int MinimumSide, double MinimumRate, int Native88, int Native92,
    int Native100, int Native104, int Native108, int Native112, int Native116)
{
    public MobileApeiBakEulerConfiguration ToBak() => new(Core, MaximumPeakWidth, MinimumSide, PeakProminence,
        MinimumAmplitude, MaximumSecondaryVariation, MinimumRate);
}
public sealed record MobileApeiSmoothingParameters(MobileApeiEulerParameters Euler, MobileApeiFovConfiguration Fov, string FovMethod);

/// <summary>Whole current SetEulerAndFovSmoothCfg4669830. Updates only original assigned fields;
/// unknown modes/task types preserve the supplied state. Flags keep their original order.</summary>
public static class MobileApeiSmoothingProfiles
{
    /// <summary>Inline Euler/FOV defaults in MultiSmoothForTracks467400c, before SetCfg.
    /// Unnamed native slots retain the original bit patterns of .05 and .1 doubles.</summary>
    public static MobileApeiSmoothingParameters CreateDefaults()
    {
        long a=BitConverter.DoubleToInt64Bits(.05),b=BitConverter.DoubleToInt64Bits(.1);
        return new(new(new(45,3,30,40,false,25,.05,.05,20,true),"quat",160,40,15,5,40,.8,
            1,90,0,unchecked((int)a),(int)(a>>32),unchecked((int)b),(int)(b>>32)),
            new(40,1,30,.25,3,3,20,true),"uniform_filter1d");
    }
    public static MobileApeiSmoothingParameters Apply(MobileApeiSmoothingParameters current, string mode,
        int taskType, bool flag1, bool flag2, bool flag3)
    {
        if (taskType is not (0 or 1) || mode is not ("" or "ee692947" or "50361d62" or "0d04d87f")) return current;
        bool primaryMode = mode is "" or "ee692947", special = taskType == 0 && mode == "0d04d87f";
        var e = BaseEuler(current.Euler, flag1); var f = BaseFov(flag1);
        if (special) e = e with { Core = e.Core with { MaximumPeakProminence = 28, RequireStationaryEndpoint = true } };
        if (taskType == 0)
        {
            if (flag1)
            {
                if (flag3 || flag2)
                {
                    e = e with { Core = e.Core with { Window = flag3 ? 30 : 25, YawThreshold = .15, PitchThreshold = .2, MergeParameter = 0, Merge = false },
                        MaximumPeakWidth = 121, MinimumAmplitude = special && flag3 ? 20 : 40, MaximumSecondaryVariation = 15, PeakProminence = 5,
                        MinimumSide = 40, Native92 = 30 };
                    if (special) e = e with { MinimumRate = 1.9 };
                    f = f with { Window = flag3 ? 25 : 15, Minimum = flag3 ? 18 : 12, Parameter3 = 1, Parameter4 = 0, Merge = false };
                    if (!flag3 && primaryMode) f = f with { Parameter2 = .8 };
                }
            }
            else if (flag3)
            {
                e = e with { Core = e.Core with { YawThreshold = .1, PitchThreshold = .1, MergeParameter = 0, Merge = false },
                    MaximumPeakWidth = 161, MinimumAmplitude = 40, MaximumSecondaryVariation = 15, PeakProminence = 10, MinimumSide = 60, Native92 = 30 };
                if (special) e = e with { MinimumRate = 1.9 };
                f = f with { Parameter4 = 0, Merge = false };
            }
            else if (flag2)
            {
                e = e with { Core = e.Core with { Window = 30, MergeParameter = 0, Merge = false },
                    MaximumPeakWidth = 161, MinimumAmplitude = 40, MaximumSecondaryVariation = 15, PeakProminence = 5, MinimumSide = 60, Native92 = 30 };
                if (special) e = e with { MinimumRate = 1.9 };
                f = WideSecondaryFov(f);
            }
        }
        else if (!flag1)
        {
            if (primaryMode)
            {
                if (flag3)
                {
                    e = e with { Core = e.Core with { YawThreshold = .1, PitchThreshold = .1, MergeParameter = 0, Merge = false } };
                    f = f with { Parameter4 = 0, Merge = false };
                }
                else if (flag2)
                {
                    e = e with { Core = e.Core with { Window = 30, MergeParameter = 0, Merge = false }, Native92 = 30 };
                    f = WideSecondaryFov(f);
                }
            }
        }
        else if (flag3)
        {
            e = e with { Core = e.Core with { PitchThreshold = .2, MergeParameter = 0, Merge = false } };
            f = f with { Minimum = 18, Parameter3 = 1, Parameter4 = 0, Merge = false };
        }
        else if (flag2)
        {
            e = e with { Core = e.Core with { Window = 25, YawThreshold = .1, PitchThreshold = .2, MergeParameter = 0, Merge = false } };
            f = f with { Window = 15, Minimum = 12, Parameter2 = .8, Parameter3 = 1, Parameter4 = 0, Merge = false };
        }
        return new(e, f, "uniform_filter1d");
    }
    private static MobileApeiEulerParameters BaseEuler(MobileApeiEulerParameters e, bool flag1) => e with
    {
        Core = e.Core with { Window = flag1 ? 30 : 45, Sigma1 = 3, Sigma2 = 30, StableMinimum = 25,
            YawThreshold = flag1 ? .13 : .05, PitchThreshold = flag1 ? .13 : .05, MergeParameter = 20, Merge = true },
        RotationMode = "quat", Native88 = 1
    };
    private static MobileApeiFovConfiguration BaseFov(bool flag1) => flag1
        ? new(25, 1, 24, .1, 1.2, .8, 10, true) : new(40, 1, 30, .25, 3, 3, 20, true);
    private static MobileApeiFovConfiguration WideSecondaryFov(MobileApeiFovConfiguration f) =>
        f with { Window = 30, Minimum = 25, Parameter1 = .2, Parameter2 = 2, Parameter3 = 2, Parameter4 = 0, Merge = false };
}
