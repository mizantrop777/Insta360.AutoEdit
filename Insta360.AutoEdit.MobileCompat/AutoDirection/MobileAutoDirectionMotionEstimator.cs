namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public sealed record MobileAutoDirectionMotionResult(MobileAutoDirectionVector Direction,ushort PreviousCount,ushort MatchedCount,ushort MovingCount);

/// <summary>Original normal pano findMovingDirectionInWorldWithTrackedPano
/// parent (0x3f5731c): sorted common IDs, angular cutoff, two-point estimation.</summary>
public sealed class MobileAutoDirectionMotionEstimator(double threshold,MobileAutoDirectionVector initialPrior=default)
{
    public MobileAutoDirectionVector Prior {get;private set;}=initialPrior;
    public MobileAutoDirectionMotionResult Estimate(MobileAutoDirectionFrame previous,MobileAutoDirectionFrame current)
    {
        long[] ids=MobileAutoDirectionFrame.IntersectIds(previous.Ids,current.Ids);
        var first=previous.DirectionsFor(ids);var second=current.DirectionsFor(ids);
        var a=new List<MobileAutoDirectionVector>();var b=new List<MobileAutoDirectionVector>();
        for(int i=0;i<ids.Length;i++)
        {
            double dot=first[i].Z*second[i].Z+(first[i].X*second[i].X+first[i].Y*second[i].Y);
            if(dot<.999961923d) {a.Add(first[i]);b.Add(second[i]);}
        }
        MobileAutoDirectionVector direction=default;
        if(a.Count>5)
        {
            var fit=MobileAutoDirectionRansac.Run(a,b,threshold);Prior=fit.Direction;
            if(fit.Success) direction=fit.Direction;
        }
        return new(direction,unchecked((ushort)previous.Points.Count),unchecked((ushort)ids.Length),unchecked((ushort)a.Count));
    }
}
