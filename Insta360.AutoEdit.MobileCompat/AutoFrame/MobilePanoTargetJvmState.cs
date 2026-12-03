namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

/// <summary>AutoPanoTarget JNI output, before SmartTrack applies player FOV/offsets.</summary>
public sealed record MobilePanoTargetJvmState(double TimestampMilliseconds, float FovRadians, float Distance,
    MobileModelRotation Rotation, float PreRollRadians, float PitchRadians, float YawRadians)
{
    public static MobilePanoTargetJvmState FromNative(MobileTargetRecorderState state)
    {
        static float ToRadians(float degrees) => (float)((double)degrees / 180 * Math.PI);
        return new(state.TimeMilliseconds, state.Field16, state.Field20,
            new(state.RotationX, state.RotationY, state.RotationZ, state.RotationW),
            ToRadians(state.PreRoll), ToRadians(state.Angle80), ToRadians(state.Angle84));
    }

    // The next phone step copies these fields and converts FOV. Offset application
    // and optional non9:16 realXFov conversion remain separate, not silently omitted.
    public MobileSmartTrackBaseStatePoint ToBaseStatePoint(bool isNewPlayer, (int Width, int Height)? constraintRatio) =>
        new(TimestampMilliseconds, PitchRadians, YawRadians, PreRollRadians, Distance,
            MobileSmartTrackFov.ConvertTargetFov(FovRadians, isNewPlayer, constraintRatio));
}

public readonly record struct MobileSmartTrackBaseStatePoint(double TimeMilliseconds, float PitchRadians,
    float YawRadians, float PreRollRadians, float Distance, float FovRadians);
