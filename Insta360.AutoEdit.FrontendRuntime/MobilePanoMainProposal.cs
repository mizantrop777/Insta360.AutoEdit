using Insta360.AutoEdit.MobileCompat.FlatBuffers;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobilePanoMainPosition(int FrameIndex,MobilePanoMainCropBox Box,string DisplayName,
    float Weight,float AuxiliaryScore,int MatchDetectionId,int DecayCount,bool Usable,bool SourceFlag,bool Forward,
    IReadOnlyDictionary<int,float> Weights,IReadOnlyList<float> Histogram,IReadOnlyList<float> AuxiliaryFeatures)
{
    // Optional original PanoRenderView, required by nonempty APEI matching.
    // Fresh MAIN/Forward positions retain the existing null/sentinel contract.
    public MobilePanoStoredRenderView? StoredRenderView {get;init;}
}

/// <summary>Observed ProposalPano position accumulation. Keeps the native incremental
/// cursor separate from list length: saving a window does not discard its history.</summary>
public sealed class MobilePanoMainProposal
{
    private readonly List<MobilePanoMainPosition> _positions=[];
    public bool IsActive { get; set; }=true;
    public int Id { get; private set; }
    internal void SetId(int id)=>Id=id;
    internal object MetadataIdentity=>_metadata;
    internal void RestoreSnapshotState(int cursor,MobilePanoMainProposal? sharedMetadata=null){Cursor=cursor;if(sharedMetadata is not null)_metadata=sharedMetadata._metadata;}
    public int SourceWidth { get; }
    public int SourceHeight { get; }
    public int FramesPerSecond { get; }
    private sealed class Metadata
    {
        public int TrackerId=-1,MatchDetectionId=-1,DecayCount,StopStatus;
        public int ClipType;
        public int ClipIndex;
        public int CamMoverType=100;
        public float RenderSpeed=1;
        public float UnmatchedWeightDecay;
        public IReadOnlyList<int> PathProposalIds=Array.Empty<int>();
    }
    private Metadata _metadata=new();
    public int TrackerId {get=>_metadata.TrackerId;set=>_metadata.TrackerId=value;}
    public int MatchDetectionId {get=>_metadata.MatchDetectionId;set=>_metadata.MatchDetectionId=value;}
    public int DecayCount {get=>_metadata.DecayCount;set=>_metadata.DecayCount=value;}
    public float UnmatchedWeightDecay {get=>_metadata.UnmatchedWeightDecay;set=>_metadata.UnmatchedWeightDecay=value;}
    public int StopStatus {get=>_metadata.StopStatus;set=>_metadata.StopStatus=value;}
    public IReadOnlyList<int> PathProposalIds {get=>_metadata.PathProposalIds;set=>_metadata.PathProposalIds=Array.AsReadOnly(value.ToArray());}
    public int ClipType {get=>_metadata.ClipType;set=>_metadata.ClipType=value;}
    public int ClipIndex {get=>_metadata.ClipIndex;set=>_metadata.ClipIndex=value;}
    public int CamMoverType {get=>_metadata.CamMoverType;set=>_metadata.CamMoverType=value;}
    public float RenderSpeed {get=>_metadata.RenderSpeed;set=>_metadata.RenderSpeed=value;}
    public int CfoStatus { get; set; }
    public bool OnChest { get; set; }
    public string VideoName { get; init; }=string.Empty;
    public int Cursor { get; private set; }
    public bool SaveFlag { get; set; }
    public bool RunEndFlag { get; set; }
    public bool FirstLastFlag { get; set; }
    public IReadOnlyList<MobilePanoMainPosition> Positions=>_positions.AsReadOnly();
    public MobilePanoMainProposal(int id,int sourceWidth,int sourceHeight,int framesPerSecond)
    {Id=id;SourceWidth=sourceWidth;SourceHeight=sourceHeight;FramesPerSecond=framesPerSecond;}

    /// <summary>Native copy: independent position list/cursor/flags but shared tracker metadata.</summary>
    public MobilePanoMainProposal Copy(string? videoName=null)
    {
        var copy=new MobilePanoMainProposal(Id,SourceWidth,SourceHeight,FramesPerSecond)
        {_metadata=_metadata,IsActive=IsActive,Cursor=Cursor,SaveFlag=SaveFlag,RunEndFlag=RunEndFlag,FirstLastFlag=FirstLastFlag,CfoStatus=CfoStatus,OnChest=OnChest,VideoName=videoName??VideoName};
        copy._positions.AddRange(_positions);return copy;
    }

    public MobilePanoMainPosition Append(int frameIndex,MobilePanoMainCropBox box,string displayName,float weight,
        IReadOnlyDictionary<int,float> weights,bool sourceFlag,IReadOnlyList<float> histogram,
        IReadOnlyList<float>? auxiliaryFeatures=null,float auxiliaryScore=0,bool forward=false)
    {
        // Original isArrayEmpty regards an all-near-zero vector as absent, and
        // then copies the previous position's 256-bin feature. Auxiliary features
        // are copied independently and never inherited by this branch.
        IReadOnlyList<float> feature=histogram;
        if (!histogram.Any(v=>Math.Abs((double)v)>0.000001) && _positions.Count>0)
            feature=_positions[^1].Histogram;
        var position=new MobilePanoMainPosition(frameIndex,box,displayName,weight,auxiliaryScore,
            MatchDetectionId,DecayCount,true,sourceFlag,forward,
            new System.Collections.ObjectModel.ReadOnlyDictionary<int,float>(weights.ToDictionary(p=>p.Key,p=>p.Value)),
            Array.AsReadOnly(feature.ToArray()),Array.AsReadOnly(auxiliaryFeatures?.ToArray() ?? []));
        _positions.Add(position);return position;
    }
    public IReadOnlyList<MobilePanoMainPosition> DrainCurrentPositions()
    {
        var result=_positions.Skip(Cursor).ToArray();Cursor=_positions.Count;return Array.AsReadOnly(result);
    }
    public void AddPositions(IEnumerable<MobilePanoMainPosition> positions)=>_positions.AddRange(positions);
    public void KeepLastPosition()
    {
        if (_positions.Count==0) throw new InvalidOperationException("Cannot retain the last position of an empty proposal.");
        var last=_positions[^1];_positions.Clear();_positions.Add(last);Cursor=1;FirstLastFlag=true;
    }
    internal void ReplacePositions(IEnumerable<MobilePanoMainPosition> positions) {var values=positions.ToArray();_positions.Clear();_positions.AddRange(values);}
    internal void RemoveFirstPosition()=>_positions.RemoveAt(0);
    internal void TransformPositions(Func<MobilePanoMainPosition,MobilePanoMainPosition> transform)
    {for (int i=0;i<_positions.Count;i++) _positions[i]=transform(_positions[i]);}
    public void PopLastPosition()
    {
        if (_positions.Count==0) throw new InvalidOperationException("Cannot pop an empty proposal.");
        _positions.RemoveAt(_positions.Count-1);
    }
}


