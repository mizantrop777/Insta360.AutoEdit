using Insta360.AutoEdit.ModelRuntime;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoMainPaddedTrackerFrame(MobilePanoMainTrackerStatus Status,MobilePanoMainTrackerPosition Position,
    MobilePanoMainCropBox PaddedBox,MobilePanoMainLongTermFrame InnerFrame);

/// <summary>Observed PanoTrackerPadded wrapper for the MAIN640x320 configuration.
/// Preserves initialization scale, pole/wrap extension, native LongTerm hint
/// ownership and post-update horizontal candidate relocation.</summary>
public sealed class MobilePanoMainPaddedTracker : IDisposable
{
    private readonly MobilePanoMainLongTermTracker _inner;
    private readonly SdkOpenCvRgbResizer _resize;
    private float _scale;
    private MobilePanoMainCropBox _box;
    private bool _initialized,_disposed;
    public MobilePanoMainPaddedTracker(string modelDirectory,SdkOpenCvRgbResizer resize,MnnExecutionOptions? execution=null)
    { _resize=resize;_inner=new(modelDirectory,resize,execution); }
    public void Initialize(ReadOnlySpan<byte> rgb,int width,int height,long timestamp,MobilePanoMainCropBox box)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);_initialized=false;
        float scale=width==640 && height==320 ? 1f:640f/width;
        var b=new MobilePanoMainCropBox(box.X*scale+160,box.Y*scale+80,box.Width*scale,box.Height*scale);
        double left=Math.Max(0,b.X),top=Math.Max(0,b.Y);
        double w=b.X<0 ? Math.Min(960,b.Width-(0-b.X)):Math.Min(b.Width,960-b.X);
        double h=b.Y<0 ? Math.Min(480,b.Height-(0-b.Y)):Math.Min(b.Height,480-b.Y);
        b=w>0 && h>0 ? new(left,top,w,h):new(0,0,0,0);
        var prepared=Prepare(rgb,width,height);_inner.Initialize(prepared,960,480,timestamp,b);_scale=scale;_box=b;_initialized=true;
    }
    public MobilePanoMainPaddedTrackerFrame Update(ReadOnlySpan<byte> rgb,int width,int height,long timestamp)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (!_initialized) throw new InvalidOperationException("Padded tracker is not initialized.");
        var prepared=Prepare(rgb,width,height);var frame=_inner.Update(prepared,timestamp,_box);
        if (frame.Status!=MobilePanoMainTrackerStatus.Error) _box=frame.Box;
        _box=_box with {X=MobilePanoMainTrackerGeometry.MoveXToPaddedCenter(_box,640,160)};
        return new(frame.Status,MobilePanoMainPaddedGeometry.Position(_box,_scale),_box,frame);
    }
    private byte[] Prepare(ReadOnlySpan<byte> rgb,int width,int height)=>
        MobilePanoMainTrackerPadding.EnlargeRgb(_resize.Resize(rgb,width,height,640,320),640,320);
    public void Dispose() { if (_disposed) return;_disposed=true;_initialized=false;_inner.Dispose(); }
}
