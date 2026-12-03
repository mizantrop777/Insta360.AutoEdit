namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameFinishedMontage(MobileAutoFrameTransitionPlan Plan,int FineShotCounter);
/// <summary>Editor Montage continuation after UniTrans: independent fine IDs,
/// one smoothing pass, source clip indices and source/merged-source selection.</summary>
public static class MobileAutoFrameMontageFinalization
{
    public static MobileAutoFrameFinishedMontage Complete(MobileAutoFrameTransitionPlan plan,IReadOnlyDictionary<int,MobilePanoFilterShot> rawShots,int initialCounter=-1,int smoothWindow=18,IReadOnlyList<string>? forwardSourceCategories=null,MobilePanoFilterShot? rawForward=null,CancellationToken cancellationToken=default)
    {
        int counter=initialCounter;var output=new List<MobileAutoFramePlannedTransition>();
        for(int index=0;index<plan.Shots.Count;index++)
        {
            cancellationToken.ThrowIfCancellationRequested();var original=plan.Shots[index];
            var shot=original.Shot with{FineShotId=unchecked(++counter),Proposal=original.Shot.Proposal.Copy()};
            MobilePanoProposalSmoothing.Smooth(shot.Proposal,smoothWindow,1);shot.Proposal.ClipIndex=index;shot.Pick();
            if(rawShots.TryGetValue(shot.Id,out var raw))raw.Pick();
            if(forwardSourceCategories is not null&&forwardSourceCategories.Contains(shot.Category,StringComparer.Ordinal))
            {
                if(rawForward is null)throw new InvalidDataException("Original forward source is missing from the raw category.");rawForward.Pick();
            }
            foreach(int id in shot.MergedFilterIds)if(rawShots.TryGetValue(id,out var merged))merged.Pick();
            output.Add(original with{Shot=shot});
        }
        return new(plan with{Shots=output.AsReadOnly()},counter);
    }
}
