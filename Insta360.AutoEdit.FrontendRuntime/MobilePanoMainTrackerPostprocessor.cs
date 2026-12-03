namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainTrackerUpdate(MobilePanoMainCropBox Box,float PositiveLogitMean,
    float NextWidth,float NextHeight,int SelectedCell)
{ public float MaxRawLogit { get; init; } }

/// <summary>LightTrackerImpl::Update numeric model-response path for the MAIN
/// official 16x16/stride16 configuration. Crop/preprocess/inference are external.</summary>
public static class MobilePanoMainTrackerPostprocessor
{
    public static MobilePanoMainTrackerUpdate Update(MobilePanoMainCropBox previous,int frameWidth,int frameHeight,
        MobilePanoMainTrackerResponse response,ReadOnlySpan<float> hann)
    {
        if (response.ClassificationLogits.Length!=256 || response.Regression.Length!=4 || response.Regression.Any(r=>r.Length!=256) || hann.Length!=256)
            throw new ArgumentException("Unexpected MAIN tracker response/window dimensions.");
        var context=MobilePanoMainTrackerGeometry.Context((float)previous.Width,(float)previous.Height,.465f,127,255);
        float scale=context.Scale;
        float oldW=(float)(scale*previous.Width),oldH=(float)(scale*previous.Height);
        float oldBorder=(oldW+oldH)*.5f;
        float oldSize=MathF.Sqrt((oldW+oldBorder)*(oldH+oldBorder));
        double oldRatio=previous.Width/previous.Height;
        float sum=0,count=0,bestScore=float.NegativeInfinity,bestProbability=0,bestPenalty=0;
        float bestX1=0,bestY1=0,bestX2=0,bestY2=0;int selected=0;
        for (int i=0;i<256;i++)
        {
            float logit=response.ClassificationLogits[i];
            if (logit>0) { sum+=logit;count+=1f; }
            float probability=1f/(MathF.Exp(-logit)+1f);
            float x1=(i%16)*16f-response.Regression[0][i];
            float y1=(i/16)*16f-response.Regression[1][i];
            float x2=(i%16)*16f+response.Regression[2][i];
            float y2=(i/16)*16f+response.Regression[3][i];
            float w=x2-x1,h=y2-y1,border=(w+h)*.5f;
            float sizeChange=MathF.Sqrt((w+border)*(h+border))/oldSize;
            sizeChange=MathF.Max(sizeChange,1f/sizeChange);
            float ratioChange=(float)(oldRatio/(w/h));ratioChange=MathF.Max(ratioChange,1f/ratioChange);
            float penalty=MathF.Exp(MathF.FusedMultiplyAdd(-ratioChange,sizeChange,1f)*.007f);
            float score=MathF.FusedMultiplyAdd(1f-.225f,probability*penalty,hann[i]*.225f);
            if (score>bestScore)
            {
                bestScore=score;bestProbability=probability;bestPenalty=penalty;selected=i;
                bestX1=x1;bestX2=x2;bestY1=y1;bestY2=y2;
            }
        }
        float lr=(bestPenalty*bestProbability)*.5f,keep=1f-lr;
        float priorW=(float)previous.Width,priorH=(float)previous.Height;
        // Original applies two smoothing steps with the same rate.
        float w1=MathF.FusedMultiplyAdd((bestX2-bestX1)/scale,lr,priorW*keep);
        float h1=MathF.FusedMultiplyAdd((bestY2-bestY1)/scale,lr,priorH*keep);
        float width=MathF.Max(MathF.FusedMultiplyAdd(priorW,keep,w1*lr),10f);
        float height=MathF.Max(MathF.FusedMultiplyAdd(priorH,keep,h1*lr),10f);
        float dx=((bestX1+bestX2)-255f)*.5f/scale;
        float dy=((bestY1+bestY2)-255f)*.5f/scale;
        float cx=(float)(Math.FusedMultiplyAdd(previous.Width,.5,previous.X)+dx);
        float cy=(float)(Math.FusedMultiplyAdd(previous.Height,.5,previous.Y)+dy);
        float x=MathF.Min(MathF.Max(MathF.FusedMultiplyAdd(-.5f,width,cx),0f),frameWidth-10f);
        float y=MathF.Min(MathF.Max(MathF.FusedMultiplyAdd(-.5f,height,cy),0f),frameHeight-10f);
        // Final native helper intersects the predicted box with the frame; the
        // next internal width/height retain their pre-intersection values.
        return new(new(x,y,Math.Min(width,frameWidth-(double)x),Math.Min(height,frameHeight-(double)y)),sum/(count+.00001f),width,height,selected) { MaxRawLogit=response.ClassificationLogits.Max() };
    }
}
