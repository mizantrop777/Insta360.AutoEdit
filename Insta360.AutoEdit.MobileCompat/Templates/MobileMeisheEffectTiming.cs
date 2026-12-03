namespace Insta360.AutoEdit.MobileCompat.Templates;
/// <summary>NumberEqualUtil and MeisheV2Delegate/EffectRenderCoreWrapper timing,2.34.7.</summary>
public static class MobileMeisheEffectTiming
{
    private static bool Equal(double a,double b)=>a==b||Math.Abs(a-b)<1e-6;
    public static bool Includes(double startMilliseconds,double endMilliseconds,double currentMilliseconds,bool rightOpen=false)=>
        (startMilliseconds<=currentMilliseconds||Equal(startMilliseconds,currentMilliseconds))&&
        (endMilliseconds>=currentMilliseconds||Equal(endMilliseconds,currentMilliseconds))&&
        !(rightOpen&&Equal(endMilliseconds,currentMilliseconds));
    public static long GetRelativeMicroseconds(long currentMicroseconds,double startMilliseconds)
    {
        // Mobile casts effectStartTime to long (truncation), then subtracts only positive origins.
        long origin=checked((long)(startMilliseconds*1000));
        return origin>0?checked(currentMicroseconds-origin):currentMicroseconds;
    }
}
