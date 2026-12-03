using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class MusicInfoResponse
{
    [JsonProperty("musicInfo")]
    public MusicInfo? MusicInfo { get; init; }
}

public sealed class MusicInfo
{
    [JsonProperty("auditionBegin")]
    public int? AuditionBegin { get; init; }

    [JsonProperty("auditionEnd")]
    public int? AuditionEnd { get; init; }

    [JsonProperty("bgmUrl")]
    public string? BgmUrl { get; init; }

    [JsonProperty("categoryId")]
    public int? CategoryId { get; init; }

    [JsonProperty("coverUrl")]
    public string? CoverUrl { get; init; }

    [JsonProperty("duration")]
    public long? Duration { get; init; }

    [JsonProperty("musicAuthor")]
    public Dictionary<string, string>? MusicAuthor { get; init; }

    [JsonProperty("musicId")]
    public long MusicId { get; init; }

    [JsonProperty("musicIdStr")]
    public string? MusicIdString { get; init; }

    [JsonProperty("musicName")]
    public Dictionary<string, string>? MusicName { get; init; }

    [JsonProperty("musicSource")]
    public string? MusicSource { get; init; }

    [JsonProperty("sort")]
    public int? Sort { get; init; }

    [JsonProperty("waveUrl")]
    public string? WaveUrl { get; init; }

    [JsonProperty("stuckPointJson")]
    public string? StuckPointJson { get; init; }
}

public sealed class MusicItemResultWrapper
{
    [JsonProperty("item")]
    public MusicItemResult? Item { get; init; }
}

public sealed class MusicItemResult
{
    [JsonProperty("id")]
    public long Id { get; init; }

    [JsonProperty("id_str")]
    public long IdString { get; init; }

    [JsonProperty("author")]
    public string? Author { get; init; }

    [JsonProperty("category_id")]
    public long CategoryId { get; init; }

    [JsonProperty("cover")]
    public string? Cover { get; init; }

    [JsonProperty("duration")]
    public long Duration { get; init; }

    [JsonProperty("name")]
    public string? Name { get; init; }

    [JsonProperty("order_index")]
    public int OrderIndex { get; init; }

    [JsonProperty("url")]
    public string? Url { get; init; }

    [JsonProperty("stuckPointJson")]
    public string? StuckPointJson { get; init; }

    [JsonProperty("localDurationMs")]
    public long LocalDurationMilliseconds { get; init; }
}
