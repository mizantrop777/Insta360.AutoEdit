using Insta360.AutoEdit.MobileCompat.FlatBuffers;

namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public readonly record struct MobilePanoTargetRenderView(int FrameIndex, float TimestampMilliseconds,
    float PitchDegrees, float YawDegrees, float HorizontalFovDegrees, float VerticalFovDegrees,
    float Distance, float AuxiliaryField7);

/// <summary>Original RenderViewRunner::Pos2View0x36979c8 for the target path's
/// square1080 intermediate and verified role/category framing. Does not replace the later
/// RecorderSection interpolation, quaternion composition or camera animation.</summary>
public sealed class MobilePanoTargetViewBuilder
{
    private readonly MobilePanoViewTransformer _transformer;
    private readonly int _framesPerSecond;
    private readonly float _verticalBias,_distance;

    public MobilePanoTargetViewBuilder(int sourceWidth, int sourceHeight, int framesPerSecond,string activity="",string category="")
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(framesPerSecond);
        _transformer = new(sourceWidth, sourceHeight);
        _framesPerSecond = framesPerSecond;
        bool ridingHero=activity=="riding"&&category=="hero";
        _distance=ridingHero?.75f:.5f;
        _verticalBias=category is "hero" or "main_role_and_partners" or "doing_highlight"?(ridingHero?-.15f:-.25f):0;
    }

    public MobilePanoTargetRenderView Build(MobilePanoPosition position, bool isNewPlayer)
        =>Build(position.FrameIndex,position.Bounds.X,position.Bounds.Y,position.Bounds.Width,position.Bounds.Height,position.ScalarField3,isNewPlayer);
    public MobilePanoTargetRenderView Build(int frameIndex,double x,double y,double width,double height,float auxiliary,bool isNewPlayer)
    {
        var center=MobilePanoTargetGeometry.BoundingBoxCenter(x,y,width,height,
            _transformer.SourceWidth,_transformer.SourceHeight,true,_verticalBias);
        var window = _transformer.Transform(x,y,width,height,true);
        float normalizedX = center.X / _transformer.SourceWidth;
        float normalizedY = center.Y / _transformer.SourceHeight;
        float yaw = -(normalizedX + -0.5f) * 360f;
        float pitch = -(normalizedY + -0.5f) * 180f;
        float timestamp = frameIndex / (float)_framesPerSecond;
        timestamp *= 1000f;
        // The original class-group max clamp precedes the unconditional
        // [.33,.5] clamp; it leaves the same finite result for this configuration.
        float fov = Math.Clamp(window.HorizontalFovHalfTurnFraction, .33f, .5f) * 180f;
        float xFov = fov, yFov = fov;
        if (isNewPlayer)
        {
            yFov = ConvertDegrees(fov, .5625f, true) * .9f;
            xFov = ConvertDegrees(yFov, .5625f, false);
        }
        return new(frameIndex, timestamp, pitch, yaw, xFov, yFov, _distance, auxiliary);
    }

    // Original bva Xfov2yfov/Yfov2xfov: float half-angle and tanf/atanf;
    // double degree/radian constants, float boundaries retained. This is
    // separate from the Java radians converter used later by SmartTrack.
    public static float ConvertDegrees(float degrees, float aspect, bool xToY)
    {
        float half = degrees * .5f;
        float radians = (float)((double)half * (Math.PI / 180d));
        float tangent = MathF.Tan(radians);
        tangent = xToY ? tangent / aspect : tangent * aspect;
        float angle = MathF.Atan(tangent);
        angle += angle;
        return MathF.Abs((float)((double)angle * (180d / Math.PI)));
    }
}
