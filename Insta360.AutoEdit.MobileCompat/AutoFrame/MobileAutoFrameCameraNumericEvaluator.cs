namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

/// <summary>Numeric ModelState components before quaternion/target composition.</summary>
public readonly record struct MobileAutoFrameCameraNumericSample(float FieldOfViewRadians,
    float DistanceInModelUnits, float PreRollRadians, float TiltRadians, float PanRadians);

public static class MobileAutoFrameCameraNumericEvaluator
{
    /// <summary>Original SlerpState with stateType2 (FOV/distance enabled). CameraInfo
    /// already contains negated source roll. Quaternion and object paths are separate.</summary>
    public static MobileAutoFrameCameraNumericSample InterpolateWithFovDistance(
        MobileAutoFrameCameraInfo left, MobileAutoFrameCameraInfo right, double timeRatio,
        MobileAutoFrameBezier? curve = null)
    {
        if (!double.IsFinite(timeRatio) || !float.IsFinite(left.TimeRatio) || !float.IsFinite(right.TimeRatio) ||
            right.TimeRatio <= left.TimeRatio)
            throw new ArgumentException("Некорректный интервал камеры.");
        float deltaTime = right.TimeRatio - left.TimeRatio;
        double normalized = (timeRatio - left.TimeRatio) / deltaTime;
        double amount = Math.Abs(normalized);
        if (curve is { } easing)
        {
            double adjusted = MobileAutoFrameBezierEvaluator.Evaluate(easing, amount);
            if (adjusted != -1) amount = adjusted;
        }
        static double Blend(float a, float b, double amount) => Math.FusedMultiplyAdd((double)(b - a), amount, a);
        static float Radians(double degrees) => (float)(degrees / 180 * Math.PI);
        return new(Radians(Blend(left.FovDegrees, right.FovDegrees, amount)),
            (float)(Blend(left.DistanceUnits, right.DistanceUnits, amount) / 800),
            Radians(Blend(left.RotateDegrees, right.RotateDegrees, amount)),
            Radians(Blend(left.TiltDegrees, right.TiltDegrees, amount)),
            Radians(Blend(left.PanDegrees, right.PanDegrees, amount)));
    }
}
