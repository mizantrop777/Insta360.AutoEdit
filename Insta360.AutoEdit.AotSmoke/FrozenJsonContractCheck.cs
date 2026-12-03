using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MobileCompat.Templates;
using Newtonsoft.Json.Linq;

internal static class FrozenJsonContractCheck
{
    internal static int Run(string directory, string realCacheReport)
    {
        int count=0;
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"template-contracts.json"))).ArrayItems())
        {
            string name=row.Required("Contract").StringValue()!;
            var expected=StrictJson.Parse(row.Required("Json").StringValue()!);
            JToken emitted=name switch
            {
                "ApiRandomTemplateData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadApiRandomTemplateData(expected)),
                "ApiTemplateCategory" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadApiTemplateCategory(expected)),
                "ApiTemplateList" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadApiTemplateList(expected)),
                "MusicInfo" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicInfo(expected)),
                "MusicInfoResponse" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicInfoResponse(expected)),
                "MusicItemResult" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicItemResult(expected)),
                "MusicItemResultWrapper" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicItemResultWrapper(expected)),
                "MusicLibraryCategories" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicLibraryCategories(expected)),
                "MusicLibraryCategory" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicLibraryCategory(expected)),
                "MusicLibraryItems" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicLibraryItems(expected)),
                "MusicLibraryMediaUrl" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicLibraryMediaUrl(expected)),
                "MusicLibraryUrl" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadMusicLibraryUrl(expected)),
                "TemplateBgmData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateBgmData(expected)),
                "TemplateCategory" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateCategory(expected)),
                "TemplateEffectData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateEffectData(expected)),
                "TemplateEffectFontData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateEffectFontData(expected)),
                "TemplateEffectRuleData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateEffectRuleData(expected)),
                "TemplateItemData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateItemData(expected)),
                "TemplateLocalizedName" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateLocalizedName(expected)),
                "TemplateResourceData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateResourceData(expected)),
                "TemplateResourceItemData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateResourceItemData(expected)),
                "TemplateStartEndVideoData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateStartEndVideoData(expected)),
                "TemplateStickerData" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateStickerData(expected)),
                "TemplateTimeScale" => TemplateExplicitContracts.Write(TemplateExplicitContracts.ReadTemplateTimeScale(expected)),
                _ => throw new InvalidDataException("Unregistered frozen template contract: "+name)
            };
            if(!JToken.DeepEquals(expected,StrictJson.Parse(emitted.CompactJson())))throw new InvalidDataException("Frozen template mismatch: "+name);
            count++;
        }
        foreach(var row in StrictJson.Parse(File.ReadAllBytes(Path.Combine(directory,"analysis-contracts.json"))).ArrayItems())
        {
            string name=row.Required("Contract").StringValue()!,json=row.Required("Json").StringValue()!;
            var token=StrictJson.Parse(json);
            if(name is "MainIdentity" or "ForwardIdentity")
            {
                var inputs=token.Required("inputs").ArrayItems().Select(v=>new MobilePanoMainAnalysisInput(v.Required("FullPath").StringValue()!,v.Required("Length").Int64Value(),v.Required("LastWriteTimeUtcTicks").Int64Value())).ToArray();
                var c=token.Required("calibration");var calibration=new StitchCalibrationSelection((StitchCalibrationProfile)c.Required("Profile").Int32Value(),(StitchCalibrationSelectionSource)c.Required("Source").Int32Value());
                string actual;
                if(name=="MainIdentity")
                {
                    var models=token.Required("models").ArrayItems().Select(v=>new MobilePanoMainAnalysisArtifact(v.Required("FileName").StringValue()!,v.Required("Sha256").StringValue()!)).ToArray();
                    actual=AnalysisJsonContracts.MainIdentity(token.Required("PipelineId").StringValue()!,token.Required("preparationId").StringValue()!,inputs,models,calibration,row.Required("Execution").BooleanValue()?models:null);
                }
                else actual=AnalysisJsonContracts.ForwardIdentity(token.Required("PipelineId").StringValue()!,inputs,calibration,token.Required("cvSha").StringValue()!,token.Required("preparation").StringValue()!,token.Required("motion").StringValue()!);
                if(actual!=json)throw new InvalidDataException("Frozen identity bytes differ: "+name);
            }
            else
            {
                var emitted=ReadWriteAnalysis(name,token);
                if(!JToken.DeepEquals(token,StrictJson.Parse(emitted.CompactJson())))throw new InvalidDataException("Frozen analysis mismatch: "+name);
            }
            count++;
        }
        Console.WriteLine($"PASS native frozen JSON contracts: {count}");
        var report=StrictJson.Parse(File.ReadAllBytes(realCacheReport));
        foreach(var pair in new[]{("MobilePanoMainAnalysisRunResult","CachePath"),("MobilePanoForwardTrackResult","ForwardCache")})
        {
            string path=report.Required(pair.Item2).StringValue()!;
            var original=StrictJson.Parse(File.ReadAllBytes(path));
            if(!JToken.DeepEquals(original,StrictJson.Parse(ReadWriteAnalysis(pair.Item1,original).CompactJson())))throw new InvalidDataException("Actual cache differs: "+path);
            Console.WriteLine($"PASS native actual cache: {pair.Item1}, bytes={new FileInfo(path).Length}");
        }
        return 0;
    }
    private static JToken ReadWriteAnalysis(string name,JToken token)=>name switch
    {
        "MobilePanoMainAnalysisRunResult" => AnalysisJsonContracts.Write(AnalysisJsonContracts.ReadMobilePanoMainAnalysisRunResult(token)),
        "MobilePanoForwardTrackResult" => AnalysisJsonContracts.Write(AnalysisJsonContracts.ReadMobilePanoForwardTrackResult(token)),
        "MobilePanoForwardProposalResult" => AnalysisJsonContracts.Write(AnalysisJsonContracts.ReadMobilePanoForwardProposalResult(token)),
        "MobilePanoFilterPreparationResult" => AnalysisJsonContracts.Write(AnalysisJsonContracts.ReadMobilePanoFilterPreparationResult(token)),
        _=>throw new InvalidDataException("Unregistered frozen analysis contract: "+name)
    };
}
