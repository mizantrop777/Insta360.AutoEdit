namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFineCoreResult(IReadOnlyList<MobilePanoFilterShot> Shots,IReadOnlyList<MobilePanoFilterShot> DeferredHero,float MaximumSeconds);
/// <summary>Original ordinary/APEI and on-chest FineShots selection through the
/// opening Forward removal, before story insertion/expansion and speedup.</summary>
public static class MobileAutoFrameFineCore
{
    private static bool Overlap(MobilePanoFilterShot a,MobilePanoFilterShot b)=>Math.Max(a.Proposal.Positions[0].FrameIndex,b.Proposal.Positions[0].FrameIndex)<Math.Min(a.Proposal.Positions[^1].FrameIndex,b.Proposal.Positions[^1].FrameIndex);
    public static MobileAutoFrameFineCoreResult Select(MobileAutoFrameFineCandidates prepared,string activity,bool firstCut,
        bool fixedChoices=false,Func<uint>? entropy=null,CancellationToken cancellationToken=default,bool onChest=false,bool hasSourcePrimaryApei=false)
    {
        // Plan reads the source APEI header before CutMarginShots/Detach/Shift.
        // The prepared pool may be empty after those operations.
        var scene=MobileAutoFrameFineSceneConfiguration.CreateDefault(activity,hasSourcePrimaryApei);
        var combined=MobileAutoFrameFineSelection.Select(prepared.Pools);
        if(onChest)
        {
            // Original on-chest path bypasses focus/ordinary deduplication and
            // admission quotas, and consumes exactly three pool shuffles.
            var apeiOrder=MobileAutoFrameFineShuffle.Indices(combined.PrimaryApei.Count,fixedChoices,entropy);
            var primaryOrder=MobileAutoFrameFineShuffle.Indices(combined.Primary.Count,fixedChoices,entropy);
            var detachedOrder=MobileAutoFrameFineShuffle.Indices(prepared.Forward.Count,fixedChoices,entropy);
            var selected=new List<MobilePanoFilterShot>();float total=0;
            void Pick(IReadOnlyList<MobilePanoFilterShot> pool,IReadOnlyList<int> order)
            {
                foreach(int index in order)
                {
                    cancellationToken.ThrowIfCancellationRequested();var shot=pool[index];float duration=MobilePanoFilterShotCore.Duration(shot.Proposal);
                    if((float)(total+duration)-scene.MaximumSeconds>.000001)break;
                    selected.Add(shot with{Proposal=shot.Proposal.Copy()});total+=duration;
                }
            }
            Pick(combined.PrimaryApei,apeiOrder);Pick(combined.Primary,primaryOrder);Pick(prepared.Forward,detachedOrder);
            return new(MobilePanoFilterProjectSort.Time(selected),Array.Empty<MobilePanoFilterShot>(),scene.MaximumSeconds);
        }
        var focus=combined.Primary.Where(s=>scene.FocusCategories.Contains(s.Category)&&!scene.FocusDeduplicationBypassCategories.Contains(s.Category)).ToArray();
        var bypass=combined.Primary.Where(s=>scene.FocusDeduplicationBypassCategories.Contains(s.Category)).ToArray();
        var ordinary=combined.Primary.Where(s=>!scene.FocusCategories.Contains(s.Category)).ToArray();
        var ordinaryDedup=MobileAutoFrameFineDeduplicator.Run(ordinary,scene.OrdinaryDeduplicationThreshold);
        var focusDedup=MobileAutoFrameFineDeduplicator.Run(focus,scene.FocusDeduplicationThreshold);
        var focusSelected=MobilePanoFilterProjectSort.Time(focusDedup.Selected.Concat(bypass).ToArray());
        // Original consumes four independent shuffles in this order, even for
        // empty pools. The focus/APEI paired pass later uses ordinal positions.
        _=MobileAutoFrameFineShuffle.Indices(combined.PrimaryApei.Count,fixedChoices,entropy);
        var forwardOrder=MobileAutoFrameFineShuffle.Indices(prepared.Forward.Count,fixedChoices,entropy);
        _=MobileAutoFrameFineShuffle.Indices(focusSelected.Count,fixedChoices,entropy);
        var ordinaryOrder=MobileAutoFrameFineShuffle.Indices(ordinaryDedup.Selected.Count,fixedChoices,entropy);
        var admission=new MobileAutoFrameFineAdmission(scene);var output=new List<MobilePanoFilterShot>();float duration=0;float maximum=scene.MaximumSeconds;
        void Add(MobilePanoFilterShot shot){output.Add(shot with{Proposal=shot.Proposal.Copy()});duration+=MobilePanoFilterShotCore.Duration(shot.Proposal);}
        bool Exceeds(MobilePanoFilterShot shot)=>(float)(duration+MobilePanoFilterShotCore.Duration(shot.Proposal))-maximum>.000001;
        for(int index=0;index<Math.Max(combined.PrimaryApei.Count,focusSelected.Count);index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if(index<combined.PrimaryApei.Count)
            {
                var shot=combined.PrimaryApei[index];if(Exceeds(shot))break;if(admission.Check(shot))Add(shot);
            }
            if(index<focusSelected.Count)
            {
                var shot=focusSelected[index];if(Exceeds(shot))break;if(admission.Check(shot))Add(shot);
            }
        }
        foreach(int index in ordinaryOrder)
        {cancellationToken.ThrowIfCancellationRequested();var shot=ordinaryDedup.Selected[index];if(Exceeds(shot))break;if(admission.Check(shot))Add(shot);}
        var forward=new List<MobilePanoFilterShot>();
        foreach(int index in forwardOrder)
        {
            var shot=prepared.Forward[index];if(Exceeds(shot))break;
            if(output.Any(existing=>Overlap(shot,existing)))continue;
            if(admission.Check(shot))forward.Add(shot);
        }
        foreach(var shot in forward)Add(shot);
        if(firstCut&&(float)(scene.MinimumSeconds-duration)>.000001)
        {
            foreach(var shot in MobileAutoFrameFineDeduplicator.PickAlternatives(focus,focusDedup,scene.MinimumSeconds-duration))if(admission.Check(shot))Add(shot);
            if((float)(scene.MinimumSeconds-duration)>.000001)foreach(var shot in MobileAutoFrameFineDeduplicator.PickAlternatives(ordinary,ordinaryDedup,scene.MinimumSeconds-duration))if(admission.Check(shot))Add(shot);
        }
        var ordered=MobilePanoFilterProjectSort.Time(output);
        if(ordered.Count>1&&ordered[0].Category=="cutted_forward")ordered=Array.AsReadOnly(ordered.Skip(1).ToArray());
        return new(ordered,admission.Deferred,maximum);
    }
}
