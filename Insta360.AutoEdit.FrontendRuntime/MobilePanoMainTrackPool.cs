using Insta360.AutoEdit.MobileCompat.Apei;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoMainTrackSlot(int TrackerSlot,MobilePanoMainProposal Proposal,bool Marker=false);

/// <summary>Observed one/three-slot TopObjectsTracker pool, including native
/// equal-weight sorting, Camholder promotion, slot recycling and final flushing.</summary>
public sealed class MobilePanoMainTrackPool
{
    private readonly List<MobilePanoMainTrackSlot> _slots;
    public IReadOnlyList<MobilePanoMainTrackSlot> Slots=>_slots.AsReadOnly();
    public MobilePanoMainProposalCollector Collector { get; }=new();
    public MobilePanoMainTrackPool(int capacity=3)
    {
        if (capacity is not (1 or 3)) throw new ArgumentOutOfRangeException(nameof(capacity),"Observed MAIN pool capacity is one or three.");
        _slots=Enumerable.Range(0,capacity).Select(i=>new MobilePanoMainTrackSlot(i,Empty())).ToList();
    }
    public void Install(int index,MobilePanoMainProposal proposal,bool marker=false)=>_slots[index]=new(_slots[index].TrackerSlot,proposal,marker);
    internal void ReplaceSlot(int index,MobilePanoMainTrackSlot slot)=>_slots[index]=slot;
    public void Sort()
    {
        int active=0;while (active<_slots.Count && _slots[active].Proposal.IsActive) active++;
        var prefix=_slots.Take(active).ToArray();
        var indices=MobileApeiNativeSort.DescendingIndices(prefix.Select(s=>(double)s.Proposal.Positions[^1].Weight).ToArray());
        for (int i=0;i<active;i++) _slots[i]=prefix[indices[i]];
        for (int i=0;i<active;i++)
            if (_slots[i].Proposal.Positions[^1].DisplayName.Contains("Camholder",StringComparison.Ordinal))
                (_slots[0],_slots[i])=(_slots[i],_slots[0]);
    }
    public void Pop(int index)
    {
        var removed=_slots[index];Collector.SaveFinished(removed.Proposal.Copy());
        for (int i=index;i<_slots.Count-1;i++) _slots[i]=_slots[i+1];
        _slots[^1]=new(removed.TrackerSlot,Empty());
    }
    public void SaveCurrent(int sourceWidth=1280,int sourceHeight=640)=>Collector.SaveCurrent(_slots.Select(s=>s.Proposal).ToArray(),sourceWidth,sourceHeight);
    /// <summary>Original ClearProposalList retains only the last position in the
    /// active prefix and sets its cursor/FirstLastFlag; physical trackers survive.</summary>
    public void ClearWindowPositions()
    {
        foreach (var slot in _slots)
        {
            if (!slot.Proposal.IsActive) break;
            slot.Proposal.KeepLastPosition();
        }
    }
    public void Finish(int sourceWidth=1280,int sourceHeight=640)
    {
        SaveCurrent(sourceWidth,sourceHeight);
        for (int i=0;i<_slots.Count;i++)
        {
            var slot=_slots[i];if (!slot.Proposal.IsActive) continue;
            var copy=slot.Proposal.Copy();copy.StopStatus=4;Collector.SaveFinished(copy);
            _slots[i]=slot with {Proposal=Empty()};
        }
    }
    private static MobilePanoMainProposal Empty()=>new(0,1280,640,0){IsActive=false};
}

