namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public enum MobileHybridProcessorKind
{
    Plane,
    PanoPhoto,
    Panorama,
    PanoSpecial,
    SingleFisheye
}

public enum MobileHybridErrorDomain
{
    Unknown,
    Bva,
    Fcp
}

public static class MobileHybridNativeRules
{
    public const int InvalidProcessorType = -1;
    public const int PanoPhotoProcessorType = 100;
    public const int PanoramaProcessorType = 101;
    public const int PanoSpecialProcessorType = 102;

    public static bool TryMapProcessorType(int processorType, out MobileHybridProcessorKind kind)
    {
        if (processorType is >= 0 and < 3)
        {
            kind = MobileHybridProcessorKind.Plane;
            return true;
        }

        switch (processorType)
        {
            case PanoPhotoProcessorType:
                kind = MobileHybridProcessorKind.PanoPhoto;
                return true;
            case PanoramaProcessorType:
                kind = MobileHybridProcessorKind.Panorama;
                return true;
            case PanoSpecialProcessorType:
                kind = MobileHybridProcessorKind.PanoSpecial;
                return true;
            case >= 200 and < 203:
                kind = MobileHybridProcessorKind.SingleFisheye;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    public static bool ShouldUseFallback(
        double totalTrimDurationMs,
        int parserMode,
        int processorType) =>
        totalTrimDurationMs < 20_000d &&
        parserMode == 0 &&
        processorType == PanoramaProcessorType;

    public static bool IsSkippableError(MobileHybridErrorDomain domain, int code) =>
        domain switch
        {
            MobileHybridErrorDomain.Bva => code is 511 or 512 or 514,
            MobileHybridErrorDomain.Fcp => code == -9000,
            _ => false
        };
}
