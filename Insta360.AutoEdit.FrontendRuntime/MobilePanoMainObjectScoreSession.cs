using Insta360.AutoEdit.ModelRuntime;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainObjectScoreResult(MobilePanoMainObjectScoreRole Role,
    IReadOnlyList<MobilePanoMainClassification> Classifications,float Weight);

/// <summary>Persistent original MAIN object score models, CPU/raw-model route.
/// Callers must supply actual FrameCache temporal crops, not repeated guesses.
/// Does not implement native GPU compiled-model cache/tuning or proposal ranking.</summary>
public sealed class MobilePanoMainObjectScoreSession : IDisposable
{
    private readonly string _directory;
    private readonly int _threads;
    private readonly Func<MobilePanoMainObjectScoreRole,MnnExecutionOptions?>? _execution;
    private readonly Dictionary<MobilePanoMainObjectScoreRole,MnnModel> _models=[];
    private bool _disposed;
    public MobilePanoMainObjectScoreSession(string modelDirectory,int threadCount=4,Func<MobilePanoMainObjectScoreRole,MnnExecutionOptions?>? execution=null)
    {
        _directory=Path.GetFullPath(modelDirectory);
        if (threadCount<1) throw new ArgumentOutOfRangeException(nameof(threadCount));
        _threads=threadCount;_execution=execution;
    }
    public MobilePanoMainObjectScoreResult Highlight(IReadOnlyList<byte[]> rgbFrames)=>
        Run(MobilePanoMainObjectScoreRole.Highlight,MobilePanoMainObjectScorePreparation.Highlight(rgbFrames));
    public MobilePanoMainObjectScoreResult Doing(IReadOnlyList<byte[]> rgbFrames)=>
        Run(MobilePanoMainObjectScoreRole.Doing,MobilePanoMainObjectScorePreparation.Doing(rgbFrames));
    public MobilePanoMainObjectScoreResult Orient(ReadOnlySpan<byte> rgb24)=>
        Run(MobilePanoMainObjectScoreRole.Orient,MobilePanoMainObjectScorePreparation.Orient(rgb24));

    public MobilePanoMainObjectScoreResult Run(MobilePanoMainObjectScoreRole role,ReadOnlySpan<float> tensor)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        var (fileName,inputName,outputName,frames,side,classes)=role switch
        {
            MobilePanoMainObjectScoreRole.Highlight=>("tsm_hl_b35ec9da.FP16.ins","images","score",8,224,2),
            MobilePanoMainObjectScoreRole.Doing=>("action_twohead_e74323ef.FP16.ins","images","bin_logits",10,112,2),
            MobilePanoMainObjectScoreRole.Orient=>("orient_92993da3.ins","idea_inputs","idea_outputs",1,224,3),
            _=>throw new ArgumentOutOfRangeException(nameof(role))
        };
        if (tensor.Length!=checked(frames*3*side*side)) throw new ArgumentException("Incomplete object-score tensor.",nameof(tensor));
        foreach (float value in tensor) if (!float.IsFinite(value)) throw new ArgumentException("Non-finite object-score tensor.",nameof(tensor));
        if (!_models.TryGetValue(role,out var model))
        {
            model=MnnModel.LoadInsta360Model(Path.Combine(_directory,fileName),_threads,_execution?.Invoke(role));
            try
            {
                var d=model.Description;
                if (d.Inputs.Length!=1 || d.Inputs[0].Name!=inputName || d.Inputs[0].ScalarType!="float32" ||
                    !d.Inputs[0].Shape.SequenceEqual(new[]{frames,3,side,side}) ||
                    d.Outputs.Length!=(role==MobilePanoMainObjectScoreRole.Doing ? 2:1) ||
                    !d.Outputs.Any(o=>o.Name==outputName && o.ScalarType=="float32" && o.Shape.SequenceEqual(new[]{1,classes})) ||
                    role==MobilePanoMainObjectScoreRole.Doing && !d.Outputs.Any(o=>o.Name=="multi_logits" && o.ScalarType=="float32" && o.Shape.SequenceEqual(new[]{1,200})))
                    throw new InvalidDataException("Unexpected MAIN object-score model contract.");
                _models.Add(role,model);
            }
            catch { model.Dispose();throw; }
        }
        model.SetInput(tensor,inputName);model.Run();
        var result=MobilePanoMainObjectScorePostprocessor.Classify(role,model.GetOutput(outputName));
        return new(role,result,MobilePanoMainObjectScorePostprocessor.Weight(role,result));
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed=true;foreach (var model in _models.Values) model.Dispose();_models.Clear();
    }
}
