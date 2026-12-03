using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterCategorySettings(MobilePanoFilterMainRoleSettings MainRole,float BabyProximity,
    float HighlightThreshold,float BuildingFraction,float BuildingDuration)
{
    // Original ordered-filter constructors; independently captured native controls.
    public static MobilePanoFilterCategorySettings Original { get; }=new(new(.5f,.25f,.3f,.5f,.1f,20f,.4f),.1f,5f,.5f,2f);
}
public sealed record MobilePanoFilterCategoryRunResult(
    IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> Categories,
    MobilePanoFilterMainRoleRunResult MainRole,
    IReadOnlyDictionary<int,IReadOnlyList<(int Start,int End)>> Highlights,
    IReadOnlyDictionary<int,IReadOnlyList<(int Start,int End)>> ImuHighlights);
/// <summary>The16 ordered category lifecycles before FilterController postprocess.
/// Inputs retain the current JNI's map order; this stage does not produce shots.
/// Previously selected IDs accumulate after each category, never per proposal.</summary>
public static class MobilePanoFilterCategoryLoop
{
    public static IReadOnlyList<string> Order { get; }=Array.AsReadOnly(new[]{"main_role_and_partners","baby_kid","baby_kid_interaction","animal","animal_interaction","doing_highlight","highlight","riding_partners","sport_partners","diving_partners","skiing_partners","travel_partners","special_building","landscape","imu_highlight","other"});
    public static MobilePanoFilterCategoryRunResult Run(IReadOnlyList<MobilePanoFilterProposalInfo> input,
        IReadOnlyList<string> globalScenes,MobilePanoMainProposal? forward,MobilePanoFilterCategorySettings settings,
        Action<string,int,int>? progress=null,CancellationToken cancellationToken=default)
    {
        var proposals=input.Select(i=>i.Proposal).ToArray();var frames=MobilePanoFilterFrameIndex.Build(proposals);
        var main=MobilePanoFilterMainRoleLoop.Run(proposals,globalScenes,frames,settings.MainRole,cancellationToken);
        var eligible=input.Where(i=>i.Proposal.Id>=0&&i.Proposal.Positions.Count>=2
            &&(float)unchecked(i.Proposal.Positions[^1].FrameIndex-i.Proposal.Positions[0].FrameIndex)/i.Proposal.FramesPerSecond>=2f).ToArray();
        var categories=new Dictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>>(StringComparer.Ordinal);
        var selected=new HashSet<int>();var highlights=new Dictionary<int,IReadOnlyList<(int Start,int End)>>();
        var imu=new Dictionary<int,IReadOnlyList<(int Start,int End)>>();
        IReadOnlyList<(int Start,int End)> forwardRanges=Array.Empty<(int,int)>();
        foreach(string category in Order)
        {
            var output=new List<MobilePanoFilterProposalInfo>();int completed=0;
            foreach(var info in eligible)
            {
                cancellationToken.ThrowIfCancellationRequested();var p=info.Proposal;bool member=main.AcceptedIds.Contains(p.Id),holder=main.AcceptedHolderIds.Contains(p.Id);
                var positions=p.Positions;var indexes=positions.Select(v=>v.FrameIndex).ToArray();int fps=p.FramesPerSecond;
                bool accept=false;
                int[] Flags(Func<MobilePanoMainPosition,bool> predicate)=>positions.Select(v=>predicate(v)?1:0).ToArray();
                switch(category)
                {
                    case "main_role_and_partners":accept=member;break;
                    case "baby_kid":
                    {
                        var observations=positions.Select(v=>MobilePanoFilterBabyKidPosition.Process(new(p.Id,v),frames[v.FrameIndex],p.SourceWidth,p.SourceHeight,main.AcceptedIds,settings.BabyProximity)).ToArray();
                        accept=MobilePanoFilterBasicResults.BabyKid(indexes,fps,observations.Select(v=>v.Kid?1:0).ToArray(),observations.Select(v=>v.NearMainRole?1:0).ToArray(),observations.Where(v=>v.NoOtherKid.HasValue).Select(v=>v.NoOtherKid!.Value?1:0).ToArray());break;
                    }
                    case "baby_kid_interaction":accept=MobilePanoFilterInteractions.Result(indexes,fps,Flags(v=>MobilePanoFilterInteractions.BabyKidPosition(v,member)),2f,.5f,.3f);break;
                    case "animal":accept=MobilePanoFilterBasicResults.Animal(indexes,fps,Flags(v=>MobilePanoFilterBasicCategories.Animal(MobilePanoFilterClassNames.Parse(v),main.PublicActivity,member)));break;
                    case "animal_interaction":accept=MobilePanoFilterInteractions.Result(indexes,fps,Flags(MobilePanoFilterInteractions.AnimalPosition),2f,.5f,.2f);break;
                    case "doing_highlight":
                    {
                        forwardRanges=MobilePanoFilterDoingHighlight.ForwardIntervals(forwardRanges,forward);
                        var result=MobilePanoFilterDoingHighlight.Result(p,member,main.PublicHolderIds.Contains(p.Id),main.PublicActivity,forwardRanges,settings.HighlightThreshold);
                        output.AddRange(MobilePanoFilterRangeCopies.ForIntervals(info,result.Doing));
                        if(result.Highlight.Count>0)highlights[p.Id]=result.Highlight;
                        if(result.Imu.Count>0)imu[p.Id]=result.Imu;break;
                    }
                    case "highlight":if(highlights.TryGetValue(p.Id,out var h))output.AddRange(MobilePanoFilterRangeCopies.ForIntervals(info,h));break;
                    case "imu_highlight":if(imu.TryGetValue(p.Id,out var m))output.AddRange(MobilePanoFilterRangeCopies.ForIntervals(info,m));break;
                    case "riding_partners":accept=MobilePanoFilterRidingSportPartners.RidingResult(indexes,fps,positions.Select(v=>MobilePanoFilterRidingSportPartners.RidingPosition(v,member,holder)).Where(v=>v.HasValue).Select(v=>v!.Value?1:0).ToArray(),main.PublicActivity,member,holder);break;
                    case "sport_partners":accept=MobilePanoFilterRidingSportPartners.SportResult(indexes,fps,positions.Select(v=>MobilePanoFilterRidingSportPartners.SportPosition(v,member,holder)).Where(v=>v.HasValue).Select(v=>v!.Value?1:0).ToArray(),main.PublicActivity,member,holder);break;
                    case "diving_partners":accept=MobilePanoFilterBasicResults.DivingPartners(indexes,fps,Flags(v=>MobilePanoFilterBasicCategories.DivingPartners(MobilePanoFilterClassNames.Parse(v))),main.PublicActivity,holder);break;
                    case "skiing_partners":accept=MobilePanoFilterBasicResults.SkiingPartners(indexes,fps,Flags(v=>MobilePanoFilterBasicCategories.SkiingPartners(MobilePanoFilterClassNames.Parse(v))),main.PublicActivity,holder);break;
                    case "travel_partners":accept=MobilePanoFilterBasicResults.TravelPartners(indexes,fps,Flags(v=>MobilePanoFilterBasicCategories.TravelPartners(MobilePanoFilterClassNames.Parse(v))),main.PublicActivity,member,holder);break;
                    case "special_building":accept=MobilePanoFilterBasicResults.SpecialBuilding(p,Flags(v=>MobilePanoFilterBasicCategories.SpecialBuilding(MobilePanoFilterClassNames.Parse(v))),settings.BuildingFraction,settings.BuildingDuration);break;
                    case "landscape":accept=MobilePanoFilterBasicResults.Landscape(Flags(v=>MobilePanoFilterBasicCategories.Landscape(MobilePanoFilterClassNames.Parse(v))));break;
                    case "other":output.AddRange(MobilePanoFilterRangeCopies.Other(info,selected));break;
                    default:throw new InvalidOperationException("Unknown original Filter category: "+category);
                }
                if(accept)output.Add(info);progress?.Invoke(category,++completed,eligible.Length);
            }
            categories.Add(category,output.AsReadOnly());selected.UnionWith(output.Select(i=>i.Proposal.Id));
        }
        return new(new ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>>(categories),main,
            new ReadOnlyDictionary<int,IReadOnlyList<(int Start,int End)>>(highlights),new ReadOnlyDictionary<int,IReadOnlyList<(int Start,int End)>>(imu));
    }
}
