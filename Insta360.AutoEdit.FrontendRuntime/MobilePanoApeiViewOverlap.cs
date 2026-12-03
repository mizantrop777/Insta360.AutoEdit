using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public readonly record struct MobilePanoApeiViewOverlapResult(float Seconds,float Coverage,float Similarity);
/// <summary>Original FilterRes::GetSFovIou0x365dee0. Three-float ABI, exclusive
/// overlap endpoints for time, inclusive dense views for all-pairs similarity.</summary>
public static class MobilePanoApeiViewOverlap
{
    /// <summary>Original FilterRes::GetIouStatus0x365dba8: values are symmetric;
    /// ordinary sentinel ID -1 is skipped, and every APEI row is reset on entry.</summary>
    public static IReadOnlyDictionary<int, Dictionary<int, MobilePanoApeiViewOverlapResult>> BuildStatusMap(
        IReadOnlyList<MobilePanoFilterShot> apei, IReadOnlyList<MobilePanoFilterShot> ordinary)
    {
        var result = new Dictionary<int, Dictionary<int, MobilePanoApeiViewOverlapResult>>();
        foreach (var left in apei)
        {
            result[left.Id] = new();
            foreach (var right in ordinary)
            {
                if (right.Id == -1) continue;
                if (!result.TryGetValue(right.Id, out var reverse))
                    result[right.Id] = reverse = new();
                var overlap = Compare(left, right);
                result[left.Id][right.Id] = overlap;
                reverse[left.Id] = overlap;
            }
        }
        return result;
    }

    public static MobilePanoApeiViewOverlapResult Compare(MobilePanoFilterShot apei,MobilePanoFilterShot ordinary)
    {
        var a=apei.Proposal;var b=ordinary.Proposal;
        if(a.Positions.Count==0||b.Positions.Count==0)return new(-1,-1,-1);
        int first=Math.Max(a.Positions[0].FrameIndex,b.Positions[0].FrameIndex),last=Math.Min(a.Positions[^1].FrameIndex,b.Positions[^1].FrameIndex);
        float seconds=(float)unchecked(last-first)/b.FramesPerSecond;
        if(seconds<0||Math.Abs((double)seconds)<.000001)return new(-1,-1,-1);
        float coverage=MathF.Max(seconds/MobilePanoFilterShotCore.Duration(a),seconds/MobilePanoFilterShotCore.Duration(b));
        var builder=new MobilePanoTargetViewBuilder(b.SourceWidth,b.SourceHeight,b.FramesPerSecond,ordinary.Activity,ordinary.Category);
        var left=new List<MobilePanoTargetRenderView>();var right=new List<MobilePanoTargetRenderView>();
        MobilePanoMainPosition At(MobilePanoMainProposal source,int frame)
        {
            int index=unchecked(frame-source.Positions[0].FrameIndex);
            if(index<0||index>=source.Positions.Count||source.Positions[index].FrameIndex!=frame)
                throw new InvalidDataException("SFov matching requires the original dense proposal timeline.");
            return source.Positions[index];
        }
        for(int frame=first;frame<=last;frame++)
        {
            var stored=At(a,frame).StoredRenderView??throw new InvalidDataException("APEI matching requires stored render views.");
            if(stored.FloatFields1To7.Count!=7)throw new InvalidDataException("Stored PanoRenderView requires seven float slots.");
            var f=stored.FloatFields1To7;left.Add(new(stored.Int32Field0,f[0],f[1],f[2],f[3],f[4],f[5],f[6]));
            var normal=At(b,frame);var box=normal.Box;
            right.Add(builder.Build(normal.FrameIndex,box.X,box.Y,box.Width,box.Height,normal.AuxiliaryScore,true));
        }
        return new(seconds,coverage,MobilePanoViewSimilarity.Mean(left,right,.5f));
    }
}
