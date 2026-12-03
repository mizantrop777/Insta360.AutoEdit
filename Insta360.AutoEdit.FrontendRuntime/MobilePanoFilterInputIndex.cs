namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original FilterController::FilterAndSplitProposalInfo. Maps all ids,
/// records the last scene/forward input slot, and counts eligible object inputs.
/// Its two-second test is NON-inclusive, unlike front GetDuration.</summary>
public sealed class MobilePanoFilterInputIndex
{
    private readonly Dictionary<int,MobilePanoMainProposal> _byId=[];
    public IReadOnlyDictionary<int,MobilePanoMainProposal> Proposals=>_byId;
    public int SceneIndex { get; private set; }
    public int ForwardIndex { get; private set; }
    public int ObjectCount { get; private set; }
    public MobilePanoFilterInputIndex(int sceneIndex=-1,int forwardIndex=-1,int objectCount=0)
    {SceneIndex=sceneIndex;ForwardIndex=forwardIndex;ObjectCount=objectCount;}
    public void Index(IReadOnlyList<MobilePanoMainProposal> inputs)
    {
        for(int i=0;i<inputs.Count;i++)
        {
            var p=inputs[i];_byId[p.Id]=p;
            if(p.Id==-5) SceneIndex=i;
            else if(p.Id==-3) ForwardIndex=i;
            else if(p.Id>=0 && p.Positions.Count>=2 &&
                (float)unchecked(p.Positions[^1].FrameIndex-p.Positions[0].FrameIndex)/p.FramesPerSecond>=2f) ObjectCount++;
        }
    }
}
