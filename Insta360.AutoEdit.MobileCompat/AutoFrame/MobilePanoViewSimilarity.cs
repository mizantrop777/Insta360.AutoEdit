namespace Insta360.AutoEdit.MobileCompat.AutoFrame;
/// <summary>Original MeanFovL1Similarity0x36bdbe4 and normalization0x36bded8.
/// Compares every pair of views across both sequences, not frame-aligned pairs.
/// Horizontal FOV is normalized by the original helper but is not in its metric.</summary>
public static class MobilePanoViewSimilarity
{
    private readonly record struct Normalized(float Yaw,float Pitch,float VerticalFov,float Distance,float Auxiliary);
    private static Normalized Normalize(MobilePanoTargetRenderView v)
    {
        const double radians=Math.PI/180d;
        return new((float)((double)(v.YawDegrees+180f)*radians),(float)((double)(90f-v.PitchDegrees)*radians),
            (float)((double)v.VerticalFovDegrees*radians),v.Distance,(float)((double)(v.AuxiliaryField7+180f)*radians));
    }
    public static float Mean(IReadOnlyList<MobilePanoTargetRenderView> left,IReadOnlyList<MobilePanoTargetRenderView> right,float orientationWeight=.5f)
    {
        if(left.Count==0||right.Count==0)return 0;
        var a=left.Select(Normalize).ToArray();var b=right.Select(Normalize).ToArray();double sum=0;
        float otherWeight=(1f-orientationWeight)*.5f;
        foreach(var x in a)
        {
            float shifted=(float)((double)x.Yaw+2d*Math.PI);
            foreach(var y in b)
            {
                float yawA=x.Yaw,yawB=y.Yaw;
                if((float)(yawA-yawB)>Math.PI)yawB=(float)((double)yawB+2d*Math.PI);
                else if((float)(yawB-yawA)>Math.PI)yawA=shifted;
                float denominator=(MathF.Abs(yawA-yawB)*orientationWeight+1f)+MathF.Abs(x.Pitch-y.Pitch)*orientationWeight;
                denominator+=otherWeight*(MathF.Abs(x.VerticalFov-y.VerticalFov)+MathF.Abs(x.Distance-y.Distance));
                denominator+=otherWeight*(float)Math.Sin(MathF.Abs(x.Auxiliary-y.Auxiliary));
                sum+=(float)(1d/denominator);
            }
        }
        return (float)(sum/((double)left.Count*right.Count));
    }
}
