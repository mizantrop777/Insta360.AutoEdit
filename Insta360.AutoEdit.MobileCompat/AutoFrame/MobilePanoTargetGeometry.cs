using Insta360.AutoEdit.MobileCompat.FlatBuffers;

namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

public readonly record struct MobilePanoTargetPoint(float X, float Y);

/// <summary>2.34.7 Bbox2CenterPoint0x36bcc00. Source pixel coordinates, not
/// preview/thumbnail coordinates. Used by the target-to-render-view path.</summary>
public static class MobilePanoTargetGeometry
{
    /// <summary>TargetCtor's bbox -> spherical position -> MoveLookAt rotation,
    /// including its89.9degree pole adjustment. Not Euler yaw/pitch substitution.</summary>
    public static MobileModelRotation RotationFromBounds(MobilePanoBoundingBox bounds, int sourceWidth, int sourceHeight)
    {
        var center = BoundingBoxCenter(bounds, sourceWidth, sourceHeight, true);
        float longitude = (float)((double)((center.X / sourceWidth) * 2f) * Math.PI);
        float latitude = (float)((double)(center.Y / sourceHeight) * Math.PI);
        double sinLatitude = Math.Sin(latitude);
        float x = (float)(-(sinLatitude * Math.Sin(longitude)));
        float y = (float)Math.Cos(latitude);
        float z = (float)(Math.Cos(longitude) * sinLatitude);
        float xx = x * x, yy = y * y, zz = z * z;
        float norm = MathF.Sqrt((xx + yy) + zz);
        float tilt = (float)Math.Asin(y / norm);
        if (Math.Abs(Math.Abs((double)tilt) - Math.PI / 2) <= 1e-6)
            tilt = (float)((tilt < 0 ? -1d : 1d) * 89.9d * (Math.PI / 180d));
        float pan = (float)Math.Atan2(-x, -z);
        return MobileBmgCameraRotation.FromLookAngles(tilt, pan);
    }

    public static MobilePanoTargetPoint BoundingBoxCenter(MobilePanoBoundingBox bounds,
        int sourceWidth, int sourceHeight, bool wrapAndClamp, float verticalOffset = 0) =>
        BoundingBoxCenter(bounds.X, bounds.Y, bounds.Width, bounds.Height,
            sourceWidth, sourceHeight, wrapAndClamp, verticalOffset);

    public static MobilePanoTargetPoint BoundingBoxCenter(double x, double y, double width, double height,
        int sourceWidth, int sourceHeight, bool wrapAndClamp, float verticalOffset = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);
        float offset = verticalOffset + 0.5f;
        float centerX = (float)Math.FusedMultiplyAdd(width, 0.5d, x);
        float centerY = (float)Math.FusedMultiplyAdd(height, offset, y);
        if (wrapAndClamp)
        {
            centerX = (float)((double)centerX % sourceWidth);
            centerX += centerX < 0 ? (float)sourceWidth : -0f;
            float limit = sourceHeight;
            centerY = centerY < 0 ? 0 : limit <= centerY ? limit : centerY;
        }
        return new(centerX, centerY);
    }
}
