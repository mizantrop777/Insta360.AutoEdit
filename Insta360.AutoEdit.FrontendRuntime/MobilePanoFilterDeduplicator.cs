namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterDedupGroup(int Representative,IReadOnlyList<int> Members);
public sealed record MobilePanoFilterDedupResult(IReadOnlyList<MobilePanoFilterDedupGroup> Groups,IReadOnlyList<MobilePanoMainProposal> Selected);
/// <summary>Original Deduplicator4821cc4. This compares mean track histograms,
/// separately from the MAIN observer's image-to-HSV feature extraction.</summary>
public static class MobilePanoFilterDeduplicator
{
    public static float AverageScore(MobilePanoMainProposal p)
    {float sum=0;foreach(var v in p.Positions)sum+=v.Weight;return p.Positions.Count==0?0:sum/p.Positions.Count;}
    public static float[] MeanHistogram(MobilePanoMainProposal p,int missingDimension)
    {
        if(p.Positions.Count==0)return [];
        var values=p.Positions.Select(v=>v.Histogram.Count==0?new float[missingDimension]:v.Histogram.ToArray()).ToArray();
        int dimension=values[0].Length;if(values.Any(v=>v.Length!=dimension))throw new InvalidDataException("Inconsistent proposal histogram dimensions.");
        var output=new float[dimension];
        for(int column=0;column<dimension;column++)
        {
            float sum=0;foreach(var v in values)sum+=v[column];output[column]=sum/values.Length;
        }
        return output;
    }
    public static float Similarity(IReadOnlyList<float> a,IReadOnlyList<float> b)
    {
        if(a.Count==0||b.Count==0)return 0;
        if(a.Count!=b.Count)throw new InvalidDataException("Inconsistent dedup histogram dimensions.");
        double dot=0,squareA=0,squareB=0;
        for(int i=0;i<a.Count;i++){dot+=(float)(a[i]*b[i]);squareA+=(float)(a[i]*a[i]);squareB+=(float)(b[i]*b[i]);}
        float normA=(float)Math.Sqrt(squareA),normB=(float)Math.Sqrt(squareB);
        return Math.Abs((double)normA)>.000001&&Math.Abs((double)normB)>.000001?(float)dot/(normA*normB):0f;
    }
    public static MobilePanoFilterDedupResult Run(IReadOnlyList<MobilePanoMainProposal> proposals,int missingDimension,bool returnProposals)
    {
        var features=proposals.Select(p=>MeanHistogram(p,missingDimension)).ToArray();
        var order=Enumerable.Range(0,proposals.Count).OrderByDescending(i=>AverageScore(proposals[i])).ToArray();
        var used=new HashSet<int>();var groups=new List<MobilePanoFilterDedupGroup>();
        for(int i=0;i<order.Length;i++)
        {
            int representative=order[i];if(used.Contains(representative))continue;var members=new List<int>();
            foreach(int candidate in order.Skip(i+1))
            {
                if(used.Contains(candidate))continue;
                if(Similarity(features[representative],features[candidate])>=.6f){members.Add(candidate);used.Add(candidate);}
            }
            groups.Add(new(representative,Array.AsReadOnly(members.Order().ToArray())));
        }
        return new(groups.AsReadOnly(),returnProposals?Array.AsReadOnly(groups.Select(g=>proposals[g.Representative].Copy()).ToArray()):Array.Empty<MobilePanoMainProposal>());
    }
}
