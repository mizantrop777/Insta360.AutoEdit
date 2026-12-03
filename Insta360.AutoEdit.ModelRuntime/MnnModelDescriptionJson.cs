using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.ModelRuntime;

/// <summary>Explicit native bridge wire contract, without reflection-based DTO materialization.</summary>
public static class MnnModelDescriptionJson
{
    public static MnnModelDescription? Parse(string json)
    {
        using var input = new StringReader(json);
        using var reader = new JsonTextReader(input) { DateParseHandling = DateParseHandling.None };
        var token = JToken.ReadFrom(reader);
        while (reader.Read())
            if (reader.TokenType != JsonToken.Comment) throw new JsonReaderException("Unexpected model metadata content.");
        if (token.Type == JTokenType.Null) return null;
        var obj = token as JObject ?? throw new JsonSerializationException("Model metadata must be an object.");
        var ok = Field(obj, "Ok");
        if (ok is not null && ok.Type != JTokenType.Boolean) throw new JsonSerializationException("Ok must be boolean.");
        return new(ok?.Value<bool>() ?? false, Tensors(Field(obj, "Inputs"))!, Tensors(Field(obj, "Outputs"))!,
            OptionalInt(Field(obj, "RequestedBackend")), OptionalInt(Field(obj, "RequestedPrecision")),
            IntArray(Field(obj, "ExecutionBackends")), OptionalInt(Field(obj, "RequestedGpuMode")));
    }

    private static JToken? Field(JObject obj, string name) => obj.GetValue(name, StringComparison.OrdinalIgnoreCase);
    private static int? OptionalInt(JToken? t) => t is null || t.Type == JTokenType.Null ? null : checked((int)Integer(t));
    private static long Integer(JToken t) => t.Type == JTokenType.Integer ? t.Value<long>()
        : throw new JsonSerializationException("Expected integer model metadata.");
    private static string? Text(JToken? t) => t is null || t.Type == JTokenType.Null ? null
        : t.Type == JTokenType.String ? t.Value<string>() : throw new JsonSerializationException("Expected string model metadata.");
    private static int[]? IntArray(JToken? t) => t is null || t.Type == JTokenType.Null ? null
        : t is JArray a ? a.Select(v => checked((int)Integer(v))).ToArray()
        : throw new JsonSerializationException("Expected integer array model metadata.");
    private static MnnTensorInfo[]? Tensors(JToken? t)
    {
        if (t is null || t.Type == JTokenType.Null) return null;
        if (t is not JArray a) throw new JsonSerializationException("Expected tensor array.");
        return a.Select(v =>
        {
            var o = v as JObject ?? throw new JsonSerializationException("Expected tensor object.");
            return new MnnTensorInfo(Text(Field(o, "Name"))!, Text(Field(o, "DimensionType"))!, Text(Field(o, "ScalarType"))!,
                OptionalInt(Field(o, "TypeCode")) ?? 0, OptionalInt(Field(o, "TypeBits")) ?? 0,
                OptionalInt(Field(o, "Lanes")) ?? 0, Field(o, "Bytes") is { } bytes ? Integer(bytes) : 0,
                IntArray(Field(o, "Shape"))!);
        }).ToArray();
    }
}
