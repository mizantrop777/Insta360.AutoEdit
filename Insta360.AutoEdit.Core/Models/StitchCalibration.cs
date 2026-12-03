namespace Insta360.AutoEdit.Core.Models;

// Values match com.arashivision.inskmp.editsdk.clipedit.editor.offset.OffsetType.
public enum StitchCalibrationProfile
{
    Original = 0,
    ProtectorFasten = 1,
    DivingWater = 2,
    DivingAir = 3,
    Waterproof = 4,
    ProtectorAdhere = 5,
    DivingInvisibleWater = 6,
    DivingInvisibleAir = 7,
    ProtectorA = 8,
    ProtectorS = 9,
    ProtectorAsAverage = 10,
    FilterNd16 = 11,
    FilterNd32 = 12,
    FilterNd64 = 13,
    DivingWaterPro = 14,
    DivingAirPro = 15,
    Micro = 16,
    FilterNd128 = 17,
    WideAngle = 18,
    Micro50 = 19,
    Micro116 = 20,
    Micro215 = 21,
    Micro380 = 22
}

public enum Insta360CameraModel
{
    Unknown,
    Drone,
    OneX2,
    Akiko,
    OneRs,
    X3,
    X4,
    X5,
    B2
}

public enum StitchCalibrationSelectionSource
{
    OriginalDefault,
    AutoDetected,
    User
}

public sealed record StitchCalibrationSelection(
    StitchCalibrationProfile Profile,
    StitchCalibrationSelectionSource Source);

public sealed record StitchOffsetConversionOptions
{
    public bool EnableProtectiveShell { get; init; }
    public bool EnableProtectiveShellSphere { get; init; }
    public bool EnablePlasticProtectiveShell { get; init; }
    public bool EnableGlassProtectiveShell { get; init; }
    public bool EnableAverageShell { get; init; }
    public bool EnableDivingWater { get; init; }
    public bool EnableDivingWaterV2 { get; init; }
    public bool EnableDivingAir { get; init; }
    public bool EnableDivingAirV2 { get; init; }
    public bool EnableWaterproof { get; init; }
    public bool EnableNd { get; init; }
    public bool EnableDivingWaterPro { get; init; }
    public bool EnableDivingAirPro { get; init; }
}

public sealed record StitchCalibrationEditorState
{
    private StitchCalibrationEditorState(
        Insta360CameraModel cameraModel,
        int cameraLensType,
        IReadOnlyList<StitchCalibrationProfile> availableProfiles,
        StitchCalibrationProfile? autoDetectedProfile,
        StitchCalibrationProfile? userProfile)
    {
        CameraModel = cameraModel;
        CameraLensType = cameraLensType;
        AvailableProfiles = availableProfiles;
        AutoDetectedProfile = autoDetectedProfile;
        UserProfile = userProfile;
    }

    public Insta360CameraModel CameraModel { get; }
    public int CameraLensType { get; }
    public IReadOnlyList<StitchCalibrationProfile> AvailableProfiles { get; }
    public StitchCalibrationProfile? AutoDetectedProfile { get; }
    public StitchCalibrationProfile? UserProfile { get; }

    public bool CanChangeCalibration => true;

    public StitchCalibrationSelection Selection => UserProfile is { } manual
        ? new StitchCalibrationSelection(manual, StitchCalibrationSelectionSource.User)
        : AutoDetectedProfile is { } detected
            ? new StitchCalibrationSelection(detected, StitchCalibrationSelectionSource.AutoDetected)
            : new StitchCalibrationSelection(
                StitchCalibrationProfile.Original,
                StitchCalibrationSelectionSource.OriginalDefault);

    public static StitchCalibrationEditorState Create(
        Insta360CameraModel cameraModel,
        int cameraLensType = 0,
        StitchCalibrationProfile? autoDetectedProfile = null,
        StitchCalibrationProfile? userProfile = null)
    {
        var availableProfiles = StitchCalibrationCatalog.GetSupportedProfiles(cameraModel, cameraLensType);
        return new StitchCalibrationEditorState(
            cameraModel,
            cameraLensType,
            availableProfiles,
            Normalize(autoDetectedProfile, availableProfiles),
            Normalize(userProfile, availableProfiles));
    }

    public StitchCalibrationEditorState ApplyAutoDetection(StitchCalibrationProfile profile) =>
        new(
            CameraModel,
            CameraLensType,
            AvailableProfiles,
            Normalize(profile, AvailableProfiles),
            UserProfile);

    public StitchCalibrationEditorState ApplyUserSelection(StitchCalibrationProfile profile)
    {
        if (!AvailableProfiles.Contains(profile))
        {
            throw new ArgumentOutOfRangeException(nameof(profile), profile, "Profile is not supported by this camera.");
        }

        return new StitchCalibrationEditorState(
            CameraModel,
            CameraLensType,
            AvailableProfiles,
            AutoDetectedProfile,
            profile);
    }

    public StitchCalibrationEditorState UseAutomaticSelection() =>
        new(CameraModel, CameraLensType, AvailableProfiles, AutoDetectedProfile, null);

    private static StitchCalibrationProfile? Normalize(
        StitchCalibrationProfile? profile,
        IReadOnlyList<StitchCalibrationProfile> availableProfiles) =>
        profile is { } value && availableProfiles.Contains(value) ? value : null;
}

