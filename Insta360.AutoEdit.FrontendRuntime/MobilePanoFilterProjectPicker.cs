namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original PickShotsFromGroup3660f2c. Mutates shared group budgets,
/// inclusive per-frame coverage and proposal-ID set between ordered passes.
/// The repeat pass ignores used IDs and can exceed a zero group budget, but
/// maxcoverage exactly2 still rejects a candidate.</summary>
public static class MobilePanoFilterProjectPicker
{
    public static IReadOnlyList<MobilePanoFilterShot> Pick(IReadOnlyList<IReadOnlyList<MobilePanoFilterShot>> groups,
        int[] budgets,int[] coverage,ISet<int> usedProposalIds,bool allowRepeatedProposals)
    {
        if(groups.Count!=budgets.Length)throw new ArgumentException("Group budget count mismatch.");
        var output=new List<MobilePanoFilterShot>();
        for(int group=0;group<groups.Count;group++)
        {
            foreach(var shot in groups[group])
            {
                if(!allowRepeatedProposals&&usedProposalIds.Contains(shot.Proposal.Id))continue;
                int first=shot.Proposal.Positions[0].FrameIndex,last=shot.Proposal.Positions[^1].FrameIndex,maximum=0;
                if(first<0||last>=coverage.Length)throw new InvalidDataException("Project candidate outside recording frame coverage.");
                for(int frame=first;frame<=last;frame++)maximum=Math.Max(maximum,coverage[frame]);
                if(budgets[group]>0&&maximum<2)budgets[group]--;
                else
                {
                    if(maximum==2||budgets[group]!=0)continue;
                    if(!allowRepeatedProposals)break;
                }
                for(int frame=first;frame<=last;frame++)coverage[frame]=unchecked(coverage[frame]+1);
                output.Add(shot);usedProposalIds.Add(shot.Proposal.Id);
            }
        }
        return output.AsReadOnly();
    }
}
