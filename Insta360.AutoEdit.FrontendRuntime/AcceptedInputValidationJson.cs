using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.FrontendRuntime;

internal static class AcceptedInputValidationJson
{
    internal static byte[] Write(AcceptedInputValidationReport v)
    {
        if (!double.IsFinite(v.SourceDurationSeconds) || !double.IsFinite(v.SourceFramesPerSecond))
            throw new JsonSerializationException("Non-finite validation report timing.");
        var o = new JObject
        {
            ["SchemaVersion"] = v.SchemaVersion, ["Status"] = v.Status, ["PreparationId"] = v.PreparationId,
            ["SourceName"] = v.SourceName, ["SourceDurationSeconds"] = v.SourceDurationSeconds,
            ["SourceFramesPerSecond"] = v.SourceFramesPerSecond, ["Width"] = v.Width, ["Height"] = v.Height,
            ["OriginalPaths"] = new JArray(v.OriginalPaths), ["CalibrationProfile"] = v.CalibrationProfile,
            ["Frames"] = new JArray(v.Frames.Select(f => new JObject { ["SourceFrameIndex"] = f.SourceFrameIndex, ["RgbSha256"] = f.RgbSha256 })),
            ["BatchReceipts"] = new JArray(v.BatchReceipts), ["PhonePixelParityClaimed"] = v.PhonePixelParityClaimed
        };
        return Encoding.UTF8.GetBytes(o.ToString(Formatting.Indented));
    }
}
