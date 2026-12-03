using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public static class MeisheFilterStreamJobCodec
{
    public static byte[] Write(MeisheFilterStreamJob v)
    {
        ArgumentNullException.ThrowIfNull(v);
        var job = new JObject
        {
            ["Version"] = v.Version, ["SdkLibraryPath"] = v.SdkLibraryPath, ["SdkLicensePath"] = v.SdkLicensePath,
            ["WorkDirectory"] = v.WorkDirectory, ["OutputPath"] = v.OutputPath,
            ["Width"] = v.Width, ["Height"] = v.Height, ["FrameRate"] = v.FrameRate,
            ["TotalFrames"] = v.TotalFrames, ["BitRate"] = v.BitRate,
            ["Effects"] = v.Effects is null ? null : new JArray(v.Effects.Select(e => new JObject
            {
                ["InstanceId"] = e.InstanceId, ["PackageId"] = e.PackageId, ["PackagePath"] = e.PackagePath,
                ["LicensePath"] = e.LicensePath, ["StartMilliseconds"] = Finite(e.StartMilliseconds),
                ["EndMilliseconds"] = Finite(e.EndMilliseconds), ["RightOpen"] = e.RightOpen,
                ["ReuseKey"] = e.ReuseKey, ["Caption"] = e.Caption is null ? null : new JObject { ["FontPaths"] = e.Caption.FontPaths is null ? null : new JArray(e.Caption.FontPaths) },
                ["Priority"] = e.Priority
            })),
            ["Transitions"] = v.Transitions is null ? null : new JArray(v.Transitions.Select(t => new JObject
            {
                ["InstanceId"] = t.InstanceId, ["PackageId"] = t.PackageId, ["PackagePath"] = t.PackagePath,
                ["LicensePath"] = t.LicensePath, ["StartMilliseconds"] = Finite(t.StartMilliseconds),
                ["DurationMilliseconds"] = t.DurationMilliseconds, ["ClipIndex"] = t.ClipIndex
            })),
            ["CaptionBoundaryMarginPixels"] = Finite(v.CaptionBoundaryMarginPixels)
        };
        return Encoding.UTF8.GetBytes(job.ToString(Formatting.None));
    }

    public static MeisheFilterStreamJob Read(byte[] json)
    {
        using var input = new MemoryStream(json, writable: false);
        using var text = new StreamReader(input, Encoding.UTF8);
        using var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None };
        var token = JToken.ReadFrom(reader);
        while (reader.Read()) if (reader.TokenType != JsonToken.Comment) throw new JsonReaderException("Unexpected stream job content.");
        if (token.Type == JTokenType.Null) throw new InvalidDataException("Missing Meishe stream job.");
        var o = Object(token);
        return new(Int(o, "Version"), Str(o, "SdkLibraryPath")!, Str(o, "SdkLicensePath")!, Str(o, "WorkDirectory")!,
            Str(o, "OutputPath")!, Int(o, "Width"), Int(o, "Height"), Int(o, "FrameRate"), Int(o, "TotalFrames"), Long(o["BitRate"]),
            o["Effects"] is null || o["Effects"]!.Type == JTokenType.Null ? null! : Array(o["Effects"]!).Select(v =>
            {
                var e = Object(v);
                var caption = e["Caption"];
                return new MeisheFilterStreamEffect(Str(e, "InstanceId")!, Str(e, "PackageId")!, Str(e, "PackagePath")!, Str(e, "LicensePath")!,
                    Number(e["StartMilliseconds"]), Number(e["EndMilliseconds"]), Bool(e["RightOpen"]), Str(e, "ReuseKey"),
                    caption is null || caption.Type == JTokenType.Null ? null : new MeisheStreamCaption(
                        Object(caption)["FontPaths"] is { Type: not JTokenType.Null } fonts ? Array(fonts).Select(v => StringValue(v)!).ToArray() : null!),
                    Int(e, "Priority"));
            }).ToArray(),
            o["Transitions"] is null || o["Transitions"]!.Type == JTokenType.Null ? null : Array(o["Transitions"]!).Select(v =>
            {
                var t = Object(v);
                return new MeisheStreamTransition(Str(t, "InstanceId")!, Str(t, "PackageId")!, Str(t, "PackagePath")!, Str(t, "LicensePath")!,
                    Number(t["StartMilliseconds"]), Int(t, "DurationMilliseconds"), Int(t, "ClipIndex", -1));
            }).ToArray(), checked((float)Number(o["CaptionBoundaryMarginPixels"], 4)));
    }

    private static JObject Object(JToken t) => t as JObject ?? throw new JsonSerializationException("Expected stream job object.");
    private static JArray Array(JToken t) => t as JArray ?? throw new JsonSerializationException("Expected stream job array.");
    private static string? Str(JObject o, string name) => StringValue(o[name]);
    private static string? StringValue(JToken? t) => t is null || t.Type == JTokenType.Null ? null
        : t.Type == JTokenType.String ? t.Value<string>() : throw new JsonSerializationException("Expected stream job string.");
    private static long Long(JToken? t) => t is null ? 0 : t.Type == JTokenType.Integer ? t.Value<long>()
        : throw new JsonSerializationException("Expected stream job integer.");
    private static int Int(JObject o, string key, int fallback = 0) => o[key] is { } t ? checked((int)Long(t)) : fallback;
    private static bool Bool(JToken? t) => t is null ? false : t.Type == JTokenType.Boolean ? t.Value<bool>()
        : throw new JsonSerializationException("Expected stream job boolean.");
    private static double Number(JToken? t, double fallback = 0) => t is null ? fallback
        : t.Type is JTokenType.Float or JTokenType.Integer ? Finite(t.Value<double>())
        : throw new JsonSerializationException("Expected stream job number.");
    private static double Finite(double v) => double.IsFinite(v) ? v : throw new JsonSerializationException("Non-finite stream job number.");
}
