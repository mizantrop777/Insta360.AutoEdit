using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Confirmed fields read by native GetBigboom's ViewingCfg.</summary>
public sealed record MobileApeiViewingConfig(
    double ScoreThreshold,
    double AsteroidScoreThreshold,
    double MixingCoefficient,
    double NmsThreshold,
    double GeometryScoreThreshold,
    IReadOnlyList<double> RetryThresholds,
    MobileApeiNmsSortField PanoSortField);

/// <summary>Per-frame GetBigboom sequence, Android 0x3b8970c. Does not connect temporal tracks.</summary>
public static class MobileApeiFrameSelector
{
    public static MobileApeiSelectedPanoView[] Select(IReadOnlyList<ApeiModelResult> candidates,
        IReadOnlyList<int> aspectCodes, MobileApeiViewingConfig config, MobileApeiNmsSortField nmsSortField,
        IReadOnlyList<bool>? incomingNativeFlags128 = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        var nms = MobileApeiFrameNms.SelectViews(candidates, aspectCodes, config.NmsThreshold,
            config.MixingCoefficient, nmsSortField, config.GeometryScoreThreshold, incomingNativeFlags128);
        var selected = MobileApeiPanoViewSelector.Select(nms.Select(view => candidates[view.OriginalIndex]).ToArray(),
            config.ScoreThreshold, config.AsteroidScoreThreshold, config.RetryThresholds, config.PanoSortField,
            nms.Select(view => view.NativeFlag128).ToArray());
        return selected.Select(view => view with { OriginalIndex=nms[view.OriginalIndex].OriginalIndex }).ToArray();
    }
}
