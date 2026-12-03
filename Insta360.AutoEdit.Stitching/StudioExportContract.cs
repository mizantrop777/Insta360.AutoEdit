using System.Buffers;

namespace Insta360.AutoEdit.Stitching;

/// <summary>
/// Exact protobuf fields recovered from Studio's service.Export contract.
/// Values that have not yet been observed in a real Studio request remain
/// nullable so the serializer cannot silently invent defaults.
/// </summary>
public sealed record StudioExportRequestContract
{
    public required string Uuid { get; init; }
    public required StudioExportClipContract Clip { get; init; }
    public required StudioExportParametersContract Parameters { get; init; }
    public string? JsonSetting { get; init; }
    public string? GroupUuid { get; init; }
    public int? BaseViewCount { get; init; }
}

public sealed record StudioExportClipContract
{
    public required IReadOnlyList<string> SourceFiles { get; init; }
    public IReadOnlyList<string> FileNames { get; init; } = [];
    public int? SourceGroupType { get; init; }
    public string? GroupIdentifier { get; init; }
    public string? GroupName { get; init; }
    public int? GroupStartIndex { get; init; }
    public StudioTimelineContract? Timeline { get; init; }
    public StudioStitchingContract? Stitching { get; init; }
    public int? SourceFileType { get; init; }
    public bool? IsPanoSource { get; init; }
}

public sealed record StudioTimelineContract
{
    public double? TrimStartMs { get; init; }
    public double? TrimEndMs { get; init; }
    public double? DurationMs { get; init; }
    public double? MediaTrimStartMs { get; init; }
    public double? MediaTrimEndMs { get; init; }
    public IReadOnlyList<StudioViewSegmentContract> ViewSegments { get; init; } = [];
}

public sealed record StudioViewSegmentContract
{
    public int? Type { get; init; }
    public string? Id { get; init; }
    public IReadOnlyList<StudioViewDataContract> KeyPoints { get; init; } = [];
}

public sealed record StudioViewDataContract
{
    public float? Yaw { get; init; }
    public float? Pitch { get; init; }
    public float? Roll { get; init; }
    public float? FieldOfView { get; init; }
    public float? Distance { get; init; }
    public double? SourceTime { get; init; }
    public int? KeyFrameType { get; init; }
    public float? Alpha { get; init; }
}

public sealed record StudioStitchingContract
{
    public bool? EnableStabilization { get; init; }
    public bool? EnableDynamicStitching { get; init; }
    public bool? EnableOpticalFlowStitching { get; init; }
    public float? CustomBlendAngle { get; init; }
    public string? OptimizedOffset { get; init; }
    public int? ShellType { get; init; }
    public int? UserRotateDegrees { get; init; }
    public uint? ProjectionLayout { get; init; }
    public bool? EnableAiStitching { get; init; }
    public int? ViewDirection { get; init; }
    public bool? EnableCameraMovement { get; init; }
}

public sealed record StudioExportParametersContract
{
    public required string Path { get; init; }
    public string? DestinationDirectory { get; init; }
    public int? ExportType { get; init; }
    public StudioResolutionContract? Resolution { get; init; }
    public StudioFrameRateContract? FrameRate { get; init; }
    public int? EncodeType { get; init; }
    public long? EncodeBitrate { get; init; }
    public bool? IsSpherical { get; init; }
    public bool? HasAudio { get; init; }
    public bool? IsExportPano { get; init; }
    public bool? IsScreenshotExport { get; init; }
    public double? ScreenshotTargetTimeMs { get; init; }
    public bool? EnableAiStitching30 { get; init; }
}

public sealed record StudioResolutionContract(int Width, int Height);

public sealed record StudioFrameRateContract(int Numerator, int Denominator);

