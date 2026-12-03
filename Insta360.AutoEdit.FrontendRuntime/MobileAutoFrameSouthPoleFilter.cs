namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original riding RemoveSouthPoleHero: unstable Hero tracks near
/// the lower pole are removed; constant low camera paths remain valid.</summary>
public static class MobileAutoFrameSouthPoleFilter
{
    private static float Variance(float[] values)
    {
        if(values.Length==0)return 0;
        double sum=0;foreach(float value in values)sum+=value;
        double mean=sum/values.Length,variance=0;int vectorEnd=values.Length/8*8;
        for(int i=0;i<vectorEnd;i++){double difference=values[i]-mean;variance+=difference*difference;}
        for(int i=vectorEnd;i<values.Length;i++){double difference=values[i]-mean;variance=Math.FusedMultiplyAdd(difference,difference,variance);}
        return (float)(variance/values.Length);
    }
    public static IReadOnlyList<MobilePanoFilterShot> Remove(IReadOnlyList<MobilePanoFilterShot> shots)
    {
        var output=new List<MobilePanoFilterShot>();
        foreach(var shot in shots)
        {
            if(shot.Category!="hero"){output.Add(shot with{Proposal=shot.Proposal.Copy()});continue;}
            var p=shot.Proposal;
            var centers=p.Positions.Select(v=>(float)Math.FusedMultiplyAdd(v.Box.Height,.5,v.Box.Y)/p.SourceHeight).ToArray();
            int south=centers.Count(v=>v>.75f||Math.Abs((double)(v-.75f))<.000001);
            if((float)south/centers.Length<=.2f||Variance(centers)<=.01f)output.Add(shot with{Proposal=p.Copy()});
        }
        return output.AsReadOnly();
    }
}
