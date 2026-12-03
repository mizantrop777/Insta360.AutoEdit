namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiAspectClassification(int AspectCode, double AspectRatio);

/// <summary>Native GetClosestResolution (Android 0x3b2a0ec), used by ScreenSpecificAspect.</summary>
public static class MobileApeiAspectClassifier
{
    // Preserve the native double constant and float-derived boundary values.
    private const double DegreesToRadians = 0.01745329238474369;

    public static MobileApeiAspectClassification GetClosestResolution(
        IReadOnlyList<double> sfovs, bool anglesInDegrees = true)
    {
        ArgumentNullException.ThrowIfNull(sfovs);
        if (sfovs.Count < 6) return new(64, 0);
        double horizontal = sfovs[2];
        double vertical = sfovs[3];
        if (anglesInDegrees)
        {
            horizontal *= DegreesToRadians;
            vertical *= DegreesToRadians;
        }
        double ratio = Math.Tan(horizontal * .5) / Math.Tan(vertical * .5);
        int aspect = ratio < .75 ? (int)MobileApeiViewAspect.Vertical9By16
            : ratio < 1.149999976158142 ? (int)MobileApeiViewAspect.Square
            : ratio < 1.3700000047683716 ? (int)MobileApeiViewAspect.FourByThree
            : ratio >= 2.109999895095825 && ratio < 2.75 ? (int)MobileApeiViewAspect.Anamorphic235By100
            : (int)MobileApeiViewAspect.Wide16By9;
        return new(aspect, ratio);
    }
}
