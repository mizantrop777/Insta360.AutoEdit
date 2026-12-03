using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.MobileCompat.Templates;

internal sealed record TemplateWireContract<T>(Func<JToken?,T?> Read, Func<T?,JToken> Write);
internal static class TemplateJsonCodec
{
    internal static T? Deserialize<T>(string json, TemplateWireContract<T> contract)
    {
        using var text = new StringReader(json);
        using var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None };
        var root = JToken.ReadFrom(reader);
        while(reader.Read()) if(reader.TokenType != JsonToken.Comment) throw new JsonReaderException("Unexpected catalog JSON content.");
        return contract.Read(root);
    }
    internal static T? Deserialize<T>(byte[] json, TemplateWireContract<T> contract) => Deserialize(Encoding.UTF8.GetString(json),contract);
    internal static string Serialize<T>(T value, TemplateWireContract<T> contract) => contract.Write(value).ToString(Formatting.None);
    internal static byte[] SerializeToUtf8Bytes<T>(T value, TemplateWireContract<T> contract) => Encoding.UTF8.GetBytes(Serialize(value,contract));
    internal static async Task<T?> DeserializeAsync<T>(Stream stream, TemplateWireContract<T> contract, CancellationToken token=default)
    {
        using var text = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks:true, leaveOpen:true);
        return Deserialize(await text.ReadToEndAsync(token).ConfigureAwait(false),contract);
    }
    internal static async Task SerializeAsync<T>(Stream stream,T value,TemplateWireContract<T> contract,CancellationToken token=default)
    {
        token.ThrowIfCancellationRequested();
        await stream.WriteAsync(SerializeToUtf8Bytes(value,contract),token).ConfigureAwait(false);
    }
    internal static async Task<T?> ReadTemplateJsonAsync<T>(this HttpContent content,TemplateWireContract<T> contract,CancellationToken token=default) =>
        Deserialize(await content.ReadAsStringAsync(token).ConfigureAwait(false),contract);
}

internal static partial class TemplateExplicitContracts
{
    internal static InstaApiResult<T>? ReadApi<T>(JToken? token, Func<JToken?,T?> read)
    {
        if(token is null || token.Type==JTokenType.Null)return null;
        var o=Object(token);
        return new(){Code=ReadInt(o["code"]??new JValue(0)),Data=read(o["data"]),ErrorData=Raw(o["errorData"]),ErrorMessage=ReadString(o["errorMsg"]),RequestId=ReadString(o["requestId"])};
    }
    internal static JToken WriteApi<T>(InstaApiResult<T>? value,Func<T?,JToken> write) => value is null ? JValue.CreateNull() : new JObject
    { ["code"]=value.Code,["data"]=write(value.Data),["errorData"]=value.ErrorData?.DeepClone(),["errorMsg"]=value.ErrorMessage,["requestId"]=value.RequestId };
    internal static MaterialResourceResponse? ReadMaterialResourceResponse(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null;var o=Object(token);
        return new(){Sticker=ReadTemplateStickerData(o["sticker"]),Material=ReadMaterialArchiveResource(o["material"])};
    }
    internal static MaterialArchiveResource? ReadMaterialArchiveResource(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null;var o=Object(token);
        return new(){Uuid=ReadString(o["uuid"]),RemotePackageUrl=ReadString(o["remotePackageUrl"])};
    }
    internal static JToken Write(MaterialResourceResponse? v)=>v is null?JValue.CreateNull():new JObject{["sticker"]=Write(v.Sticker),["material"]=Write(v.Material)};
    internal static JToken Write(MaterialArchiveResource? v)=>v is null?JValue.CreateNull():new JObject{["uuid"]=v.Uuid,["remotePackageUrl"]=v.RemotePackageUrl};
    internal static TemplateResourceOverrideReceipt? ReadReceipt(JToken? token)
    {
        if(token is null || token.Type==JTokenType.Null)return null;var o=Object(token);
        return new(ReadString(o["PackageId"])!,ReadString(o["RequestedFile"])!,ReadString(o["ActualFile"])!,ReadString(o["PackageSha256"])!,ReadString(o["LicenseSha256"])!,ReadString(o["SourceUrl"])!);
    }
    internal static JToken Write(TemplateResourceOverrideReceipt? v)=>v is null?JValue.CreateNull():new JObject
    { ["PackageId"]=v.PackageId,["RequestedFile"]=v.RequestedFile,["ActualFile"]=v.ActualFile,["PackageSha256"]=v.PackageSha256,["LicenseSha256"]=v.LicenseSha256,["SourceUrl"]=v.SourceUrl };
    internal static List<TemplateCategory>? ReadCategories(JToken? t)=>ReadList(t,x=>ReadTemplateCategory(x)!);
    internal static List<TemplateItemData>? ReadItems(JToken? t)=>ReadList(t,x=>ReadTemplateItemData(x)!);
    internal static JToken Write(List<TemplateCategory>? t)=>t is null?JValue.CreateNull():new JArray(t.Select(Write));
    internal static JToken Write(List<TemplateItemData>? t)=>t is null?JValue.CreateNull():new JArray(t.Select(Write));
}

