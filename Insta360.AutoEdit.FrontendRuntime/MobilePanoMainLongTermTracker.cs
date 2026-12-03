using Insta360.AutoEdit.ModelRuntime;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainLongTermFrame(MobilePanoMainTrackerStatus Status,MobilePanoMainCropBox Box,
    float MaxRawConfidence,float HistogramCorrelation,double SpatialCorrelation,bool TemplateRefreshed);

/// <summary>Observed MAIN LongTermLightMbTracker composition. Advances the type7
/// predictor, model, confidence history, histogram, optional spatial recovery,
/// decision state and conditional reference/template update in native order.</summary>
public sealed class MobilePanoMainLongTermTracker : IDisposable
{
    private readonly MobilePanoMainLightTracker _algorithm;
    private readonly SdkOpenCvRgbResizer _resize;
    private MobilePanoMainLongTermState? _state;
    private MobilePanoMainTrackerPredictor? _predictor;
    private float[]? _referenceHistogram;
    private byte[]? _referencePatch;
    private float _fallbackSize;
    private int _width,_height;
    private bool _disposed;
    public MobilePanoMainLongTermTracker(string models,SdkOpenCvRgbResizer resize,MnnExecutionOptions? execution=null)
    { _resize=resize;_algorithm=new(models,resize,execution:execution); }
    public void Initialize(ReadOnlySpan<byte> rgb,int width,int height,long timestamp,MobilePanoMainCropBox box)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (box.Width<=5 || box.Height<=5) throw new ArgumentException("Native LongTerm target is too small.",nameof(box));
        _state=null;_algorithm.Initialize(rgb,width,height,box);
        var state=new MobilePanoMainLongTermState(box,timestamp);var predictor=new MobilePanoMainTrackerPredictor(box);
        var histogram=MobilePanoMainTrackerHistogram.FromRgb(rgb,width,height,box,_resize);
        _fallbackSize=(float)((box.Width+box.Height)*.5);
        var patch=MobilePanoMainTrackerRoiResize.NormalizedPatchRgb(rgb,width,height,box);
        _width=width;_height=height;_predictor=predictor;_referenceHistogram=histogram;_referencePatch=patch;_state=state;
    }
    public MobilePanoMainLongTermFrame Update(ReadOnlySpan<byte> rgb,long timestamp,MobilePanoMainCropBox hint)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);var state=_state ?? throw new InvalidOperationException("LongTerm tracker is not initialized.");
        state.BeginFrame();_predictor!.Propagate();var search=state.GoodBox;
        bool recovering=state.Status==MobilePanoMainTrackerStatus.Lost;
        if (recovering)
        {
            var recovery=MobilePanoMainTrackerRecoverySearch.Next(search,_width,_height,state.FrameStep,_fallbackSize);
            search=recovery.Box;_fallbackSize=recovery.NextFallbackSize;
        }
        MobilePanoMainTrackerUpdate update;
        try { update=_algorithm.Update(rgb,search); }
        catch (Exception error) when (error is ArgumentException or MnnRuntimeException)
        {
            var failed=state.Complete(timestamp,true,hint,hint,0,0,0,_width,_height);
            return new(failed.Status,state.CurrentBox,0,0,0,false);
        }
        float meanConfidence=state.RecordConfidence(update.MaxRawLogit);
        var histogram=MobilePanoMainTrackerHistogram.FromRgb(rgb,_width,_height,update.Box,_resize);
        float correlation=MobilePanoMainTrackerHistogram.Correlation(_referenceHistogram!,histogram);
        double spatial=0;
        if (recovering)
        {
            var patch=MobilePanoMainTrackerRoiResize.NormalizedPatchRgb(rgb,_width,_height,update.Box);
            spatial=_resize.RecoveryPatchSimilarity(patch,_referencePatch!,128,128);
        }
        var decision=state.Complete(timestamp,false,hint,update.Box,update.MaxRawLogit,correlation,spatial,_width,_height,meanConfidence);
        if (decision.RefreshTemplate)
        {
            _referenceHistogram=histogram;
            _referencePatch=MobilePanoMainTrackerRoiResize.NormalizedPatchRgb(rgb,_width,_height,state.GoodBox);
            _algorithm.Initialize(rgb,_width,_height,state.GoodBox);
        }
        return new(decision.Status,state.CurrentBox,update.MaxRawLogit,correlation,spatial,decision.RefreshTemplate);
    }
    public void Dispose() { if (_disposed) return;_disposed=true;_state=null;_predictor=null;_referencePatch=null;_referenceHistogram=null;_algorithm.Dispose(); }
}
