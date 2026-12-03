namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiTrajectorySimilarityResult(MobileApeiSmoothTrack[] Tracks,double Similarity);

/// <summary>Whole CalTrajSimilarity4682104: sampling, wrapped copied yaw, diagonal
/// PanoBatchL1Similarity, NativeAuxiliary flags, and missing-primary fallback.</summary>
public static class MobileApeiTrajectorySimilarity
{
    public static MobileApeiTrajectorySimilarityResult Evaluate(IReadOnlyList<MobileApeiSmoothTrack> tracks,int step,double threshold)
    {
        ArgumentNullException.ThrowIfNull(tracks);ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step);
        if(tracks.Count==0)throw new ArgumentException("Native fallback requires a final track.",nameof(tracks));
        var result=tracks.Select(t=>new MobileApeiSmoothTrack(t.Id,t.Views.Select(Clone).ToArray())).ToList();
        var first=Sample(result,-1,step);var second=Sample(result,0,step);
        if(first.Length==0)
        {
            foreach(var t in result.Where(t=>t.Id==0))for(int i=0;i<t.Views.Length;i++)t.Views[i]=t.Views[i] with { NativeAuxiliary=1 };
            // ASM46824bc copies the final vector element, even when its id is not zero.
            result.Add(new(-1,result[^1].Views.Select(Clone).ToArray()));
            return new(result.ToArray(),1);
        }
        if(first.Length!=second.Length)throw new ArgumentException("Native comparison requires matching sampled primary and zero trajectories in its defined indexing domain.",nameof(tracks));
        var matrix=MobileApeiPanoSimilarity.CompareBatch(first,second,false,.5);var flags=new bool[first.Length];double count=0;
        for(int i=0;i<flags.Length;i++){flags[i]=matrix[i][i]-threshold>.000001;if(flags[i])count++;}
        foreach(var t in result.Where(t=>t.Id is -1 or 0))for(int i=0;i<t.Views.Length;i++)t.Views[i]=t.Views[i] with { NativeAuxiliary=flags[i/step]?1:0 };
        return new(result.ToArray(),count/flags.Length);
    }
    private static double[][] Sample(IReadOnlyList<MobileApeiSmoothTrack> tracks,int id,int step)
    {
        var result=new List<double[]>();
        foreach(var track in tracks.Where(t=>t.Id==id))for(int i=0;i<track.Views.Length;i+=step)
        {
            var value=(double[])track.Views[i].Sfovs.Clone();value[0]%=360;if(value[0]<0)value[0]+=360;result.Add(value);
        }
        return result.ToArray();
    }
    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view)=>view with
        { Sfovs=(double[])view.Sfovs.Clone(),AttributeIndices=(int[])view.AttributeIndices.Clone() };
}