public static class StudioExportContractSerializer
{
    public static byte[] Serialize(StudioExportRequestContract request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Uuid))
        {
            throw new ArgumentException("Studio export UUID is required.", nameof(request));
        }

        if (request.Clip.SourceFiles.Count == 0 || request.Clip.SourceFiles.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("At least one valid source file is required.", nameof(request));
        }

        var output = new ArrayBufferWriter<byte>();
        ProtoWire.WriteString(output, 1, request.Uuid);
        ProtoWire.WriteBytes(output, 2, SerializeExportClipInfo(request.Clip));
        ProtoWire.WriteBytes(output, 3, SerializeExportParameters(request.Parameters));
        WriteString(output, 4, request.JsonSetting);
        WriteString(output, 7, request.GroupUuid);
        WriteInt32(output, 8, request.BaseViewCount);
        return output.WrittenSpan.ToArray();
    }

    private static ReadOnlySpan<byte> SerializeExportClipInfo(StudioExportClipContract clip)
    {
        var clipInfo = new ArrayBufferWriter<byte>();
        ProtoWire.WriteBytes(clipInfo, 1, SerializeSourceGroup(clip));
        if (clip.Timeline is not null)
        {
            ProtoWire.WriteBytes(clipInfo, 2, SerializeTimeline(clip.Timeline));
        }

        if (clip.Stitching is not null)
        {
            ProtoWire.WriteBytes(clipInfo, 3, SerializeStitching(clip.Stitching));
        }

        WriteInt32(clipInfo, 8, clip.SourceFileType);
        WriteBool(clipInfo, 19, clip.IsPanoSource);

        var exportClipInfo = new ArrayBufferWriter<byte>();
        ProtoWire.WriteBytes(exportClipInfo, 1, clipInfo.WrittenSpan);
        return exportClipInfo.WrittenSpan;
    }

    private static ReadOnlySpan<byte> SerializeSourceGroup(StudioExportClipContract clip)
    {
        var output = new ArrayBufferWriter<byte>();
        foreach (string path in clip.SourceFiles)
        {
            ProtoWire.WriteString(output, 1, path);
        }

        foreach (string name in clip.FileNames)
        {
            ProtoWire.WriteString(output, 2, name);
        }

        WriteInt32(output, 4, clip.SourceGroupType);
        WriteString(output, 5, clip.GroupIdentifier);
        WriteString(output, 6, clip.GroupName);
        WriteInt32(output, 7, clip.GroupStartIndex);

        return output.WrittenSpan;
    }

    private static ReadOnlySpan<byte> SerializeTimeline(StudioTimelineContract timeline)
    {
        var output = new ArrayBufferWriter<byte>();
        WriteDouble(output, 1, timeline.TrimStartMs);
        WriteDouble(output, 2, timeline.TrimEndMs);
        foreach (StudioViewSegmentContract segment in timeline.ViewSegments)
        {
            ProtoWire.WriteBytes(output, 3, SerializeViewSegment(segment));
        }

        WriteDouble(output, 6, timeline.DurationMs);
        WriteDouble(output, 7, timeline.MediaTrimEndMs);
        WriteDouble(output, 8, timeline.MediaTrimStartMs);
        return output.WrittenSpan;
    }

    private static ReadOnlySpan<byte> SerializeViewSegment(StudioViewSegmentContract segment)
    {
        var output = new ArrayBufferWriter<byte>();
        WriteInt32(output, 1, segment.Type);
        WriteString(output, 2, segment.Id);
        foreach (StudioViewDataContract point in segment.KeyPoints)
        {
            ProtoWire.WriteBytes(output, 3, SerializeViewData(point));
        }

        return output.WrittenSpan;
    }

    private static ReadOnlySpan<byte> SerializeViewData(StudioViewDataContract point)
    {
        var output = new ArrayBufferWriter<byte>();
        WriteFloat(output, 1, point.Yaw);
        WriteFloat(output, 2, point.Pitch);
        WriteFloat(output, 3, point.Roll);
        WriteFloat(output, 4, point.FieldOfView);
        WriteFloat(output, 5, point.Distance);
        WriteDouble(output, 6, point.SourceTime);
        WriteInt32(output, 7, point.KeyFrameType);
        WriteFloat(output, 8, point.Alpha);
        return output.WrittenSpan;
    }

    private static ReadOnlySpan<byte> SerializeStitching(StudioStitchingContract stitching)
    {
        var output = new ArrayBufferWriter<byte>();
        WriteBool(output, 1, stitching.EnableStabilization);
        WriteBool(output, 3, stitching.EnableDynamicStitching);
        WriteBool(output, 4, stitching.EnableOpticalFlowStitching);
        WriteFloat(output, 16, stitching.CustomBlendAngle);
        WriteString(output, 17, stitching.OptimizedOffset);
        WriteInt32(output, 25, stitching.ShellType);
        WriteInt32(output, 29, stitching.UserRotateDegrees);
        if (stitching.ProjectionLayout is { } projectionLayout)
        {
            ProtoWire.WriteInt64(output, 32, projectionLayout);
        }

        WriteBool(output, 37, stitching.EnableAiStitching);
        WriteInt32(output, 53, stitching.ViewDirection);
        WriteBool(output, 55, stitching.EnableCameraMovement);
        return output.WrittenSpan;
    }

    private static ReadOnlySpan<byte> SerializeExportParameters(StudioExportParametersContract parameters)
    {
        if (string.IsNullOrWhiteSpace(parameters.Path))
        {
            throw new ArgumentException("Studio export destination path is required.", nameof(parameters));
        }

        var output = new ArrayBufferWriter<byte>();
        ProtoWire.WriteString(output, 1, parameters.Path);
        WriteString(output, 2, parameters.DestinationDirectory);
        WriteInt32(output, 3, parameters.ExportType);
        if (parameters.Resolution is { } resolution)
        {
            var value = new ArrayBufferWriter<byte>();
            ProtoWire.WriteInt32(value, 1, resolution.Width);
            ProtoWire.WriteInt32(value, 2, resolution.Height);
            ProtoWire.WriteBytes(output, 4, value.WrittenSpan);
        }

        if (parameters.FrameRate is { } frameRate)
        {
            var value = new ArrayBufferWriter<byte>();
            ProtoWire.WriteInt32(value, 1, frameRate.Denominator);
            ProtoWire.WriteInt32(value, 2, frameRate.Numerator);
            ProtoWire.WriteBytes(output, 5, value.WrittenSpan);
        }

        WriteInt32(output, 6, parameters.EncodeType);
        WriteInt64(output, 7, parameters.EncodeBitrate);
        WriteBool(output, 11, parameters.IsSpherical);
        WriteBool(output, 14, parameters.HasAudio);
        WriteBool(output, 21, parameters.IsExportPano);
        WriteBool(output, 29, parameters.IsScreenshotExport);
        WriteDouble(output, 30, parameters.ScreenshotTargetTimeMs);
        WriteBool(output, 32, parameters.EnableAiStitching30);
        return output.WrittenSpan;
    }

    private static void WriteString(IBufferWriter<byte> output, int field, string? value)
    {
        if (value is not null)
        {
            ProtoWire.WriteString(output, field, value);
        }
    }

    private static void WriteBool(IBufferWriter<byte> output, int field, bool? value)
    {
        if (value is { } actual)
        {
            ProtoWire.WriteBool(output, field, actual);
        }
    }

    private static void WriteInt32(IBufferWriter<byte> output, int field, int? value)
    {
        if (value is { } actual)
        {
            ProtoWire.WriteInt32(output, field, actual);
        }
    }

    private static void WriteInt64(IBufferWriter<byte> output, int field, long? value)
    {
        if (value is { } actual)
        {
            ProtoWire.WriteInt64(output, field, actual);
        }
    }

    private static void WriteFloat(IBufferWriter<byte> output, int field, float? value)
    {
        if (value is { } actual)
        {
            ProtoWire.WriteFloat(output, field, actual);
        }
    }

    private static void WriteDouble(IBufferWriter<byte> output, int field, double? value)
    {
        if (value is { } actual)
        {
            ProtoWire.WriteDouble(output, field, actual);
        }
    }
}
