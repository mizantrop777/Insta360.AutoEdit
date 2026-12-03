namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

/// <summary>SmartTrackCameraStatePointProvider.toStatePoint + FovDistanceUtils,
/// 2.34.7 classes14/classes12. Input/output FOV are radians. This step precedes
/// RecordCallbackUtils.applyOffset and the optional new-player ratio converter.</summary>
public static class MobileSmartTrackFov
{
    public static float ConvertTargetFov(float modelFovRadians, bool isNewPlayer,
        (int Width, int Height)? constraintRatio)
    {
        if (isNewPlayer) return HorizontalToVertical(modelFovRadians, 9, 16);
        if (constraintRatio is not { } ratio) return modelFovRadians;
        if (ratio.Width < ratio.Height)
            return HorizontalToVertical((double)modelFovRadians * 0.9d, ratio.Width, ratio.Height);
        if (ratio.Width > ratio.Height)
            return HorizontalToVertical(VerticalToHorizontal(modelFovRadians, ratio.Width, ratio.Height) * 0.83d,
                ratio.Width, ratio.Height);
        return modelFovRadians;
    }

    public static float HorizontalToVertical(double radians, int width, int height)
    {
        double aspect = ((double)width * 1d) / height;
        return (float)(Math.Atan(Math.Tan(radians / 2d) / aspect) * 2d);
    }

    // Original Java signature returns double but explicitly narrows to float
    // first. Removing that narrowing changes the subsequent legacy0.83 scaling.
    public static double VerticalToHorizontal(double radians, int width, int height)
    {
        double aspect = ((double)width * 1d) / height;
        return (float)(Math.Atan(Math.Tan(radians / 2d) * aspect) * 2d);
    }
}
