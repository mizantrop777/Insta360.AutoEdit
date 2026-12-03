using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Stitching;

// Numeric values follow the public Media SDK CameraAccessoryType declaration.
public enum MediaSdkCameraAccessoryType
{
    AutoDetect = -1,
    Normal = 0,
    Waterproof = 1,
    OnerLensGuard = 2,
    OnerLensGuardPro = 3,
    Onex2LensGuard = 4,
    Onex2LensGuardPro = 5,
    Pano283LensGuardPro = 6,
    DiveCaseAir = 7,
    DiveCaseWater = 8,
    InvisibleDiveCaseAir = 9,
    InvisibleDiveCaseWater = 10,
    LensGuardA = 11,
    LensGuardS = 12,
    LensGuardAS = 13,
    Onex5Nd16 = 14,
    Onex5Nd32 = 15,
    Onex5Nd64 = 16,
    Oner283LensGuardPro = 17,
    OnerLensGuardFpv = 18,
    Onex4AirDiveCaseAir = 19,
    Onex4AirDiveCaseWater = 20,
    Undetermined = 100
}

public static class MediaSdkCalibrationMap
{
    public static MediaSdkCameraAccessoryType Resolve(StitchCalibrationSelection selection) =>
        selection.Source == StitchCalibrationSelectionSource.User
            ? ResolveProfile(selection.Profile)
            : MediaSdkCameraAccessoryType.AutoDetect;

    public static MediaSdkCameraAccessoryType ResolveProfile(StitchCalibrationProfile profile) => profile switch
    {
        StitchCalibrationProfile.Original => MediaSdkCameraAccessoryType.Normal,
        StitchCalibrationProfile.ProtectorFasten => MediaSdkCameraAccessoryType.Onex2LensGuardPro,
        StitchCalibrationProfile.ProtectorAdhere => MediaSdkCameraAccessoryType.Onex2LensGuard,
        StitchCalibrationProfile.ProtectorA => MediaSdkCameraAccessoryType.LensGuardA,
        StitchCalibrationProfile.ProtectorS => MediaSdkCameraAccessoryType.LensGuardS,
        StitchCalibrationProfile.ProtectorAsAverage => MediaSdkCameraAccessoryType.LensGuardAS,
        StitchCalibrationProfile.DivingAir => MediaSdkCameraAccessoryType.DiveCaseAir,
        StitchCalibrationProfile.DivingWater => MediaSdkCameraAccessoryType.DiveCaseWater,
        StitchCalibrationProfile.DivingInvisibleAir => MediaSdkCameraAccessoryType.InvisibleDiveCaseAir,
        StitchCalibrationProfile.DivingInvisibleWater => MediaSdkCameraAccessoryType.InvisibleDiveCaseWater,
        StitchCalibrationProfile.Waterproof => MediaSdkCameraAccessoryType.Waterproof,
        StitchCalibrationProfile.FilterNd16 => MediaSdkCameraAccessoryType.Onex5Nd16,
        StitchCalibrationProfile.FilterNd32 => MediaSdkCameraAccessoryType.Onex5Nd32,
        StitchCalibrationProfile.FilterNd64 => MediaSdkCameraAccessoryType.Onex5Nd64,
        _ => throw new NotSupportedException(
            $"Media SDK does not expose an accessory mapping for {profile}.")
    };
}
