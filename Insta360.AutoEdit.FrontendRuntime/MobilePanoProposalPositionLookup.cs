namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original GetPosByFrameId: first exact match when requested,
/// otherwise first stored position whose frame is at least the query.
/// The native empty sentinel is represented by null.</summary>
public static class MobilePanoProposalPositionLookup
{
    public static MobilePanoMainPosition? Find(MobilePanoMainProposal proposal,int frame,bool exact=false)
        =>proposal.Positions.FirstOrDefault(p=>exact?p.FrameIndex==frame:p.FrameIndex>=frame);
}
