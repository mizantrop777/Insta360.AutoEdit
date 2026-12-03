using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameWaveBeatLocalMaxima(IReadOnlyList<int> Centers,IReadOnlyList<int> LeftEdges,IReadOnlyList<int> RightEdges);
public sealed record MobileAutoFrameWaveBeatPeakResult(IReadOnlyList<int> Indices,IReadOnlyList<float> Heights);
public sealed record MobileAutoFrameWaveBeatEventResult(float MaximumTime,IReadOnlyList<float> Times,IReadOnlyList<float> NormalizedProbabilities);
/// <summary>Original WaveBeat local maxima, height admission, priority distance
/// suppression and probability normalization. Does not invent beat spacing.</summary>
public static class MobileAutoFrameWaveBeatPeaks
{
    public static MobileAutoFrameWaveBeatLocalMaxima LocalMaxima(IReadOnlyList<float> values)
    {
        var mid=new List<int>();var left=new List<int>();var right=new List<int>();int i=1;
        while(i<values.Count-1)
        {
            if(values[i-1]<values[i])
            {
                int end=i+1;while(end<values.Count-1&&values[end]==values[i])end++;
                if(values[end]<values[i]){left.Add(i);right.Add(end-1);mid.Add((i+end-1)/2);i=end+1;continue;}
            }
            i++;
        }
        return new(mid.AsReadOnly(),left.AsReadOnly(),right.AsReadOnly());
    }
    public static MobileAutoFrameWaveBeatPeakResult FindPeaks(IReadOnlyList<float> values,float height,float distance)
    {
        var indices=LocalMaxima(values).Centers.Where(i=>!(values[i]<height)).ToArray();var priorities=indices.Select(i=>values[i]).ToArray();
        int[] order=MobileApeiNativeSort.DescendingIndices(priorities.Select(v=>-(double)v).ToArray());var keep=Enumerable.Repeat(true,indices.Length).ToArray();int separation=(int)MathF.Ceiling(distance);
        for(int r=order.Length-1;r>=0;r--)
        {
            int index=order[r];if(!keep[index])continue;
            for(int j=index-1;j>=0&&indices[index]-indices[j]<separation;j--)keep[j]=false;
            for(int j=index+1;j<indices.Length&&indices[j]-indices[index]<separation;j++)keep[j]=false;
        }
        return new(Array.AsReadOnly(indices.Where((_,i)=>keep[i]).ToArray()),Array.AsReadOnly(priorities.Where((_,i)=>keep[i]).ToArray()));
    }
    public static MobileAutoFrameWaveBeatEventResult FindBeats(IReadOnlyList<float> values,string kind,float rate=86.133f)
    {
        float maximum=-1;foreach(float v in values)if(Math.Abs(v)>=maximum)maximum=Math.Abs(v);
        var normalized=values.Select(v=>v/maximum).ToArray();float distance=kind=="beat"?rate*.25f:kind=="downbeat"?rate*.5f:0;
        var peaks=FindPeaks(normalized,.5f,distance);int maxIndex=0;for(int i=1;i<values.Count;i++)if(values[maxIndex]<values[i])maxIndex=i;
        return new((float)maxIndex/rate,Array.AsReadOnly(peaks.Indices.Select(i=>(float)i/rate).ToArray()),Array.AsReadOnly(normalized));
    }
}
