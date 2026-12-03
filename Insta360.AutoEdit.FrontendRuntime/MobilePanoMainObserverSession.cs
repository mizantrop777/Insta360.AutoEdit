using Insta360.AutoEdit.ModelRuntime;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoMainObserverOperation(int SourceFrameIndex,int Window,int Slot,MobilePanoMainObserverAction Action);

/// <summary>Normal2.34.7 prepared MAIN Observer: real detector/scorer sessions,
/// native-equivalent ring/crop/scheduling, owned TopObjectsTracker, incremental
/// normalized object results and the separate scene/transition stream.</summary>
public sealed class MobilePanoMainObserverSession : IDisposable
{
    private readonly SdkOpenCvRgbResizer _resize;
    private readonly MobilePanoMainClassifierPreparation _classifierPreparation;
    private readonly MobilePanoMainDetectorSession _detectors;
    private readonly MobilePanoMainObjectScoreSession _scores;
    private readonly MobilePanoMainTopTracker _tracker;
    private readonly MobilePanoMainSourceFrameCache _sourceCache=new();
    private readonly MobilePanoMainObjectScoreCache _objectCache;
    private readonly MobilePanoMainObserverSchedule _schedule=new();
    private readonly MobilePanoMainObserverGlobalResult _global=new();
    private readonly Dictionary<MobilePanoMainModelRole,MobilePanoMainModelRunner> _classifiers=[];
    private readonly List<MobilePanoMainProposalResult> _results=[];
    private readonly Dictionary<MobilePanoMainObserverAction,int> _actionCounts=[];
    private readonly string _modelDirectory;
    private readonly double _sourceFramesPerSecond;
    private readonly MnnExecutionOptions? _classifierExecution;
    private byte[] _current=[],_detectorFrame=[];
    private int _currentIndex=-1;
    private IReadOnlyList<MobilePanoMainDetection> _processedDetections=Array.Empty<MobilePanoMainDetection>();
    private IReadOnlyList<MobilePanoMainDetection> _persons=Array.Empty<MobilePanoMainDetection>();
    private MobilePanoMainClassifierInputs? _classifierInput;
    private string _scene="other";
    private IReadOnlyList<float> _transition=Array.Empty<float>();
    private bool _firstWindow=true,_finished,_disposed;
    private CancellationToken _cancellation;
    public event Action<MobilePanoMainObserverOperation>? Operation;
    public int CompletedWindows=>_schedule.Window;
    public int PendingWindowFrames=>_schedule.Slot;
    public IReadOnlyList<MobilePanoMainProposalResult> Results=>_results.AsReadOnly();
    public IReadOnlyDictionary<MobilePanoMainObserverAction,int> ActionCounts=>_actionCounts;
    public MobilePanoMainObserverSession(string modelDirectory,MediaSdkOptions options,double sourceFramesPerSecond,MnnExecutionOptions? detectorExecution=null,
        Func<MobilePanoMainObjectScoreRole,MnnExecutionOptions?>? scoreExecution=null,MnnExecutionOptions? classifierExecution=null,MnnExecutionOptions? trackerExecution=null)
    {
        _classifierExecution=classifierExecution;_modelDirectory=Path.GetFullPath(modelDirectory);_sourceFramesPerSecond=sourceFramesPerSecond;
        // Load SDK OpenCV through the System32-CRT route before any MNN model.
        _resize=new(options);_classifierPreparation=new(options);_detectors=new(_modelDirectory,execution:detectorExecution);_scores=new(_modelDirectory,execution:scoreExecution);
        try {_tracker=new(_modelDirectory,_resize,sourceFramesPerSecond,execution:trackerExecution);}
        catch {_scores.Dispose();_detectors.Dispose();_classifierPreparation.Dispose();_resize.Dispose();throw;}
        _objectCache=new((rgb,w,h,tw,th)=>_resize.Resize(rgb,w,h,tw,th));
    }
    public IReadOnlyList<MobilePanoMainProposalResult> ProcessFrame(int sourceFrameIndex,ReadOnlySpan<byte> rgb,CancellationToken cancellationToken=default)
    {
        CheckActive();cancellationToken.ThrowIfCancellationRequested();
        if (sourceFrameIndex<0 || sourceFrameIndex<=_currentIndex || rgb.Length!=1280*640*3) throw new ArgumentException("Invalid ordered MAIN frame.");
        int before=_results.Count;_current=rgb.ToArray();_currentIndex=sourceFrameIndex;_cancellation=cancellationToken;
        var flags=new MobilePanoMainObserverFlags(false,true,true,_firstWindow,true,true,_global.Resume);
        int status=_schedule.Run(flags,sourceFrameIndex,Execute);
        if (status!=0) throw new InvalidDataException("MAIN Observer failed: "+status);
        return Array.AsReadOnly(_results.Skip(before).ToArray());
    }
    public IReadOnlyList<MobilePanoMainProposalResult> Finish()
    {
        CheckActive();_cancellation.ThrowIfCancellationRequested();int before=_results.Count;
        foreach (var proposal in _tracker.Finish()) _results.Add(MobilePanoMainProposalFinalizer.GetFinalResult(proposal,5*((int)_sourceFramesPerSecond/5),1280,640));
        _results.Add(_global.Finish(_detectors.PersonState.GetOnChestRatio()));_finished=true;
        return Array.AsReadOnly(_results.Skip(before).ToArray());
    }
    private int Execute(MobilePanoMainObserverAction action,int? detectorSourceFrameIndex)
    {
        _cancellation.ThrowIfCancellationRequested();_actionCounts[action]=_actionCounts.GetValueOrDefault(action)+1;
        Operation?.Invoke(new(_currentIndex,_schedule.Window,_schedule.Slot,action));
        switch (action)
        {
            case MobilePanoMainObserverAction.PushFrame:_sourceCache.Push(_current,_currentIndex);return 0;
            case MobilePanoMainObserverAction.DetectFrame:_detectorFrame=_current;_classifierInput=null;return 0;
            case MobilePanoMainObserverAction.ForwardDetectorPreprocess:
                _detectors.RunForward(_detectorFrame,detectorSourceFrameIndex!.Value);UpdateDetectorResults();return 0;
            case MobilePanoMainObserverAction.LastDetectorPreprocess:
                _detectors.RunLast();UpdateDetectorResults();return 0;
            case MobilePanoMainObserverAction.CropCacheFrame:
                _objectCache.CropNext(_sourceCache,_persons.Select(p=>new MobilePanoMainCropBox(p.Candidate.X,p.Candidate.Y,p.Candidate.Width,p.Candidate.Height)).ToArray());return 0;
            case MobilePanoMainObserverAction.Transition:Classify(MobilePanoMainModelRole.Transition);return 0;
            case MobilePanoMainObserverAction.Scene:Classify(MobilePanoMainModelRole.Scene);return 0;
            case MobilePanoMainObserverAction.OrientScores:
            case MobilePanoMainObserverAction.HighlightScores:
            case MobilePanoMainObserverAction.DoingScores:
                for (int i=0;i<_persons.Count;i++)
                {
                    _cancellation.ThrowIfCancellationRequested();var result=action switch
                    {MobilePanoMainObserverAction.OrientScores=>_scores.Orient(_objectCache.OrientFrame(i)),MobilePanoMainObserverAction.HighlightScores=>_scores.Highlight(_objectCache.HighlightFrames(i)),_=>_scores.Doing(_objectCache.DoingFrames(i))};
                    _persons[i].Weights.Set(result.Role==MobilePanoMainObjectScoreRole.Highlight ? 2:result.Role==MobilePanoMainObjectScoreRole.Doing ? 3:5,result.Weight);
                }
                return 0;
            case MobilePanoMainObserverAction.TrackerResults:TrackWindow();return 0;
            case MobilePanoMainObserverAction.ResetCache:_sourceCache.ResetWindow();_objectCache.ResetWindow();return 0;
            default:throw new NotSupportedException("Not a normal prepared MAIN Observer action: "+action);
        }
    }
    private void Classify(MobilePanoMainModelRole role)
    {
        _classifierInput??=_classifierPreparation.PrepareRgb24(_detectorFrame,1280,640);
        if (!_classifiers.TryGetValue(role,out var runner))
        {runner=new(MobilePanoMainModelContract.ObservedMainModels.Single(c=>c.Role==role),_modelDirectory,4,_classifierExecution);_classifiers.Add(role,runner);}
        float[] logits=runner.RunPreparedTensor(role==MobilePanoMainModelRole.Scene ? _classifierInput.Scene:_classifierInput.Transition).Single().Value;
        if (role==MobilePanoMainModelRole.Scene)
        {var values=MobilePanoMainClassificationPostprocessor.Scene(logits);if (values.Count>0) _scene=values[0].ClassName;}
        else _transition=MobilePanoMainClassificationPostprocessor.Transition(logits).Select(v=>v.Score).ToArray();
    }
    private void UpdateDetectorResults()
    {
        // Original RunForward/RunLast wrappers BOTH call GetDetectorResult.
        // Scorers and GetEvalResult share this MidInfo vector, not raw model outputs.
        var processed=MobilePanoMainBboxPostprocessor.Process(_detectors.CollectDetections());
        _processedDetections=processed.Detections;
        _persons=Array.AsReadOnly(processed.PersonIndices.Select(i=>_processedDetections[i]).ToArray());
    }
    private void TrackWindow()
    {
        var detections=_processedDetections;
        foreach (var d in detections)
        {string[] labels=d.Classifications.Select(c=>c.ClassName).ToArray();d.Weights.Set(1,MobilePanoMainDetectionWeights.DetectionBaseScore(labels));d.Weights.Complete(labels);}
        var objects=MobilePanoMainControllerObjects.Convert(detections);
        var first=_sourceCache.GetTrackerFrame(0);var middle=_sourceCache.GetTrackerFrame(2);var last=_sourceCache.GetTrackerFrame(4);
        if (_firstWindow) {_firstWindow=false;_tracker.Initialize(first.Rgb24.Span,first.SourceFrameIndex,objects);}
        else _tracker.UpdateKey(first.Rgb24.Span,first.SourceFrameIndex,objects);
        _cancellation.ThrowIfCancellationRequested();_tracker.UpdateGeneral(middle.Rgb24.Span,middle.SourceFrameIndex);
        _cancellation.ThrowIfCancellationRequested();_tracker.UpdateGeneral(last.Rgb24.Span,last.SourceFrameIndex);
        _results.AddRange(_tracker.ReadWindowResults());
        var global=_global.ObserveWindow(new[]{first.SourceFrameIndex,middle.SourceFrameIndex,last.SourceFrameIndex},_scene,_transition);
        if (global is not null) _results.Add(global);
        _tracker.ResetWindow();
    }
    private void CheckActive()
    {ObjectDisposedException.ThrowIf(_disposed,this);if (_finished) throw new InvalidOperationException("MAIN Observer is finished.");}
    public void Dispose()
    {
        if (_disposed) return;_disposed=true;foreach (var model in _classifiers.Values) model.Dispose();_classifiers.Clear();
        _tracker.Dispose();_scores.Dispose();_detectors.Dispose();_classifierPreparation.Dispose();_resize.Dispose();_current=[];_detectorFrame=[];
    }
}
