using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>GenDisplayFilterOutput3654098 for the observed Highlight2 useApei=false
/// route. ProcessAPEI clears/creates its two categories before returning on empty
/// APEI inputs. This is a display-category projection, not GenProjectShots.</summary>
public static class MobilePanoFilterDisplay
{
    public static IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> WithoutApei(MobilePanoFilterShotCoreResult core,string activity,bool onChest)
    {
        foreach(string key in new[]{"apei_focus","apei_landscape"})
            if(core.Primary.TryGetValue(key,out var values)&&values.Count>0||core.Secondary.TryGetValue(key,out values)&&values.Count>0)
                throw new InvalidDataException("This display route requires useApei=false and empty APEI sources.");
        return Generate(core,activity,onChest,new Dictionary<int,MobilePanoExtractedApeiShot>());
    }
    /// <summary>Original GenDisplayFilterOutput, including primary APEI category
    /// projection and low-score gating. The explicit registry preserves native
    /// APEI-only flags without guessing them from category or priority.</summary>
    public static IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Generate(MobilePanoFilterShotCoreResult core,string activity,bool onChest,
        IReadOnlyDictionary<int,MobilePanoExtractedApeiShot> rawApeiShots)
    {
        ArgumentNullException.ThrowIfNull(rawApeiShots);
        var result=new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>(StringComparer.Ordinal);
        var focus=core.Primary.TryGetValue("apei_focus",out var candidates)?candidates:Array.Empty<MobilePanoFilterShot>();
        bool Eligible(MobilePanoFilterShot shot)
        {
            if(!rawApeiShots.TryGetValue(shot.Id,out var raw)||!ReferenceEquals(raw.Shot,shot))
                throw new InvalidDataException("APEI display requires the original shared-shot flag registry.");
            return !raw.IsLowScore;
        }
        var eligible=focus.Where(Eligible).ToArray();
        foreach(string key in new[]{"animal","animal_interaction","baby_kid","baby_kid_interaction","doing_highlight","main_role_and_partners","landscape","special_building"})
        {
            var shots=core.Primary.TryGetValue(key,out var normal)?normal.ToList():new List<MobilePanoFilterShot>();
            // Native landscape concatenates ordinary and APEI-landscape first;
            // unlike Focus, APEI-landscape is not low-score gated here.
            if(key=="landscape"&&core.Primary.TryGetValue("apei_landscape",out var landscape))shots.AddRange(landscape);
            shots.AddRange(eligible.Where(s=>s.AssociatedCategory==key));result[key]=shots.AsReadOnly();
        }
        foreach(string key in new[]{"hero","forward_orient"})result[key]=Array.AsReadOnly(eligible.Where(s=>s.AssociatedCategory==key).ToArray());
        if(activity=="diving"&&!onChest)result.Remove("forward_orient");
        if(onChest&&result["forward_orient"].Count==0&&core.Secondary.TryGetValue("cutted_forward",out var cutted))
            result["forward_orient"]=Array.AsReadOnly(cutted.Where(s=>Math.Abs((double)(MobilePanoFilterShotCore.Duration(s.Proposal)-6f))<.1).ToArray());
        return new ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>>(result);
    }
}
