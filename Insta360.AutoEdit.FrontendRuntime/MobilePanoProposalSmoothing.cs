namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original ProposalPano::Smooth/SmoothOnce and MovingAverageSmooth.
/// The argument is a RADIUS (20 means 41 taps), with clamped endpoints and
/// center-relative circular adjustment, repeated in original FLOAT order.</summary>
public static class MobilePanoProposalSmoothing
{
    public static bool CheckBboxSize(MobilePanoMainProposal proposal)
    {
        if(proposal.Positions.Count==0)return true;var box=proposal.Positions[0].Box;
        if(box.Width>2*proposal.SourceWidth)return false;return box.Height<=2*proposal.SourceHeight;
    }
    public static int Smooth(MobilePanoMainProposal proposal,int radius=20,int iterations=2)
    {
        if(radius<0||radius>10000)throw new ArgumentOutOfRangeException(nameof(radius));
        for(int iteration=0;iteration<iterations;iteration++)
        {
            if(proposal.Positions.Count==0)return 345;
            int count=proposal.Positions.Count;var x=new float[count];var y=new float[count];var width=new float[count];var height=new float[count];var score=new float[count];
            for(int i=0;i<count;i++)
            {
                var p=proposal.Positions[i];float cx=(float)Math.FusedMultiplyAdd(p.Box.Width,.5,p.Box.X),cy=(float)Math.FusedMultiplyAdd(p.Box.Height,.5,p.Box.Y);
                cx=(float)((double)cx%proposal.SourceWidth);if(cx<0)cx+=proposal.SourceWidth;
                x[i]=cx;y[i]=Math.Clamp(cy,0,proposal.SourceHeight);width[i]=(float)p.Box.Width;height[i]=(float)p.Box.Height;score[i]=p.AuxiliaryScore;
            }
            x=Average(x,radius,proposal.SourceWidth);y=Average(y,radius,0);width=Average(width,radius,0);height=Average(height,radius,0);
            score=Average(score,radius,BitConverter.Int32BitsToSingle(0x40c90fdb));
            var positions=new MobilePanoMainPosition[count];
            for(int i=0;i<count;i++)positions[i]=proposal.Positions[i] with{Box=new((float)(x[i]-width[i]*.5f),(float)(y[i]-height[i]*.5f),width[i],height[i]),AuxiliaryScore=score[i]};
            proposal.ReplacePositions(positions);
        }
        return 0;
    }
    internal static float[] Average(float[] values,int radius,float period)
    {
        int taps=checked(2*radius+1);var result=new float[values.Length];
        for(int i=0;i<values.Length;i++)
        {
            float sum=0,center=values[i];
            for(int j=i-radius;j<=i+radius;j++)
            {
                float value=values[Math.Clamp(j,0,values.Length-1)];
                if(period>0&&Math.Abs(value-center)>period*.5f)value=value>center?value-period:value+period;
                sum+=value;
            }
            float average=sum/taps;
            if(period>0){if(average>=0){if(average>=period)average-=period;}else average+=period;}
            result[i]=average;
        }
        return result;
    }
}
