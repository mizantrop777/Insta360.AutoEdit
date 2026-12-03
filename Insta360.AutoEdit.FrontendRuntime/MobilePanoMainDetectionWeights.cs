namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original DetResult::SetWeightItem/completed and Decider::HandleDetScore.
/// Complete mutates positive map values by SourceMultiplier on every invocation;
/// it is intentionally not an idempotent read-only score calculation.</summary>
public sealed class MobilePanoMainDetectionWeights
{
    private readonly SortedDictionary<int,float> _items=[];
    public MobilePanoMainDetectionWeights()
    {
        // Original DetResult constructor installs all six keys at zero even
        // when the caller supplies an empty map.
        for (int key=0;key<6;key++) _items.Add(key,0f);
    }
    public IReadOnlyDictionary<int,float> Items=>_items;
    public float SourceMultiplier { get; set; }=1f;
    public float Total { get; private set; }
    private static readonly string[] PersonGroup=["Person","Rider","Baby","Kids","Camholder"];
    private static readonly string[] Group0=["Castle","Skyscraper","Tower","Lighthouse","Ancient building","Art building","Bird","Mammal","Reptile","Aquatic animal","Sculpture","Landscape","Focus","Baby","Kids"];
    public void Set(int key,float value)
    {
        if (key is <0 or >5) throw new ArgumentOutOfRangeException(nameof(key));
        if (!float.IsFinite(value)) throw new ArgumentException("Non-finite weight.",nameof(value));
        _items[key]=value;
    }
    public static float DetectionBaseScore(IEnumerable<string> labels,float group0=8f,float other=4f,float personOrCar=2f)
    {
        float score=0;
        foreach (string label in labels)
        {
            if (Group0.Contains(label,StringComparer.Ordinal) && group0>=score) score=group0;
            float candidate=label is "Person" or "Car" ? personOrCar : other;
            if (candidate>=score) score=candidate;
        }
        return score;
    }
    public void Complete(IEnumerable<string> labels)
    {
        if (!float.IsFinite(SourceMultiplier)) throw new InvalidOperationException("Non-finite source multiplier.");
        bool person=labels.Any(label=>PersonGroup.Contains(label,StringComparer.Ordinal));
        ReadOnlySpan<float> coefficients=[0f,1f,.5f,.5f,0f,0f];
        float total=0;
        foreach (int key in _items.Keys.ToArray())
        {
            float value=_items[key];
            if (key is 2 or 3 && !person) value=0;
            else if (value>0) value*=SourceMultiplier;
            _items[key]=value;
            total=MathF.FusedMultiplyAdd(coefficients[key],value,total);
        }
        Total=total;
    }
    public MobilePanoMainDetectionWeights Clone()
    {
        var copy=new MobilePanoMainDetectionWeights { SourceMultiplier=SourceMultiplier,Total=Total };
        foreach (var pair in _items) copy._items[pair.Key]=pair.Value;
        return copy;
    }
}
