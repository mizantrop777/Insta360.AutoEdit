namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original shared-pointer ProposalPano::Segment36ce9b4 + Copy36c8f24.
/// Copy arguments are position-list offsets, even though Segment's outer
/// schedule uses frame identifiers. Preserve that distinction on sparse input.</summary>
public static class MobilePanoProposalSegmentation
{
    public static IReadOnlyList<MobilePanoMainProposal> Segment(MobilePanoMainProposal input,int length,bool keepRemainder)
    {
        if(length<1||input.Positions.Count==0)throw new ArgumentException("Segmentation requires positions and positive length.");
        var output=new List<MobilePanoMainProposal>();int first=input.Positions[0].FrameIndex;
        int next=checked(first+length),limit=checked(input.Positions[^1].FrameIndex-length),offset=0;
        if(next<=limit)
        {
            do
            {
                if(output.Count>=1000000)throw new InvalidDataException("Too many proposal segments.");
                output.Add(CopyRange(input,offset,checked(length+offset)));offset=checked(offset+length);
            }while(checked(next+offset)<=limit);
            next=checked(next+offset);
        }
        if(keepRemainder)output.Add(CopyRange(input,offset,-1));
        else
        {
            output.Add(CopyRange(input,offset,checked(next-first)));
            var tail=CopyRange(input,checked(next-first),-1);if(tail.Positions.Count>0)output.Add(tail);
        }
        return output;
    }
    internal static MobilePanoMainProposal CopyRange(MobilePanoMainProposal input,int start,int end)
    {
        int count=input.Positions.Count;start=start<0?0:Math.Min(start,count-1);
        if(end<0)end=checked(end+count+1);end=Math.Min(end,count);if(end<0)end=checked(end+count+1);
        if(start<0||end<=start||end>count)throw new InvalidDataException("Invalid proposal copy range.");
        // Copy(range) copies tracker metadata VALUES into its new metadata.
        // The plain copy constructor used by ForwardOrient shares metadata.
        var result=new MobilePanoMainProposal(input.Id,input.SourceWidth,input.SourceHeight,input.FramesPerSecond)
        {VideoName=input.VideoName,OnChest=input.OnChest,TrackerId=input.TrackerId,MatchDetectionId=input.MatchDetectionId,
            DecayCount=input.DecayCount,UnmatchedWeightDecay=input.UnmatchedWeightDecay,CfoStatus=input.CfoStatus,ClipType=input.ClipType};
        result.AddPositions(input.Positions.Skip(start).Take(end-start));return result;
    }
}
public static class MobilePanoHeroUsability
{
    /// <summary>Original HeroGenerator::IsUsable48332e8. The native +130
    /// flag is also used by ForwardOrient; Usable(+128) is a separate field.</summary>
    public static bool IsUsable(MobilePanoMainProposal proposal,int expectedId=-6,float threshold=.8f)=>
        proposal.Id==expectedId&&proposal.Positions.Count>0&&
        (float)proposal.Positions.Count(p=>p.Forward)/proposal.Positions.Count>=threshold;
}
