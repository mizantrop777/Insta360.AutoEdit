namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original ExpandShot reads FilterRes' raw SHOT map by Shot.Id;
/// this is a separate map from proposal IDs and from edited candidate pools.</summary>
public static class MobileAutoFrameFineExpansion
{
    private static int PythonRound(float value)
    {
        float fraction=value-MathF.Floor(value);
        if(Math.Abs(.5-(double)fraction)<.000001){int integer=(int)value;return unchecked(integer+(integer&1));}
        return (int)MathF.Round(value,MidpointRounding.AwayFromZero);
    }
    public static MobilePanoFilterShot Expand(MobilePanoFilterShot shot,IReadOnlyDictionary<int,MobilePanoFilterShot> rawShots,float targetSeconds,int expandType)
    {
        var current=shot.Proposal;float duration=MobilePanoFilterShotCore.Duration(current);
        if(duration>=targetSeconds)return shot with{Proposal=current.Copy()};
        if(!rawShots.TryGetValue(shot.Id,out var original))throw new InvalidDataException($"Original shot {shot.Id} is missing for story expansion.");
        float half=((targetSeconds-duration)*current.FramesPerSecond)*.5f;
        int shift=expandType==2?PythonRound(half):expandType==1?-PythonRound(half):0;
        int center=unchecked(current.Positions[current.Positions.Count/2].FrameIndex+shift);
        var source=original.Proposal;int count=source.Positions.Count;
        if(count==0)throw new InvalidDataException("Original story shot has no positions.");
        int requested=PythonRound(source.FramesPerSecond*targetSeconds);
        MobilePanoMainProposal output;
        if(requested>=count)output=MobileAutoFrameProposalCuts.CopyIndices(source,0,-1).Proposal;
        else
        {
            int first=center-PythonRound((targetSeconds*.5f)*source.FramesPerSecond);
            int start=Math.Max(0,unchecked(first-source.Positions[0].FrameIndex));
            int end=Math.Min(unchecked(start+requested),count);
            output=MobileAutoFrameProposalCuts.CopyIndices(source,start,end).Proposal;
        }
        return shot with{Proposal=output};
    }
}
