using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace Insta360.AutoEdit.Stitching;

internal static class ProtoWire
{
    public static void WriteInt64(IBufferWriter<byte> output, int field, long value) =>
        WriteVarintField(output, field, unchecked((ulong)value));

    public static void WriteInt32(IBufferWriter<byte> output, int field, int value) =>
        WriteVarintField(output, field, unchecked((ulong)value));

    public static void WriteBool(IBufferWriter<byte> output, int field, bool value) =>
        WriteVarintField(output, field, value ? 1UL : 0UL);

    public static void WriteFloat(IBufferWriter<byte> output, int field, float value)
    {
        WriteTag(output, field, 5);
        Span<byte> bytes = stackalloc byte[sizeof(float)];
        BinaryPrimitives.WriteSingleLittleEndian(bytes, value);
        output.Write(bytes);
    }

    public static void WriteDouble(IBufferWriter<byte> output, int field, double value)
    {
        WriteTag(output, field, 1);
        Span<byte> bytes = stackalloc byte[sizeof(double)];
        BinaryPrimitives.WriteDoubleLittleEndian(bytes, value);
        output.Write(bytes);
    }

    public static void WriteBytes(IBufferWriter<byte> output, int field, ReadOnlySpan<byte> value)
    {
        WriteTag(output, field, 2);
        WriteVarint(output, (ulong)value.Length);
        output.Write(value);
    }

    public static void WriteString(IBufferWriter<byte> output, int field, string value) =>
        WriteBytes(output, field, Encoding.UTF8.GetBytes(value));

    public static byte[] FrameGrpc(ReadOnlySpan<byte> message)
    {
        var result = new byte[checked(message.Length + 5)];
        BinaryPrimitives.WriteInt32BigEndian(result.AsSpan(1, 4), message.Length);
        message.CopyTo(result.AsSpan(5));
        return result;
    }

    public static ReadOnlySpan<byte> ReadGrpcMessage(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 5 || frame[0] != 0)
        {
            throw new InvalidDataException("Unsupported gRPC response frame.");
        }

        int length = BinaryPrimitives.ReadInt32BigEndian(frame.Slice(1, 4));
        if (length < 0 || length > frame.Length - 5)
        {
            throw new InvalidDataException("Incomplete gRPC response frame.");
        }

        return frame.Slice(5, length);
    }

    public static ulong ReadVarint(ReadOnlySpan<byte> data, ref int offset)
    {
        ulong value = 0;
        for (int shift = 0; shift < 64; shift += 7)
        {
            if (offset >= data.Length)
            {
                throw new EndOfStreamException("Unexpected end of protobuf varint.");
            }

            byte current = data[offset++];
            value |= (ulong)(current & 0x7f) << shift;
            if ((current & 0x80) == 0)
            {
                return value;
            }
        }

        throw new InvalidDataException("Protobuf varint is too long.");
    }

    public static ReadOnlySpan<byte> ReadLengthDelimited(ReadOnlySpan<byte> data, ref int offset)
    {
        int length = checked((int)ReadVarint(data, ref offset));
        if (length < 0 || offset > data.Length - length)
        {
            throw new InvalidDataException("Invalid protobuf length-delimited field.");
        }

        ReadOnlySpan<byte> result = data.Slice(offset, length);
        offset += length;
        return result;
    }

    public static string ReadString(ReadOnlySpan<byte> data, ref int offset) =>
        Encoding.UTF8.GetString(ReadLengthDelimited(data, ref offset));

    public static void Skip(ReadOnlySpan<byte> data, ref int offset, int wireType)
    {
        switch (wireType)
        {
            case 0:
                _ = ReadVarint(data, ref offset);
                break;
            case 1:
                offset = checked(offset + 8);
                break;
            case 2:
                _ = ReadLengthDelimited(data, ref offset);
                break;
            case 5:
                offset = checked(offset + 4);
                break;
            default:
                throw new InvalidDataException($"Unsupported protobuf wire type {wireType}.");
        }

        if (offset > data.Length)
        {
            throw new EndOfStreamException("Unexpected end of protobuf field.");
        }
    }

    private static void WriteVarintField(IBufferWriter<byte> output, int field, ulong value)
    {
        WriteTag(output, field, 0);
        WriteVarint(output, value);
    }

    private static void WriteTag(IBufferWriter<byte> output, int field, int wireType) =>
        WriteVarint(output, checked((ulong)((field << 3) | wireType)));

    private static void WriteVarint(IBufferWriter<byte> output, ulong value)
    {
        Span<byte> bytes = stackalloc byte[10];
        int count = 0;
        while (value >= 0x80)
        {
            bytes[count++] = (byte)(value | 0x80);
            value >>= 7;
        }

        bytes[count++] = (byte)value;
        output.Write(bytes[..count]);
    }
}
