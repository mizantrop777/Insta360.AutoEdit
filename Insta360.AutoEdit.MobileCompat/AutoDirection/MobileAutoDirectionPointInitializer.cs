namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public readonly record struct MobileAutoDirectionFeatureTile(int X,int Y,int Width,int Height);
public sealed record MobileAutoDirectionPointInitialization(bool Success,MobileAutoDirectionPoint[] Points);

/// <summary>Original initMorePoints + DetectFeature for normal pano KLT settings.
/// Image feature extraction and custom corner refinement are explicit children.</summary>
public static class MobileAutoDirectionPointInitializer
{
    public static MobileAutoDirectionPointInitialization Initialize(int width,int height,byte[]? mask,
        IReadOnlyList<MobileAutoDirectionPoint> existing,int requested,
        Func<IReadOnlyList<MobileAutoDirectionPoint>> goodFeatures,
        Func<MobileAutoDirectionFeatureTile,IReadOnlyList<MobileAutoDirectionKeypoint>> fast,
        Func<IReadOnlyList<MobileAutoDirectionPoint>,MobileAutoDirectionPoint[]> refine)
    {
        if(width<8 || height<2 || (mask!=null && mask.Length!=checked(width*height))) throw new ArgumentException("Invalid pano feature dimensions/mask.");
        int needed=requested==0 ? 128-existing.Count:requested;
        if(existing.Count==0 || needed<1)
        {
            var initial=needed>=1 ? goodFeatures().ToArray():Array.Empty<MobileAutoDirectionPoint>();
            return new(true,initial.Length!=0 ? refine(initial):initial);
        }
        const int columns=8,rows=2;
        int binWidth=width/columns,binHeight=height/rows;
        int[][] targets=MobileAutoDirectionFeatures.BinTargets(columns,rows,128);
        int[][] counts=Enumerable.Range(0,columns).Select(_=>new int[rows]).ToArray();
        foreach(var point in existing)
        {
            int x=(int)(point.X/(float)binWidth),y=(int)(point.Y/(float)binHeight);
            if(x>=0 && x<columns && y>=0 && y<rows) counts[x][y]++;
        }
        MobileAutoDirectionKeypoint[] selected=[],remaining=[];
        for(int y=0;y<rows;y++) for(int x=0;x<columns;x++)
        {
            int deficit=targets[x][y]-counts[x][y];if(deficit<=0) continue;
            int left=binWidth*x,top=binHeight*y;
            var tile=new MobileAutoDirectionFeatureTile(left,top,Math.Min(width,binWidth*(x+1))-left,Math.Min(height,binHeight*(y+1))-top);
            IEnumerable<MobileAutoDirectionKeypoint> candidates=fast(tile);
            if(mask!=null) candidates=candidates.Where(p=>mask[(top+(int)MathF.Round(p.Y))*width+left+(int)MathF.Round(p.X)]!=0);
            var ordered=candidates.OrderByDescending(p=>p.Response).Select(p=>p with {X=p.X+left,Y=p.Y+top}).ToArray();
            var partition=MobileAutoDirectionFeatures.FilterByDistance(existing,selected,[],ordered,remaining,10,deficit);
            selected=partition.All;remaining=partition.Remaining;
        }
        if(selected.Length>needed) selected=MobileAutoDirectionFeatures.Reduce(selected,needed);
        if(selected.Length<needed)
        {
            uint distance=10;
            selected=MobileAutoDirectionFeatures.Add(existing,selected,remaining,ref distance,needed);
        }
        if(selected.Length==0) return new(false,[]);
        var result=selected.Select(p=>new MobileAutoDirectionPoint(p.X,p.Y)).ToArray();
        return new(true,refine(result));
    }
}
