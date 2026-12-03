namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current MultiAsteroidPostProcess460ef40 and GetSmoothAsteroidView460e1e0.
/// Processes positive-pitch runs before negative-pitch runs and retains the original flags.</summary>
public static class MobileApeiAsteroidPostProcess
{
    public static MobileApeiSmoothView[] Process(IReadOnlyList<MobileApeiSmoothView> views)
    {
        ArgumentNullException.ThrowIfNull(views);var result=views.Select(Clone).ToArray();
        var signs=new double[views.Count];bool any=false;
        for(int i=0;i<views.Count;i++)
        {
            if(!views[i].IsAsteroid)continue;any=true;double pitch=views[i].Sfovs[1];signs[i]=pitch<0?-1:pitch>0?1:0;
        }
        if(!any)return result;
        var positive=new double[views.Count];var negative=new double[views.Count];
        for(int i=0;i<views.Count;i++)
        {
            int plus=0,minus=0;
            for(int j=Math.Max(0,i-15);j<Math.Min(views.Count,i+16);j++)
            {
                if(signs[j]==1)plus++;if(signs[j]==-1)minus++;
            }
            if(plus>10)positive[i]=1;if(minus>10)negative[i]=-1;
        }
        foreach(var range in MobileApeiGeometrySignals.Continuous(positive,1))SmoothRange(result,range.First,range.Last);
        foreach(var range in MobileApeiGeometrySignals.Continuous(negative,-1))SmoothRange(result,range.First,range.Last);
        return result;
    }
    public static void SmoothRange(MobileApeiSmoothView[] views,int first,int last,
        int halfWindow=45,int sigmaFactor=3,int angularSigma=30)
    {
        ArgumentNullException.ThrowIfNull(views);if(first<0 || last>views.Length)throw new ArgumentOutOfRangeException(nameof(first));
        if(last-first<1)return;
        var angles=views.Skip(first).Take(last-first).Select(v=>new[]{v.Sfovs[0],v.Sfovs[1],v.Sfovs[5]}).ToArray();
        var yaw=MobileApeiGeometrySignals.Unwrap(angles.Select(v=>v[0]).ToArray());for(int i=0;i<angles.Length;i++)angles[i][0]=yaw[i];
        var smoothed=MobileApeiEulerSmoothing.Smooth(angles,checked(2*halfWindow),checked(3*sigmaFactor),angularSigma,"bilateral");
        double total=0;
        for(int i=first;i<last;i++)
        {
            var sfovs=(double[])views[i].Sfovs.Clone();var value=smoothed[i-first];sfovs[0]=value[0];sfovs[1]=value[1];sfovs[5]=value[2];total+=value[2];
            views[i]=views[i] with { Sfovs=sfovs };
        }
        double mean=total/(last-first);for(int i=first;i<last;i++)views[i].Sfovs[5]=mean;
    }
    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view)=>view with
        { Sfovs=(double[])view.Sfovs.Clone(),AttributeIndices=(int[])view.AttributeIndices.Clone() };
}
