namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public enum MobileHybridFileType
{
    Plane,
    Vr360,
    FishEye
}

public sealed record MobileHybridMediaTraits
{
    public required MobileHybridFileType FileType { get; init; }

    public required bool IsVideo { get; init; }

    public bool IsBurst { get; init; }

    public bool HasPhotoHdr { get; init; }

    public bool IsIntervalShooting { get; init; }

    public bool IsHdrVideo { get; init; }

    public bool HasSlowMotion { get; init; }

    public bool IsBulletTime { get; init; }

    public bool IsTimeLapse { get; init; }

    public bool IsTimeShift { get; init; }

    public bool IsSuperVideo { get; init; }

    public bool IsLoopRecording { get; init; }

    public bool IsStarLapse { get; init; }

    public bool IsDrivingRecordVideo { get; init; }

    public bool IsIntervalVideo { get; init; }

    public bool IsInstaMedia { get; init; }

    public bool IsFmg { get; init; }

    public bool IsPriorityCloud { get; init; }

    public bool IsStitchInside { get; init; }
}

public static class MobileHybridMediaClassifier
{
    public static MobileHybridShootingMode GetShootingMode(MobileHybridMediaTraits media)
    {
        ArgumentNullException.ThrowIfNull(media);

        if (!media.IsVideo)
        {
            if (media.IsBurst)
            {
                return MobileHybridShootingMode.PhotoBurst;
            }

            if (media.HasPhotoHdr)
            {
                return MobileHybridShootingMode.PhotoHdr;
            }

            return media.IsIntervalShooting
                ? MobileHybridShootingMode.PhotoIntervalShooting
                : MobileHybridShootingMode.PhotoNormal;
        }

        if (media.IsHdrVideo)
        {
            return MobileHybridShootingMode.VideoHdr;
        }

        if (media.HasSlowMotion)
        {
            return MobileHybridShootingMode.VideoSlowMotion;
        }

        if (media.IsBulletTime)
        {
            return MobileHybridShootingMode.VideoBulletTime;
        }

        if (media.IsTimeLapse)
        {
            return MobileHybridShootingMode.VideoTimelapse;
        }

        if (media.IsTimeShift)
        {
            return MobileHybridShootingMode.VideoTimeshift;
        }

        if (media.IsSuperVideo)
        {
            return MobileHybridShootingMode.VideoSuperNormal;
        }

        if (media.IsLoopRecording)
        {
            return MobileHybridShootingMode.VideoLoopRecording;
        }

        if (media.IsStarLapse)
        {
            return MobileHybridShootingMode.VideoStarlapse;
        }

        if (media.IsDrivingRecordVideo)
        {
            return MobileHybridShootingMode.VideoDashCam;
        }

        return media.IsIntervalVideo
            ? MobileHybridShootingMode.FolderTypeIntervalVideo
            : MobileHybridShootingMode.VideoNormal;
    }

    public static MobileHybridSourceType GetSourceType(MobileHybridMediaTraits media)
    {
        ArgumentNullException.ThrowIfNull(media);
        return media.FileType switch
        {
            MobileHybridFileType.Vr360 => MobileHybridSourceType.Panorama,
            MobileHybridFileType.FishEye => MobileHybridSourceType.SingleFisheye,
            _ => MobileHybridSourceType.Plane
        };
    }

    public static bool GetIsStitched(MobileHybridMediaTraits media)
    {
        ArgumentNullException.ThrowIfNull(media);
        if (media.FileType == MobileHybridFileType.Vr360 &&
            (!media.IsInstaMedia || media.IsFmg || media.IsPriorityCloud))
        {
            return true;
        }

        return media.IsStitchInside;
    }

    public static bool NeedsStabilizer(MobileHybridMediaTraits media)
    {
        ArgumentNullException.ThrowIfNull(media);
        return !(media.FileType == MobileHybridFileType.Vr360 && !media.IsInstaMedia);
    }
}
