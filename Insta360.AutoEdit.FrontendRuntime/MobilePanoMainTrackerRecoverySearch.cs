namespace Insta360.AutoEdit.FrontendRuntime;

public readonly record struct MobilePanoMainRecoverySearch(MobilePanoMainCropBox Box,float NextFallbackSize);

/// <summary>Original LongTermLightMbTracker::UpdateRecvPosition five-position
/// lost-target search, including near-frame-edge square fallback and clipping.</summary>
public static class MobilePanoMainTrackerRecoverySearch
{
    public static MobilePanoMainRecoverySearch Next(MobilePanoMainCropBox goodBox,int width,int height,int frameStep,float fallbackSize)
    {
        if (width<1 || height<1 || frameStep<0) throw new ArgumentOutOfRangeException(nameof(frameStep));
        double w=goodBox.Width,h=goodBox.Height;
        double centerX=Math.FusedMultiplyAdd(w,.5,goodBox.X),centerY=Math.FusedMultiplyAdd(h,.5,goodBox.Y);
        float edgeX=(float)Math.Min(centerX,width-centerX),edgeY=(float)Math.Min(centerY,height-centerY);
        if (width*.15>=edgeX || height*.15>=edgeY) { w=fallbackSize;h=fallbackSize; }
        else fallbackSize=(float)((w+h)*.5);
        (int dx,int dy)=(frameStep%5) switch {0=>(0,0),1=>(0,-1),2=>(0,1),3=>(1,0),_=>(-1,0)};
        double x=goodBox.X+(dx*2.5f)*fallbackSize,y=goodBox.Y+(dy*2.5f)*fallbackSize;
        x=Math.Min(Math.Max(x,0),width-w);y=Math.Min(Math.Max(y,0),height-h);
        double left=Math.Max(x,0),top=Math.Max(y,0);
        double cw=x<0 ? Math.Min(width,w-(0-x)):Math.Min(w,width-x);
        double ch=y<0 ? Math.Min(height,h-(0-y)):Math.Min(h,height-y);
        var box=cw>0 && ch>0 ? new MobilePanoMainCropBox(left,top,cw,ch):new(0,0,0,0);
        return new(box,fallbackSize);
    }
}
