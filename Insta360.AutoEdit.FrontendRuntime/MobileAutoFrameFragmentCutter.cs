namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FragmentCutter float-duration overload, normal trim=false.
/// Includes score compression before extrema search and the exclusive last offset.</summary>
public static class MobileAutoFrameFragmentCutter
{
    private static int PythonRound(float value)
    {
        float fraction=value-MathF.Floor(value);
        if(Math.Abs(.5-(double)fraction)<.000001){int integer=(int)value;return unchecked(integer+(integer&1));}
        return (int)MathF.Round(value,MidpointRounding.AwayFromZero);
    }
    public static (int Code,IReadOnlyList<MobilePanoMainProposal> Proposals) Cut(MobilePanoMainProposal input,
        float minimumSeconds,float maximumSeconds,int count,int cutType,float preferredSeconds=-1)
    {
        if(input.Positions.Count==0)throw new ArgumentException("Fragment cutting requires a nonempty track.",nameof(input));
        if(count<1||cutType<0||cutType>2)throw new ArgumentOutOfRangeException(nameof(count));
        int minimum=PythonRound(input.FramesPerSecond*minimumSeconds),maximum=PythonRound(input.FramesPerSecond*maximumSeconds);
        float duration=(float)(input.Positions[^1].FrameIndex-input.Positions[0].FrameIndex)/input.FramesPerSecond;
        if(duration<(cutType==2?preferredSeconds:minimumSeconds))return(0,Array.Empty<MobilePanoMainProposal>());
        // Native Copy writes basic metadata even when its exclusive range is empty.
        MobilePanoMainProposal proposal=input.Positions.Count==1?
            new(input.Id,input.SourceWidth,input.SourceHeight,input.FramesPerSecond){VideoName=input.VideoName,OnChest=input.OnChest}:
            MobilePanoProposalSegmentation.CopyRange(input,0,input.Positions.Count-1);
        if(cutType==1)return(MobileAutoFrameProposalCuts.CenterCut(proposal,maximumSeconds),Array.Empty<MobilePanoMainProposal>());
        if(proposal.Positions.Count==0)return(0,Array.Empty<MobilePanoMainProposal>());
        var scores=MobilePanoProposalSmoothing.Average(proposal.Positions.Select(p=>p.Weight).ToArray(),30,0);
        var points=new List<MobileAutoFrameInflectionPoint>{new(0,scores[0])};float previous=scores[0];
        for(int i=1;i<scores.Length;i++)
        {
            if(i!=scores.Length-1&&Math.Abs((double)(scores[i]-previous))<=.00001)continue;
            points.Add(new(i,scores[i]));previous=scores[i];
        }
        var peaks=MobileAutoFrameInflectionPoints.Peaks(points);
        if(peaks.Count==0)
        {
            var copy=proposal.Copy();MobileAutoFrameProposalCuts.CenterCut(copy,cutType==2?preferredSeconds:maximumSeconds,scores[0]<=scores[^1]?scores.Length:0);
            return(0,Array.AsReadOnly(new[]{copy}));
        }
        var top=MobileAutoFrameInflectionPoints.Top(peaks,count);var output=new List<MobilePanoMainProposal>();
        if(cutType==2)
        {
            foreach(var peak in top)output.Add(MobileAutoFrameProposalCuts.AroundPeak(proposal,peak.FrameIndex,0,proposal.Positions.Count,minimum,maximum,preferredSeconds).Proposal);
            return(0,output.AsReadOnly());
        }
        var valleys=MobileAutoFrameInflectionPoints.Valleys(points);
        if(valleys.Count==0)
            output.Add(MobileAutoFrameProposalCuts.AroundPeak(proposal,top[0].FrameIndex,0,proposal.Positions.Count,minimum,maximum).Proposal);
        else foreach(var peak in top)
        {
            int ordinal=peak.PeakOrdinal,start,end;
            if(peaks[0].FrameIndex>=valleys[0].FrameIndex)
            {
                start=ordinal>=valleys.Count-1?valleys[^1].FrameIndex:valleys[ordinal].FrameIndex;
                end=ordinal>=valleys.Count-1?proposal.Positions.Count:valleys[ordinal+1].FrameIndex;
            }
            else
            {
                start=ordinal==0?0:ordinal>=valleys.Count?valleys[^1].FrameIndex:valleys[ordinal-1].FrameIndex;
                end=ordinal>=valleys.Count?proposal.Positions.Count:valleys[ordinal].FrameIndex;
            }
            output.Add(MobileAutoFrameProposalCuts.AroundPeak(proposal,peak.FrameIndex,start,end,minimum,maximum).Proposal);
        }
        return(0,output.AsReadOnly());
    }
}
