using System.Buffers.Binary;
using System.Text;

namespace Insta360.AutoEdit.MobileCompat.Container;

public static class Insta360ExtraInfoFrameType
{
    public const byte Metadata = 1;
    public const byte EditorData = 18;
    public const byte ForwardDirection = 20;
    public const byte Apei = 26;
}

public sealed record Insta360ExtraInfoFrame(byte Type, byte Flags, long Offset, int Length);

public sealed class Insta360ExtraInfoReader : IDisposable
{
    private const int V2TailSize = 40;
    private const int V3TailSize = 72;
    private const int V3FrameFooterSize = 6;
    private const string ContainerUuid = "8db42d694ccc418790edff439fe026bf";

    private readonly FileStream _stream;

    private Insta360ExtraInfoReader(
        FileStream stream,
        int version,
        long startPosition,
        long totalSize,
        IReadOnlyList<Insta360ExtraInfoFrame> frames)
    {
        _stream = stream;
        Version = version;
        StartPosition = startPosition;
        TotalSize = totalSize;
        Frames = frames;
    }

    public int Version { get; }

    public long StartPosition { get; }

    public long TotalSize { get; }

    public IReadOnlyList<Insta360ExtraInfoFrame> Frames { get; }

    public static Insta360ExtraInfoReader Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            FileOptions.RandomAccess);

        try
        {
            return TryReadV3(stream) ?? TryReadV2(stream) ??
                throw new InvalidDataException("The file has no supported Insta360 extra-info V2/V3 trailer.");
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    public Insta360ExtraInfoFrame? FindLastFrame(byte type)
    {
        return Frames.LastOrDefault(frame => frame.Type == type);
    }

    public bool TryReadFrame(byte type, out byte[] payload)
    {
        Insta360ExtraInfoFrame? frame = FindLastFrame(type);
        if (frame is null)
        {
            payload = [];
            return false;
        }

        payload = ReadFrame(frame);
        return true;
    }

    public bool TryReadCameraApei(out byte[] payload) =>
        TryReadFrame(Insta360ExtraInfoFrameType.Apei, out payload);

    public byte[] ReadFrame(byte type)
    {
        Insta360ExtraInfoFrame frame = FindLastFrame(type) ??
            throw new InvalidDataException($"Extra-info frame type {type} was not found.");
        return ReadFrame(frame);
    }

    public byte[] ReadFrame(Insta360ExtraInfoFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (!Frames.Contains(frame))
        {
            throw new ArgumentException("The frame does not belong to this reader.", nameof(frame));
        }

        byte[] payload = GC.AllocateUninitializedArray<byte>(frame.Length);
        ReadExactlyAt(frame.Offset, payload);
        return payload;
    }

    public void Dispose()
    {
        _stream.Dispose();
    }

    private static Insta360ExtraInfoReader? TryReadV3(FileStream stream)
    {
        if (stream.Length < V3TailSize)
        {
            return null;
        }

        Span<byte> tail = stackalloc byte[V3TailSize];
        ReadExactlyAt(stream, stream.Length - V3TailSize, tail);
        uint totalSize = BinaryPrimitives.ReadUInt32LittleEndian(tail[32..]);
        uint version = BinaryPrimitives.ReadUInt32LittleEndian(tail[36..]);
        if (version != 3 || !HasContainerUuid(tail[40..72]))
        {
            return null;
        }

        if (totalSize < V3TailSize || totalSize > stream.Length)
        {
            throw new InvalidDataException("Invalid Insta360 V3 extra-info size.");
        }

        long start = stream.Length - totalSize;
        long cursor = stream.Length - V3TailSize;
        var reverseFrames = new List<Insta360ExtraInfoFrame>();
        Span<byte> footer = stackalloc byte[V3FrameFooterSize];

        while (cursor > start)
        {
            if (cursor - V3FrameFooterSize < start)
            {
                throw new InvalidDataException("Truncated Insta360 V3 frame footer.");
            }

            long footerPosition = cursor - V3FrameFooterSize;
            ReadExactlyAt(stream, footerPosition, footer);
            byte flags = footer[0];
            byte type = footer[1];
            uint unsignedLength = BinaryPrimitives.ReadUInt32LittleEndian(footer[2..]);
            if (unsignedLength > int.MaxValue)
            {
                throw new InvalidDataException("Insta360 V3 frame length exceeds the mobile reader limit.");
            }

            long payloadPosition = footerPosition - unsignedLength;
            if (payloadPosition < start)
            {
                throw new InvalidDataException("Insta360 V3 frame points outside extra-info.");
            }

            if (type == 0 && flags == 0)
            {
                throw new InvalidDataException("Nested dirty-data V3 tails are not supported yet.");
            }

            reverseFrames.Add(new Insta360ExtraInfoFrame(type, flags, payloadPosition, (int)unsignedLength));
            cursor = payloadPosition;
        }

        if (cursor != start)
        {
            throw new InvalidDataException("Insta360 V3 frames do not fill the declared extra-info region.");
        }

        reverseFrames.Reverse();
        return new Insta360ExtraInfoReader(stream, 3, start, totalSize, reverseFrames);
    }

    private static Insta360ExtraInfoReader? TryReadV2(FileStream stream)
    {
        if (stream.Length < V2TailSize)
        {
            return null;
        }

        Span<byte> tail = stackalloc byte[V2TailSize];
        ReadExactlyAt(stream, stream.Length - V2TailSize, tail);
        uint payloadSize = BinaryPrimitives.ReadUInt32LittleEndian(tail);
        uint version = BinaryPrimitives.ReadUInt32LittleEndian(tail[4..]);
        if (version != 2 || !HasContainerUuid(tail[8..40]))
        {
            return null;
        }

        long totalSize = payloadSize + V2TailSize;
        if (payloadSize > int.MaxValue || totalSize > stream.Length)
        {
            throw new InvalidDataException("Invalid Insta360 V2 extra-info size.");
        }

        long start = stream.Length - totalSize;
        Insta360ExtraInfoFrame[] frames =
        [
            new Insta360ExtraInfoFrame(
                Type: Insta360ExtraInfoFrameType.Metadata,
                Flags: 2,
                Offset: start,
                Length: (int)payloadSize)
        ];
        return new Insta360ExtraInfoReader(stream, 2, start, totalSize, frames);
    }

    private static bool HasContainerUuid(ReadOnlySpan<byte> bytes)
    {
        return bytes.Length == ContainerUuid.Length &&
            Encoding.ASCII.GetString(bytes).Equals(ContainerUuid, StringComparison.Ordinal);
    }

    private void ReadExactlyAt(long offset, Span<byte> buffer)
    {
        ReadExactlyAt(_stream, offset, buffer);
    }

    private static void ReadExactlyAt(FileStream stream, long offset, Span<byte> buffer)
    {
        int totalRead = 0;
        while (totalRead < buffer.Length)
        {
            int read = RandomAccess.Read(
                stream.SafeFileHandle,
                buffer[totalRead..],
                checked(offset + totalRead));
            if (read == 0)
            {
                throw new EndOfStreamException(
                    $"Expected {buffer.Length} bytes at offset {offset}, got {totalRead}.");
            }

            totalRead += read;
        }
    }
}
