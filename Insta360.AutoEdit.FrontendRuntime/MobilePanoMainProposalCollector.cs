namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original TopObjectsTracker SaveCurPosList/SaveCurPos output ownership.
/// Incremental summaries initially have independent metadata; completed copies
/// share tracker metadata, as the native ProposalPano copy constructor does.</summary>
public sealed class MobilePanoMainProposalCollector
{
    private readonly List<MobilePanoMainProposal> _output=[];
    public IReadOnlyList<MobilePanoMainProposal> Output=>_output.AsReadOnly();
    /// <summary>Observer creates a fresh temporary output vector for each window.
    /// Clear converted summaries without resetting the pool cursor/history.</summary>
    public void ClearWindowOutput()=>_output.Clear();
    public void SaveCurrent(IReadOnlyList<MobilePanoMainProposal> pool,int sourceWidth,int sourceHeight)
    {
        foreach (var proposal in pool)
        {
            if (!proposal.IsActive) break;
            var current=proposal.DrainCurrentPositions();
            var summary=new MobilePanoMainProposal(proposal.Id,sourceWidth,sourceHeight,0){IsActive=false,SaveFlag=proposal.SaveFlag};
            summary.AddPositions(current);proposal.SaveFlag=true;
            var existing=_output.FirstOrDefault(p=>p.Id==proposal.Id);
            if (existing is null) _output.Add(summary);
            else {existing.AddPositions(current);existing.RunEndFlag=proposal.RunEndFlag;}
        }
    }
    public void SaveFinished(MobilePanoMainProposal proposal)
    {
        var current=proposal.DrainCurrentPositions();var result=proposal.Copy();result.AddPositions(current);
        if (proposal.StopStatus is 1 or 3) result.PopLastPosition();
        result.RunEndFlag=true;
        int index=_output.FindIndex(p=>p.Id==proposal.Id);
        if (index<0) _output.Add(result);
        else {result.SaveFlag=_output[index].SaveFlag;_output[index]=result;}
    }
}
