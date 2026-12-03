namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original partner proximity47dc654, using normalized PosPano boxes.
/// Preserve native integer end-coordinate truncation and wrapped remainders.</summary>
public static class MobilePanoFilterRoleProximity
{
    private readonly record struct Rect(double X,double Y,double Width,double Height);
    private static int NativeInt(double value)=>double.IsNaN(value)?0:value>=int.MaxValue?int.MaxValue:value<=int.MinValue?int.MinValue:(int)value;
    private static Rect Convert(MobilePanoMainCropBox b,int width,int height)
    {
        double x=b.X*width,y=b.Y*height;
        double endX=NativeInt((b.X+b.Width)*width)%width,endY=NativeInt((b.Y+b.Height)*height)%height;
        return new((x+endX)*.5,(y+endY)*.5,Math.Abs(endX-x),Math.Abs(endY-y));
    }
    public static bool Any(MobilePanoFilterPosItem source,IReadOnlyList<MobilePanoFilterPosItem> others,int width,int height,float threshold)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if(others.Count==0)return false;
        var a=Convert(source.Position.Box,width,height);
        foreach(var other in others)
        {
            if(other.ProposalId==source.ProposalId)continue;
            var b=Convert(other.Position.Box,width,height);
            double halfWidth=(a.Width+b.Width)*.5,halfHeight=(a.Height+b.Height)*.5;
            double deltaX=Math.Abs(b.X-a.X),wrapped=Math.Min(b.X,a.X)+width-Math.Max(b.X,a.X);
            if(deltaX-wrapped>0.000001)deltaX=wrapped;
            double deltaY=Math.Abs(b.Y-a.Y),verticalOverlap=halfHeight-deltaY,distance;
            if(halfWidth-deltaX<=0.000001)
            {
                distance=deltaX-halfWidth;
                if(verticalOverlap<=0.000001)distance=Math.Sqrt((deltaY-halfHeight)*(deltaY-halfHeight)+distance*distance);
            }
            else
            {
                distance=verticalOverlap>0.000001?0:deltaY-halfHeight;
            }
            double normalized=distance>0?distance/width:0;
            if(normalized-threshold<=0.000001)return true;
        }
        return false;
    }
}
