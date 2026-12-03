namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original full prepared Person ModuleRun's HandleCamholder0x3b7ebd0
/// and HandelRider0x3b7f108. Merges labels/scores, retaining base rectangles;
/// unmatched Camholder/Rider observations are appended in native order.</summary>
public static class MobilePanoMainPersonHandling
{
    private static MobilePanoMainClassification? Label(MobilePanoMainDetection d,string label)=>d.Classifications.FirstOrDefault(c=>c.ClassName==label);
    private static MobilePanoMainDetection Add(MobilePanoMainDetection d,string name,float score)=>
        d with { Classifications=d.Classifications.Append(new(name,score)).ToArray(),Weights=d.Weights.Clone() };
    public static IReadOnlyList<MobilePanoMainDetection> Apply(IReadOnlyList<MobilePanoMainDetection> input)=>HandleRider(HandleCamholder(input));
    public static IReadOnlyList<MobilePanoMainDetection> HandleCamholder(IReadOnlyList<MobilePanoMainDetection> input)
    {
        var result=new List<MobilePanoMainDetection>();
        MobilePanoMainDetection? best=null;float score=-1f;
        foreach (var detection in input)
        {
            var label=Label(detection,"Camholder");
            if (label is null) result.Add(detection);
            else if (label.Score>score) { score=label.Score;best=detection; }
        }
        if (best is null) return result;
        int match=-1;float overlap=0;
        for (int i=0;i<result.Count;i++)
        {
            float candidate=MobilePanoMainGeometry.Overlap(best.Candidate,result[i].Candidate,1280,640);
            // Original promotes the float IoU for the double0.3 comparison.
            if ((double)candidate>.3d && candidate>overlap) { match=i;overlap=candidate; }
        }
        if (match<0) result.Add(best);
        else result[match]=Add(result[match],"Camholder",score);
        return result;
    }
    public static IReadOnlyList<MobilePanoMainDetection> HandleRider(IReadOnlyList<MobilePanoMainDetection> input)
    {
        var riders=input.Where(d=>Label(d,"Rider") is not null).ToArray();
        var result=input.Where(d=>Label(d,"Rider") is null).ToList();
        int[] matches=new int[riders.Length];float[] bestScores=new float[result.Count];
        for (int r=0;r<riders.Length;r++)
        {
            int match=-1;float overlap=.2f;
            for (int i=0;i<result.Count;i++)
            {
                float candidate=MobilePanoMainGeometry.Overlap(riders[r].Candidate,result[i].Candidate,1280,640);
                if (candidate>overlap) { match=i;overlap=candidate; }
            }
            matches[r]=match;
            if (match>=0) bestScores[match]=Math.Max(bestScores[match],Label(riders[r],"Rider")!.Score);
        }
        for (int r=0;r<riders.Length;r++)
        {
            int match=matches[r];
            if (match<0) result.Add(riders[r]);
            else if (Label(result[match],"Rider") is null) result[match]=Add(result[match],"Rider",bestScores[match]);
        }
        return result;
    }
}
