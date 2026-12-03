namespace Insta360.AutoEdit.MobileCompat.Templates;
/// <summary>Public2.34.7 EditorHttpApi endpoints. Selection resolves a fresh
/// getMusicUrl response, as MusicRepository.getBgmStruct does on Android.</summary>
public sealed class MusicLibraryApiClient
{
    private readonly HttpClient _http;
    public MusicLibraryApiClient(HttpClient http)
    {
        _http=http;_http.BaseAddress??=TemplateApiClient.MobileBaseAddress;
        foreach(var (name,value) in new[]{("X-APP","oner_android"),("X-APP-VERSION","2.34.7"),("X-Language","en_US"),("X-Country","RU")})
            if(!_http.DefaultRequestHeaders.Contains(name))_http.DefaultRequestHeaders.Add(name,value);
    }
    public async Task<MusicLibraryCategories> CategoriesAsync(CancellationToken token=default)=>
        await GetAsync("app/service/music/getCategoryList",TemplateJsonContracts.Default.InstaApiResultMusicLibraryCategories,token).ConfigureAwait(false);
    public async Task<MusicLibraryItems> ItemsAsync(long categoryId,CancellationToken token=default)=>
        await GetAsync("app/service/music/getMusicList?categoryId="+categoryId.ToString(System.Globalization.CultureInfo.InvariantCulture),TemplateJsonContracts.Default.InstaApiResultMusicLibraryItems,token).ConfigureAwait(false);
    // KMPMusicLibraryNetworkManager.getRecommendMusic, original2.34.7.
    // Recommendation responses use data.musics, independently of category data.list.
    public Task<MusicLibraryRecommendations> RecommendedAsync(string tag,string musicSource="all",string? selectedMusicId=null,CancellationToken token=default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);ArgumentException.ThrowIfNullOrWhiteSpace(musicSource);
        string path="app/service/music/recommend?tag="+Uri.EscapeDataString(tag)+"&musicSource="+Uri.EscapeDataString(musicSource);
        if(!string.IsNullOrEmpty(selectedMusicId))path+="&selectMusicId="+Uri.EscapeDataString(selectedMusicId);
        return GetAsync(path,TemplateJsonContracts.Default.InstaApiResultMusicLibraryRecommendations,token);
    }
    public async Task<Uri> MediaUrlAsync(MusicInfo track,CancellationToken token=default)
    {
        string path="app/service/music/getMusicUrl?musicIdStr="+Uri.EscapeDataString(MusicLibraryText.Id(track))+"&musicSource="+Uri.EscapeDataString(MusicLibraryText.Source(track));
        var result=await GetAsync(path,TemplateJsonContracts.Default.InstaApiResultMusicLibraryUrl,token).ConfigureAwait(false);
        if(!Uri.TryCreate(result.Media?.Url,UriKind.Absolute,out var uri)||uri.Scheme is not ("http" or "https"))throw new InvalidDataException("Сервер не предоставил ссылку на выбранную музыку.");
        return uri;
    }
    private async Task<T> GetAsync<T>(string path,TemplateWireContract<InstaApiResult<T>> type,CancellationToken token)
    {
        using var response=await _http.GetAsync(path,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);response.EnsureSuccessStatusCode();
        var result=await response.Content.ReadTemplateJsonAsync(type,token).ConfigureAwait(false)??throw new InvalidDataException("Музыкальный каталог вернул пустой ответ.");
        if(result.Code!=0)throw new TemplateApiException(result.Code,result.ErrorMessage??"Музыкальный каталог недоступен.",result.RequestId);
        return result.Data??throw new InvalidDataException("В ответе отсутствуют данные музыкального каталога.");
    }
}
