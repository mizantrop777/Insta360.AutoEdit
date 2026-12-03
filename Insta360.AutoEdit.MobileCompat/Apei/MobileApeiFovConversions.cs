namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current GetRealFovFromCamFov45ff6d8 and GetCamFovFromRealFov4672050, radians.</summary>
public static class MobileApeiFovConversions
{
    public static double ToReal(double distance,double cameraFov,double aspect=1)
    {
        double value=distance*Math.Sin(cameraFov*.5)/aspect;
        if(value< -1)value=-1;else if(value>1)value=1;
        double half=Math.FusedMultiplyAdd(cameraFov,.5,Math.Asin(value));return half+half;
    }
    public static double ToCamera(double distance,double realFov)
    {
        double half=realFov*.5,value=Math.Atan(Math.Sin(half)/(distance+Math.Cos(half)));return value+value;
    }
}

