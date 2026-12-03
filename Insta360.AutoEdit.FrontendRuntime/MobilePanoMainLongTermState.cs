namespace Insta360.AutoEdit.FrontendRuntime;

public enum MobilePanoMainTrackerStatus { Tracking=0,Error=1,Expired=2,Lost=3 }
public readonly record struct MobilePanoMainLongTermDecision(MobilePanoMainTrackerStatus Status,bool RefreshTemplate);

/// <summary>Original LongTermLightMbTracker::Update decision/state boundary.
/// Model, histogram and normalized spatial-filter results are supplied by their
/// respective original-compatible stages; this class does not infer them.</summary>
public sealed class MobilePanoMainLongTermState
{
    private readonly MobilePanoMainTrackerHistory _history=new();
    private readonly float _initialArea,_initialAspect;
    public MobilePanoMainTrackerStatus Status { get; private set; }
    public MobilePanoMainCropBox CurrentBox { get; private set; }
    public MobilePanoMainCropBox GoodBox { get; private set; }
    public long LastSuccessTimestamp { get; private set; }
    public int FrameStep { get; private set; }
    public MobilePanoMainLongTermState(MobilePanoMainCropBox initialBox,long timestamp=0,int frameStep=0,
        MobilePanoMainTrackerStatus status=MobilePanoMainTrackerStatus.Tracking,IEnumerable<float>? confidenceHistory=null)
    {
        CurrentBox=GoodBox=initialBox;LastSuccessTimestamp=timestamp;FrameStep=frameStep;Status=status;
        _initialArea=(float)(initialBox.Width*initialBox.Height);_initialAspect=(float)(initialBox.Width/initialBox.Height);
        if (confidenceHistory is not null) foreach (float value in confidenceHistory) _history.AddConfidence(value);
    }
    public void BeginFrame()=>FrameStep=unchecked(FrameStep+1);
    public float RecordConfidence(float value)=>_history.AddConfidence(value);
    public MobilePanoMainLongTermDecision Advance(long timestamp,bool coreError,MobilePanoMainCropBox hint,
        MobilePanoMainCropBox prediction,float maxRawConfidence,float histogramCorrelation,double spatialCorrelation,int frameWidth,int frameHeight)
    {
        BeginFrame();
        return Complete(timestamp,coreError,hint,prediction,maxRawConfidence,histogramCorrelation,spatialCorrelation,frameWidth,frameHeight);
    }
    public MobilePanoMainLongTermDecision Complete(long timestamp,bool coreError,MobilePanoMainCropBox hint,
        MobilePanoMainCropBox prediction,float maxRawConfidence,float histogramCorrelation,double spatialCorrelation,int frameWidth,int frameHeight,float? recordedMean=null)
    {
        if (coreError) { Status=MobilePanoMainTrackerStatus.Error;return new(Status,false); }
        float mean=recordedMean ?? RecordConfidence(maxRawConfidence);
        if (Status==MobilePanoMainTrackerStatus.Lost)
        {
            if (maxRawConfidence>7f && histogramCorrelation>.1 && spatialCorrelation>.2 ||
                7f*.9<maxRawConfidence && histogramCorrelation>.9 && spatialCorrelation>.6)
                Status=MobilePanoMainTrackerStatus.Tracking;
        }
        else if (6f*.7>maxRawConfidence || histogramCorrelation<.95 && 6f*.83>maxRawConfidence ||
            histogramCorrelation<.75 && mean<6f) Status=MobilePanoMainTrackerStatus.Lost;
        if (unchecked(timestamp-LastSuccessTimestamp)>=3000)
        { Status=MobilePanoMainTrackerStatus.Expired;return new(Status,false); }
        if (Status!=MobilePanoMainTrackerStatus.Tracking)
        { CurrentBox=GoodBox=hint;return new(Status,false); }
        CurrentBox=GoodBox=prediction;LastSuccessTimestamp=timestamp;
        float aspect=(float)(prediction.Width/prediction.Height),change=_initialAspect/aspect;
        change=MathF.Max(change,1f/change);
        double area=prediction.Width*prediction.Height;
        float coverage=(float)(area/frameWidth/frameHeight),growth=(float)(area/_initialArea);
        bool refresh=FrameStep%60==0 && maxRawConfidence>7.5 && coverage>.005 && change<2.0 && growth>.7;
        return new(Status,refresh);
    }
}
