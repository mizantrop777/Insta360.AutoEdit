using Insta360.AutoEdit.ModelRuntime;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainTrackerResponse(float[] ClassificationLogits,float[][] Regression);

/// <summary>Native MAIN LightTracker raw CPU model sequence: template output is
/// retained, then search output and template feed the two-input head. Callers
/// provide native-prepared CHW tensors; crop selection/tracker state is separate.</summary>
public sealed class MobilePanoMainTrackerModels : IDisposable
{
    private readonly MnnModel _template,_search,_head;
    private float[]? _templateFeature;
    private bool _disposed;
    public const string TemplateFile="light_template_mb_fc5614cf.FP16.ins";
    public const string SearchFile="light_search_mb_efe6b125.FP16.ins";
    public const string HeadFile="light_head_mb_53434e61.FP16.ins";
    public MobilePanoMainTrackerModels(string modelDirectory,int threads=4,MnnExecutionOptions? execution=null)
    {
        _template=Load(TemplateFile,[("input",new[]{1,3,127,127})],[("output",new[]{1,96,8,8})]);
        try
        {
            _search=Load(SearchFile,[("input",new[]{1,3,255,255})],[("output",new[]{1,96,16,16})]);
            try { _head=Load(HeadFile,[("input1",new[]{1,96,8,8}),("input2",new[]{1,96,16,16})],[("cls",new[]{1,1,16,16}),("reg",new[]{1,4,16,16})]); }
            catch { _search.Dispose();throw; }
        }
        catch { _template.Dispose();throw; }
        MnnModel Load(string file,(string Name,int[] Shape)[] inputs,(string Name,int[] Shape)[] outputs)
        {
            var model=MnnModel.LoadInsta360Model(Path.Combine(modelDirectory,file),threads,execution);
            try
            {
                Check(model.Description.Inputs,inputs);Check(model.Description.Outputs,outputs);return model;
            }
            catch { model.Dispose();throw; }
        }
        static void Check(MnnTensorInfo[] actual,(string Name,int[] Shape)[] expected)
        {
            if (actual.Length!=expected.Length || expected.Any(e=>!actual.Any(a=>a.Name==e.Name && a.ScalarType=="float32" && a.Shape.SequenceEqual(e.Shape))))
                throw new InvalidDataException("Unexpected MAIN LightTracker model tensor contract.");
        }
    }
    public void CreateTemplate(ReadOnlySpan<float> tensor)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);Validate(tensor,3*127*127);
        _templateFeature=null;_template.SetInput(tensor,"input");_template.Run();
        var feature=_template.GetOutput("output");Validate(feature,96*8*8);_templateFeature=feature;
    }
    public MobilePanoMainTrackerResponse Search(ReadOnlySpan<float> tensor)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (_templateFeature is null) throw new InvalidOperationException("Tracker template has not been initialized.");
        Validate(tensor,3*255*255);_search.SetInput(tensor,"input");_search.Run();
        var feature=_search.GetOutput("output");Validate(feature,96*16*16);
        _head.SetInput(_templateFeature,"input1");_head.SetInput(feature,"input2");_head.Run();
        var cls=_head.GetOutput("cls");var reg=_head.GetOutput("reg");Validate(cls,256);Validate(reg,4*256);
        return new(cls,Enumerable.Range(0,4).Select(i=>reg.AsSpan(i*256,256).ToArray()).ToArray());
    }
    private static void Validate(ReadOnlySpan<float> tensor,int size)
    {
        if (tensor.Length!=size) throw new ArgumentException("Incomplete tracker tensor.");
        foreach (float value in tensor) if (!float.IsFinite(value)) throw new InvalidDataException("Non-finite tracker tensor.");
    }
    public void Dispose()
    {
        if (_disposed) return;_disposed=true;_templateFeature=null;_head.Dispose();_search.Dispose();_template.Dispose();
    }
}
