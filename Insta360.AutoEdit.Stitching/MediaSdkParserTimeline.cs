using System.Buffers.Binary;
namespace Insta360.AutoEdit.Stitching;
public readonly record struct MediaSdkParserTime(int FrameIndex,double SourceTimestampMs,double GyroTimestampMs);
/// <summary>SDK source PTS table and original native time-map query at each
/// DOUBLE PTS. These clocks are intentionally distinct from Forward feed's
/// rounded-FPS integer source/gyro milliseconds.</summary>
public static class MediaSdkParserTimeline
{
    public static IReadOnlyList<MediaSdkParserTime> Parse(ReadOnlySpan<byte> data)
    {
        if(data.Length<16||!data[..8].SequenceEqual("IAPTS1\0\0"u8))throw new InvalidDataException("Unknown SDK Parser timeline.");
        ulong count=BinaryPrimitives.ReadUInt64LittleEndian(data[8..]);
        if(count is <1 or >10000000||data.Length!=16+checked((long)count*16))throw new InvalidDataException("Invalid SDK Parser timeline length.");
        var values=new MediaSdkParserTime[(int)count];
        for(int i=0;i<values.Length;i++)
        {
            int offset=16+i*16;double pts=BinaryPrimitives.ReadDoubleLittleEndian(data[offset..]),gyro=BinaryPrimitives.ReadDoubleLittleEndian(data[(offset+8)..]);
            if(!double.IsFinite(pts)||!double.IsFinite(gyro)||(i>0&&pts<values[i-1].SourceTimestampMs))throw new InvalidDataException("Invalid SDK source PTS clocks.");
            values[i]=new(i,pts,gyro);
        }
        return values;
    }
}
