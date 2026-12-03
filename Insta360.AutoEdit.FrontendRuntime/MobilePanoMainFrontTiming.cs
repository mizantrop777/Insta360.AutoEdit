using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Current AutoPanoCutFrontAnalyze::Init0x4b32638. This caller rounds
/// asset FLOAT FPS before constructing ObserverImpl, unlike the separate
/// PanoAEFront config path. Its source gate uses DOUBLE .2 then llround.</summary>
public sealed class MobilePanoMainFrontTiming
{
    public int FramesPerSecond { get; }
    public int SourceInterval { get; }
    public MobilePanoMainFrontTiming(double assetFramesPerSecond)
    {
        if(!double.IsFinite(assetFramesPerSecond) || assetFramesPerSecond<=0 || assetFramesPerSecond>10000) throw new ArgumentOutOfRangeException(nameof(assetFramesPerSecond));
        FramesPerSecond=MobilePanoViewTransformer.OriginalRound((float)assetFramesPerSecond);
        SourceInterval=checked((int)Math.Round(FramesPerSecond*.2d,MidpointRounding.AwayFromZero));
    }
    public int[] SourceIndices(int frameCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frameCount);
        return SourceInterval<1 ? []:Enumerable.Range(0,frameCount).Where(i=>i%SourceInterval==0).ToArray();
    }
}