public static class StitchCalibrationCatalog
{
    private static readonly StitchCalibrationProfile[] UnknownProfiles =
    [
        StitchCalibrationProfile.Original,
        StitchCalibrationProfile.ProtectorFasten,
        StitchCalibrationProfile.ProtectorAdhere,
        StitchCalibrationProfile.ProtectorA,
        StitchCalibrationProfile.ProtectorS,
        StitchCalibrationProfile.ProtectorAsAverage
    ];

    public static IReadOnlyList<StitchCalibrationProfile> GetSupportedProfiles(
        Insta360CameraModel cameraModel,
        int cameraLensType = 0) => cameraModel switch
        {
            Insta360CameraModel.Drone =>
            [
                StitchCalibrationProfile.Original,
                StitchCalibrationProfile.ProtectorFasten,
                StitchCalibrationProfile.ProtectorAdhere
            ],
            Insta360CameraModel.OneX2 =>
            [
                StitchCalibrationProfile.Original,
                StitchCalibrationProfile.DivingWater,
                StitchCalibrationProfile.ProtectorAdhere,
                StitchCalibrationProfile.ProtectorFasten
            ],
            Insta360CameraModel.Akiko or Insta360CameraModel.OneRs when cameraModel == Insta360CameraModel.Akiko || cameraLensType == 33 =>
            [
                StitchCalibrationProfile.Original,
                StitchCalibrationProfile.DivingWater,
                StitchCalibrationProfile.ProtectorFasten,
                StitchCalibrationProfile.ProtectorAdhere
            ],
            Insta360CameraModel.X3 =>
            [
                StitchCalibrationProfile.Original,
                StitchCalibrationProfile.ProtectorA,
                StitchCalibrationProfile.DivingWater,
                StitchCalibrationProfile.DivingInvisibleWater,
                StitchCalibrationProfile.DivingAir,
                StitchCalibrationProfile.DivingInvisibleAir,
                StitchCalibrationProfile.ProtectorS,
                StitchCalibrationProfile.ProtectorAsAverage
            ],
            Insta360CameraModel.X4 =>
            [
                StitchCalibrationProfile.Original,
                StitchCalibrationProfile.ProtectorS,
                StitchCalibrationProfile.ProtectorA,
                StitchCalibrationProfile.DivingInvisibleWater,
                StitchCalibrationProfile.ProtectorAsAverage,
                StitchCalibrationProfile.DivingInvisibleAir
            ],
            Insta360CameraModel.X5 =>
            [
                StitchCalibrationProfile.Original,
                StitchCalibrationProfile.ProtectorS,
                StitchCalibrationProfile.ProtectorA,
                StitchCalibrationProfile.FilterNd16,
                StitchCalibrationProfile.FilterNd32,
                StitchCalibrationProfile.FilterNd64,
                StitchCalibrationProfile.FilterNd128,
                StitchCalibrationProfile.DivingInvisibleWater,
                StitchCalibrationProfile.DivingInvisibleAir,
                StitchCalibrationProfile.DivingWaterPro,
                StitchCalibrationProfile.DivingAirPro
            ],
            _ => UnknownProfiles
        };

    public static StitchOffsetConversionOptions GetConversionOptions(
        StitchCalibrationProfile profile,
        Insta360CameraModel cameraModel) => profile switch
        {
            StitchCalibrationProfile.ProtectorFasten => new() { EnableProtectiveShell = true },
            StitchCalibrationProfile.DivingWater => new() { EnableDivingWater = true },
            StitchCalibrationProfile.DivingAir => new() { EnableDivingAir = true },
            StitchCalibrationProfile.Waterproof => new() { EnableWaterproof = true },
            StitchCalibrationProfile.ProtectorAdhere => new() { EnableProtectiveShellSphere = true },
            StitchCalibrationProfile.DivingInvisibleWater when cameraModel is Insta360CameraModel.X5 or Insta360CameraModel.B2 =>
                new() { EnableDivingWater = true },
            StitchCalibrationProfile.DivingInvisibleWater => new() { EnableDivingWaterV2 = true },
            StitchCalibrationProfile.DivingInvisibleAir when cameraModel is Insta360CameraModel.X5 or Insta360CameraModel.B2 =>
                new() { EnableDivingAir = true },
            StitchCalibrationProfile.DivingInvisibleAir => new() { EnableDivingAirV2 = true },
            StitchCalibrationProfile.ProtectorA when cameraModel == Insta360CameraModel.B2 =>
                new() { EnablePlasticProtectiveShell = true },
            StitchCalibrationProfile.ProtectorA => new() { EnableProtectiveShellSphere = true },
            StitchCalibrationProfile.ProtectorS when cameraModel == Insta360CameraModel.B2 =>
                new() { EnableGlassProtectiveShell = true },
            StitchCalibrationProfile.ProtectorS => new() { EnableProtectiveShell = true },
            StitchCalibrationProfile.ProtectorAsAverage => new() { EnableAverageShell = true },
            StitchCalibrationProfile.FilterNd16 or
            StitchCalibrationProfile.FilterNd32 or
            StitchCalibrationProfile.FilterNd64 or
            StitchCalibrationProfile.FilterNd128 => new() { EnableNd = true },
            StitchCalibrationProfile.DivingWaterPro => new() { EnableDivingWaterPro = true },
            StitchCalibrationProfile.DivingAirPro => new() { EnableDivingAirPro = true },
            _ => new()
        };
}
