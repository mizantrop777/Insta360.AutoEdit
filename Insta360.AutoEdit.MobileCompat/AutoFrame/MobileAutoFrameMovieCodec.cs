using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

/// <summary>AutoFrameSerializer nativeDeSerializeMovie2f6af08 and
/// EncryptUtil::decrypt40c72e8. Cache format is unrelated to apei.pb.</summary>
public static class MobileAutoFrameMovieCodec
{
    public const int ObservedXorPrefixLength = 25;
    public const int MaximumCacheBytes = 64 * 1024 * 1024;

    public static MobileAutoFrameMovie Read(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty || bytes.Length > MaximumCacheBytes)
            throw new InvalidDataException("Некорректный размер результата AutoFrame.");
        byte[] plain;
        if (bytes.TrimStart((byte)' ').StartsWith("{"u8)) plain = bytes.ToArray();
        else
        {
            if (bytes.Length <= ObservedXorPrefixLength)
                throw new InvalidDataException("Обрезанный результат AutoFrame.");
            plain = new byte[bytes.Length - ObservedXorPrefixLength];
            for (int i = 0; i < plain.Length; i++)
                plain[i] = (byte)(bytes[i + ObservedXorPrefixLength] ^ bytes[i % ObservedXorPrefixLength]);
        }
        var document = StrictJson.Parse(plain);
        JToken root = document;
        var shots = new List<MobileAutoFrameShot>();
        var ids = new HashSet<int>();
        foreach (JToken shot in root.Required("fine_shots").ArrayItems())
        {
            int id = shot.Required("fine_shot_id").Int32Value();
            if (!ids.Add(id)) throw new InvalidDataException("Повторный идентификатор клипа AutoFrame.");
            JToken animation = shot.Required("uni_trans_result");
            double start = Finite(animation.Required("startTime"));
            double end = Finite(animation.Required("endTime"));
            double duration = Finite(shot.Required("render_duration"));
            if (start < 0 || end <= start || duration <= 0)
                throw new InvalidDataException("Некорректный интервал клипа AutoFrame.");
            // Retain the complete original animation and shot, including camera,
            // object, alpha, timescale, proposal and future fields. Never discard
            // an effect merely because its renderer has not yet been implemented.
            shots.Add(new(id, shot.Required("filter_id").Int32Value(),
                shot.Required("filter_name").StringValue() ?? "",
                shot.Required("scene_name").StringValue() ?? "",
                shot.Required("shot_type").StringValue() ?? "",
                shot.Required("is_apei_shot").BooleanValue(), duration, start, end,
                animation.Required("video_name").StringValue() ?? "", animation.DeepClone(), shot.DeepClone()));
        }
        if (shots.Count == 0) throw new InvalidDataException("Результат AutoFrame не содержит клипов.");
        JToken config = root.Required("edit_configs");
        JToken music = root.Required("music_template");
        double musicStart = Finite(music.Required("start"));
        double musicEnd = Finite(music.Required("end"));
        int loop = music.Required("loop_times").Int32Value();
        if (musicStart < 0 || musicEnd < musicStart || loop < 1 ||
            (musicEnd == musicStart && (musicStart != 0 || music.Required("beats").ArrayCount() != 0)))
            throw new InvalidDataException("Некорректный музыкальный интервал AutoFrame.");
        double[] beats = music.Required("beats").ArrayItems().Select(Finite).ToArray();
        if (beats.Any(value => value < 0) || !beats.SequenceEqual(beats.Order()))
            throw new InvalidDataException("Нарушен порядок музыкальных границ AutoFrame.");
        return new(shots.AsReadOnly(), config.Required("music_path").StringValue() ?? "",
            musicStart, musicEnd, loop, Array.AsReadOnly(beats), root.DeepClone());
    }

    private static double Finite(JToken element)
    {
        double value = element.DoubleValue();
        return double.IsFinite(value) ? value : throw new InvalidDataException("Нефинитное значение AutoFrame.");
    }
}
