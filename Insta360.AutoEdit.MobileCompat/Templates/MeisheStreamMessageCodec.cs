using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.MobileCompat.Templates;

/// <summary>Line-delimited worker protocol. Explicit fields avoid runtime DTO discovery.</summary>
public sealed record MeisheStreamMessage(string? Event, int? Count, int? Frames, int? Version, string? Message);

public static class MeisheStreamMessageCodec
{
    public static MeisheStreamMessage Read(string json)
    {
        using var input = new StringReader(json);
        using var reader = new Newtonsoft.Json.JsonTextReader(input)
            { DateParseHandling = Newtonsoft.Json.DateParseHandling.None };
        var o = Newtonsoft.Json.Linq.JObject.Load(reader);
        while (reader.Read())
            if (reader.TokenType != Newtonsoft.Json.JsonToken.Comment)
                throw new Newtonsoft.Json.JsonReaderException("Unexpected worker message content.");
        return new(Text(o["event"]), Number(o["count"]), Number(o["frames"]), Number(o["version"]), Text(o["message"]));
    }

    public static string Ready() => Write(new("ready", null, null, 1, null));
    public static string Frame(int count) => Write(new("frame", count, null, null, null));
    public static string Done(int frames) => Write(new("done", null, frames, null, null));
    public static string Error(string message) => Write(new("error", null, null, null, message));

    private static string Write(MeisheStreamMessage m)
    {
        var o = new Newtonsoft.Json.Linq.JObject { ["event"] = m.Event };
        if (m.Count is { } count) o["count"] = count;
        if (m.Frames is { } frames) o["frames"] = frames;
        if (m.Version is { } version) o["version"] = version;
        if (m.Message is { } message) o["message"] = message;
        return o.ToString(Newtonsoft.Json.Formatting.None);
    }

    private static int? Number(Newtonsoft.Json.Linq.JToken? t) => t is null || t.Type == Newtonsoft.Json.Linq.JTokenType.Null
        ? null : t.Type == Newtonsoft.Json.Linq.JTokenType.Integer ? t.Value<int>()
        : throw new Newtonsoft.Json.JsonSerializationException("Worker count must be an integer.");
    private static string? Text(Newtonsoft.Json.Linq.JToken? t) => t is null || t.Type == Newtonsoft.Json.Linq.JTokenType.Null
        ? null : t.Type == Newtonsoft.Json.Linq.JTokenType.String ? t.Value<string>()
        : throw new Newtonsoft.Json.JsonSerializationException("Worker event/message must be a string.");
}
