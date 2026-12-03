using System.Globalization;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public enum MobileHybridTemplateType
{
    Common = 0,
    Beat = 1,
    Ugc = 2
}

public sealed class MobileHybridUgcMusicPoints
{
    public bool HasHead { get; init; }

    public bool HasTail { get; init; }

    public IReadOnlyList<double> Points { get; init; } = [];
}

public static class MobileHybridMusicRequest
{
    public static MobileHybridTemplateType MapTemplateType(string? mobileTemplateType)
    {
        return mobileTemplateType switch
        {
            "beat" => MobileHybridTemplateType.Beat,
            "ugc" => MobileHybridTemplateType.Ugc,
            _ => MobileHybridTemplateType.Common
        };
    }

    public static string CreateAnalyzeRequest(
        string? musicBeatJsonText,
        string? musicWavPath,
        string scene,
        string? templateType,
        string? templateId,
        MobileHybridUgcMusicPoints? ugcPoints = null)
    {
        ArgumentNullException.ThrowIfNull(scene);

        return WriteJson(writer =>
        {
            if (!string.IsNullOrEmpty(musicBeatJsonText))
            {
                Put(writer, "order_music_json", musicBeatJsonText);
            }
            else if (!string.IsNullOrEmpty(musicWavPath))
            {
                Put(writer, "order_music_path", musicWavPath);
            }

            Put(writer, "scene", scene);
            Put(writer, "hard_beat_loop", false);
            Put(writer, "hard_beat_id", templateId ?? string.Empty);
            Put(writer, "template_type", (int)MapTemplateType(templateType));
            WriteUgcPoints(writer, ugcPoints);
        });
    }

    public static string CreatePackRequestFromMusicJson(
        string musicBeatJsonText,
        bool isAdd,
        string? templateType,
        string? templateId,
        MobileHybridUgcMusicPoints? ugcPoints = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(musicBeatJsonText);

        return WriteJson(writer =>
        {
            Put(writer, "order_music_json", musicBeatJsonText);
            Put(writer, "hard_beat_loop", isAdd);
            Put(writer, "hard_beat_id", templateId ?? string.Empty);
            Put(writer, "template_type", (int)MapTemplateType(templateType));
            WriteUgcPoints(writer, ugcPoints);
        });
    }

    public static string CreatePackRequestFromWav(
        string musicWavPath,
        bool isAdd,
        string? templateType)
    {
        ArgumentException.ThrowIfNullOrEmpty(musicWavPath);

        return WriteJson(writer =>
        {
            Put(writer, "order_music_path", musicWavPath);
            Put(writer, "hard_beat_loop", isAdd);
            Put(writer, "template_type", (int)MapTemplateType(templateType));
        });
    }

    public static string CreateUgcPackRequest(
        bool isAdd,
        MobileHybridUgcMusicPoints ugcPoints)
    {
        ArgumentNullException.ThrowIfNull(ugcPoints);

        return WriteJson(writer =>
        {
            Put(writer, "hard_beat_loop", isAdd);
            Put(writer, "template_type", (int)MobileHybridTemplateType.Ugc);
            WriteUgcPoints(writer, ugcPoints);
        });
    }

    public static string CreateDefaultPackRequest(string defaultMusicWavPath, bool isAdd)
    {
        return CreatePackRequestFromWav(defaultMusicWavPath, isAdd, "common");
    }

    private static void WriteUgcPoints(JObject writer, MobileHybridUgcMusicPoints? ugcPoints)
    {
        if (ugcPoints is null)
        {
            return;
        }

        Put(writer, "ugc_st", ugcPoints.HasHead);
        Put(writer, "ugc_ed", ugcPoints.HasTail);
        writer["ugc_cut_points"] = new JArray(ugcPoints.Points.Select(point =>
            double.IsFinite(point) ? new JRaw(point.ToString("R", CultureInfo.InvariantCulture))
                : throw new JsonSerializationException("Non-finite UGC cut point.")));
    }

    private static string WriteJson(Action<JObject> writeProperties)
    {
        var writer = new JObject();
        writeProperties(writer);
        return writer.ToString(Formatting.None);
    }

    private static void Put(JObject writer, string name, string value) => writer[name] = value;
    private static void Put(JObject writer, string name, bool value) => writer[name] = value;
    private static void Put(JObject writer, string name, int value) => writer[name] = value;
}
