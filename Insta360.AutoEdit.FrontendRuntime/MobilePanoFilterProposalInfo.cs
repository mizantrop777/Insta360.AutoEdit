namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original ProposalInfo40-byte ABI: six int32 values followed by
/// the shared proposal pointer/control block. First24bytes are not a string.
/// Processor copies dimensions/count from config VideoInfo, starts ranges at
/// -1/-1 and takes the smoothing window from initialized filmmaker globals.</summary>
public sealed record MobilePanoFilterProposalInfo(int FrameWidth,int FrameHeight,int TotalFrameCount,
    int StartFrame,int EndFrame,int SmoothingWindowSize,MobilePanoMainProposal Proposal)
{
    // Original ELF.init_array36dceb4: source constant20 minus2, verified natively.
    public const int InitializedSmoothingWindowSize=18;
}
/// <summary>Original Highlight47eaae8 / ImuHighlight47eed7c range copies and
/// Other47ef148 fallback. No clipping/sorting of supplied native ranges.</summary>
public static class MobilePanoFilterRangeCopies
{
    public static IReadOnlyList<MobilePanoFilterProposalInfo> ForIntervals(MobilePanoFilterProposalInfo source,
        IReadOnlyList<(int Start,int End)> ranges)=>Array.AsReadOnly(ranges.Select(r=>source with{StartFrame=r.Start,EndFrame=r.End}).ToArray());
    public static IReadOnlyList<MobilePanoFilterProposalInfo> Other(MobilePanoFilterProposalInfo source,IReadOnlySet<int> alreadySelected)
        =>alreadySelected.Contains(source.Proposal.Id)?Array.Empty<MobilePanoFilterProposalInfo>():Array.AsReadOnly(new[]{source});
}
