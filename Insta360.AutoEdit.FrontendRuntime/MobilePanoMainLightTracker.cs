using Insta360.AutoEdit.ModelRuntime;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>LightTracker algorithm core, below the original LongTerm and padded
/// panorama wrappers. The wrapper supplies its current search box explicitly.</summary>
public sealed class MobilePanoMainLightTracker : IDisposable
{
    private readonly MobilePanoMainTrackerModels _models;
    private readonly SdkOpenCvRgbResizer _resize;
    private readonly float[] _hann=MobilePanoMainTrackerGeometry.HannWindow();
    private byte[]? _border;
    private int _width,_height;
    private bool _disposed;
    public MobilePanoMainLightTracker(string modelDirectory,SdkOpenCvRgbResizer resize,int threads=4,MnnExecutionOptions? execution=null)
    {
        _resize=resize ?? throw new ArgumentNullException(nameof(resize));_models=new(modelDirectory,threads,execution);
    }
    public void Initialize(ReadOnlySpan<byte> rgb,int width,int height,MobilePanoMainCropBox box)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);CheckFrame(rgb,width,height,box);
        if (box.Width+box.Height<10) throw new ArgumentException("Native tracker target is too small.",nameof(box));
        _border=null;var border=MobilePanoMainTrackerPatchPreparation.MeanBorderRgb(rgb,width,height);
        float[] tensor=MobilePanoMainTrackerPatchPreparation.Prepare(rgb,width,height,box,
            MobilePanoMainTrackerGeometry.TemplateCropSize(box),127,border,_resize);
        _models.CreateTemplate(tensor);_width=width;_height=height;_border=border;
    }
    public MobilePanoMainTrackerUpdate Update(ReadOnlySpan<byte> rgb,MobilePanoMainCropBox searchBox)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (_border is null) throw new InvalidOperationException("Tracker has not been initialized.");
        CheckFrame(rgb,_width,_height,searchBox);
        var context=MobilePanoMainTrackerGeometry.Context((float)searchBox.Width,(float)searchBox.Height,.465f,127,255);
        var tensor=MobilePanoMainTrackerPatchPreparation.Prepare(rgb,_width,_height,searchBox,context.SearchCropSize,255,_border,_resize);
        return MobilePanoMainTrackerPostprocessor.Update(searchBox,_width,_height,_models.Search(tensor),_hann);
    }
    private static void CheckFrame(ReadOnlySpan<byte> rgb,int width,int height,MobilePanoMainCropBox box)
    {
        if (width<1 || height<1 || rgb.Length!=checked(width*height*3)) throw new ArgumentException("Incomplete tracker frame.");
        if (!double.IsFinite(box.X) || !double.IsFinite(box.Y) || !double.IsFinite(box.Width) || !double.IsFinite(box.Height) ||
            box.X<0 || box.Y<0 || box.X>width || box.Y>height || box.Width<=0 || box.Height<=0 || box.Width>width || box.Height>height)
            throw new ArgumentException("Invalid native tracker box.",nameof(box));
    }
    public void Dispose() { if (_disposed) return;_disposed=true;_border=null;_models.Dispose(); }
}
