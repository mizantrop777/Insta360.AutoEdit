namespace Insta360.AutoEdit.MobileCompat.AutoFrame;
/// <summary>Original CameraAnimation::GetTimeRatio(double), before float spline sampling.</summary>
public static class MobileAutoFrameCameraSourceTime
{
    public static double GetRatio(double startMilliseconds,double endMilliseconds,double sourceMilliseconds)
    {
        if(!double.IsFinite(startMilliseconds)||!double.IsFinite(endMilliseconds)||!double.IsFinite(sourceMilliseconds)||endMilliseconds<=startMilliseconds)throw new ArgumentException("Invalid camera source interval/time.");
        double time=sourceMilliseconds;if(time<startMilliseconds)time=startMilliseconds;if(time>endMilliseconds)time=endMilliseconds;
        return (time-startMilliseconds)/(endMilliseconds-startMilliseconds);
    }
}
