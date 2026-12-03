using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original PosDedupHelper: rank by complete proposal span, then test
/// range overlap and spherical overlap on common range-frame IDs. Return survivors
/// in their original input order, not rank order.</summary>
public static class MobilePanoFilterPosDedup
{
    public static IReadOnlyList<MobilePanoFilterProposalInfo> Apply(IReadOnlyList<MobilePanoFilterProposalInfo> source)
    {
        if(source.Count==0)return Array.Empty<MobilePanoFilterProposalInfo>();
        var order=MobileApeiNativeSort.DescendingIndices(source.Select(i=>(double)unchecked(i.Proposal.Positions[^1].FrameIndex-i.Proposal.Positions[0].FrameIndex)).ToArray());
        var keep=new List<int>{order[0]};int width=source[0].Proposal.SourceWidth,height=source[0].Proposal.SourceHeight;
        var frameMaps=source.Select(i=>i.Proposal.Positions.GroupBy(p=>p.FrameIndex).ToDictionary(g=>g.Key,g=>g.First())).ToArray();
        var rangeFrames=source.Select((i,n)=>frameMaps[n].Keys.Where(k=>k>=i.StartFrame&&k<=i.EndFrame).ToHashSet()).ToArray();
        foreach(int candidate in order.Skip(1))
        {
            var a=source[candidate];bool duplicate=false;
            foreach(int previous in keep)
            {
                var b=source[previous];int intersection=unchecked(Math.Min(a.EndFrame,b.EndFrame)-Math.Max(a.StartFrame,b.StartFrame));
                int union=unchecked(Math.Max(a.EndFrame,b.EndFrame)-Math.Min(a.StartFrame,b.StartFrame));
                float temporal=(float)intersection/union;if((double).6f-temporal>.000001)continue;
                var common=rangeFrames[candidate].Intersect(rangeFrames[previous]).ToArray();if(common.Length==0)continue;
                float count=0;
                foreach(int frame in common)
                {
                    var x=frameMaps[candidate][frame].Box;var y=frameMaps[previous][frame].Box;
                    float overlap=MobilePanoMainGeometry.Overlap(new(0,0,x.X*width,x.Y*height,x.Width*width,x.Height*height),new(0,0,y.X*width,y.Y*height,y.Width*width,y.Height*height),width,height);
                    if(.5-(double)overlap<=.000001)count+=1f;
                }
                if((double).6f-(float)(count/common.Length)<=.000001){duplicate=true;break;}
            }
            if(!duplicate)keep.Add(candidate);
        }
        return Array.AsReadOnly(keep.Order().Select(i=>source[i]).ToArray());
    }
}
