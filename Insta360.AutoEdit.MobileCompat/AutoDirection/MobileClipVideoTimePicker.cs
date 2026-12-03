namespace Insta360.AutoEdit.MobileCompat.AutoDirection;
/// <summary>Native packed FrameTimeEntity has file/group index at0, source PTS at4,
/// and the independent selection clock at12. Preserve both DOUBLE clocks.</summary>
public readonly record struct MobileClipFrameTime(int FileIndex,double SourceTimestampMs,double SelectionTimestampMs);
public static class MobileClipVideoTimePicker
{
    /// <summary>Original CalculateVideoTimeSequence600e6f8 supplied-source route.
    /// The first sample beyond end is appended before the original loop breaks.</summary>
    public static MobileClipFrameTime[] Select(IReadOnlyList<MobileClipFrameTime> source,double beginMs,double endMs,
        double extraBeforeMs=0,double extraAfterMs=0,bool strict=true)
    {
        if(!double.IsFinite(beginMs)||!double.IsFinite(endMs)||!double.IsFinite(extraBeforeMs)||!double.IsFinite(extraAfterMs))throw new ArgumentException("Nonfinite trim interval.");
        bool bounded=endMs>0;
        if(!strict){beginMs-=2000;endMs+=2000;}
        beginMs-=extraBeforeMs;endMs+=extraAfterMs;if(beginMs<0)beginMs=0;
        var result=new List<MobileClipFrameTime>();
        foreach(var item in source)
        {
            if(!double.IsFinite(item.SourceTimestampMs)||!double.IsFinite(item.SelectionTimestampMs))throw new InvalidDataException("Nonfinite frame clock.");
            if(item.SelectionTimestampMs>=beginMs)result.Add(item);
            if(bounded&&item.SelectionTimestampMs>endMs)break;
        }
        return result.ToArray();
    }
}
