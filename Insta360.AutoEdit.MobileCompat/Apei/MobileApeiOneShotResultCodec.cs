using Google.Protobuf;
using Insta360.AutoEdit.MobileCompat.ApeiOneShotProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiViewData(
    double YawDegrees,
    double PitchDegrees,
    double HorizontalFieldOfViewDegrees,
    double VerticalFieldOfViewDegrees,
    double DistanceNormalized,
    double RollDegrees);

public static class MobileApeiOneShotResultCodec
{
    public const int ViewDataFieldCount = 6;

    /// <summary>Original fcp::convertToProtobuf48a2dd0. Persists frame IDs and six geometry
    /// doubles; runtime weights, attributes and asteroid flags are not fields of this wire format.</summary>
    public static ApeiOneShotResult Create(IReadOnlyList<MobileApeiOneShotAspectViews> views, string frontPbPath)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(frontPbPath);
        if (views.Select(v => v.Aspect).Distinct().Count() != views.Count)
            throw new ArgumentException("The native aspect map cannot contain duplicate keys.", nameof(views));
        var result = new ApeiOneShotResult { ApeiFrontPbPath = frontPbPath };
        foreach (var aspect in views.OrderBy(v => v.Aspect))
        {
            var ratio = new ApeiOneShotRatio { Ratio = aspect.Aspect };
            if (aspect.Tracks.Select(t => t.Id).Distinct().Count() != aspect.Tracks.Length)
                throw new ArgumentException("The native track map cannot contain duplicate keys.", nameof(views));
            foreach (var source in aspect.Tracks.OrderBy(t => t.Id))
            {
                var track = new Track { TrackId = source.Id };
                foreach (var nativeView in source.Views)
                {
                    if (nativeView.Geometry.Length != ViewDataFieldCount)
                        throw new ArgumentException("OneShot protobuf requires six geometry doubles.", nameof(views));
                    var view = new View { FrameId = nativeView.FrameIndex };
                    view.Data.Add(nativeView.Geometry);
                    track.Views.Add(view);
                }
                ratio.Tracks.Add(track);
            }
            result.Ratios.Add(ratio);
        }
        return result;
    }

    public static ApeiOneShotResult Parse(ReadOnlySpan<byte> payload)
    {
        return ApeiOneShotResult.Parser.ParseFrom(payload.ToArray());
    }

    public static byte[] Serialize(ApeiOneShotResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.ToByteArray();
    }

    public static MobileApeiViewData DecodeViewData(View view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.Data.Count != ViewDataFieldCount)
        {
            throw new InvalidDataException(
                $"APEI one-shot View.data must contain {ViewDataFieldCount} doubles, but contains {view.Data.Count}.");
        }

        return new MobileApeiViewData(
            YawDegrees: view.Data[0],
            PitchDegrees: view.Data[1],
            HorizontalFieldOfViewDegrees: view.Data[2],
            VerticalFieldOfViewDegrees: view.Data[3],
            DistanceNormalized: view.Data[4],
            RollDegrees: view.Data[5]);
    }

    public static void ReplaceViewData(View view, MobileApeiViewData data)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.Data.Clear();
        view.Data.Add([
            data.YawDegrees,
            data.PitchDegrees,
            data.HorizontalFieldOfViewDegrees,
            data.VerticalFieldOfViewDegrees,
            data.DistanceNormalized,
            data.RollDegrees,
        ]);
    }
}

