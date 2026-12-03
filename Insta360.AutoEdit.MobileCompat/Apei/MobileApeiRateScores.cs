namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Rate CaluTracSoure4682cd0, distinct from ViewGraph.CaluTracScores and FrameGraph scoring.
/// The rate caller uses confidence .95 and two sequential smoothing passes.</summary>
public static class MobileApeiRateScores
{
    public static double[] Calculate(IReadOnlyList<MobileApeiSmoothView> views,string policy,
        double confidenceThreshold,int filterWindow,bool smooth)
    {
        ArgumentNullException.ThrowIfNull(views);ArgumentNullException.ThrowIfNull(policy);
        var values=views.Select(v=>policy=="views" || policy=="high_confidence_view_score" && confidenceThreshold-v.Score<=.000001
            ? v.ViewScore:v.Score*v.ViewScore).ToArray();
        return smooth?MobileApeiSectionSignals.UniformFilter(values,filterWindow):values;
    }
    public static double[] PrepareSelectedTrack(int trackId,IReadOnlyList<MobileApeiSmoothView> views,int sampleFps)
    {
        if(trackId is not (0 or -1))return [];
        var values=MobileApeiSectionSignals.UniformFilter(Calculate(views,"high_confidence_view_score",.95,sampleFps,true),10);
        if(trackId==-1)for(int i=0;i<values.Length;i++)values[i]=values[i]-unchecked(20*views[i].NativeAuxiliary);
        return values;
    }
}
