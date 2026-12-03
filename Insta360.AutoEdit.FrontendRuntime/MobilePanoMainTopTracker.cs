using Insta360.AutoEdit.ModelRuntime;
using Insta360.AutoEdit.Stitching;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoMainTopTrackerFrame(int SourceFrameIndex,int TrackerSlot,int Result,
    MobilePanoMainPaddedTrackerFrame? TrackerFrame);

/// <summary>Observed MAIN TopObjectsTracker composition over owned physical
/// trackers and the native one/three-slot proposal pool. The Observer supplies
/// the actual key/general source frames and already ordered detector objects.</summary>
public sealed class MobilePanoMainTopTracker : IDisposable
{
    private readonly MobilePanoMainPaddedTracker[] _trackers;
    private readonly SdkOpenCvRgbResizer _resize;
    private readonly int _sourceWidth,_sourceHeight,_fps;
    private readonly float _sourceScale;
    private byte[]? _frame;
    private MobilePanoMainDeduper? _deduper;
    private int _sourceFrameIndex,_nextId;
    private bool _sourceFlag,_initialized,_finished,_disposed;
    private readonly List<MobilePanoMainTopTrackerFrame> _updates=[];
    public MobilePanoMainTrackPool Pool { get; }
    public IReadOnlyList<MobilePanoMainTopTrackerFrame> Updates=>_updates.AsReadOnly();
    public MobilePanoMainTopTracker(string models,SdkOpenCvRgbResizer resize,double sourceFramesPerSecond,
        int sourceWidth=1280,int sourceHeight=640,int capacity=3,MnnExecutionOptions? execution=null)
    {
        if (sourceWidth<1 || sourceHeight<1 || sourceWidth!=sourceHeight*2 || !double.IsFinite(sourceFramesPerSecond) || sourceFramesPerSecond<=0) throw new ArgumentException("Invalid MAIN panorama geometry/timing.");
        Pool=new(capacity);_resize=resize;_sourceWidth=sourceWidth;_sourceHeight=sourceHeight;_fps=(int)sourceFramesPerSecond;_sourceScale=640f/sourceWidth;
        var trackers=new List<MobilePanoMainPaddedTracker>();
        try { for (int i=0;i<capacity;i++) trackers.Add(new(models,resize,execution));_trackers=trackers.ToArray(); }
        catch {foreach (var tracker in trackers) tracker.Dispose();throw;}
    }
    public void Initialize(ReadOnlySpan<byte> rgb,int sourceFrameIndex,IReadOnlyList<MobilePanoMainTrackerObject> detections,bool sourceFlag=false)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (_initialized) throw new InvalidOperationException("Top tracker is already initialized.");
        Prepare(rgb,sourceFrameIndex,sourceFlag,true);
        // Native InitProposalList visits only the first min(detCount,capacity),
        // preserving failed-init holes rather than filling them with later objects.
        for (int i=0;i<Math.Min(detections.Count,_trackers.Length);i++)
            if (InitializePhysical(i,unchecked(sourceFrameIndex*33),Rounded(detections[i].Box))==0)
                Pool.Install(i,Create(detections[i],i));
        _initialized=true;
    }
    public void UpdateGeneral(ReadOnlySpan<byte> rgb,int sourceFrameIndex,bool sourceFlag=false)
    {
        CheckActive();Prepare(rgb,sourceFrameIndex,sourceFlag,false);var pop=new List<int>();
        // The real TBB range body checks every slot, including entries after a hole.
        for (int i=0;i<Pool.Slots.Count;i++)
        {
            var p=Pool.Slots[i].Proposal;if (!p.IsActive) continue;
            int status=Track(i,p.Positions[^1]);if (status!=0) {p.StopStatus=status;pop.Add(i);}
        }
        foreach (int index in pop.AsEnumerable().Reverse()) Pool.Pop(index);
        Pool.SaveCurrent(_sourceWidth,_sourceHeight);
    }
    public void UpdateKey(ReadOnlySpan<byte> rgb,int sourceFrameIndex,IReadOnlyList<MobilePanoMainTrackerObject> detections,bool sourceFlag=false)
    {
        CheckActive();Prepare(rgb,sourceFrameIndex,sourceFlag,true);
        MobilePanoMainKeyframeUpdate.Process(Pool,detections,sourceFrameIndex,sourceFlag,InitializePhysical,Track,
            box=>_deduper!.Feature(box),Create,_sourceWidth,_sourceHeight,_sourceScale);
    }
    public IReadOnlyList<MobilePanoMainProposalResult> ReadWindowResults()
    {
        CheckActive();return Array.AsReadOnly(Pool.Collector.Output.Select(p=>MobilePanoMainProposalFinalizer.GetFinalResult(p,5*(_fps/5),_sourceWidth,_sourceHeight)).ToArray());
    }
    public void ResetWindow()
    {CheckActive();Pool.ClearWindowPositions();Pool.Collector.ClearWindowOutput();}
    public IReadOnlyList<MobilePanoMainProposalResult> ReadWindowResultsAndReset()
    {var results=ReadWindowResults();ResetWindow();return results;}
    public IReadOnlyList<MobilePanoMainProposal> Finish()
    {
        ObjectDisposedException.ThrowIf(_disposed,this);if (_finished) throw new InvalidOperationException("Top tracker is finished.");Pool.Finish(_sourceWidth,_sourceHeight);_finished=true;_frame=null;_deduper=null;return Pool.Collector.Output;
    }
    private int InitializePhysical(int slot,long timestamp,MobilePanoMainCropBox box)
    {
        try {_trackers[slot].Initialize(_frame!,640,320,timestamp,box);return 0;}
        catch (Exception error) when (error is ArgumentException or MnnRuntimeException) {return 1;}
    }
    private int Track(int index,MobilePanoMainPosition previous)
    {
        var slot=Pool.Slots[index];int status;MobilePanoMainPaddedTrackerFrame? frame=null;
        if (previous.Weight<1f) status=7;
        else
        {
            frame=_trackers[slot.TrackerSlot].Update(_frame!,640,320,unchecked(_sourceFrameIndex*33));
            if (frame.Status is not (MobilePanoMainTrackerStatus.Tracking or MobilePanoMainTrackerStatus.Lost)) status=2;
            else
            {
                var box=MobilePanoMainTopTrackerGeometry.SourceBox(frame.Position,_sourceScale,_sourceWidth,_sourceHeight);
                status=(int)MobilePanoMainGeometry.ValidateBox(new(0,0,box.X,box.Y,box.Width,box.Height),_sourceWidth,_sourceHeight,.12f);
                if (status==0) slot.Proposal.Append(_sourceFrameIndex,box,previous.DisplayName,previous.Weight,previous.Weights,_sourceFlag,[]);
            }
        }
        _updates.Add(new(_sourceFrameIndex,slot.TrackerSlot,status,frame));return status;
    }
    private MobilePanoMainProposal Create(MobilePanoMainTrackerObject detection,int physicalSlot)
    {
        var b=detection.Box;var feature=_deduper!.Feature(new(b.X*_sourceScale,b.Y*_sourceScale,b.Width*_sourceScale,b.Height*_sourceScale));
        var result=new MobilePanoMainProposal(_nextId++,_sourceWidth,_sourceHeight,_fps);
        result.Append(_sourceFrameIndex,b,detection.DisplayName,detection.Weight,detection.WeightItems,_sourceFlag,feature);
        result.TrackerId=physicalSlot;result.MatchDetectionId=detection.FrameDetectionId;result.UnmatchedWeightDecay=.5f;return result;
    }
    private MobilePanoMainCropBox Rounded(MobilePanoMainCropBox b)=>new(Math.Round(b.X*_sourceScale,MidpointRounding.AwayFromZero),Math.Round(b.Y*_sourceScale,MidpointRounding.AwayFromZero),Math.Round(b.Width*_sourceScale,MidpointRounding.AwayFromZero),Math.Round(b.Height*_sourceScale,MidpointRounding.AwayFromZero));
    private void Prepare(ReadOnlySpan<byte> rgb,int sourceFrameIndex,bool sourceFlag,bool deduper)
    {
        _frame=_resize.Resize(rgb,_sourceWidth,_sourceHeight,640,320);_sourceFrameIndex=sourceFrameIndex;_sourceFlag=sourceFlag;
        _deduper=deduper ? new(_frame,640,320,_resize):null;
    }
    private void CheckActive()
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (!_initialized || _finished) throw new InvalidOperationException("Top tracker is not active.");
    }
    public void Dispose()
    {
        if (_disposed) return;_disposed=true;_frame=null;_deduper=null;
        foreach (var tracker in _trackers) tracker.Dispose();
    }
}
