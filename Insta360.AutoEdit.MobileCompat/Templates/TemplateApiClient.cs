using System.Globalization;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateApiClient
{
    public static readonly Uri MobileBaseAddress = new("https://openapi.insta360.com/", UriKind.Absolute);

    private readonly HttpClient _httpClient;

    public TemplateApiClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
        _httpClient.BaseAddress ??= MobileBaseAddress;
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        // FrameworksRetrofitFactory / AkikoFrameworksConfig, APK 2.34.7.
        // Public catalog identity only: no phone IDs, account tokens or serials.
        if(!_httpClient.DefaultRequestHeaders.Contains("X-APP"))_httpClient.DefaultRequestHeaders.Add("X-APP","oner_android");
        if(!_httpClient.DefaultRequestHeaders.Contains("X-APP-VERSION"))_httpClient.DefaultRequestHeaders.Add("X-APP-VERSION","2.34.7");
        if(!_httpClient.DefaultRequestHeaders.Contains("X-Language"))_httpClient.DefaultRequestHeaders.Add("X-Language","en_US");
        if(!_httpClient.DefaultRequestHeaders.Contains("X-Country"))_httpClient.DefaultRequestHeaders.Add("X-Country","RU");
    }

    // Current 2.34.7 PanoAutoFrame -> AiFilmRequest -> TemplateApiServices.
    // The older editor2.oneclickfilm API below has additional query parameters.
    public async Task<IReadOnlyList<TemplateCategory>> GetAutoFrameCategoriesAsync(CancellationToken cancellationToken=default)
    {
        var result=await GetAutoFrameAsync("app/service/project/templateAi/categories",
            TemplateJsonContracts.Default.InstaApiResultApiTemplateCategory,cancellationToken).ConfigureAwait(false);
        ThrowIfApiFailed(result);return result.Data?.Categories??[];
    }

    public async Task<IReadOnlyList<TemplateItemData>> GetAutoFrameItemsAsync(int categoryId,CancellationToken cancellationToken=default)
    {
        var result=await GetAutoFrameAsync("app/service/project/templateAi/getItems?category_id="+
            categoryId.ToString(CultureInfo.InvariantCulture)+"&page_size=100&page_number=1",
            TemplateJsonContracts.Default.InstaApiResultApiTemplateList,cancellationToken).ConfigureAwait(false);
        ThrowIfApiFailed(result);return result.Data?.Items??[];
    }

    // AiFilmRandomTemplateHelper: initial new-project template, not a category's
    // first card and not the separate scene-recommendation endpoint.
    public async Task<TemplateItemData?> GetAutoFrameRandomAsync(CancellationToken cancellationToken=default)
    {
        var result=await GetAutoFrameAsync("app/service/project/templateAi/getRandomItem",
            TemplateJsonContracts.Default.InstaApiResultApiRandomTemplateData,cancellationToken).ConfigureAwait(false);
        ThrowIfApiFailed(result);return result.Data?.Item;
    }

    public async Task<TemplateItemData?> GetAutoFrameRecommendedAsync(string scene,CancellationToken cancellationToken=default)
    {
        var result=await GetAutoFrameAsync("app/service/project/templateAi/getRecommendItem?user_scene="+Uri.EscapeDataString(scene),
            TemplateJsonContracts.Default.InstaApiResultApiRandomTemplateData,cancellationToken).ConfigureAwait(false);
        ThrowIfApiFailed(result);return result.Data?.Item;
    }

    private async Task<T> GetAutoFrameAsync<T>(string path,TemplateWireContract<T> type,
        CancellationToken cancellationToken)
    {
        using var response=await _httpClient.GetAsync(path,HttpCompletionOption.ResponseHeadersRead,cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadTemplateJsonAsync(type,cancellationToken).ConfigureAwait(false)
            ??throw new InvalidDataException("Insta360 AutoFrame API returned an empty response.");
    }

    public async Task<TemplateItemData?> GetRecommendedTemplateAsync(
        RecommendTemplateParameters parameters,
        int algorithmGroup = RecommendTemplateParameters.ControlAlgorithmGroup,
        CancellationToken cancellationToken = default)
    {
        InstaApiResult<ApiRandomTemplateData> result = await GetAsync(
            "app/service/project/templateAi/getRecommendItem",
            parameters,
            algorithmGroup,
            extraParameters: null,
            TemplateJsonContracts.Default.InstaApiResultApiRandomTemplateData,
            cancellationToken).ConfigureAwait(false);

        ThrowIfApiFailed(result);
        TemplateItemData? item = result.Data?.Item;
        if (item is not null)
        {
            item.AlgorithmRecommended = result.Data?.AlgorithmRecommended;
        }

        return item;
    }

    public async Task<IReadOnlyList<TemplateCategory>> GetCategoriesAsync(
        RecommendTemplateParameters parameters,
        int algorithmGroup = RecommendTemplateParameters.ControlAlgorithmGroup,
        CancellationToken cancellationToken = default)
    {
        InstaApiResult<ApiTemplateCategory> result = await GetAsync(
            "app/service/project/templateAi/categories",
            parameters,
            algorithmGroup,
            extraParameters: null,
            TemplateJsonContracts.Default.InstaApiResultApiTemplateCategory,
            cancellationToken).ConfigureAwait(false);

        ThrowIfApiFailed(result);
        return result.Data?.Categories ?? [];
    }

    public async Task<IReadOnlyList<TemplateItemData>> GetItemsAsync(
        int categoryId,
        RecommendTemplateParameters parameters,
        int algorithmGroup = RecommendTemplateParameters.ControlAlgorithmGroup,
        CancellationToken cancellationToken = default)
    {
        KeyValuePair<string, string?>[] page =
        [
            new("category_id", categoryId.ToString(CultureInfo.InvariantCulture)),
            new("page_number", "1"),
            new("page_size", "500")
        ];
        InstaApiResult<ApiTemplateList> result = await GetAsync(
            "app/service/project/templateAi/getItems",
            parameters,
            algorithmGroup,
            page,
            TemplateJsonContracts.Default.InstaApiResultApiTemplateList,
            cancellationToken).ConfigureAwait(false);

        ThrowIfApiFailed(result);
        return result.Data?.Items ?? [];
    }

    public async Task<TemplateEffectData?> GetTemplateDetailsAsync(
        TemplateItemData template,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (string.IsNullOrWhiteSpace(template.TemplateFileUrl))
        {
            return null;
        }

        using HttpResponseMessage response = await _httpClient.GetAsync(
            template.TemplateFileUrl,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadTemplateJsonAsync(
            TemplateJsonContracts.Default.TemplateEffectData,
            cancellationToken).ConfigureAwait(false);
    }

    // Current APK editor2 StoryApi.getMaterialMeisheData, exact UUID lookup.
    public async Task<MaterialResourceResponse?> GetMaterialResourceAsync(string uuid,CancellationToken token=default)
    {
        var result=await GetAutoFrameAsync("app/project/beautyPhoto/v2/getMaterials?uuid="+Uri.EscapeDataString(uuid),
            TemplateJsonContracts.Default.InstaApiResultMaterialResourceResponse,token).ConfigureAwait(false);
        ThrowIfApiFailed(result);return result.Data;
    }

    public async Task<MusicItemResult> GetMusicItemAsync(
        long musicId,
        string language = "en_US",
        CancellationToken cancellationToken = default)
    {
        string path = "app/service/music/getMusicInfo?musicIdStr=" +
            Uri.EscapeDataString(musicId.ToString(CultureInfo.InvariantCulture)) +
            "&musicSource=all";
        using HttpResponseMessage response = await _httpClient.GetAsync(
            path,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        InstaApiResult<MusicInfoResponse>? result = await response.Content.ReadTemplateJsonAsync(
            TemplateJsonContracts.Default.InstaApiResultMusicInfoResponse,
            cancellationToken).ConfigureAwait(false);
        if (result is null)
        {
            throw new InvalidDataException("Insta360 music API returned an empty response.");
        }

        ThrowIfApiFailed(result);
        MusicInfo music = result.Data?.MusicInfo ??
            throw new TemplateApiException(-100, "musicInfo is null", result.RequestId);
        return ConvertMusicInfo(music, language);
    }

    private async Task<T> GetAsync<T>(
        string path,
        RecommendTemplateParameters parameters,
        int algorithmGroup,
        IReadOnlyList<KeyValuePair<string, string?>>? extraParameters,
        TemplateWireContract<T> jsonTypeInfo,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        List<KeyValuePair<string, string?>> query = extraParameters?.ToList() ?? [];
        query.Add(new("new_template_type", RecommendTemplateParameters.RequestTypes));
        query.Add(new("algo_group", algorithmGroup.ToString(CultureInfo.InvariantCulture)));
        if (parameters.RequiredClipCount is int clipCount)
        {
            query.Add(new("require_clip_count", clipCount.ToString(CultureInfo.InvariantCulture)));
        }

        query.Add(new("user_scene", parameters.UserScene));
        query.Add(new("ratio", parameters.Ratio));
        query.Add(new("algo_segment_length", parameters.AlgorithmSegmentLength.ToString(CultureInfo.InvariantCulture)));

        string queryString = string.Join(
            "&",
            query.Select(item => $"{Uri.EscapeDataString(item.Key)}={Uri.EscapeDataString(item.Value ?? string.Empty)}"));
        using HttpResponseMessage response = await _httpClient.GetAsync(
            $"{path}?{queryString}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        T? result = await response.Content.ReadTemplateJsonAsync(jsonTypeInfo, cancellationToken).ConfigureAwait(false);
        return result ?? throw new InvalidDataException("Insta360 template API returned an empty response.");
    }

    private static void ThrowIfApiFailed<T>(InstaApiResult<T> result)
    {
        if (result.Code != 0)
        {
            throw new TemplateApiException(result.Code, result.ErrorMessage, result.RequestId);
        }
    }

    private static MusicItemResult ConvertMusicInfo(MusicInfo source, string language)
    {
        string name = GetLocalizedValue(source.MusicName, language);
        string author = GetLocalizedValue(source.MusicAuthor, language);
        long idString = long.TryParse(source.MusicIdString, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedId)
            ? parsedId
            : source.MusicId;
        return new MusicItemResult
        {
            Id = source.MusicId,
            IdString = idString,
            Author = author,
            CategoryId = source.CategoryId ?? 0,
            Cover = source.CoverUrl,
            Duration = source.Duration ?? 0,
            Name = name,
            OrderIndex = source.Sort ?? 0,
            Url = source.BgmUrl,
            StuckPointJson = source.StuckPointJson
        };
    }

    private static string GetLocalizedValue(
        IReadOnlyDictionary<string, string>? values,
        string language)
    {
        if (values is null || values.Count == 0)
        {
            return string.Empty;
        }

        if (values.TryGetValue(language, out string? selected))
        {
            return selected;
        }

        return values.Values.FirstOrDefault() ?? string.Empty;
    }
}
