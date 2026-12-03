namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current QuaternionIntrinsicDistance4614580 and BilateralWeights1DCentered461472c.
/// Distance is signed using the native cross component; the bool selects degrees, not normalization.</summary>
public static class MobileApeiQuaternionMetrics
{
    public static double[] Distances(IReadOnlyList<double[]> quaternions,IReadOnlyList<double> reference,bool degrees)
    {
        ArgumentNullException.ThrowIfNull(quaternions);ArgumentNullException.ThrowIfNull(reference);
        if(reference.Count!=4 || quaternions.Any(q=>q.Length!=4))throw new ArgumentException("Quaternion metrics require four components.");
        var result=new double[quaternions.Count];
        for(int i=0;i<result.Length;i++)
        {
            var q=quaternions[i];
            double dot=Math.FusedMultiplyAdd(q[3],reference[3],Math.FusedMultiplyAdd(q[2],reference[2],Math.FusedMultiplyAdd(q[0],reference[0],q[1]*reference[1])));
            double cross=Math.FusedMultiplyAdd(q[1],reference[2],-q[2]*reference[1]);
            double sign=dot>=0?cross:-cross;
            double value=Math.Acos(Math.Max(-1.0,Math.Min(1.0,Math.Abs(dot))));value=value+value;
            if(sign<0)value=-value;
            result[i]=degrees?value*57.29577951308232:value;
        }
        return result;
    }
    public static double[] BilateralWeights(IReadOnlyList<double[]> quaternions,double sigma1,double sigma2)
    {
        ArgumentNullException.ThrowIfNull(quaternions);if(quaternions.Count==0)return [];
        int centre=quaternions.Count/2;var distance=Distances(quaternions,quaternions[centre],true);
        double spatial=(sigma1+sigma1)*sigma1,angular=(sigma2+sigma2)*sigma2;
        var result=new double[distance.Length];
        for(int i=0;i<result.Length;i++)
        {
            double offset=i-centre;
            result[i]=Math.Exp(-(offset*offset)/spatial)*Math.Exp(-(distance[i]*distance[i])/angular);
        }
        return result;
    }
}
