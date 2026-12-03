namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Observed 2.34.7 ForwardToTarget route. The original zero-range Copy
/// returns 349 after the duration/availability gates; Move then returns 1 without
/// generating a clip. Preserve that native exit instead of inventing a transition.</summary>
public static class MobileAutoFrameForwardToTargetMover
{
    private static int PythonRound(float value)
    {
        float fraction=value-MathF.Floor(value);
        if(Math.Abs(.5-(double)fraction)<.000001){int integer=(int)value;return unchecked(integer+(integer&1));}
        return (int)MathF.Round(value,MidpointRounding.AwayFromZero);
    }
    public static (int Code,MobilePanoMainProposal? Proposal) Move(MobilePanoMainProposal forward,MobilePanoMainProposal target)
    {
        if(forward.Positions.Count==0||target.Positions.Count==0)return(1,null);
        float duration=MobilePanoFilterShotCore.Duration(target)/.45f;
        if(!(duration>=3f))return(1,null);
        float before=(float)((double)duration*(1d-.45f));
        if((float)((float)target.Positions[0].FrameIndex/target.FramesPerSecond-1f)<before)return(1,null);
        int start=target.Positions[0].FrameIndex-PythonRound(before*forward.FramesPerSecond);
        int end=start+PythonRound((float)((double)duration*.25f*(float)forward.FramesPerSecond));
        var left=MobileAutoFrameProposalCuts.CopyIndices(forward,start,end);
        if(left.Code!=0)return(1,null);
        float Ratio(int key)=>(float)left.Proposal.Positions.Count(p=>p.Weights.TryGetValue(key,out float score)&&Math.Abs((double)score)>.000001)/left.Proposal.Positions.Count;
        if(!(Ratio(6)>=.2f&&Ratio(7)>=.75f))return(1,null);
        var middle=MobileAutoFrameProposalCuts.CopyIndices(forward,0,0);
        if(middle.Code!=0)return(1,null);
        throw new InvalidDataException("ForwardToTarget zero-range Copy diverged from verified native 2.34.7 behavior.");
    }
}
