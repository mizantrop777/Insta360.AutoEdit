namespace Insta360.AutoEdit.MobileCompat.Templates;

public readonly record struct MobileMeisheClipTiming(double StartMilliseconds,double DurationMilliseconds,
    double StartTransitionMilliseconds,double EndTransitionMilliseconds)
{
    public double EndMilliseconds => StartMilliseconds+DurationMilliseconds;
    public double ExtendedStartMilliseconds => StartMilliseconds-StartTransitionMilliseconds/2;
    public double ExtendedEndMilliseconds => EndMilliseconds+EndTransitionMilliseconds/2;
    public (double Start,double End) StartTransitionRange => (ExtendedStartMilliseconds,StartMilliseconds+StartTransitionMilliseconds/2);
    public (double Start,double End) EndTransitionRange => (EndMilliseconds-EndTransitionMilliseconds/2,ExtendedEndMilliseconds);
}
