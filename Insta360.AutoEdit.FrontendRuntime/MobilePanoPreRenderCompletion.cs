namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original Completed36c9e48 -> pre-render InterpPosList36cc69c.
/// This stage densifies between existing endpoints without padding the recording.
/// Rendered camera interpolation is outside this pre-render analysis contract.</summary>
public static class MobilePanoPreRenderCompletion
{
    public static void Complete(MobilePanoMainProposal proposal)
    {
        if(proposal.Positions.Count==0)return; // Native returns300 and leaves empty.
        var sparse=proposal.Positions;
        var dense=new List<MobilePanoMainPosition>();
        static float Lerp(float a,float b,int n,int i)=>i==0?a:MathF.FusedMultiplyAdd((b-a)/n,i,a);
        (float X,float Y) Center(MobilePanoMainPosition p)
        {
            float x=(float)Math.FusedMultiplyAdd(p.Box.Width,.5,p.Box.X),y=(float)Math.FusedMultiplyAdd(p.Box.Height,.5,p.Box.Y);
            x=(float)((double)x%proposal.SourceWidth);if(x<0)x+=proposal.SourceWidth;
            return(x,Math.Clamp(y,0,proposal.SourceHeight));
        }
        for(int i=0;i+1<sparse.Count;i++)
        {
            var left=sparse[i];var right=sparse[i+1];int n=right.FrameIndex-left.FrameIndex;
            // Original computes the vectors even for descending frames, but the
            // signed n>=1 emission branch skips that left position entirely.
            if(n<0)continue;
            if(n>10000000||dense.Count+n>10000000)throw new InvalidDataException("Invalid proposal interpolation range.");
            var a=Center(left);var b=Center(right);
            // InterpPosList supplies an empty history to LinSpaceLoop: shortest
            // branch, with start/end shifted by one panorama width at the seam.
            if(Math.Abs(a.X-b.X)>proposal.SourceWidth*.5f)
            {if(a.X<b.X)a.X+=proposal.SourceWidth;else b.X+=proposal.SourceWidth;}
            for(int j=0;j<n;j++)
            {
                float w=Lerp((float)left.Box.Width,(float)right.Box.Width,n,j),h=Lerp((float)left.Box.Height,(float)right.Box.Height,n,j);
                float x=Lerp(a.X,b.X,n,j),y=Lerp(a.Y,b.Y,n,j);
                dense.Add(left with{FrameIndex=left.FrameIndex+j,Box=new((float)(x-w*.5f),(float)(y-h*.5f),w,h),
                    AuxiliaryScore=Lerp(left.AuxiliaryScore,right.AuxiliaryScore,n,j)});
            }
        }
        dense.Add(sparse[^1]);proposal.ReplacePositions(dense);
    }
}
