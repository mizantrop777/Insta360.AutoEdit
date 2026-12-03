using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameInflectionPoint(int FrameIndex,float Score,int PeakOrdinal=-1,int ValleyOrdinal=-1);
/// <summary>Original FragmentCutter strict extrema and two native top-N sorts.
/// Endpoints and flat plateaus are excluded. Ordinals count found extrema,
/// not source frames; the original also writes them into its input vector.</summary>
public static class MobileAutoFrameInflectionPoints
{
    private static IReadOnlyList<MobileAutoFrameInflectionPoint> Find(IList<MobileAutoFrameInflectionPoint> points,bool peaks)
    {
        var output=new List<MobileAutoFrameInflectionPoint>();
        for(int i=1;i+1<points.Count;i++)
        {
            float value=points[i].Score;
            bool found=peaks?value>points[i-1].Score&&value>points[i+1].Score:value<points[i-1].Score&&value<points[i+1].Score;
            if(!found)continue;
            points[i]=peaks?points[i] with{PeakOrdinal=output.Count}:points[i] with{ValleyOrdinal=output.Count};
            output.Add(points[i]);
        }
        return output.AsReadOnly();
    }
    public static IReadOnlyList<MobileAutoFrameInflectionPoint> Peaks(IList<MobileAutoFrameInflectionPoint> points)=>Find(points,true);
    public static IReadOnlyList<MobileAutoFrameInflectionPoint> Valleys(IList<MobileAutoFrameInflectionPoint> points)=>Find(points,false);
    public static IReadOnlyList<MobileAutoFrameInflectionPoint> Top(IReadOnlyList<MobileAutoFrameInflectionPoint> points,int count)
    {
        if(count<0)throw new ArgumentOutOfRangeException(nameof(count));
        var chosen=MobileApeiNativeSort.DescendingIndices(points.Select(p=>(double)p.Score).ToArray()).Take(count).Select(i=>points[i]).ToArray();
        return Array.AsReadOnly(MobileApeiNativeSort.DescendingIndices(chosen.Select(p=>-(double)p.FrameIndex).ToArray()).Select(i=>chosen[i]).ToArray());
    }
}
