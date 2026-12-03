namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterInitialPostprocessResult(
    IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> Categories,MobilePanoFilterHeroForwardResult Generated,string Activity,
    MobilePanoFilterShotCoreResult ShotCore,IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Display,IReadOnlyList<MobilePanoFilterShot> ProjectShots)
{
    // Transient native extraction registry for subsequent live montage stages.
    internal MobilePanoApeiSegmentExtractionResult? ApeiExtraction {get;init;}
    // FilterController::Run0x47fb9d4 reads Proposal(-5).GetOnChest into FilterRes+288.
    public bool OnChest=>Categories.TryGetValue("scene",out var scene)&&scene.Count>0&&scene[0].Proposal.OnChest;
}
/// <summary>Actual first ordered postprocess stages, through Proposal2Shot construction/display projection:
/// PosDedup -> MainRole -> Hero/Forward -> MainRole2 -> GeneralDedup -> Scene -> Other -> MainRole3 -> Interaction -> shot construction and display.
/// Includes empty-APEI project selection with original on-chest normalization.</summary>
public static class MobilePanoFilterInitialPostprocess
{
    public static MobilePanoFilterInitialPostprocessResult Run(IReadOnlyList<MobilePanoFilterProposalInfo> input,
        MobilePanoFilterCategoryRunResult categories,IReadOnlyList<MobilePanoBottomPoint> bottoms,
        IProgress<string>? progress=null,CancellationToken cancellationToken=default,IReadOnlyList<MobilePanoApeiSegmentInput>? apeiInputs=null)
    {
        // FilterController::Run snapshots undedup_total_filter_output immediately
        // after the category loop, before PosDedup and subsequent role filters.
        var undeduplicated=categories.Categories.ToDictionary(p=>p.Key,p=>p.Value,StringComparer.Ordinal);
        var result=categories.Categories.ToDictionary(p=>p.Key,p=>p.Value,StringComparer.Ordinal);
        progress?.Report("Устранение повторов ярких моментов");
        foreach(string name in MobilePanoFilterGroups.Get("pos_dedup_name_list"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if(result.TryGetValue(name,out var values))result[name]=MobilePanoFilterPosDedup.Apply(values);
        }
        progress?.Report("Уточнение основной роли");
        result["main_role_and_partners"]=MobilePanoFilterPostRoles.MainRole(result["main_role_and_partners"],categories.MainRole.PublicHolderIds);
        progress?.Report("Траектории главного персонажа и направления движения");
        var generated=MobilePanoFilterHeroForward.Generate(input,bottoms,cancellationToken);
        result["hero"]=generated.Hero;result["forward_orient"]=generated.Forward;result["cutted_forward"]=generated.CuttedForward;
        progress?.Report("Сверка основной роли с траекторией Hero");
        result["main_role_and_partners"]=MobilePanoFilterPostRoles.RemoveHero(result["main_role_and_partners"],generated.Hero);
        progress?.Report("Отбор похожих фрагментов по категориям");
        cancellationToken.ThrowIfCancellationRequested();
        var deduplicated=MobilePanoFilterGeneralDedup.Run(result,input[0].TotalFrameCount,input[0].Proposal.FramesPerSecond,cancellationToken);
        result=deduplicated.ToDictionary(p=>p.Key,p=>p.Value,StringComparer.Ordinal);
        progress?.Report("Уточнение сцены и взаимодействий");
        string activity=MobilePanoFilterScenePostprocess.Run(categories.MainRole.PublicActivity,result);
        result["other"]=MobilePanoFilterPostRoles.RemoveHero(result["other"],result["hero"]);
        result["main_role_and_partners"]=MobilePanoFilterPostRoles.MainRole3(result["main_role_and_partners"],result["doing_highlight"]);
        var interaction=MobilePanoFilterInteractionPostprocess.Apply(result["animal"],result["baby_kid"],result["main_role_and_partners"],result["animal_interaction"],result["baby_kid_interaction"]);
        result["animal"]=interaction.Animal;result["baby_kid"]=interaction.BabyKid;result["main_role_and_partners"]=interaction.MainRole;
        cancellationToken.ThrowIfCancellationRequested();
        progress?.Report("Подготовка монтажных фрагментов");
        if(activity.Length==0)activity="travel";
        var scene=input.Single(i=>i.Proposal.Id==-5);
        result["scene"]=Array.AsReadOnly(new[]{scene});
        var shotCore=MobilePanoFilterShotCore.Build(result,undeduplicated,activity,scene.Proposal.FramesPerSecond,scene.TotalFrameCount,cancellationToken);
        var completed=MobilePanoFilterShotPostprocess.Complete(shotCore,activity,scene.Proposal.FramesPerSecond,scene.TotalFrameCount,scene.Proposal.OnChest,apeiInputs??Array.Empty<MobilePanoApeiSegmentInput>(),cancellationToken);
        shotCore=completed.Core;var display=completed.Display;var projectShots=completed.ProjectShots;
        progress?.Report("Выбор фрагментов проекта");
        return new(new System.Collections.ObjectModel.ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>>(result),generated,activity,shotCore,display,projectShots){ApeiExtraction=completed.ApeiExtraction};
    }
}
