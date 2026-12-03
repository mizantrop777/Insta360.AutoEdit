namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>ObserverFull's separate proposalId-5 scene/transition stream. Its
/// native rectangle remains in source pixels and is not passed to GetFinalResult.
/// This record also controls the native Resume1292 scheduling flag.</summary>
public sealed class MobilePanoMainObserverGlobalResult
{
    private readonly int _width,_height;
    private IReadOnlyList<MobilePanoMainPosition> _positions=Array.Empty<MobilePanoMainPosition>();
    public bool Resume { get; private set; }
    public MobilePanoMainObserverGlobalResult(int width=1280,int height=640,bool resume=false)
    {_width=width;_height=height;Resume=resume;}
    public IReadOnlyList<MobilePanoMainPosition> Positions=>_positions;
    public MobilePanoMainProposalResult? ObserveWindow(IReadOnlyList<int> sourceFrameIndices,string scene,
        IReadOnlyList<float> transitionScores,bool classifierEnabled=true)
    {
        if (sourceFrameIndices.Count!=3) throw new ArgumentException("Native Observer emits scene positions for cache slots0,2,4.",nameof(sourceFrameIndices));
        // Original GetTrackerResults constructs these six defaults before PosPano.
        var weights=new System.Collections.ObjectModel.ReadOnlyDictionary<int,float>(new Dictionary<int,float>{{0,0},{1,1},{2,.5f},{3,.5f},{4,0},{5,0}});
        _positions=Array.AsReadOnly(sourceFrameIndices.Select(frame=>new MobilePanoMainPosition(frame,
            new(_width*.5,_height*.5,1,1),scene,0,0,-1,0,true,false,false,weights,Array.Empty<float>(),Array.AsReadOnly(transitionScores.ToArray()))).ToArray());
        if (!classifierEnabled) return null;
        var result=Snapshot(false,false);Resume=true;return result;
    }
    public MobilePanoMainProposalResult Finish(float onChestRatio)=>Snapshot(true,onChestRatio>.8f);
    private MobilePanoMainProposalResult Snapshot(bool end,bool onChest)=>
        new(-5,-1,Resume,end,"SUCCEED",Array.Empty<int>(),_positions){OnChest=onChest};
}
