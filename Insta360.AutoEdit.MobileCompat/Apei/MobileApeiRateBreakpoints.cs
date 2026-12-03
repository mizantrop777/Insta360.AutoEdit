namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRateMetadata(IReadOnlyDictionary<int,IReadOnlyList<double[]>> Geometries,
    IReadOnlyDictionary<int,IReadOnlyList<int>> Detections,IReadOnlyDictionary<int,IReadOnlyList<bool>> Asteroid);
public readonly record struct MobileApeiRateBreakResult(bool IsBreak,int Position);

/// <summary>Current rate FindBreakPoint4683d3c and NewBreakPoint46847e8.</summary>
public static class MobileApeiRateBreakpoints
{
    public static int Refine(IReadOnlyList<double> values,IReadOnlyList<double> similarities,double threshold)
    {
        ArgumentNullException.ThrowIfNull(values);ArgumentNullException.ThrowIfNull(similarities);
        return Math.Max(FirstChange(values),Math.Max(FirstFlat(values,threshold),Math.Max(FirstChange(similarities),FirstFlat(similarities,threshold))));
    }
    public static MobileApeiRateBreakResult Find(int trackId,int position,MobileApeiRateMetadata metadata,int window,double threshold)
    {
        ArgumentNullException.ThrowIfNull(metadata);int count=metadata.Geometries[trackId].Count;
        if(position<0 || position>count || window<=0)throw new ArgumentOutOfRangeException(nameof(position));
        int first=Math.Max(position-window,0),last=Math.Min(position+window,count);
        var detections=metadata.Detections[trackId];var lengths=new List<int>();
        for(int i=first;i<last;)
        {
            int end=i+1;while(end<last && detections[end]==detections[i])end++;
            lengths.Add(end-i);i=end;
        }
        bool isBreak=false;int result=position;
        if(lengths.Count==0 || lengths[0]==last-first)return new(false,result);
        foreach(int length in lengths)
        {
            if(length==last-first)break;
            // Original uses the fixed window start plus EACH run's length, not a cumulative
            // offset. It also retains the last inspected position after any earlier rejection.
            int boundary=first+length;int left=detections[boundary-1],right=detections[boundary];
            var leftView=metadata.Geometries[left][boundary-1];var rightView=metadata.Geometries[right][boundary];
            // Unlike ViewGraph, Rate passes raw SFOV0/1/5 directly to EulerAnglesToMatrix.
            // Native Euler inputs include [0.3,0,-4] and [120.45,0,-4], without degree conversion.
            var a=MobileApeiViewGraphRotation.FromEuler(leftView[0],leftView[1],leftView[5]);
            var b=MobileApeiViewGraphRotation.FromEuler(rightView[0],rightView[1],rightView[5]);
            double angle=MobileApeiViewGraphRotation.RelativeAngle(a,b)*180.0/Math.PI;
            isBreak|=angle-threshold>.000001 || metadata.Asteroid[left][boundary-1] || metadata.Asteroid[right][boundary];
            result=boundary;
        }
        return new(isBreak,result);
    }
    private static int FirstFlat(IReadOnlyList<double> values,double threshold)
    {for(int i=0;i+1<values.Count;i++)if(Math.Abs(values[i+1]-values[i])<threshold)return i;return 0;}
    private static int FirstChange(IReadOnlyList<double> values)
    {for(int i=0;i+2<values.Count;i++)if(Sign(values[i+2]-values[i+1])!=Sign(values[i+1]-values[i]))return i;return 0;}
    private static int Sign(double value)=>value>0?1:value<0?-1:0;
}
