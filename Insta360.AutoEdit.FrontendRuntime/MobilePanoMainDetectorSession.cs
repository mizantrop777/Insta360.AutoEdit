using Insta360.AutoEdit.ModelRuntime;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainDetectorWindowResult(int SourceFrameIndex,
    IReadOnlyDictionary<MobilePanoMainModelRole,IReadOnlyList<MobilePanoMainDetection>> Detections);

/// <summary>Normal prepared-input Decider split: forward Person/Landscape/BS
/// (0x48d5e04 native task bodies0x48da37c/420/4c4), last VehicleSport/Animal
/// (0x48d6b98 task bodies0x48da568/60c). Both stages share the saved source tensor.
/// This owns models and Person history; it does not invent trackers/proposals.</summary>
public sealed class MobilePanoMainDetectorSession : IDisposable
{
    private readonly string _modelDirectory;
    private readonly int _threadCount;
    private readonly MnnExecutionOptions? _execution;
    private readonly Dictionary<MobilePanoMainModelRole,MobilePanoMainModelRunner> _models=[];
    private readonly MobilePanoMainDetectorPostprocessor _postprocess=new();
    private readonly Dictionary<MobilePanoMainModelRole,IReadOnlyList<MobilePanoMainDetection>> _detections=[];
    private float[]? _prepared;
    private int _sourceIndex;
    private bool _lastCompleted,_disposed;
    public MobilePanoMainPersonState PersonState=>_postprocess.PersonState;
    public MobilePanoMainDetectorSession(string modelDirectory,int threadCount=4,MnnExecutionOptions? execution=null)
    {
        _modelDirectory=Path.GetFullPath(modelDirectory);
        if (threadCount<1) throw new ArgumentOutOfRangeException(nameof(threadCount));
        _threadCount=threadCount;_execution=execution;
    }
    public MobilePanoMainDetectorWindowResult RunForward(ReadOnlySpan<byte> rgb24,int sourceFrameIndex)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (sourceFrameIndex<0) throw new ArgumentOutOfRangeException(nameof(sourceFrameIndex));
        _prepared=MobilePanoMainTensorPreprocessor.FromRgb24(rgb24,1280,640);
        _sourceIndex=sourceFrameIndex;_lastCompleted=false;_detections.Clear();
        Run(MobilePanoMainModelRole.Person);Run(MobilePanoMainModelRole.Landscape);Run(MobilePanoMainModelRole.BuildingSculpture);
        return Snapshot();
    }
    public MobilePanoMainDetectorWindowResult RunLast()
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (_prepared is null || _lastCompleted) throw new InvalidOperationException("A pending forward detector input is required.");
        Run(MobilePanoMainModelRole.VehicleSport);Run(MobilePanoMainModelRole.Animal);
        _lastCompleted=true;return Snapshot();
    }
    /// <summary>Normal Decider::GetDetResult concatenation and global minimum
    /// view extent. ModelResult offsets48/0/72/144/24; not a global score sort.</summary>
    public IReadOnlyList<MobilePanoMainDetection> CollectDetections()
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        MobilePanoMainModelRole[] order=[MobilePanoMainModelRole.Person,MobilePanoMainModelRole.Animal,
            MobilePanoMainModelRole.VehicleSport,MobilePanoMainModelRole.BuildingSculpture,MobilePanoMainModelRole.Landscape];
        var combined=order.Where(_detections.ContainsKey).SelectMany(role=>_detections[role])
            .Select(d=>d with { Weights=d.Weights.Clone() }).ToArray();
        return MobilePanoMainDetectorPostprocessor.RemoveInvalidSize(combined,-1f);
    }

    private void Run(MobilePanoMainModelRole role)
    {
        if (!_models.TryGetValue(role,out var runner))
        {
            var contract=MobilePanoMainModelContract.ObservedMainModels.Single(c=>c.Role==role);
            runner=new(contract,_modelDirectory,_threadCount,_execution);_models.Add(role,runner);
        }
        var outputs=runner.RunPreparedTensor(_prepared!);
        _detections[role]=_postprocess.Process(role,outputs,
            role==MobilePanoMainModelRole.BuildingSculpture ? _detections[MobilePanoMainModelRole.Person] : null);
    }
    private MobilePanoMainDetectorWindowResult Snapshot()=>new(_sourceIndex,
        new Dictionary<MobilePanoMainModelRole,IReadOnlyList<MobilePanoMainDetection>>(_detections));
    public void Dispose()
    {
        if (_disposed) return;
        _disposed=true;foreach (var model in _models.Values) model.Dispose();
        _models.Clear();_prepared=null;_detections.Clear();
    }
}
