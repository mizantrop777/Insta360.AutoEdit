using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public sealed partial class FrontendResultCache
{
    // Explicit wire contracts preserve schema 1 without reflection-based DTO discovery.
    private static JObject SourceJson(FrontendSourceIdentity s) => new()
    {
        ["FullPath"] = s.FullPath, ["Length"] = s.Length,
        ["LastWriteTimeUtcTicks"] = s.LastWriteTimeUtcTicks, ["FrameCount"] = s.FrameCount,
        ["FrameRate"] = s.FrameRate, ["Width"] = s.Width, ["Height"] = s.Height,
        ["ModelSetFingerprint"] = s.ModelSetFingerprint
    };

    private static FrontendSourceIdentity? ReadSource(JObject j) => j["Source"] is JObject s
        ? new(s.Value<string>("FullPath")!, s.Value<long>("Length"), s.Value<long>("LastWriteTimeUtcTicks"),
            s.Value<int>("FrameCount"), s.Value<double>("FrameRate"), s.Value<int>("Width"),
            s.Value<int>("Height"), s.Value<string>("ModelSetFingerprint")!) : null;

    private static JObject? ParseManifest(string text)
    {
        using var input = new StringReader(text);
        using var reader = new JsonTextReader(input) { DateParseHandling = DateParseHandling.None };
        var token = JToken.ReadFrom(reader);
        while (reader.Read())
            if (reader.TokenType != JsonToken.Comment)
                throw new JsonReaderException("Unexpected content after cache manifest.");
        return token.Type == JTokenType.Null ? null : token as JObject
            ?? throw new JsonSerializationException("Cache manifest must be an object.");
    }

    private static JObject CommonManifest(int version, FrontendSourceIdentity source, string file, long length, string sha) => new()
    {
        ["SchemaVersion"] = version, ["Source"] = SourceJson(source),
        ["PayloadFileName"] = file, ["PayloadLength"] = length, ["PayloadSha256"] = sha
    };

    private static string EncodeManifest(FrontendCacheManifest m)
    {
        var j = CommonManifest(m.SchemaVersion, m.Source, m.PayloadFileName, m.PayloadLength, m.PayloadSha256);
        j["VideoName"] = m.VideoName;
        j["TrimSections"] = new JArray(m.TrimSections.Select(r => new JObject { ["Start"] = r.Start, ["End"] = r.End }));
        return j.ToString(Formatting.None);
    }

    private static string EncodeManifest(PartialFrontendCacheManifest m)
    {
        var j = CommonManifest(m.SchemaVersion, m.Source, m.PayloadFileName, m.PayloadLength, m.PayloadSha256);
        j["StartFrameId"] = m.StartFrameId; j["StartFrameIndex"] = m.StartFrameIndex;
        return j.ToString(Formatting.None);
    }

    private static FrontendCacheManifest? DecodeMiddleManifest(string text)
    {
        var j = ParseManifest(text); if (j is null) return null; var source = ReadSource(j);
        if (source is null) return null;
        var ranges = (j["TrimSections"] as JArray)?.Select(r => new AutoEditFrameRange(r.Value<int>("Start"), r.Value<int>("End"))).ToArray();
        return new(j.Value<int>("SchemaVersion"), source, j.Value<string>("VideoName")!, ranges!,
            j.Value<string>("PayloadFileName")!, j.Value<long>("PayloadLength"), j.Value<string>("PayloadSha256")!);
    }

    private static PartialFrontendCacheManifest? DecodePartialManifest(string text)
    {
        var j = ParseManifest(text); if (j is null) return null; var source = ReadSource(j);
        return source is null ? null : new(j.Value<int>("SchemaVersion"), source,
            j.Value<int>("StartFrameId"), j.Value<int>("StartFrameIndex"), j.Value<string>("PayloadFileName")!,
            j.Value<long>("PayloadLength"), j.Value<string>("PayloadSha256")!);
    }
}
