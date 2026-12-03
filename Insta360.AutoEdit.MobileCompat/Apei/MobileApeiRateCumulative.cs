namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Rate MaxCumSumBench46834b8. Its ranges use a strict length limit;
/// the running cumulative sum continues even when a range restarts.</summary>
public static class MobileApeiRateCumulative
{
    public static MobileApeiCumulativeSections Calculate(IReadOnlyList<double> values,int rangeLimit)
    {
        ArgumentNullException.ThrowIfNull(values);
        if(values.Count==0)throw new ArgumentException("The rate caller provides a nonempty signal.",nameof(values));
        var sums=values.ToArray();var ranges=new MobileApeiSampleRange[values.Count];var means=new double[values.Count];
        ranges[0]=new(0,1);means[0]=values[0];
        for(int i=1;i<values.Count;i++)
        {
            double extended=values[i]+sums[i-1];
            sums[i]=values[i]<extended?extended:values[i];
            int start=i-ranges[i-1].Start+1<rangeLimit && values[i]<=extended?ranges[i-1].Start:i;
            ranges[i]=new(start,i+1);means[i]=sums[i]/(i+1-start);
        }
        return new(sums,ranges,means);
    }
}