internal sealed class TemplateJsonContracts
{
    internal static TemplateJsonContracts Default {get;}=new();
    private static TemplateWireContract<InstaApiResult<T>> Api<T>(Func<JToken?,T?> read,Func<T?,JToken> write)=>
        new(t=>TemplateExplicitContracts.ReadApi(t,read),v=>TemplateExplicitContracts.WriteApi(v,write));
    internal TemplateWireContract<InstaApiResult<ApiRandomTemplateData>> InstaApiResultApiRandomTemplateData {get;}=Api(TemplateExplicitContracts.ReadApiRandomTemplateData,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<ApiTemplateCategory>> InstaApiResultApiTemplateCategory {get;}=Api(TemplateExplicitContracts.ReadApiTemplateCategory,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<ApiTemplateList>> InstaApiResultApiTemplateList {get;}=Api(TemplateExplicitContracts.ReadApiTemplateList,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<MusicInfoResponse>> InstaApiResultMusicInfoResponse {get;}=Api(TemplateExplicitContracts.ReadMusicInfoResponse,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<MusicItemResultWrapper>> InstaApiResultMusicItemResultWrapper {get;}=Api(TemplateExplicitContracts.ReadMusicItemResultWrapper,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<MaterialResourceResponse>> InstaApiResultMaterialResourceResponse {get;}=Api(TemplateExplicitContracts.ReadMaterialResourceResponse,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<MusicLibraryCategories>> InstaApiResultMusicLibraryCategories {get;}=Api(TemplateExplicitContracts.ReadMusicLibraryCategories,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<MusicLibraryItems>> InstaApiResultMusicLibraryItems {get;}=Api(TemplateExplicitContracts.ReadMusicLibraryItems,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<MusicLibraryRecommendations>> InstaApiResultMusicLibraryRecommendations {get;}=Api(TemplateExplicitContracts.ReadMusicLibraryRecommendations,TemplateExplicitContracts.Write);
    internal TemplateWireContract<InstaApiResult<MusicLibraryUrl>> InstaApiResultMusicLibraryUrl {get;}=Api(TemplateExplicitContracts.ReadMusicLibraryUrl,TemplateExplicitContracts.Write);
    internal TemplateWireContract<TemplateItemData> TemplateItemData {get;}=new(TemplateExplicitContracts.ReadTemplateItemData,TemplateExplicitContracts.Write);
    internal TemplateWireContract<TemplateEffectData> TemplateEffectData {get;}=new(TemplateExplicitContracts.ReadTemplateEffectData,TemplateExplicitContracts.Write);
    internal TemplateWireContract<MusicItemResult> MusicItemResult {get;}=new(TemplateExplicitContracts.ReadMusicItemResult,TemplateExplicitContracts.Write);
    internal TemplateWireContract<MusicLibraryCategories> MusicLibraryCategories {get;}=new(TemplateExplicitContracts.ReadMusicLibraryCategories,TemplateExplicitContracts.Write);
    internal TemplateWireContract<MusicLibraryItems> MusicLibraryItems {get;}=new(TemplateExplicitContracts.ReadMusicLibraryItems,TemplateExplicitContracts.Write);
    internal TemplateWireContract<List<TemplateCategory>> ListTemplateCategory {get;}=new(TemplateExplicitContracts.ReadCategories,TemplateExplicitContracts.Write);
    internal TemplateWireContract<List<TemplateItemData>> ListTemplateItemData {get;}=new(TemplateExplicitContracts.ReadItems,TemplateExplicitContracts.Write);
    internal TemplateWireContract<TemplateResourceOverrideReceipt> TemplateResourceOverrideReceipt {get;}=new(TemplateExplicitContracts.ReadReceipt,TemplateExplicitContracts.Write);
}
