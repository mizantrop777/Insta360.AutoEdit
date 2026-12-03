namespace Insta360.AutoEdit.FrontendRuntime;

public enum MobilePanoMainObserverAction
{
    LastDetectorPreprocess, LastDetector, Transition, Scene, OrientScores,
    HighlightScores, DoingScores, ForwardDetectorPreprocess, ForwardDetector,
    TrackerResults, ResetCache, PushFrame, DetectFrame, CropCacheFrame,
    PrunedTrackerResults, InputPreSecondImage
}

/// <summary>Explicit native ObserverFull flags. Offset names are retained until
/// their configuration semantics are recovered; they are not desktop UI options.</summary>
public sealed record MobilePanoMainObserverFlags(bool Flag836,bool Flag839,bool Flag840,
    bool FirstWindow1152,bool Preprocess1154,bool Detector838,bool Resume1292,
    bool SkipOddWindow837=false,bool Interrupted1176=false);

/// <summary>Control flow of original RunAlgorithm0x48f3068. The caller supplies
/// actual child operations and state; this class alone is NOT a full MAIN analyzer.
/// Child operations can mutate their own frame/detection/tracker state.</summary>
public sealed class MobilePanoMainObserverSchedule
{
    public int Slot { get; private set; }
    public int Window { get; private set; }
    public int StoredSourceFrameIndex { get; private set; }
    public MobilePanoMainObserverSchedule(int slot=0,int window=0,int storedSourceFrameIndex=0)
    {
        if (slot is < 0 or > 4 || window < 0) throw new ArgumentOutOfRangeException(nameof(slot));
        Slot=slot;Window=window;StoredSourceFrameIndex=storedSourceFrameIndex;
    }

    /// <summary>Original Run0x48f1b3c, including first-frame padding, five
    /// initial crops and odd-window pruning. Flags are a caller-supplied snapshot;
    /// full analysis must recover and apply child state changes between calls.</summary>
    public int Run(MobilePanoMainObserverFlags flags,int inputSourceFrameIndex,
        Func<MobilePanoMainObserverAction,int?,int> execute)
    {
        ArgumentNullException.ThrowIfNull(flags);ArgumentNullException.ThrowIfNull(execute);
        if (flags.Interrupted1176) return execute(MobilePanoMainObserverAction.InputPreSecondImage,inputSourceFrameIndex);
        int result;
        if (Slot==0)
        {
            if (!flags.Flag836 && flags.FirstWindow1152)
                for (int i=0;i<5;i++)
                {
                    result=execute(MobilePanoMainObserverAction.PushFrame,inputSourceFrameIndex);
                    if (result!=0) return result;
                }
            if (!flags.SkipOddWindow837 || (Window & 1)==0)
            {
                result=execute(MobilePanoMainObserverAction.DetectFrame,null);
                if (result!=0) return result;
                if (flags.Detector838)
                {
                    result=execute(flags.Preprocess1154 ? MobilePanoMainObserverAction.ForwardDetectorPreprocess
                        : MobilePanoMainObserverAction.ForwardDetector,inputSourceFrameIndex);
                    if (result!=0) return result;
                    if (!flags.Flag836 || Window!=0)
                        for (int i=0;i<5;i++)
                        {
                            result=execute(MobilePanoMainObserverAction.CropCacheFrame,null);
                            if (result!=0) return result;
                        }
                }
                else StoredSourceFrameIndex=inputSourceFrameIndex;
            }
        }
        result=execute(MobilePanoMainObserverAction.PushFrame,inputSourceFrameIndex);
        if (result!=0) return result;
        if (flags.SkipOddWindow837 && (Window & 1)!=0)
        {
            Slot++;
            if (Slot==5)
            {
                execute(MobilePanoMainObserverAction.PrunedTrackerResults,null);
                Slot=0;execute(MobilePanoMainObserverAction.ResetCache,null);
            }
            return 0;
        }
        if (!flags.Flag836 || Window!=0)
        {
            result=execute(MobilePanoMainObserverAction.CropCacheFrame,null);
            if (result!=0) return result;
        }
        return RunAlgorithm(flags,StoredSourceFrameIndex,execute);
    }

    public int RunAlgorithm(MobilePanoMainObserverFlags flags,int storedSourceFrameIndex,
        Func<MobilePanoMainObserverAction,int?,int> execute)
    {
        ArgumentNullException.ThrowIfNull(flags);ArgumentNullException.ThrowIfNull(execute);
        int oldSlot=Slot++;
        int Invoke(MobilePanoMainObserverAction action) => execute(action,null);
        switch (oldSlot)
        {
            case 1:
                return flags.Flag840 ? Invoke(flags.Preprocess1154
                    ? MobilePanoMainObserverAction.LastDetectorPreprocess : MobilePanoMainObserverAction.LastDetector) : 0;
            case 2:
                if (!flags.Flag840) return 0;
                if (!flags.Resume1292 || (Window & 1)==0)
                {
                    int result=Invoke(MobilePanoMainObserverAction.Transition);
                    if (result!=0) return result;
                    if (!flags.Resume1292 || Window % 10==0)
                    {
                        result=Invoke(MobilePanoMainObserverAction.Scene);
                        if (result!=0) return result;
                    }
                }
                return Invoke(MobilePanoMainObserverAction.OrientScores);
            case 3:
                return !flags.Flag836 || (flags.Flag839 && Window!=0)
                    ? Invoke(MobilePanoMainObserverAction.HighlightScores) : 0;
            case 4:
                if (flags.Flag840)
                {
                    int result=Invoke(MobilePanoMainObserverAction.DoingScores);
                    if (result!=0) return result;
                }
                else if (flags.Detector838 && flags.FirstWindow1152)
                {
                    int result=execute(flags.Preprocess1154 ? MobilePanoMainObserverAction.ForwardDetectorPreprocess
                        : MobilePanoMainObserverAction.ForwardDetector,storedSourceFrameIndex);
                    if (result!=0) return result;
                }
                if (flags.Flag840 || flags.Detector838) Invoke(MobilePanoMainObserverAction.TrackerResults);
                Slot=0;Window=unchecked(Window+1);
                Invoke(MobilePanoMainObserverAction.ResetCache);
                return 0;
            default: return 0;
        }
    }
}
