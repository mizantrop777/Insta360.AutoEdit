namespace Insta360.AutoEdit.FrontendRuntime;
public readonly record struct MobilePanoMainTrackerPoint(double X,double Y);
public sealed record MobilePanoMainTrackerPosition(MobilePanoMainCropBox Box,MobilePanoMainTrackerPoint Center,IReadOnlyList<MobilePanoMainTrackerPoint> Contours);

/// <summary>Original PanoTrackerPadded::GetTargetPosition and BoxUtil's eight
/// contour points in native order. Undo padding and initialization scale before
/// constructing the center and contours; midpoint calculations use double FMA.</summary>
public static class MobilePanoMainPaddedGeometry
{
    public static MobilePanoMainTrackerPosition Position(MobilePanoMainCropBox paddedBox,float scale,int paddingX=160,int paddingY=80)
    {
        if (!float.IsFinite(scale) || scale<=0) throw new ArgumentOutOfRangeException(nameof(scale));
        var box=new MobilePanoMainCropBox((paddedBox.X-paddingX)/scale,(paddedBox.Y-paddingY)/scale,paddedBox.Width/scale,paddedBox.Height/scale);
        double cx=Math.FusedMultiplyAdd(box.Width,.5,box.X),cy=Math.FusedMultiplyAdd(box.Height,.5,box.Y),right=box.X+box.Width,bottom=box.Y+box.Height;
        return new(box,new(cx,cy),[new(box.X,box.Y),new(box.X,cy),new(box.X,bottom),new(cx,bottom),new(right,bottom),new(right,cy),new(right,box.Y),new(cx,box.Y)]);
    }
}
