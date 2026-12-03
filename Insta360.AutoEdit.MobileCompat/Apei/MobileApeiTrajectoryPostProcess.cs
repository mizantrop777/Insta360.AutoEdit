namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current PostProcessTracks460d844 on nonnegative frame indices.
/// The fourth native argument is the target final frame index, not a sample rate.</summary>
public static class MobileApeiTrajectoryPostProcess
{
    public static MobileApeiSmoothView[] Process(IReadOnlyList<MobileApeiSmoothView> views,
        string fovMode,string rotationMode,int maximumFrame)
    {
        ArgumentNullException.ThrowIfNull(views);ArgumentNullException.ThrowIfNull(fovMode);ArgumentNullException.ThrowIfNull(rotationMode);
        if(views.Count==0)return [];
        if(views.Any(v=>v.FrameIndex<0))throw new ArgumentException("Trajectory frame indices must be nonnegative.",nameof(views));
        int first=views[0].FrameIndex,last=views[^1].FrameIndex;
        int tail=maximumFrame==-1?0:Math.Max(0,maximumFrame-last);
        bool interpolate=Math.Max(last,maximumFrame)>60 && fovMode=="fov" && rotationMode!="linear";
        var result=new List<MobileApeiSmoothView>();
        for(int i=0;i<first;i++)result.Add(Clone(views[0]) with { FrameIndex=i });
        for(int i=0;i<views.Count;i++)
        {
            result.Add(Clone(views[i]));
            if(interpolate && i+1<views.Count && views[i+1].FrameIndex-views[i].FrameIndex>=2)
                result.AddRange(MobileApeiTrajectoryInterpolation.Interpolate(views[i],views[i+1]));
        }
        for(int i=1;i<=tail;i++)result.Add(Clone(views[^1]) with { FrameIndex=checked(last+i) });
        return result.ToArray();
    }
    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view)=>view with
        { Sfovs=(double[])view.Sfovs.Clone(),AttributeIndices=(int[])view.AttributeIndices.Clone() };
}
