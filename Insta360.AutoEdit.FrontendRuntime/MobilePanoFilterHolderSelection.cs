namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FindCamHolderPpsId47df5bc. First collects sole large
/// person/kids observations, then checks raw camholder labels independently
/// of decay pruning. Returns membership; native unordered-set iteration is
/// not a ranking.</summary>
public static class MobilePanoFilterHolderSelection
{
    private static bool Eligible(MobilePanoMainProposal p)=>p.Id>=0&&p.Positions.Count>=2
        &&(float)unchecked(p.Positions[^1].FrameIndex-p.Positions[0].FrameIndex)/p.FramesPerSecond>=2f;
    private static bool RawCamholder(string value)
    {
        var chars=value.ToCharArray();for(int i=0;i<chars.Length;i++)if(chars[i]>='A'&&chars[i]<='Z')chars[i]=(char)(chars[i]+32);
        return new string(chars).Contains("camholder",StringComparison.Ordinal);
    }
    public static IReadOnlySet<int> Select(IReadOnlyList<MobilePanoMainProposal> proposals,
        IReadOnlyDictionary<int,IReadOnlyList<MobilePanoFilterPosItem>> frames,float camholderThreshold)
    {
        var eligible=new Dictionary<int,MobilePanoMainProposal>();foreach(var p in proposals)if(Eligible(p))eligible[p.Id]=p;
        var soleFrames=new Dictionary<int,HashSet<int>>();
        foreach(var entry in frames)
        {
            var candidates=entry.Value.Where(p=>p.Position.Box.Width*p.Position.Box.Height-(double).01f>0.000001
                &&MobilePanoFilterBasicCategories.TravelPartners(MobilePanoFilterClassNames.Parse(p.Position))).ToArray();
            if(candidates.Length!=1)continue;
            int id=candidates[0].ProposalId;
            if(!soleFrames.TryGetValue(id,out var indices))soleFrames.Add(id,indices=[]);
            indices.Add(entry.Key);
        }
        var result=new HashSet<int>();
        foreach(var pair in soleFrames)
        {
            var p=eligible[pair.Key];var indices=p.Positions.Select(v=>v.FrameIndex).ToArray();
            var flags=indices.Select(i=>pair.Value.Contains(i)?1:0).ToArray();
            float fraction=flags.Length==0?0:(float)flags.Sum()/flags.Length;
            if((double)MobilePanoFilterPositiveDuration.Calculate(indices,p.FramesPerSecond,flags)-5.0>0.000001
                &&(double)fraction-(double).1f>0.000001)result.Add(pair.Key);
        }
        foreach(var p in proposals)
        {
            if(!Eligible(p)||result.Contains(p.Id))continue;
            int count=p.Positions.Count(v=>RawCamholder(v.DisplayName));
            double fraction=(float)count/p.Positions.Count;
            int first=p.Positions.Min(v=>v.FrameIndex),last=p.Positions.Max(v=>v.FrameIndex);
            if(fraction-camholderThreshold>0.000001
                ||(double)((float)unchecked(last-first)/p.FramesPerSecond)-5.0>0.000001
                  &&fraction-(double).3f>0.000001)result.Add(p.Id);
        }
        return result;
    }
}
