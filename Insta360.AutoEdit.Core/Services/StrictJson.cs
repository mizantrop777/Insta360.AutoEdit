using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.Core.Services;

/// <summary>Strict JSON scalar contracts without DTO reflection or string-to-number coercion.</summary>
public static class StrictJson
{
    public static JToken Parse(string json)
    {
        using var text = new StringReader(json);
        using var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None, MaxDepth = 64 };
        var value = JToken.ReadFrom(reader);
        while (reader.Read()) throw new JsonReaderException("Unexpected trailing JSON content.");
        return value;
    }
    public static JToken Parse(byte[] bytes) => Parse(new UTF8Encoding(false,true).GetString(bytes));
    public static string CompactJson(this JToken? value) => (value ?? throw new InvalidOperationException("Missing JSON value.")).ToString(Formatting.None);
    public static byte[] Utf8Json(this JToken? value) => Encoding.UTF8.GetBytes(value.CompactJson());
    public static bool TryProperty(this JToken? value,string name,out JToken result)
    {
        if(value is not JObject o)throw new InvalidOperationException("Expected JSON object.");
        result=o[name]!;return result is not null;
    }
    public static int ArrayCount(this JToken? value) => value is JArray a ? a.Count : throw new InvalidOperationException("Expected JSON array.");
    public static IEnumerable<JProperty> ObjectProperties(this JToken? value) => value is JObject o ? o.Properties() : throw new InvalidOperationException("Expected JSON object.");
    public static JToken Parse(Stream stream)
    {
        using var reader=new StreamReader(stream,new UTF8Encoding(false,true),detectEncodingFromByteOrderMarks:true,leaveOpen:true);
        return Parse(reader.ReadToEnd());
    }
    public static JObject ObjectValue(this JToken? value)=>value as JObject ?? throw new InvalidOperationException("Expected JSON object.");
    public static JArray ArrayValue(this JToken? value)=>value as JArray ?? throw new InvalidOperationException("Expected JSON array.");
    public static JToken Required(this JToken? value, string name) => value is JObject o
        ? o[name] ?? throw new KeyNotFoundException(name)
        : throw new InvalidOperationException("Expected JSON object.");
    public static IEnumerable<JToken> ArrayItems(this JToken? value) => value is JArray a
        ? a : throw new InvalidOperationException("Expected JSON array.");
    public static JToken ArrayItem(this JToken? value,int index) => value is JArray a
        ? a[index] : throw new InvalidOperationException("Expected JSON array.");
    public static string? StringValue(this JToken? value) => value?.Type switch
    {
        JTokenType.Null => null, JTokenType.String => (string?)value,
        _ => throw new InvalidOperationException("Expected JSON string.")
    };
    public static bool BooleanValue(this JToken? value) => value?.Type == JTokenType.Boolean
        ? (bool)value : throw new InvalidOperationException("Expected JSON boolean.");
    public static long Int64Value(this JToken? value)
    {
        if(value?.Type != JTokenType.Integer) throw new InvalidOperationException("Expected JSON integer.");
        if(!long.TryParse(value.ToString(Formatting.None), NumberStyles.Integer, CultureInfo.InvariantCulture,out long result))
            throw new FormatException("JSON integer exceeds Int64 range.");
        return result;
    }
    public static int Int32Value(this JToken? value)
    {
        long result=value.Int64Value();
        return result is >=int.MinValue and <=int.MaxValue ? (int)result : throw new FormatException("JSON integer exceeds Int32 range.");
    }
    public static ulong UInt64Value(this JToken? value)
    {
        if(value?.Type!=JTokenType.Integer)throw new InvalidOperationException("Expected JSON unsigned integer.");
        return ulong.TryParse(value.ToString(Formatting.None),NumberStyles.Integer,CultureInfo.InvariantCulture,out ulong result)?result:throw new FormatException("JSON integer exceeds UInt64 range.");
    }
    public static uint UInt32Value(this JToken? value)
    {
        ulong result=value.UInt64Value();return result<=uint.MaxValue?(uint)result:throw new FormatException("JSON integer exceeds UInt32 range.");
    }
    public static byte ByteValue(this JToken? value)
    {
        ulong result=value.UInt64Value();return result<=byte.MaxValue?(byte)result:throw new FormatException("JSON integer exceeds byte range.");
    }
    public static ushort UInt16Value(this JToken? value)
    {
        ulong result=value.UInt64Value();return result<=ushort.MaxValue?(ushort)result:throw new FormatException("JSON integer exceeds UInt16 range.");
    }
    public static double DoubleValue(this JToken? value)
    {
        if (value?.Type is not (JTokenType.Integer or JTokenType.Float)) throw new InvalidOperationException("Expected JSON number.");
        return double.Parse(value.ToString(Formatting.None), CultureInfo.InvariantCulture);
    }
    public static float SingleValue(this JToken? value) => (float)value.DoubleValue();
}
