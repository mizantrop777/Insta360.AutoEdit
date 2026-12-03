namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original AutoPanoCutFrontAnalyze::MergeProposalResult. Metadata
/// mismatch emits a diagnostic in Android but does not prevent the merge.</summary>
public static class MobilePanoMainResultMerger
{
    public static MobilePanoMainProposalResult Merge(MobilePanoMainProposalResult incoming,MobilePanoMainProposalResult target)
    {
        ArgumentNullException.ThrowIfNull(incoming);ArgumentNullException.ThrowIfNull(target);
        return target with
        {
            TrackerId=incoming.TrackerId,SaveFlag=incoming.SaveFlag,RunEndFlag=incoming.RunEndFlag,
            StopReason=incoming.StopReason,OnChest=incoming.OnChest,
            Positions=Array.AsReadOnly(target.Positions.Concat(incoming.Positions).ToArray()),
            PathProposalIds=Array.AsReadOnly(target.PathProposalIds.Concat(incoming.PathProposalIds).ToArray()),
            UnknownIntegers96=Array.AsReadOnly(target.UnknownIntegers96.Concat(incoming.UnknownIntegers96).ToArray())
        };
    }
}
