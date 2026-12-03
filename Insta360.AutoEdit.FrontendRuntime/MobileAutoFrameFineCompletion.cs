namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FineShots continuation after the selection prefix:
/// story, accelerated Forward, static-source limit and deferred Hero recovery.</summary>
public static class MobileAutoFrameFineCompletion
{
    private static bool Overlap(MobilePanoFilterShot a,MobilePanoFilterShot b)
    {
        if(a.Proposal.Positions.Count==0||b.Proposal.Positions.Count==0)return false;
        return Math.Max(a.Proposal.Positions[0].FrameIndex,b.Proposal.Positions[0].FrameIndex)<Math.Min(a.Proposal.Positions[^1].FrameIndex,b.Proposal.Positions[^1].FrameIndex);
    }
    public static IReadOnlyList<MobilePanoFilterShot> Complete(MobileAutoFrameFineCoreResult core,MobilePanoFilterShotCoreResult raw,
        IReadOnlyDictionary<int,MobilePanoFilterShot> rawShots,IReadOnlyDictionary<int,MobilePanoMainProposal> rawProposals,string activity,
        bool firstCut,bool keepStatic=false,bool fixedChoices=false,Func<uint>? entropy=null,Action<string>? stage=null,CancellationToken cancellationToken=default,bool onChest=false)
    {
        cancellationToken.ThrowIfCancellationRequested();stage?.Invoke("Подготовка начала и конца фильма");
        var inserted=MobileAutoFrameFineStory.Insert(core.Shots,raw,firstCut,activity);
        var expanded=MobileAutoFrameFineStory.Expand(inserted,rawShots,fixedChoices,entropy);
        cancellationToken.ThrowIfCancellationRequested();stage?.Invoke("Подготовка ускоренных фрагментов");
        var scene=MobileAutoFrameFineSceneConfiguration.CreateDefault(activity);
        IReadOnlyList<MobilePanoFilterShot> shots=scene.InsertsForwardFragments
            ?MobileAutoFrameFineSpeedup.Insert(expanded,raw,rawProposals,firstCut,activity,fixedChoices,entropy,onChest):expanded;
        if(activity=="riding"&&keepStatic)
        {
            var limited=shots.Where(s=>s.ShotType is >=1 and <=3).ToList();
            foreach(var shot in shots.Where(s=>s.ShotType is not(>=1 and <=3)&&!s.IsStatic)){if(limited.Count>=5)break;limited.Add(shot);}
            foreach(var shot in shots.Where(s=>s.ShotType is not(>=1 and <=3)&&s.IsStatic)){if(limited.Count>=5)break;limited.Add(shot);}
            shots=MobilePanoFilterProjectSort.Time(limited);
        }
        cancellationToken.ThrowIfCancellationRequested();stage?.Invoke("Завершение последовательности фильма");
        float duration=0;foreach(var shot in shots)duration+=MobilePanoFilterShotCore.Duration(shot.Proposal)/shot.Proposal.RenderSpeed;
        if(30f-duration<=.000001||(activity=="riding"&&keepStatic))return shots;
        var recovered=new List<MobilePanoFilterShot>();
        foreach(var hero in core.DeferredHero)
        {
            if(shots.Any(s=>Overlap(hero,s)))continue;
            recovered.Add(hero with{Proposal=hero.Proposal.Copy()});duration+=MobilePanoFilterShotCore.Duration(hero.Proposal)/hero.Proposal.RenderSpeed;
            if(duration-30f>.000001)break;
        }
        return MobilePanoFilterProjectSort.Time(shots.Concat(recovered).ToArray());
    }
}
