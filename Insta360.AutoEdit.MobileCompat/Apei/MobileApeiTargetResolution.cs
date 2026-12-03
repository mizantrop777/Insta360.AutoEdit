namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>ToTargetResolution467949c and TransWideToSquare4602c34/TransWideToAnamorphic4602bbc.
/// Aspect conversion precedes SmoothResutl2OneShotResult in callback4652410.</summary>
public static class MobileApeiTargetResolution
{
    public static MobileApeiSmoothTrack[] Transform(IReadOnlyList<MobileApeiSmoothTrack> tracks,
        int aspect, double anamorphicScale = .92, double squareFovScale = 1, double squareDistanceScale = 1)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        return tracks.Select(track => new MobileApeiSmoothTrack(track.Id, track.Views.Select(view =>
        {
            if (view.Sfovs.Length != 6) throw new ArgumentException("Target resolution requires six geometry components.", nameof(tracks));
            var f = (double[])view.Sfovs.Clone();
            if (aspect == 16)
            {
                double vertical = f[3];
                if (vertical >= 75)
                {
                    vertical *= squareFovScale;
                    f[3] = vertical;
                    f[4] *= squareDistanceScale;
                }
                f[2] = vertical;
            }
            else if (aspect == 4)
            {
                f[3] *= anamorphicScale;
                double angle = f[3] * Math.PI;
                angle /= 180;
                angle *= .5;
                double horizontal = Math.Atan(Math.Tan(angle) * 2.35);
                horizontal += horizontal;
                horizontal *= 180;
                f[2] = horizontal / Math.PI;
            }
            return view with { Sfovs = f, AttributeIndices = (int[])view.AttributeIndices.Clone() };
        }).ToArray())).ToArray();
    }
}

