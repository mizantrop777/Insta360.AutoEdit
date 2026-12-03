namespace Insta360.AutoEdit.MobileCompat.FlatBuffers;

/// <summary>
/// Structural decoding of AutoPanoCut editor.bin/forward.bin, NOT APEI oneShot.pb.
/// Field numbers are zero based. Unknown semantics deliberately retain field numbers.
/// </summary>
public static class MobilePanoProposalsBufferCodec
{
    public const int SupportedVersion = 20240117;
    public static MobilePanoProposalsBuffer Load(string path) => Parse(File.ReadAllBytes(path));

    public static MobilePanoProposalsBuffer Parse(ReadOnlySpan<byte> data)
    {
        var reader = new BoundedFlatBufferReader(data);
        int root = reader.Root;
        if (reader.Int32Field(root, 0) != 1 || reader.Int32Field(root, 1) != SupportedVersion ||
            reader.Int32Field(root, 2) != SupportedVersion)
            throw new InvalidDataException("Unsupported AutoPano proposal buffer format/version.");
        var vector = reader.TableVector(root, 3);
        var proposals = new List<MobilePanoProposal>();
        // Do not allocate from untrusted counts until the complete vector is bounded.
        for (int i = 0; i < vector.Count; i++)
        {
            int table = reader.Indirect(vector.Start + i * 4);
            int?[] scalarFields = new int?[6];
            for (int field = 0; field < scalarFields.Length; field++)
            {
                scalarFields[field] = reader.Int32Field(table, field);
            }

            var samples = reader.TableVector(table, 7);
            var tables = new List<MobilePanoTableSnapshot>();
            var positions = new List<MobilePanoPosition>();
            for (int j = 0; j < samples.Count; j++)
            {
                int position = reader.Indirect(samples.Start + j * 4);
                tables.Add(reader.Snapshot(position));
                positions.Add(ReadPosition(reader, position));
            }

            proposals.Add(new(
                reader.Snapshot(table),
                Array.AsReadOnly(scalarFields),
                reader.StringField(table, 6),
                tables.AsReadOnly()) { Positions = positions.AsReadOnly(), OnChest=reader.BooleanField(table,8) ?? false });
        }

        return new(
            reader.Snapshot(root),
            reader.Int32Field(root, 0),
            reader.Int32Field(root, 1),
            reader.Int32Field(root, 2),
            proposals.AsReadOnly());
    }

    private static MobilePanoPosition ReadPosition(BoundedFlatBufferReader reader, int table)
    {
        // Current2.34.7 Serialize::DeserializeFromBuffer0x36e3238, numeric
        // block0x36e35c0..0x36e36c8; same20240117 format as earlier fixtures.
        // Bbox is an INLINE four-float struct, widened to cv::Rect_<double>.
        float[] bounds = reader.SingleStruct(table, 1, 4);
        var weights = new List<KeyValuePair<int, float>>();
        var vector = reader.TableVector(table, 9);
        for (int i = 0; i < vector.Count; i++)
        {
            int weight = reader.Indirect(vector.Start + i * 4);
            weights.Add(new(reader.Int32Field(weight, 0) ?? 0, reader.SingleField(weight, 1) ?? 0));
        }
        int? render = reader.TableField(table, 12);
        float[] viewValues = new float[7];
        for (int i = 0; i < viewValues.Length; i++)
            viewValues[i] = render is int v ? reader.SingleField(v, i + 1) ?? 0 : -1;
        var view = new MobilePanoStoredRenderView(render.HasValue,
            render is int r ? reader.Int32Field(r, 0) ?? 0 : -1, Array.AsReadOnly(viewValues));
        return new(reader.Int32Field(table, 0) ?? 0,
            new(bounds[0], bounds[1], bounds[2], bounds[3]),
            reader.SingleField(table, 2) ?? 0, reader.SingleField(table, 3) ?? 0,
            reader.Int32Field(table, 4) ?? 0, reader.Int32Field(table, 5) ?? 0,
            reader.BooleanField(table, 6) ?? false, reader.BooleanField(table, 7) ?? false,
            reader.StringField(table, 8), weights.AsReadOnly(),
            Array.AsReadOnly(reader.SingleVector(table, 10)), Array.AsReadOnly(reader.SingleVector(table, 11)), view);
    }
}

public sealed record MobilePanoProposalsBuffer(
    MobilePanoTableSnapshot Root,
    int? RootField0,
    int? VersionField1,
    int? VersionField2,
    IReadOnlyList<MobilePanoProposal> Proposals);

public sealed record MobilePanoProposal(
    MobilePanoTableSnapshot Table,
    IReadOnlyList<int?> Int32Fields0To5,
    string? Field6Text,
    IReadOnlyList<MobilePanoTableSnapshot> Field7Tables)
{
    public IReadOnlyList<MobilePanoPosition> Positions { get; init; } = [];
    public bool OnChest { get; init; }

    // Confirmed by Serialize::DeserializeFromBuffer (0x2e9df58), the
    // ProposalPano constructor (0x2e8332c), getters and explicit setter calls.
    // Native FlatBuffers scalar defaults are zero; raw absent slots stay null.
    public int FrameHeight => Int32Fields0To5[0] ?? 0;
    public int FrameWidth => Int32Fields0To5[1] ?? 0;
    public int ProposalId => Int32Fields0To5[2] ?? 0;
    public int FramesPerSecond => Int32Fields0To5[3] ?? 0;
    public int TrackerId => Int32Fields0To5[4] ?? 0;
    public int StopStatus => Int32Fields0To5[5] ?? 0;
    public string? VideoName => Field6Text;
}

/// <summary>
/// Bounds-checked table envelope. References inside ObjectBytes are NOT followed or
/// validated without a confirmed schema; offsets are absolute in the original buffer.
/// ObjectBytes is a copy, so the input buffer is not retained.
/// </summary>
public sealed record MobilePanoTableSnapshot(
    int Offset,
    IReadOnlyList<ushort> FieldOffsets,
    ReadOnlyMemory<byte> ObjectBytes);


/// <summary>Exact serialized float32 bounding box, widened by native to doubles.
/// Coordinates are source analysis-frame pixels; no thumbnail scaling is applied.</summary>
public readonly record struct MobilePanoBoundingBox(float X, float Y, float Width, float Height);

/// <summary>Confirmed PosPano field types. Unconfirmed scalar/vector meanings
/// deliberately retain field numbers instead of guessed labels.</summary>
public sealed record MobilePanoPosition(int FrameIndex, MobilePanoBoundingBox Bounds,
    float ScalarField2, float ScalarField3, int Int32Field4, int Int32Field5,
    bool BooleanField6, bool BooleanField7, string? ClassName,
    IReadOnlyList<KeyValuePair<int, float>> Weights, IReadOnlyList<float> VectorField10,
    IReadOnlyList<float> VectorField11, MobilePanoStoredRenderView StoredRenderView);

/// <summary>Optional serialized view. A present table filled with -1 values is
/// still a sentinel, not a calculated camera. Absence and default-zero slots
/// remain distinguishable. Field semantics beyond layout are not assumed.</summary>
public sealed record MobilePanoStoredRenderView(bool IsPresent, int Int32Field0, IReadOnlyList<float> FloatFields1To7);
