namespace Insta360.AutoEdit.MobileCompat.Templates;
public readonly record struct MobileMeishePoint(float X,float Y);
/// <summary>MeisheV2Delegate.h: keep a margin visible when the WHOLE decoration
/// leaves the canvas. This deliberately does not fit a partially clipped caption.</summary>
public static class MobileMeisheCaptionBounds
{
    public static MobileMeishePoint Correction(int width,int height,IReadOnlyList<MobileMeishePoint> vertices,float marginPixels)
    {
        if(vertices.Count==0)return default;
        float left=float.PositiveInfinity,right=float.NegativeInfinity,top=float.PositiveInfinity,bottom=float.NegativeInfinity;
        foreach(var point in vertices)
        {
            float x=width/2+point.X,y=height/2-point.Y;
            left=MathF.Min(left,x);right=MathF.Max(right,x);top=MathF.Min(top,y);bottom=MathF.Max(bottom,y);
        }
        float dx=right<marginPixels?marginPixels-right:left>width-marginPixels?width-marginPixels-left:0;
        float screenDy=bottom<marginPixels?marginPixels-bottom:top>height-marginPixels?height-marginPixels-top:0;
        return new(dx,-screenDy);
    }
}
