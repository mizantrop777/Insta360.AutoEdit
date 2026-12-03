using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class InstaApiResult<T>
{
    [JsonProperty("code")]
    public int Code { get; init; }

    [JsonProperty("data")]
    public T? Data { get; init; }

    [JsonProperty("errorData")]
    public JToken? ErrorData { get; init; }

    [JsonProperty("errorMsg")]
    public string? ErrorMessage { get; init; }

    [JsonProperty("requestId")]
    public string? RequestId { get; init; }
}

public sealed class ApiRandomTemplateData
{
    [JsonProperty("item")]
    public TemplateItemData? Item { get; init; }

    [JsonProperty("algo_recommend")]
    public bool? AlgorithmRecommended { get; init; }
}

public sealed class ApiTemplateCategory
{
    [JsonProperty("categories")]
    public List<TemplateCategory>? Categories { get; init; }
}

public sealed class ApiTemplateList
{
    [JsonProperty("list")]
    public List<TemplateItemData>? Items { get; init; }

    [JsonProperty("page_number")]
    public int? PageNumber { get; init; }

    [JsonProperty("page_size")]
    public int? PageSize { get; init; }

    [JsonProperty("total_count")]
    public int? TotalCount { get; init; }

    [JsonProperty("total_page")]
    public int? TotalPages { get; init; }
}

public sealed class TemplateCategory
{
    [JsonProperty("id")]
    public int Id { get; init; }

    [JsonProperty("name")]
    public string Name { get; init; } = string.Empty;

    [JsonProperty("icon")]
    public string Icon { get; init; } = string.Empty;

    [JsonProperty("order_index")]
    public int OrderIndex { get; init; }

    [JsonProperty("count")]
    public int Count { get; init; }
}

public sealed class TemplateItemData
{
    [JsonProperty("app_platform")]
    public string? AppPlatform { get; init; }

    [JsonProperty("category_id")]
    public int CategoryId { get; init; }

    [JsonProperty("cover")]
    public string? Cover { get; init; }

    [JsonProperty("vertical_cover")]
    public string? VerticalCover { get; init; }

    [JsonProperty("demo_video_url")]
    public string? DemoVideoUrl { get; init; }

    [JsonProperty("demo_webp_url")]
    public string? DemoWebpUrl { get; init; }

    [JsonProperty("description")]
    public string? Description { get; init; }

    [JsonProperty("enabled")]
    public bool? Enabled { get; init; }

    [JsonProperty("end_videos")]
    public List<TemplateStartEndVideoData>? EndVideos { get; init; }

    [JsonProperty("id")]
    public long Id { get; init; }

    [JsonProperty("modify_time")]
    public long? ModifyTime { get; init; }

    [JsonProperty("name")]
    public string? Name { get; init; }

    [JsonProperty("template_file_url")]
    public string? TemplateFileUrl { get; init; }

    [JsonProperty("new_template_type")]
    public string? NewTemplateType { get; init; }

    [JsonProperty("template_material_count")]
    public int? TemplateMaterialCount { get; init; }

    [JsonProperty("order_index")]
    public int? OrderIndex { get; init; }

    [JsonProperty("recommend_score")]
    public double? RecommendScore { get; init; }

    [JsonProperty("start_videos")]
    public List<TemplateStartEndVideoData>? StartVideos { get; init; }

    [JsonProperty("sticker_list")]
    public List<TemplateStickerData>? StickerList { get; init; }

    [JsonProperty("subhead")]
    public string? Subhead { get; init; }

    [JsonProperty("resLibId")]
    public int? ResourceLibraryId { get; init; }

    [JsonProperty("resourceZipUrl")]
    public string? ResourceZipUrl { get; init; }

    [JsonProperty("musicIds")]
    public string? MusicIds { get; init; }

    [JsonProperty("user_nickname")]
    public string? UserNickname { get; init; }

    [JsonProperty("fixed_ratio_enabled")]
    public bool? FixedRatioEnabled { get; init; }

    [JsonProperty("usedMusicId")]
    public long? UsedMusicId { get; set; }

    [JsonProperty("userScene")]
    public string? UserScene { get; init; }

    [JsonProperty("style_tags")]
    public string? StyleTags { get; init; }

    [JsonProperty("algo_recommend")]
    public bool? AlgorithmRecommended { get; set; }
}

public sealed class TemplateStartEndVideoData
{
    [JsonProperty("video_ratio")]
    public string? VideoRatio { get; init; }

    [JsonProperty("video_url")]
    public string? VideoUrl { get; init; }
}

public sealed class TemplateStickerData
{
    [JsonProperty("id")]
    public int? Id { get; init; }

    [JsonProperty("item_id")]
    public int? ItemId { get; init; }

    [JsonProperty("sticker_file")]
    public string? StickerFile { get; init; }

    [JsonProperty("sticker_fonts")]
    public List<string>? StickerFonts { get; init; }

    [JsonProperty("sticker_type")]
    public string? StickerType { get; init; }

    [JsonProperty("sticker_url")]
    public string? StickerUrl { get; init; }

    [JsonProperty("cover_small")]
    public string? SmallCover { get; init; }

    [JsonProperty("sticker_category")]
    public TemplateLocalizedName? StickerCategory { get; init; }

    [JsonProperty("sticker_name")]
    public TemplateLocalizedName? StickerName { get; init; }

    [JsonProperty("is_only_filter_effect")]
    public bool IsOnlyFilterEffect { get; init; }
}

public sealed class TemplateLocalizedName
{
    [JsonProperty("it_IT")]
    public string? Italian { get; init; }

    [JsonProperty("ru_RU")]
    public string? Russian { get; init; }

    [JsonProperty("zh_TW")]
    public string? TraditionalChinese { get; init; }

    [JsonProperty("ko_KR")]
    public string? Korean { get; init; }

    [JsonProperty("en_US")]
    public string? English { get; init; }

    [JsonProperty("es_ES")]
    public string? Spanish { get; init; }

    [JsonProperty("zh_CN")]
    public string? SimplifiedChinese { get; init; }

    [JsonProperty("fr_FR")]
    public string? French { get; init; }

    [JsonProperty("ja_JP")]
    public string? Japanese { get; init; }

    [JsonProperty("de_DE")]
    public string? German { get; init; }
}
