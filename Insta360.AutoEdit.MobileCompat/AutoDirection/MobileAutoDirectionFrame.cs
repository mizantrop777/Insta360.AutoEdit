namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

/// <summary>Normal pano frame landmark records: original append helper
/// 0x3f5926c and getKeypointDirection/getKeyPointFromFrame. Bearings are in the
/// rendered pano coordinate system; world orientation belongs to System.</summary>
public sealed class MobileAutoDirectionFrame
{
    private readonly List<long> _ids=[];
    private readonly List<MobileAutoDirectionPoint> _points=[];
    private readonly Dictionary<long,MobileAutoDirectionVector> _directions=[];
    public IReadOnlyList<long> Ids=>_ids;
    public IReadOnlyList<MobileAutoDirectionPoint> Points=>_points;
    public int Width {get;}
    public int Height {get;}
    public double Offset {get;}
    public MobileAutoDirectionFrame(int width,int height,double offset)
    {
        if(width<1 || height<2 || !double.IsFinite(offset)) throw new ArgumentException("Invalid pano direction frame geometry.");
        Width=width;Height=height;Offset=offset;
    }
    public void Append(long id,MobileAutoDirectionPoint point)
    {
        double longitude=Math.FusedMultiplyAdd(-(double)point.X,Math.Tau/Width,Math.Tau-Offset);
        double latitude=Math.FusedMultiplyAdd(-Math.PI/(Height-1),(double)point.Y,Math.PI/2);
        double c=Math.Cos(latitude),z=Math.Sin(latitude);
        double x=c*Math.Cos(longitude),y=c*Math.Sin(longitude);
        double square=z*z+(x*x+y*y);
        if(square>0) {double length=Math.Sqrt(square);x/=length;y/=length;z/=length;}
        _ids.Add(id);_points.Add(point);
        // The native map inserts the first bearing, while its parallel vectors
        // append duplicate IDs/positions. Preserve both behaviors.
        _directions.TryAdd(id,new(x,y,z));
    }
    public MobileAutoDirectionVector[] DirectionsFor(IReadOnlyList<long> ids)=>ids.Select(id=>_directions[id]).ToArray();
    public static long[] IntersectIds(IReadOnlyList<long> first,IReadOnlyList<long> second)
    {
        long[] a=first.Order().ToArray(),b=second.Order().ToArray();var result=new List<long>();int i=0,j=0;
        while(i<a.Length && j<b.Length)
        {
            if(a[i]<b[j]) i++;
            else if(b[j]<a[i]) j++;
            else {result.Add(a[i]);i++;j++;}
        }
        return result.ToArray();
    }
}
