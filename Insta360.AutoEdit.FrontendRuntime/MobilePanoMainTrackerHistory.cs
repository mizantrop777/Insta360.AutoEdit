namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original LongTermLightMbTracker GetMeanConf/GetMeanHistCorr.
/// Confidence retains ceil(historyLength*.3) observations; histogram retains
/// historyLength. Both use sequential float accumulation, including negatives.</summary>
public sealed class MobilePanoMainTrackerHistory
{
    private readonly int _length;
    private readonly List<float> _confidence=[],_histogram=[];
    public MobilePanoMainTrackerHistory(int historyLength=10)
    {
        if (historyLength<1) throw new ArgumentOutOfRangeException(nameof(historyLength));_length=historyLength;
    }
    public float AddConfidence(float value)=>Add(_confidence,value,_length*.3);
    public float AddHistogramCorrelation(float value)=>Add(_histogram,value,_length);
    public void Reset() { _confidence.Clear();_histogram.Clear(); }
    private static float Add(List<float> values,float value,double capacity)
    {
        if (values.Count>=capacity) values.RemoveAt(0);
        values.Add(value);float sum=0;foreach (float item in values) sum+=item;
        return sum/values.Count;
    }
}
