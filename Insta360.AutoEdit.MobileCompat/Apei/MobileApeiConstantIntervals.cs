namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current scalar4617688/vector461788c ConstantsInterval.
/// Each half-open range is averaged from the original input, including overlapping ranges.</summary>
public static class MobileApeiConstantIntervals
{
    public static double[] Apply(IReadOnlyList<double> values,IReadOnlyList<int[]> groups)
    {
        ArgumentNullException.ThrowIfNull(values);ArgumentNullException.ThrowIfNull(groups);var result=values.ToArray();
        foreach(var group in groups)
        {
            Check(group,values.Count);double sum=0;for(int i=group[0];i<group[1];i++)sum+=values[i];double mean=sum/(group[1]-group[0]);
            for(int i=group[0];i<group[1];i++)result[i]=mean;
        }
        return result;
    }
    public static double[][] ApplyVectors(IReadOnlyList<double[]> values,IReadOnlyList<int[]> groups)
    {
        ArgumentNullException.ThrowIfNull(values);ArgumentNullException.ThrowIfNull(groups);var result=values.Select(v=>(double[])v.Clone()).ToArray();
        foreach(var group in groups)
        {
            Check(group,values.Count);int size=values[group[0]].Length;var mean=new double[size];
            for(int i=group[0];i<group[1];i++)
            {
                if(values[i].Length!=size)throw new ArgumentException("Constant interval vectors must have equal dimensions.",nameof(values));
                for(int j=0;j<size;j++)mean[j]+=values[i][j];
            }
            for(int j=0;j<size;j++)mean[j]/=group[1]-group[0];
            for(int i=group[0];i<group[1];i++)result[i]=(double[])mean.Clone();
        }
        return result;
    }
    private static void Check(int[] group,int count)
    {
        if(group.Length<2 || group[0]<0 || group[1]<=group[0] || group[1]>count)throw new ArgumentException("Invalid start or end index",nameof(group));
    }
}
