namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current Theta2Unbounded4613d88 and FindContinuousOnes45fa548.</summary>
public static class MobileApeiGeometrySignals
{
    public static double[] Unwrap(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);var result=values.ToArray();int turns=0;
        for(int i=1;i<values.Count;i++)
        {
            double previous=values[i-1],current=values[i];
            if(Math.Abs(current-previous)>180)turns=unchecked(turns+(current-previous>0?-1:1));
            result[i]=current+(double)turns*360;
        }
        return result;
    }
    public static (int First,int Last)[] Continuous(IReadOnlyList<double> values,double target)
    {
        ArgumentNullException.ThrowIfNull(values);var result=new List<(int First,int Last)>();
        for(int i=0;i<values.Count;)
        {
            if(Math.Abs(values[i]-target)>=.000001){i++;continue;}
            int first=i;while(i<values.Count && Math.Abs(values[i]-target)<.000001)i++;
            result.Add((first,i));
        }
        return result.ToArray();
    }
}
