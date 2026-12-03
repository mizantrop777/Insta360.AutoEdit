using System.Text;
using Newtonsoft.Json;
internal static class InspectorJson
{
    internal static string Serialize(object? value,Formatting formatting=Formatting.None)=>InspectorValue.Wrap(value).ToString(formatting);
    internal static async Task SerializeAsync(Stream stream,object? value,Formatting formatting)
    {
        await stream.WriteAsync(Encoding.UTF8.GetBytes(Serialize(value,formatting))).ConfigureAwait(false);
    }
}
