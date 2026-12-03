namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original PanoTracker::GetTargetPosition float boundary and
/// TopObjectsTracker::TrackProposal -> Contours2Bbox panorama reconstruction.</summary>
public static class MobilePanoMainTopTrackerGeometry
{
    public static MobilePanoMainTrackerPosition NarrowPosition(MobilePanoMainTrackerPosition position) =>
        new(position.Box,new((float)position.Center.X,(float)position.Center.Y),
            position.Contours.Select(p=>new MobilePanoMainTrackerPoint((float)p.X,(float)p.Y)).ToArray());

    public static MobilePanoMainCropBox SourceBox(MobilePanoMainTrackerPosition paddedPosition,
        float sourceScale,int sourceWidth,int sourceHeight)
    {
        if (!float.IsFinite(sourceScale) || sourceScale<=0) throw new ArgumentOutOfRangeException(nameof(sourceScale));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);
        if (paddedPosition.Contours.Count!=8) throw new ArgumentException("Native tracker position requires eight ordered contour points.",nameof(paddedPosition));
        // Both conversions and the division occur in FLOAT in the native wrapper.
        float centerX=(float)paddedPosition.Center.X/sourceScale;
        float centerY=(float)paddedPosition.Center.Y/sourceScale;
        float[] x=paddedPosition.Contours.Select(p=>(float)p.X/sourceScale).ToArray();
        float[] y=paddedPosition.Contours.Select(p=>(float)p.Y/sourceScale).ToArray();
        for (int i=0;i<8;i++)
        {
            float distance=MathF.Abs(x[i]-centerX);
            // Preserve the original displacement, including its asymmetric subtraction.
            if (distance>(float)(sourceWidth/2)) x[i]-=distance;
        }
        int left, right, top, bottom;
        if (centerY<=sourceHeight*.5f) {left=0;right=6;top=7;bottom=4;}
        else {left=2;right=4;top=0;bottom=3;}
        float dx=x[right]-x[left],dy=y[bottom]-y[top];
        double width=dx<0 ? (double)sourceWidth-dx : dx;
        float cx=(float)Math.FusedMultiplyAdd(width,.5,x[left]);
        float cy=(float)Math.FusedMultiplyAdd(dy,.5,y[top]);
        float wrapped=(float)((double)cx%sourceWidth);
        wrapped+=(wrapped<0 ? (float)sourceWidth : -0f);
        float floatWidth=(float)width;
        float boundedY=cy<0 ? 0f : sourceHeight<=cy ? sourceHeight : cy;
        return new((double)(wrapped-floatWidth*.5f),(double)(boundedY-dy*.5f),
            Math.Min((double)floatWidth,sourceWidth),Math.Min((double)dy,sourceHeight));
    }
}
