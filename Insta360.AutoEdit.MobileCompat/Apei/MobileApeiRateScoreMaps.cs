namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRateTrackScores(int TrackId,double[] Scores);
public sealed record MobileApeiRateScoreMapResult(double Variance,bool UsesNormalizedScores,MobileApeiRateTrackScores[] Selected);

/// <summary>GetSelection's score preparation, before interval selection. Input preserves native raw-map iteration order.
/// Only selected tracks0/-1 enter this map; the original trajectory metadata is stored separately.</summary>
public static class MobileApeiRateScoreMaps
{
    public static MobileApeiRateScoreMapResult Prepare(IReadOnlyList<MobileApeiRateTrackScores> raw,
        double maximum,double minimum,int varianceGate,bool reverseSelection)
    {
        ArgumentNullException.ThrowIfNull(raw);
        if(raw.Count>2 || raw.Select(t=>t.TrackId).Distinct().Count()!=raw.Count || raw.Any(t=>t.TrackId is not (0 or -1)))
            throw new ArgumentException("Rate score preparation requires the selected0/-1 maps.",nameof(raw));
        double variance=Variance(raw.SelectMany(t=>t.Scores).ToArray());
        bool normalize=varianceGate-variance>.000001 || reverseSelection;
        // With at most two distinct selected IDs, native inserts into a fresh hash map in
        // reverse order. Normalizing creates one map and assigning creates a second.
        var order=normalize?raw:raw.Reverse();
        var selected=order.Select(t=>new MobileApeiRateTrackScores(t.TrackId,t.Scores.Select(v=>normalize?(v-minimum)*100.0/(maximum-minimum):v).ToArray())).ToArray();
        return new(variance,normalize,selected);
    }
    public static double Variance(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);if(values.Count==0)return -1;
        double sum=0;for(int i=0;i<values.Count;i++)sum=sum+values[i];double mean=sum/values.Count;
        double squares=0;int position=0;
        for(;position+1<values.Count;position+=2)
        {
            double a=values[position]-mean,b=values[position+1]-mean;
            squares=squares+a*a;squares=squares+b*b;
        }
        // Original4683250 fuses the odd trailing value; pairs use separate FMUL/FADD.
        if(position<values.Count){double delta=values[position]-mean;squares=Math.FusedMultiplyAdd(delta,delta,squares);}
        return squares/values.Count;
    }
}
