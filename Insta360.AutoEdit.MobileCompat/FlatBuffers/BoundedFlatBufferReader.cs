using System.Buffers.Binary;
using System.Text;

namespace Insta360.AutoEdit.MobileCompat.FlatBuffers;

// Only validates the structures explicitly visited by the caller. This is not a
// schema verifier for unknown fields. Only confirmed sample fields are decoded.
internal readonly ref struct BoundedFlatBufferReader(ReadOnlySpan<byte> data)
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly ReadOnlySpan<byte> _data = data;

    public int Root => Indirect(0);

    private ReadOnlySpan<byte> Slice(long offset, long size)
    {
        if (offset < 0 || size < 0 || offset > _data.Length || size > _data.Length - offset)
        {
            throw new InvalidDataException($"FlatBuffer range {offset}+{size} exceeds {_data.Length} bytes.");
        }

        return _data.Slice((int)offset, (int)size);
    }

    private ushort UInt16(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(Slice(offset, 2));
    private uint UInt32(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(Slice(offset, 4));
    private int Int32(int offset) => BinaryPrimitives.ReadInt32LittleEndian(Slice(offset, 4));

    public int Indirect(int offset)
    {
        uint relative = UInt32(offset);
        if (relative < 4)
        {
            throw new InvalidDataException($"Invalid FlatBuffer uoffset at {offset}.");
        }

        long target = (long)offset + relative;
        Slice(target, 4);
        return (int)target;
    }

    public (int VTable, int FieldCount, int ObjectSize) Table(int offset)
    {
        // soffset_t is signed: deduplicated vtables can follow their tables.
        int distance = Int32(offset);
        if (distance == 0)
        {
            throw new InvalidDataException($"FlatBuffer table at {offset} has no vtable offset.");
        }

        long vtable = (long)offset - distance;
        Slice(vtable, 4);
        int size = UInt16((int)vtable);
        int objectSize = UInt16((int)vtable + 2);
        if (size < 4 || (size & 1) != 0 || objectSize < 4)
        {
            throw new InvalidDataException($"Invalid FlatBuffer table at {offset}.");
        }

        Slice(vtable, size);
        Slice(offset, objectSize);
        int count = (size - 4) / 2;
        for (int i = 0; i < count; i++)
        {
            int field = UInt16((int)vtable + 4 + i * 2);
            if (field != 0 && (field < 4 || field >= objectSize))
            {
                throw new InvalidDataException($"Invalid field {i} in FlatBuffer table at {offset}.");
            }
        }

        return ((int)vtable, count, objectSize);
    }

    private int? Field(int table, int index, int width)
    {
        var info = Table(table);
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        if (index >= info.FieldCount)
        {
            return null;
        }

        int field = UInt16(info.VTable + 4 + index * 2);
        if (field == 0)
        {
            return null;
        }

        if (width > info.ObjectSize - field)
        {
            throw new InvalidDataException($"Field {index} extends beyond its FlatBuffer table.");
        }

        return table + field;
    }

    public int? Int32Field(int table, int index) => Field(table, index, 4) is int p ? Int32(p) : null;

    public float? SingleField(int table, int index) => Field(table, index, 4) is int p
        ? BinaryPrimitives.ReadSingleLittleEndian(Slice(p, 4)) : null;

    public bool? BooleanField(int table, int index) => Field(table, index, 1) is int p ? Slice(p, 1)[0] != 0 : null;

    public int? TableField(int table, int index) => Field(table, index, 4) is int p ? Indirect(p) : null;

    public float[] SingleStruct(int table, int index, int count)
    {
        int size = checked(count * 4);
        if (Field(table, index, size) is not int p)
            throw new InvalidDataException($"Required inline structure {index} is missing.");
        var values = new float[count];
        for (int i = 0; i < count; i++)
            values[i] = BinaryPrimitives.ReadSingleLittleEndian(Slice(p + i * 4, 4));
        return values;
    }

    public float[] SingleVector(int table, int index)
    {
        if (Field(table, index, 4) is not int field) return [];
        int vector = Indirect(field);
        uint count = UInt32(vector);
        ReadOnlySpan<byte> bytes = Slice((long)vector + 4, (long)count * 4);
        var values = new float[(int)count];
        for (int i = 0; i < values.Length; i++)
            values[i] = BinaryPrimitives.ReadSingleLittleEndian(bytes.Slice(i * 4, 4));
        return values;
    }


    public (int Start, int Count) TableVector(int table, int index)
    {
        if (Field(table, index, 4) is not int field)
        {
            return (0, 0);
        }

        int vector = Indirect(field);
        uint count = UInt32(vector);
        Slice((long)vector + 4, (long)count * 4);
        return (vector + 4, (int)count);
    }

    public string? StringField(int table, int index)
    {
        if (Field(table, index, 4) is not int field)
        {
            return null;
        }

        int str = Indirect(field);
        uint count = UInt32(str);
        ReadOnlySpan<byte> bytes = Slice((long)str + 4, (long)count + 1);
        if (bytes[^1] != 0)
        {
            throw new InvalidDataException("FlatBuffer string has no null terminator.");
        }

        try
        {
            return StrictUtf8.GetString(bytes[..^1]);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException("FlatBuffer string is not UTF-8.", exception);
        }
    }

    public MobilePanoTableSnapshot Snapshot(int table)
    {
        var info = Table(table);
        ushort[] offsets = new ushort[info.FieldCount];
        for (int i = 0; i < offsets.Length; i++)
        {
            offsets[i] = UInt16(info.VTable + 4 + i * 2);
        }

        return new(table, Array.AsReadOnly(offsets), Slice(table, info.ObjectSize).ToArray());
    }
}
