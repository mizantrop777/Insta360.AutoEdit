namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original normal ForwardOrientCutter configuration (.5s sampling,
/// six-second uniform windows, zero circle fraction, non-strict starts, two-second
/// merge gap). Preserves delayed section closure and the unflushed final section.</summary>
public static class MobilePanoForwardCutter
{
    private static int PythonRound(float value)
    {
        float fraction=value-MathF.Floor(value);
        if(Math.Abs(.5-(double)fraction)<.000001){int integer=(int)value;return unchecked(integer+(integer&1));}
        return (int)MathF.Round(value,MidpointRounding.AwayFromZero);
    }
    public static (int Code,IReadOnlyList<MobilePanoMainProposal> Proposals) Cut(MobilePanoMainProposal input)
    {
        if(input.Id!=-3||input.Positions.Count==0)return(373,Array.Empty<MobilePanoMainProposal>());
        int step=PythonRound(.5f*input.FramesPerSecond);if(step<1)throw new ArgumentException("Forward FPS gives an invalid sampling step.",nameof(input));
        var ring=new bool[10];int start=0,count=0,trueCount=0;var sections=new List<MobilePanoMainProposal>();
        for(int i=0;i<input.Positions.Count;i+=step)
        {
            var p=input.Positions[i];bool flag=PythonRound(p.Weights.TryGetValue(6,out float w6)?w6:0f)!=0&&PythonRound(p.Weights.TryGetValue(7,out float w7)?w7:0f)!=0;
            ring[count%ring.Length]=flag;count++;trueCount=Math.Clamp(trueCount+(flag?1:-1),0,ring.Length);
            bool accepted=flag;
            if(!flag)
            {
                for(int j=0;j<6;j++){int index=((count-1-5+j)%ring.Length+ring.Length)%ring.Length;if(ring[index]){accepted=true;break;}}
            }
            // First sample initializes the ring and appends, without closing.
            if(i==0||accepted)continue;
            if(count>=3)
            {
                int end=unchecked(start+(count-1)*step);
                if(start<end)sections.Add(MobilePanoProposalSegmentation.CopyRange(input,start,end));
            }
            Array.Clear(ring);count=0;trueCount=0;start=i;
        }
        var sorted=sections.OrderBy(p=>p.Positions[0].FrameIndex).ToArray();var output=new List<MobilePanoMainProposal>();
        foreach(var section in sorted)
        {
            if(output.Count==0){output.Add(section.Copy());continue;}
            var previous=output[^1];float limit=MathF.FusedMultiplyAdd(2f,previous.FramesPerSecond,(float)previous.Positions[^1].FrameIndex);
            if(limit<(float)section.Positions[0].FrameIndex){output.Add(section.Copy());continue;}
            foreach(var p in section.Positions)
                previous.Append(p.FrameIndex,p.Box,p.DisplayName,p.Weight,p.Weights,false,[],[],p.AuxiliaryScore,false);
            MobilePanoPreRenderCompletion.Complete(previous);
        }
        return(0,output.AsReadOnly());
    }
    public static IReadOnlyList<MobilePanoMainProposal> Uniform(MobilePanoMainProposal input,int requested)
    {
        if(requested<0)throw new ArgumentOutOfRangeException(nameof(requested));
        int windows=input.Positions.Count/input.FramesPerSecond/6;if(windows<=2)return Array.Empty<MobilePanoMainProposal>();
        // Original ARM signed divide/remainder by zero yields only the first
        // center when caller requests0 (the on-chest eight-cuts boundary).
        int centers=windows-2,stride=centers<=requested?1:requested==0?0:centers/requested;var output=new List<MobilePanoMainProposal>();
        for(int i=0;i<centers;i++)if(stride==0?i==0:i%stride==0)
        {
            int center=6*(i+1)+3;
            output.Add(MobilePanoProposalSegmentation.CopyRange(input,(center-3)*input.FramesPerSecond,(center+3)*input.FramesPerSecond));
            if(output.Count==requested)break;
        }
        return output.AsReadOnly();
    }
}
