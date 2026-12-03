namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public readonly record struct MobileAutoDirectionKeypoint(float X,float Y,float Size,float Angle,float Response,int Octave,int ClassId);
public sealed record MobileAutoDirectionFeaturePartition(MobileAutoDirectionKeypoint[] Local,MobileAutoDirectionKeypoint[] All,MobileAutoDirectionKeypoint[] Remaining);

/// <summary>Original pano KLT feature-selection helpers. Keypoints retain all
/// seven native fields and stable response ordering; distance uses rounded
/// rectangular neighborhoods, distinct from track's Euclidean rejection.</summary>
public static class MobileAutoDirectionFeatures
{
    public static int[][] BinTargets(int columns,int rows,int target)
    {
        if(columns<1 || rows<1 || columns>128 || rows>128 || target<0) throw new ArgumentOutOfRangeException(nameof(columns));
        int each=target/columns/rows;
        return Enumerable.Range(0,columns).Select(_=>Enumerable.Repeat(each,rows).ToArray()).ToArray();
    }

    public static MobileAutoDirectionKeypoint[] Reduce(IReadOnlyList<MobileAutoDirectionKeypoint> source,int requested)
    {
        if(requested<0 || requested>source.Count) throw new ArgumentOutOfRangeException(nameof(requested));
        if(requested==0) return [];
        float ratio=(float)source.Count/requested;
        return Enumerable.Range(0,requested).Select(i=>source[(int)(ratio*(float)i)]).ToArray();
    }

    public static MobileAutoDirectionKeypoint[] Add(IReadOnlyList<MobileAutoDirectionPoint> existing,
        IReadOnlyList<MobileAutoDirectionKeypoint> selected,IReadOnlyList<MobileAutoDirectionKeypoint> candidates,
        ref uint distance,int target)
    {
        var result=selected.ToList();distance>>=1;
        foreach(var point in candidates.OrderByDescending(p=>p.Response))
        {
            if(IsNear(existing,point,distance) || IsNear(result,point,distance)) continue;
            result.Add(point);if(result.Count==target) break;
        }
        return result.ToArray();
    }

    public static MobileAutoDirectionFeaturePartition FilterByDistance(IReadOnlyList<MobileAutoDirectionPoint> existing,
        IReadOnlyList<MobileAutoDirectionKeypoint> all,IReadOnlyList<MobileAutoDirectionKeypoint> selected,
        IReadOnlyList<MobileAutoDirectionKeypoint> candidates,IReadOnlyList<MobileAutoDirectionKeypoint> remaining,uint distance,int target)
    {
        var local=selected.ToList();var pending=remaining.ToList();
        for(int i=0;i<candidates.Count;i++)
        {
            var point=candidates[i];
            if(IsNear(existing,point,distance) || IsNear(local,point,distance)) pending.Add(point);
            else
            {
                local.Add(point);
                if(local.Count==target)
                {
                    // Original tail insertion includes the just-selected item
                    // when there are further candidates. Preserve this duplicate.
                    if(i+1<candidates.Count) pending.AddRange(candidates.Skip(i));
                    break;
                }
            }
        }
        return new(local.ToArray(),all.Concat(local).ToArray(),pending.ToArray());
    }

    private static bool IsNear(IReadOnlyList<MobileAutoDirectionPoint> existing,MobileAutoDirectionKeypoint point,uint distance)
    {
        long x=Round(point.X),y=Round(point.Y);
        foreach(var p in existing) if(Math.Abs(Round(p.X)-x)<distance && Math.Abs(Round(p.Y)-y)<distance) return true;
        return false;
    }
    private static bool IsNear(IReadOnlyList<MobileAutoDirectionKeypoint> existing,MobileAutoDirectionKeypoint point,uint distance)
    {
        long x=Round(point.X),y=Round(point.Y);
        foreach(var p in existing) if(Math.Abs(Round(p.X)-x)<distance && Math.Abs(Round(p.Y)-y)<distance) return true;
        return false;
    }
    private static long Round(float value)=>(long)Math.Round((double)value,MidpointRounding.AwayFromZero);
}
