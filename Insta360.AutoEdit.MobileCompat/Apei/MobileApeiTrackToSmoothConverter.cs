namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Original 2.34.7 SmoothBigboomTracks value, before trajectory connection/smoothing.
/// NativeValue64 and NativeFlag73 retain their native defaults until their consumers are ported.</summary>
public sealed record MobileApeiSmoothView(double[] Sfovs, int[] AttributeIndices, double Score,
    double ViewScore, double NativeValue64, bool IsAsteroid, bool NativeFlag73, int DetectionIndex,
    int FrameIndex, int NativeAuxiliary, string NativeLabel, int NativeTag, int TrackId, int Kind);

public static class MobileApeiTrackToSmoothConverter
{
    /// <summary>TrackResultToSmoothBigboomTracks46a425c and ctor46a43a8.
    /// Copies the native geometry/indices and metadata, drops attribute values, and retains order.
    /// This conversion does not run MultiSot, interpolate views, or calculate highlight ranges.</summary>
    public static MobileApeiSmoothView[] Convert(IReadOnlyList<MobileApeiSotView> views)
    {
        ArgumentNullException.ThrowIfNull(views);
        return views.Select(view => new MobileApeiSmoothView((double[])view.Sfovs.Clone(),
            (int[])view.AttributeIndices.Clone(), view.Score, view.ViewScore, -10000, view.IsAsteroid,
            false, view.DetectionIndex, view.FrameIndex, view.NativeAuxiliary, view.NativeLabel,
            view.NativeTag, view.TrackId, view.Kind)).ToArray();
    }
}
