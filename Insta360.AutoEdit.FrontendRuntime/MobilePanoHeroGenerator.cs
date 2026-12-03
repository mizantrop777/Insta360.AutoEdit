using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original shared HeroGenerator4831ec4. The explicit list follows
/// the caller's native unordered-map iteration order; stable sorting additionally
/// orders segments by first frame then proposal ID. No category flags substitute
/// for the original case-sensitive, ten-sample InCls check.</summary>
public static class MobilePanoHeroGenerator
{
    private static readonly string[] PersonClasses=["Person","Rider","Baby","Kids","Camholder"];
    public static bool InClass(MobilePanoMainProposal p,string name)
    {
        int n=Math.Min(10,p.Positions.Count);if(n==0)return false;
        int stride=p.Positions.Count/n,count=0;
        for(int i=0;i<n;i++)if(p.Positions[i*stride].DisplayName.Contains(name,StringComparison.Ordinal))count++;
        return (double)((float)count/n)>=.4;
    }
    private static (float Longitude,float Latitude) Sphere(float x,float y,int width,int height)
    {
        float lon=((x/width)-.5f)*-2f;float lat=y/height;
        return ((float)((double)lon*Math.PI),(float)Math.FusedMultiplyAdd(-(double)lat,Math.PI,Math.PI/2));
    }
    private static float Distance((float Longitude,float Latitude) a,(float Longitude,float Latitude) b)
    {
        float sinA=(float)Math.Sin(a.Latitude),cosA=(float)Math.Cos(a.Latitude);
        float sinB=(float)Math.Sin(b.Latitude),cosB=(float)Math.Cos(b.Latitude);
        float cosDelta=(float)Math.Cos(a.Longitude-b.Longitude);
        float dot=MathF.FusedMultiplyAdd(sinA,sinB,(cosA*cosB)*cosDelta);
        return (float)Math.Acos(dot);
    }
    public static (int Code,MobilePanoMainProposal? Proposal) Generate(IReadOnlyList<MobilePanoMainProposal> nativeIterationOrder,
        IReadOnlyList<MobilePanoBottomPoint> bottoms,int frameCount,CancellationToken cancellationToken=default)
    {
        if(nativeIterationOrder.Count==0||bottoms.Count==0)return(371,null);
        var segments=new List<MobilePanoMainProposal>();
        foreach(var p in nativeIterationOrder)
        {
            cancellationToken.ThrowIfCancellationRequested();if(p.Positions.Count==0||!PersonClasses.Any(c=>InClass(p,c)))continue;
            float duration=(float)unchecked(p.Positions[^1].FrameIndex-p.Positions[0].FrameIndex+1)/p.FramesPerSecond;
            if(duration>=2f)segments.AddRange(MobilePanoProposalSegmentation.Segment(p,checked(2*p.FramesPerSecond),true));
        }
        if(segments.Count==0)return(371,null);
        var first=segments[0];int width=first.SourceWidth,height=first.SourceHeight;
        var ordered=segments.OrderBy(p=>p.Positions[0].FrameIndex).ThenBy(p=>p.Id).ToArray();
        var chosen=new List<MobilePanoMainProposal>();int previousEnd=-1;
        foreach(var p in ordered)
        {
            cancellationToken.ThrowIfCancellationRequested();int frame=p.Positions[0].FrameIndex;
            if(chosen.Count==0||frame>previousEnd)chosen.Add(p);
            else
            {
                var previous=chosen[^1];frame=Math.Max(frame,previous.Positions[0].FrameIndex);
                if(frame<0||frame>=bottoms.Count)return(371,null);
                var bottom=bottoms[frame];var sphere=Sphere(bottom.X,bottom.Y,width,height);
                var old=previous.Positions.FirstOrDefault(v=>v.FrameIndex==frame);
                if(old is not null)
                {
                    var center=MobilePanoTargetGeometry.BoundingBoxCenter(old.Box.X,old.Box.Y,old.Box.Width,old.Box.Height,width,height,true);
                    float before=Distance(sphere,Sphere(center.X,center.Y,width,height))*(InClass(previous,"Camholder")?.5f:1f);
                    bool camholder=InClass(p,"Camholder");int last=p.Positions[^1].FrameIndex;
                    if(frame<=last||camholder)
                    {
                        frame=Math.Min(frame,last);var next=p.Positions.FirstOrDefault(v=>v.FrameIndex==frame);
                        // Original GetPosByFrameId returns its zero-box/-1 sentinel
                        // if absent; Bbox2CenterPoint still processes that sentinel.
                        var b=next?.Box??new MobilePanoMainCropBox(0,0,0,0);
                        var c=MobilePanoTargetGeometry.BoundingBoxCenter(b.X,b.Y,b.Width,b.Height,width,height,true);
                        float after=Distance(sphere,Sphere(c.X,c.Y,width,height))*(camholder?.5f:1f);
                        if(after<before)chosen[^1]=p;
                    }
                }
            }
            if(chosen.Count>0)previousEnd=chosen[^1].Positions[^1].FrameIndex;
        }
        var byFrame=new Dictionary<int,MobilePanoMainPosition>();foreach(var p in chosen)foreach(var v in p.Positions)byFrame[v.FrameIndex]=v;
        var output=new MobilePanoMainProposal(-6,width,height,first.FramesPerSecond){VideoName=first.VideoName};
        for(int i=0;i<frameCount;i++)if(byFrame.TryGetValue(i,out var v))output.AddPositions([v]);
        if(output.Positions.Count==0)return(371,output);
        var sparse=output.Positions.ToList();if(sparse[0].FrameIndex>0)sparse.Insert(0,sparse[0] with{FrameIndex=0});
        if(sparse[^1].FrameIndex<frameCount-1)sparse.Add(sparse[^1] with{FrameIndex=frameCount-1});
        output.ReplacePositions(sparse);MobilePanoPreRenderCompletion.Complete(output);
        MobilePanoProposalSmoothing.Smooth(output,MobilePanoFilterProposalInfo.InitializedSmoothingWindowSize,2);
        output.TransformPositions(p=>byFrame.ContainsKey(p.FrameIndex)?p with{Forward=true}:p);
        return(0,output);
    }
}
