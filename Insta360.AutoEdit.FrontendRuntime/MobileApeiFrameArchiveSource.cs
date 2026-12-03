using System.Globalization;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Explicit, hash-checked prepared input; it never substitutes the older SDK renderer.</summary>
public sealed class MobileApeiFrameArchiveSource : IMobileApeiPreparedPanoramaSource
{
    private sealed record Frame(string Path, string Sha256);
    private readonly Dictionary<int, Frame> _frames;
    private bool _disposed;

    private MobileApeiFrameArchiveSource(string name, TimeSpan duration, double fps,
        string preparation, string manifestSha256, Dictionary<int, Frame> frames)
    {
        Name = name; Duration = duration; FramesPerSecond = fps;
        PreparationId = preparation; ManifestSha256 = manifestSha256; _frames = frames;
    }

    public string Name { get; }
    public TimeSpan Duration { get; }
    public double FramesPerSecond { get; }
    public string PreparationId { get; }
    public string ManifestSha256 { get; }
    public int AvailableFrameCount => _frames.Count;

    public static MobileApeiFrameArchiveSource Open(string manifestPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestPath);
        string fullPath = Path.GetFullPath(manifestPath);
        if (new FileInfo(fullPath).Length > 4 * 1024 * 1024)
            throw new InvalidDataException("Слишком большой манифест подготовленных кадров.");
        byte[] bytes = File.ReadAllBytes(fullPath);
        using var input = new MemoryStream(bytes, writable: false);
        using var text = new StreamReader(input, System.Text.Encoding.UTF8);
        using var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None };
        var root = JObject.Load(reader);
        while (reader.Read())
            if (reader.TokenType != JsonToken.Comment) throw new JsonReaderException("Unexpected archive manifest content.");
        if (Int(root, "schemaVersion") != 1 ||
            Int(root, "width") != MobileApeiFrontendAnalyzer.InputWidth ||
            Int(root, "height") != MobileApeiFrontendAnalyzer.InputHeight)
            throw new InvalidDataException("Архив APEI должен содержать RGB24 896×448, schemaVersion1.");
        double duration = Number(root, "sourceDurationSeconds");
        double fps = Number(root, "sourceFramesPerSecond");
        if (!double.IsFinite(duration) || duration <= 0 || !double.IsFinite(fps) || fps <= 0)
            throw new InvalidDataException("Нужны исходная длительность и частота видео, не длина имеющегося префикса.");
        string name = String(root, "sourceName") ?? "";
        string preparation = String(root, "preparationId") ?? "";
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(preparation))
            throw new InvalidDataException("Не указаны запись и происхождение подготовки кадров.");
        string directory = Path.GetDirectoryName(fullPath)!;
        string prefix = Path.TrimEndingDirectorySeparator(directory) + Path.DirectorySeparatorChar;
        var frames = new Dictionary<int, Frame>();
        foreach (JToken item in root["frames"] as JArray ?? throw new InvalidDataException("Archive frames must be an array."))
        {
            int index = Int(item, "sourceFrameIndex");
            string relative = String(item, "file") ?? "";
            string sha = String(item, "sha256") ?? "";
            if (index < 0 || Path.IsPathRooted(relative) || string.IsNullOrWhiteSpace(relative) ||
                sha.Length != 64 || sha.Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidDataException("Некорректная запись кадра APEI.");
            string path = Path.GetFullPath(Path.Combine(directory, relative));
            if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                !frames.TryAdd(index, new(path, sha)))
                throw new InvalidDataException("Повторный кадр либо путь вне архива APEI.");
        }
        return new(name, TimeSpan.FromSeconds(duration), fps, preparation,
            Convert.ToHexString(SHA256.HashData(bytes)), frames);
    }

    public void Prepare(IReadOnlyList<int> sourceFrameIndices)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(sourceFrameIndices);
        foreach (int index in sourceFrameIndices)
        {
            if (!_frames.TryGetValue(index, out Frame? frame))
                throw new InvalidDataException($"В подготовленном архиве отсутствует кадр {index}. Частичный архив не является анализом всего видео.");
            if (!File.Exists(frame.Path) || new FileInfo(frame.Path).Length != FrameBytes)
                throw new InvalidDataException($"Подготовленный кадр {index} отсутствует или имеет неверный размер.");
        }
    }

    public async ValueTask<RgbFrame> ReadAsync(TimeSpan position, int width, int height,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (width != MobileApeiFrontendAnalyzer.InputWidth || height != MobileApeiFrontendAnalyzer.InputHeight)
            throw new ArgumentException("Архив содержит только точные входы модели896×448.");
        if (position < TimeSpan.Zero || position >= Duration) throw new ArgumentOutOfRangeException(nameof(position));
        int index = checked((int)Math.Round(position.TotalSeconds * FramesPerSecond, MidpointRounding.AwayFromZero));
        if (!_frames.TryGetValue(index, out Frame? frame)) throw new InvalidDataException($"Отсутствует кадр {index}.");
        byte[] pixels = await File.ReadAllBytesAsync(frame.Path, cancellationToken).ConfigureAwait(false);
        if (pixels.Length != FrameBytes || !Convert.ToHexString(SHA256.HashData(pixels)).Equals(frame.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Не совпадает SHA256 подготовленного кадра {index.ToString(CultureInfo.InvariantCulture)}.");
        return new(pixels, width, height);
    }

    private static JToken Field(JToken o, string key) => o is JObject obj && obj.TryGetValue(key, out var value)
        ? value : throw new InvalidDataException("Missing archive field: " + key);
    private static int Int(JToken o, string key)
    {
        var t = Field(o, key);
        return t.Type == JTokenType.Integer ? checked((int)t.Value<long>())
            : throw new InvalidDataException("Archive field must be an integer: " + key);
    }
    private static double Number(JToken o, string key)
    {
        var t = Field(o, key);
        return t.Type is JTokenType.Integer or JTokenType.Float ? t.Value<double>()
            : throw new InvalidDataException("Archive field must be a number: " + key);
    }
    private static string? String(JToken o, string key)
    {
        var t = Field(o, key);
        return t.Type == JTokenType.Null ? null : t.Type == JTokenType.String ? t.Value<string>()
            : throw new InvalidDataException("Archive field must be a string: " + key);
    }

    public void Dispose() => _disposed = true;
    private const int FrameBytes = MobileApeiFrontendAnalyzer.InputWidth * MobileApeiFrontendAnalyzer.InputHeight * 3;
}
