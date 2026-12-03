using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

/// <summary>FCP CameraInfo fields, before model-state radians/distance conversion.
/// DistanceUnits is deliberately unscaled here. The original JNI constructor
/// does not multiply the saved distance by1000. Rotate is the NEGATED source roll.</summary>
public readonly record struct MobileAutoFrameCameraInfo(float TimeRatio, float PanDegrees,
    float TiltDegrees, float RotateDegrees, float FovDegrees, float DistanceUnits)
{
    // nativeInitWithAnimationInfo0x325b7ec -> CameraInfo constructor0x325bfd8.
    public static MobileAutoFrameCameraInfo Convert(float timeRatio, float yaw, float pitch,
        float roll, float fov, float distance) => new(timeRatio, yaw, pitch, -roll, fov, distance);
}

public sealed record MobileAutoFrameCameraState(string Id, MobileAutoFrameCameraInfo Info);
public readonly record struct MobileAutoFrameBezier(double X1, double Y1, double X2, double Y2);
public sealed record MobileAutoFrameCameraTransition(string FromState, string ToState, MobileAutoFrameBezier Curve);

/// <summary>Validated inputs for the original camera-animation path. This is not
/// a constant-camera substitute or a completed evaluator of object/alpha effects.</summary>
public sealed record MobileAutoFrameAnimation(IReadOnlyList<MobileAutoFrameCameraState> CameraStates,
    IReadOnlyList<MobileAutoFrameCameraTransition> CameraTransitions, JToken Raw)
{
    public static MobileAutoFrameAnimation Read(MobileAutoFrameShot shot)
    {
        JToken root = shot.Animation;
        if (root.Required("version").Int32Value() != 1)
            throw new NotSupportedException("Неподдерживаемая версия анимации AutoFrame.");
        var states = new List<MobileAutoFrameCameraState>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        float previous = -1;
        foreach (JToken item in root.Required("cameraStates").ArrayItems())
        {
            string id = item.Required("camera_id").StringValue() ?? "";
            float time = Number(item, "timeRatio");
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id) || time < 0 || time > 1 || time <= previous)
                throw new InvalidDataException("Некорректные состояния камеры AutoFrame.");
            var info = MobileAutoFrameCameraInfo.Convert(time, Number(item, "yaw"), Number(item, "pitch"),
                Number(item, "roll"), Number(item, "fov"), Number(item, "distance"));
            states.Add(new(id, info));
            previous = time;
        }
        if (states.Count == 0)
            throw new InvalidDataException("Анимация AutoFrame не содержит состояний камеры.");
        var transitions = new List<MobileAutoFrameCameraTransition>();
        var edges = new HashSet<(string, string)>();
        foreach (JToken item in root.Required("cameraTransitions").ArrayItems())
        {
            string from = item.Required("fromState").StringValue() ?? "";
            string to = item.Required("toState").StringValue() ?? "";
            JToken curve = item.Required("bezierCubic");
            if (!ids.Contains(from) || !ids.Contains(to) || from == to || !edges.Add((from, to)) || curve.ArrayCount() != 4)
                throw new InvalidDataException("Некорректные связи анимации камеры AutoFrame.");
            // UniTransResult stores four float32 control values; JNI widens
            // them to doubles. Reading raw JSON doubles here changes the curve.
            float[] values = curve.ArrayItems().Select(Finite).ToArray();
            transitions.Add(new(from, to, new(values[0], values[1], values[2], values[3])));
        }
        return new(states.AsReadOnly(), transitions.AsReadOnly(), root);
    }

    private static float Number(JToken item, string name) => Finite(item.Required(name));
    private static float Finite(JToken value)
    {
        float number = value.SingleValue();
        return float.IsFinite(number) ? number : throw new InvalidDataException("Нефинитный параметр камеры AutoFrame.");
    }
}
