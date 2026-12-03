namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original AutoPanoCutTools::getProposalPanoWithResult and the
/// ProposalPano duration/histogram operations called by front GetResult.</summary>
public static class MobilePanoMainResultConverter
{
    public static MobilePanoMainProposal ToProposal(MobilePanoMainProposalResult result,string videoName,int width,int height,int framesPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(framesPerSecond);
        var proposal=new MobilePanoMainProposal(result.Id,width,height,framesPerSecond)
        {
            VideoName=videoName,TrackerId=result.TrackerId,OnChest=result.OnChest,
            StopStatus=result.StopReason switch
            {"REPLACE"=>1,"END_TRACK"=>2,"NEAR_CFO"=>3,"END_VID"=>4,"TOO_SMALL"=>5,"TOO_LARGE"=>6,"LOW_WEIGHT"=>7,_=>0}
        };
        // Native conversion does not propagate Save/RunEnd flags, path ids,
        // or vector96 into the new ProposalPano. It copies positions as-is.
        proposal.AddPositions(result.Positions);return proposal;
    }
    public static float Duration(MobilePanoMainProposal proposal)=>proposal.Positions.Count==0 ? 0:
        (float)unchecked(proposal.Positions[^1].FrameIndex-proposal.Positions[0].FrameIndex+1)/proposal.FramesPerSecond;
    public static void CompressHistogram(MobilePanoMainProposal proposal,int groupSize=4)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(groupSize);
        proposal.TransformPositions(p=>
        {
            var source=p.Histogram;var output=new float[(source.Count+groupSize-1)/groupSize];
            for(int i=0;i<source.Count;i+=groupSize)
            {
                float sum=0;for(int j=i;j<Math.Min(i+groupSize,source.Count);j++) sum+=source[j];output[i/groupSize]=sum;
            }
            return p with {Histogram=Array.AsReadOnly(output)};
        });
    }
}
