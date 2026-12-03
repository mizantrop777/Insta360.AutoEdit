namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original ForwardOrientGenerator0x4836d94 and the pre-render branch
/// of Pad/InterpPosList. Forward inputs have the original unset render sentinel.</summary>
public static class MobilePanoForwardOrientGenerator
{
    public static (int Code,MobilePanoMainProposal? Proposal) Generate(MobilePanoMainProposal input,int frameCount)
    {
        if(input.Id!=-3||input.Positions.Count==0)return(370,null);
        if(frameCount<1)throw new ArgumentOutOfRangeException(nameof(frameCount));
        var copy=input.Copy(input.Positions[0].DisplayName);copy.TrackerId=-1;
        var sparse=input.Positions.ToList();
        if(sparse[0].FrameIndex>0)sparse.Insert(0,sparse[0] with{FrameIndex=0});
        if(sparse[^1].FrameIndex<frameCount-1)sparse.Add(sparse[^1] with{FrameIndex=frameCount-1});
        copy.ReplacePositions(sparse);MobilePanoPreRenderCompletion.Complete(copy);
        copy.ReplacePositions(copy.Positions.Select(p=>p with{Forward=true}));return(0,copy);
    }
}
