namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public readonly record struct MobilePanoViewWindow(int X, int Y, int Width, int Height,
    float HorizontalFovHalfTurnFraction, float Distance);

/// <summary>Original target path's square1080x1080 ViewTransformer (2.34.7).
/// Source pixel dimensions remain explicit. Final project aspect conversion is
/// a later step; changing this intermediate shape changes the tracking view.</summary>
public sealed class MobilePanoViewTransformer
{
    private static readonly float[] FovKnots = [.33f, .75f, 1f, 1.16f, 1.5f];
    private static readonly float[] Distances = [0f, .3f, .5f, .66f, .8f];
    private static readonly float[] ResizeX = [0f, .5f, 1f, 1.5f, 2f];
    private static readonly float[] ResizeY = [0f, .25f, .5f, .75f, 1f];
    private static readonly float[,] ResizeGrid = {
        {1f,1f,1f,1f,1f}, {1f,.99f,.98f,.95f,.9f}, {1f,.99f,.97f,.85f,.75f},
        {.95f,.9f,.8f,.65f,.5f}, {.6f,.58f,.55f,.49f,.4f} };
    public int SourceWidth { get; }
    public int SourceHeight { get; }

    private readonly float[] _verticalRatios;
    private readonly float _widthMultiplier,_minimumFov,_maximumFov;
    public MobilePanoViewTransformer(int sourceWidth,int sourceHeight)
        :this(sourceWidth,sourceHeight,[1f,1.2777777910232544f],1.43f,.33f,.5f) { }
    /// <summary>Exact SpecialBuilding constructor1920x1080, zoom1,min0,max2.</summary>
    public static MobilePanoViewTransformer ForSpecialBuilding(int sourceWidth,int sourceHeight)
        =>new(sourceWidth,sourceHeight,[.5625f,.71875f],1.18f,0f,2f);
    /// <summary>Actual UniTransRunner square view, distinct from target preview clamps.</summary>
    public static MobilePanoViewTransformer ForAutoFrame(int sourceWidth,int sourceHeight,bool onChest=false)
        =>new(sourceWidth,sourceHeight,[1f,1.2777777910232544f],1.43f,onChest?.25f:.3f,.55f);
    private MobilePanoViewTransformer(int sourceWidth,int sourceHeight,float[] verticalRatios,
        float widthMultiplier,float minimumFov,float maximumFov)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);
        SourceWidth = sourceWidth;
        SourceHeight = sourceHeight;
        _verticalRatios=verticalRatios;_widthMultiplier=widthMultiplier;_minimumFov=minimumFov;_maximumFov=maximumFov;
    }

    /// <summary>ViewTransformer::Transform0x36dbd98. No image preparation or
    /// default-camera substitution. Keeps original float/double/FMA boundaries.</summary>
    public MobilePanoViewWindow Transform(double x, double y, double width, double height, bool latitudeResize)
    {
        float vertical = (float)height / SourceHeight;
        float ratio = Interpolate(vertical, [.25f, .5f], _verticalRatios);
        float adjustedWidth = MathF.Max((float)height / ratio, (float)width);
        if (latitudeResize)
        {
            double normalizedLatitude = ((y - SourceHeight / 2) / (double)(float)SourceHeight) * .5d;
            float latitude = MathF.Min(MathF.Abs((float)normalizedLatitude), 1f);
            float scaledWidth = adjustedWidth * _widthMultiplier;
            float normalizedWidth = scaledWidth / SourceWidth;
            float resize = GetViewResize(normalizedWidth + normalizedWidth, latitude);
            adjustedWidth = resize * scaledWidth;
        }
        float adjustedHeight = adjustedWidth * ratio;
        int cropX = OriginalRound((float)(x - ((double)adjustedWidth - width) * .5d));
        int cropY = OriginalRound((float)(y - ((double)adjustedHeight - height) * .5d));
        float normalizedFov = adjustedWidth / SourceWidth;
        normalizedFov += normalizedFov;
        normalizedFov = Math.Clamp(normalizedFov, _minimumFov, _maximumFov);
        float distance = Interpolate(normalizedFov, FovKnots, Distances);
        return new(cropX, cropY, OriginalRound(adjustedWidth), OriginalRound(adjustedHeight), normalizedFov, distance);
    }

    public static float GetViewResize(float x, float y)
    {
        int ix = Interval(x, ResizeX), iy = Interval(y, ResizeY);
        if (ix < 0 || iy < 0) return 1f;
        float x1 = ResizeX[ix], x2 = ResizeX[ix + 1], y1 = ResizeY[iy], y2 = ResizeY[iy + 1];
        float dx = x - x1, remainingX = x2 - x, remainingY = y2 - y, dy = y - y1;
        float q21 = ResizeGrid[iy, ix + 1] * dx;
        float q22 = dx * ResizeGrid[iy + 1, ix + 1];
        float q11 = ResizeGrid[iy, ix] * remainingX;
        float q12 = remainingX * ResizeGrid[iy + 1, ix];
        float sum = remainingY * q21;
        sum = MathF.FusedMultiplyAdd(q11, remainingY, sum);
        sum = MathF.FusedMultiplyAdd(q12, dy, sum);
        sum = MathF.FusedMultiplyAdd(q22, dy, sum);
        return sum / ((x2 - x1) * (y2 - y1));
    }

    // Original GetPython3Round0x36dae28. Despite its name, negative half
    // cases are NOT general bankers rounding; preserve actual instructions.
    public static int OriginalRound(float value)
    {
        float fraction = value - MathF.Floor(value);
        if (Math.Abs(.5d - fraction) < 1e-5d)
        {
            int truncated = SaturatingInt(Math.Truncate(value));
            return unchecked(truncated + (truncated & 1));
        }
        return SaturatingInt(Math.Round(value, MidpointRounding.AwayFromZero));
    }

    private static int SaturatingInt(double value) => double.IsNaN(value) ? 0 :
        value >= int.MaxValue ? int.MaxValue : value <= int.MinValue ? int.MinValue : (int)value;

    private static int Interval(float value, ReadOnlySpan<float> knots)
    {
        for (int i = 0; i + 1 < knots.Length; i++)
            if (knots[i] <= value && value <= knots[i + 1]) return i;
        return -1;
    }

    private static float Interpolate(float value, ReadOnlySpan<float> knots, ReadOnlySpan<float> values)
    {
        if (value <= knots[0]) return values[0];
        if (value > knots[^1]) return values[^1];
        for (int i = 0; i + 1 < knots.Length; i++)
            if (knots[i] < value && value <= knots[i + 1])
            {
                float fraction = (value - knots[i]) / (knots[i + 1] - knots[i]);
                return MathF.FusedMultiplyAdd(fraction, values[i + 1] - values[i], values[i]);
            }
        return -1f;
    }
}
