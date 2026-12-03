namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>2.34.7 ViewGraph.FindContinuousPos45ca008, used while connecting overlapping track sections.</summary>
public static class MobileApeiViewGraphOccupancy
{
    public static MobileApeiSampleRange[] FindContinuousPositions(IReadOnlyList<int> mask,
        int first,int last,int minimumLength)
    {
        ArgumentNullException.ThrowIfNull(mask);
        if(first>=last)return [];
        if(first<0 || last>mask.Count)throw new ArgumentOutOfRangeException(nameof(first));
        int sum=0;for(int i=first;i<last;i++)sum=unchecked(sum+mask[i]);
        if(sum<minimumLength)return [];
        var result=new List<MobileApeiSampleRange>();
        for(int i=first;i<last;)
        {
            int start=i,value=mask[i++];while(i<last && mask[i]==value)i++;
            // Native selects exactly1, rather than interpreting every nonzero value as free.
            if(value==1 && i-start>=minimumLength)result.Add(new(start,i));
        }
        return result.ToArray();
    }
}
