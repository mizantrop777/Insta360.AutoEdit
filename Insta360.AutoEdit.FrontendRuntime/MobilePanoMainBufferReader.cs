using Insta360.AutoEdit.MobileCompat.FlatBuffers;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Confirmed native Deserialize contract for fresh, pre-render MAIN
/// and Forward buffers. The native +130 orientation flag is not serialized.</summary>
public static class MobilePanoMainBufferReader
{
    public static IReadOnlyList<MobilePanoMainProposal> ParsePreRender(byte[] data)
        =>Parse(data,false);
    /// <summary>Preserves the original optional view table for APEI/post-render
    /// buffers. Does not reinterpret a stored camera as a bounding box.</summary>
    public static IReadOnlyList<MobilePanoMainProposal> ParseWithStoredViews(byte[] data)=>Parse(data,true);
    private static IReadOnlyList<MobilePanoMainProposal> Parse(byte[] data,bool preserveViews)
    {
        var decoded=MobilePanoProposalsBufferCodec.Parse(data);var result=new List<MobilePanoMainProposal>();
        foreach(var item in decoded.Proposals)
        {
            if(item.FrameWidth<1||item.FrameHeight<1||item.FramesPerSecond<1)throw new InvalidDataException("Invalid proposal geometry or FPS.");
            var p=new MobilePanoMainProposal(item.ProposalId,item.FrameWidth,item.FrameHeight,item.FramesPerSecond)
                {TrackerId=item.TrackerId,StopStatus=item.StopStatus,VideoName=item.VideoName??string.Empty,OnChest=item.OnChest};
            foreach(var v in item.Positions)
            {
                if(!preserveViews&&(v.StoredRenderView.Int32Field0!=-1||v.StoredRenderView.FloatFields1To7.Any(f=>f!=-1)))throw new InvalidDataException("Expected pre-render proposal input.");
                var b=v.Bounds;
                p.AddPositions([new(v.FrameIndex,new(b.X,b.Y,b.Width,b.Height),v.ClassName??string.Empty,v.ScalarField2,v.ScalarField3,v.Int32Field5,v.Int32Field4,v.BooleanField6,v.BooleanField7,false,v.Weights.ToDictionary(w=>w.Key,w=>w.Value),v.VectorField10,v.VectorField11){StoredRenderView=preserveViews?v.StoredRenderView:null}]);
            }
            result.Add(p);
        }
        return result;
    }
}
