using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.Stitching;

/// <summary>Required worker evidence; a legacy worker cannot silently satisfy this profile.</summary>
public sealed record AcceptedFramePreparationReceipt(int CompletedFrameCount, string GpuVendor, string GpuRenderer)
{
    public static AcceptedFramePreparationReceipt Parse(string json, int expectedFrames,string expectedPreparationId=MediaSdkFrameBatch.AcceptedPreparationId)
    {
        if (expectedFrames is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(expectedFrames));
        if (string.IsNullOrWhiteSpace(json) || json.Length > 16 * 1024)
            throw new InvalidDataException("Нет подтверждения исполнения принятого рецепта.");
        try
        {
            var document = StrictJson.Parse(json);
            JToken root = document;
            string vendor = root.Required("gpuVendor").StringValue() ?? "";
            string renderer = root.Required("gpuRenderer").StringValue() ?? "";
            if (root.Required("preparationId").StringValue() != expectedPreparationId ||
                root.Required("completedFrameCount").Int32Value() != expectedFrames ||
                !root.Required("grayNearest").BooleanValue() || !root.Required("packedReadbackNearest").BooleanValue() ||
                root.Required("flowState").StringValue() != "computed-on-desktop-gpu" ||
                root.Required("phonePixelParityClaimed").BooleanValue() ||
                string.IsNullOrWhiteSpace(vendor) || string.IsNullOrWhiteSpace(renderer))
                throw new InvalidDataException("Worker не подтвердил полный принятый рецепт подготовки кадров.");
            return new(expectedFrames, vendor, renderer);
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException("Повреждено подтверждение подготовки кадров.", error);
        }
    }
}
