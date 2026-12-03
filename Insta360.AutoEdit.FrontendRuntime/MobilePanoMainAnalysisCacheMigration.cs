namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Upgrade our v1 raw MAIN cache without replaying frame preparation,
/// model inference or tracking. Only the proven scene-stream defaults change;
/// object results and completed user montages remain untouched.</summary>
public static class MobilePanoMainAnalysisCacheMigration
{
    public const int CurrentSchemaVersion=2;
    public static MobilePanoMainAnalysisRunResult Upgrade(MobilePanoMainAnalysisRunResult cached)
    {
        if(cached.PipelineId!=MobilePanoMainAnalysisService.PipelineId || cached.SchemaVersion is <1 or >CurrentSchemaVersion)
            throw new InvalidDataException("Unsupported desktop MAIN cache revision.");
        if(cached.SchemaVersion==CurrentSchemaVersion)return cached;
        var results=cached.Results.Select(r=>r.Id!=-5?r:r with
        {
            Positions=Array.AsReadOnly(r.Positions.Select(p=>p.Weights.Count==6 && Enumerable.Range(0,6).All(k=>p.Weights.TryGetValue(k,out float v)&&v==0)
                ?p with{Weights=new System.Collections.ObjectModel.ReadOnlyDictionary<int,float>(new Dictionary<int,float>{{0,0},{1,1},{2,.5f},{3,.5f},{4,0},{5,0}})}:p).ToArray())
        }).ToArray();
        return cached with{SchemaVersion=CurrentSchemaVersion,Results=Array.AsReadOnly(results)};
    }
}
