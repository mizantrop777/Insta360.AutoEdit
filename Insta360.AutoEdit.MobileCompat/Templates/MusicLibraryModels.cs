using Newtonsoft.Json;
namespace Insta360.AutoEdit.MobileCompat.Templates;
public sealed class MusicLibraryCategory
{
    [JsonProperty("categoryId")]public long Id {get;init;}
    [JsonProperty("categoryName")]public Dictionary<string,string>? Names {get;init;}
    [JsonProperty("categoryIcon")]public string? Icon {get;init;}
    [JsonProperty("sort")]public int Sort {get;init;}
    public string Name=>MusicLibraryText.Localize(Names,Id.ToString());
    public override string ToString()=>Name;
}
public sealed class MusicLibraryCategories
{
    [JsonProperty("categoryList")]public List<MusicLibraryCategory> Categories {get;init;}=[];
}
public sealed class MusicLibraryItems
{
    [JsonProperty("list")]public List<MusicInfo> Items {get;init;}=[];
}
public sealed class MusicLibraryRecommendations
{
    [JsonProperty("musics")]public List<MusicInfo> Items {get;init;}=[];
}
public sealed class MusicLibraryUrl
{
    [JsonProperty("musicUrl")]public MusicLibraryMediaUrl? Media {get;init;}
}
public sealed class MusicLibraryMediaUrl
{
    [JsonProperty("bgmUrl")]public string? Url {get;init;}
}
public static class MusicLibraryText
{
    public static string Localize(IReadOnlyDictionary<string,string>? values,string fallback)=>
        values is null?fallback:values.TryGetValue("ru_RU",out var ru)&&!string.IsNullOrWhiteSpace(ru)?ru:
        values.TryGetValue("en_US",out var en)&&!string.IsNullOrWhiteSpace(en)?en:values.Values.FirstOrDefault(v=>!string.IsNullOrWhiteSpace(v))??fallback;
    public static string Id(MusicInfo item)=>!string.IsNullOrWhiteSpace(item.MusicIdString)?item.MusicIdString:item.MusicId.ToString(System.Globalization.CultureInfo.InvariantCulture);
    public static string Source(MusicInfo item)=>string.IsNullOrWhiteSpace(item.MusicSource)?"all":item.MusicSource;
    public static string Name(MusicInfo item)=>Localize(item.MusicName,Id(item));
}
