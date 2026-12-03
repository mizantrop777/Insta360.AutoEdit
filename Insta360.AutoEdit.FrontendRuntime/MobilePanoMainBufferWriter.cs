using Google.FlatBuffers;
using Insta360.AutoEdit.MobileCompat.FlatBuffers;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Confirmed20240117 MAIN proposal schema. Emits semantic equivalents
/// of native SerializeToBuffer; byte order/vtable layout parity is not claimed.</summary>
public static class MobilePanoMainBufferWriter
{
    public static byte[] Serialize(IEnumerable<MobilePanoMainProposal> proposals)
    {
        var builder=new FlatBufferBuilder(4096);var offsets=new List<int>();
        foreach(var proposal in proposals.OrderBy(p=>p.Id))
        {
            int name=builder.CreateString(proposal.VideoName).Value;
            var positions=proposal.Positions.Select(p=>Position(builder,p)).ToArray();int vector=Offsets(builder,positions);
            builder.StartTable(9);builder.AddBool(8,proposal.OnChest,false);builder.AddOffset(7,vector,0);builder.AddOffset(6,name,0);
            builder.AddInt(5,proposal.StopStatus,0);builder.AddInt(4,proposal.TrackerId,0);builder.AddInt(3,proposal.FramesPerSecond,0);
            builder.AddInt(2,proposal.Id,0);builder.AddInt(1,proposal.SourceWidth,0);builder.AddInt(0,proposal.SourceHeight,0);offsets.Add(builder.EndTable());
        }
        int all=Offsets(builder,offsets);builder.StartTable(4);builder.AddOffset(3,all,0);builder.AddInt(2,MobilePanoProposalsBufferCodec.SupportedVersion,0);builder.AddInt(1,MobilePanoProposalsBufferCodec.SupportedVersion,0);builder.AddInt(0,1,0);int root=builder.EndTable();builder.Finish(root);return builder.SizedByteArray();
    }
    private static int Position(FlatBufferBuilder builder,MobilePanoMainPosition p)
    {
        int name=builder.CreateString(p.DisplayName).Value;
        var weights=new List<int>();foreach(var pair in p.Weights.OrderBy(v=>v.Key))
        {builder.StartTable(2);builder.AddFloat(1,pair.Value,0);builder.AddInt(0,pair.Key,0);weights.Add(builder.EndTable());}
        int weightVector=Offsets(builder,weights),histogram=Floats(builder,p.Histogram),auxiliary=Floats(builder,p.AuxiliaryFeatures);
        // MAIN's analysis positions carry the original unset ProposalRender
        // sentinel. Actual camera animation belongs to the later Filter stage.
        builder.StartTable(8);for(int i=7;i>=1;i--) builder.AddFloat(i,-1,0);builder.AddInt(0,-1,0);int render=builder.EndTable();
        builder.StartTable(13);builder.AddOffset(12,render,0);builder.AddOffset(11,auxiliary,0);builder.AddOffset(10,histogram,0);builder.AddOffset(9,weightVector,0);builder.AddOffset(8,name,0);
        builder.AddBool(7,p.SourceFlag,false);builder.AddBool(6,p.Usable,false);builder.AddInt(5,p.MatchDetectionId,0);builder.AddInt(4,p.DecayCount,0);builder.AddFloat(3,p.AuxiliaryScore,0);builder.AddFloat(2,p.Weight,0);
        builder.Prep(4,16);builder.PutFloat((float)p.Box.Height);builder.PutFloat((float)p.Box.Width);builder.PutFloat((float)p.Box.Y);builder.PutFloat((float)p.Box.X);builder.AddStruct(1,builder.Offset,0);
        builder.AddInt(0,p.FrameIndex,0);return builder.EndTable();
    }
    private static int Floats(FlatBufferBuilder builder,IReadOnlyList<float> values)
    {builder.StartVector(4,values.Count,4);for(int i=values.Count-1;i>=0;i--) builder.AddFloat(values[i]);return builder.EndVector().Value;}
    private static int Offsets(FlatBufferBuilder builder,IReadOnlyList<int> values)
    {builder.StartVector(4,values.Count,4);for(int i=values.Count-1;i>=0;i--) builder.AddOffset(values[i]);return builder.EndVector().Value;}
}
