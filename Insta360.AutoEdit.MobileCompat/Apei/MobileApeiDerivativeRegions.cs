namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current Derivative46185d4 region extraction, distinct from common signal differentiation.
/// Preserves the original N-2 endpoint for globally flat input, including its empty N2 range.</summary>
public static class MobileApeiDerivativeRegions
{
    public static int[][] Select(IReadOnlyList<double> values,int window,double threshold,bool merge,double parameter)
    {
        ArgumentNullException.ThrowIfNull(values);int n=values.Count;if(n<=1)return [];
        var diff=new double[n-1];var groups=new List<int[]>();int first=0;bool stable=true;
        for(int i=0;i<n-1;i++)
        {
            diff[i]=Math.Abs(values[i+1]-values[i]);
            if(!(diff[i]>threshold))continue;
            if(i-first>window)groups.Add([first,i]);first=i+1;stable=false;
        }
        if(n-1-first>window && diff[^1]>threshold)groups.Add([first,n-1]);
        if(stable)groups.Add([0,n-2]);
        if(merge)for(int i=groups.Count-1;i>0;i--)
        {
            var previous=groups[i-1];var current=groups[i];if(current[0]-previous[1]>window)continue;
            double a=Mean(values,previous[0],previous[1]),b=Mean(values,current[0],current[1]);
            if(!(Math.Abs(a-b)<parameter))continue;previous[1]=current[1];groups.RemoveAt(i);
        }
        return groups.ToArray();
    }
    private static double Mean(IReadOnlyList<double> values,int first,int last)
    {
        double sum=0;for(int i=first;i<last;i++)sum+=values[i];return sum/(last-first);
    }
}
