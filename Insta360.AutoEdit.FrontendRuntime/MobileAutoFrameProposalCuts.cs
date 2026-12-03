namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original ProposalPano::CenterCut and in-place Cut use position offsets,
/// not frame IDs. A zero-length or invalid cut leaves the input intact.</summary>
public static class MobileAutoFrameProposalCuts
{
    public static int CutIndicesInPlace(MobilePanoMainProposal proposal,int start,int end)
    {
        int count=proposal.Positions.Count;
        if(count==0)return 300;
        if(start<0||end>count||start>=end)return 311;
        proposal.ReplacePositions(proposal.Positions.Skip(start).Take(end-start));return 0;
    }
    public static int CenterCut(MobilePanoMainProposal proposal,float durationSeconds,int center=-1)
    {
        int count=proposal.Positions.Count;
        if(count==0)return 300;
        if(!float.IsFinite(durationSeconds))throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        if(durationSeconds<0)return 311;
        int half=(int)((durationSeconds*.5f)*proposal.FramesPerSecond);
        int middle=center==-1?(count-1)/2:center;
        int start=middle-half,end=middle+half;
        if(start<0){start=0;end=Math.Min(2*half,count);}
        else {start=Math.Max(0,start+Math.Min(count-end,0));end=Math.Min(end,count);}
        if(start<0||end>count||start>=end)return 311;
        proposal.ReplacePositions(proposal.Positions.Skip(start).Take(end-start));
        return 0;
    }
    public static (int Code,MobilePanoMainProposal Proposal) AroundPeak(MobilePanoMainProposal proposal,int peakIndex,
        int start,int end,int minimumFrames,int maximumFrames,float preferredSeconds=-1)
    {
        int length=preferredSeconds>0?(int)(proposal.FramesPerSecond*preferredSeconds):
            end-start>=minimumFrames?Math.Min(end-start,maximumFrames):minimumFrames;
        int half=length/2,left=peakIndex-half;
        if(left<0)start=0;
        else if(peakIndex+half>=proposal.Positions.Count){start=proposal.Positions.Count-length;length=proposal.Positions.Count;}
        else {if(start+length<=peakIndex)start=left;length+=start;}
        return CopyIndices(proposal,start,length);
    }
    internal static (int Code,MobilePanoMainProposal Proposal) CopyIndices(MobilePanoMainProposal proposal,int start,int length)
    {
        int count=proposal.Positions.Count;
        // Original Copy sets identity/video dimensions before validating its range.
        start=start<0?0:Math.Min(start,count-1);
        if(length<0)length+=count+1;length=Math.Min(length,count);if(length<0)length+=count+1;
        if(start<0||length<=start||length>count)return(349,new MobilePanoMainProposal(proposal.Id,proposal.SourceWidth,proposal.SourceHeight,proposal.FramesPerSecond){VideoName=proposal.VideoName,OnChest=proposal.OnChest});
        return(0,MobilePanoProposalSegmentation.CopyRange(proposal,start,length));
    }
}
