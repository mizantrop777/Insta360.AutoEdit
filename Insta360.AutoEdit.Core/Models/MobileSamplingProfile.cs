namespace Insta360.AutoEdit.Core.Models;

/// <summary>
/// Frontend handlers registered by Insta360 AutoeditorFrontendImpl.
/// </summary>
public enum MobileFrontendHandler
{
    DofMotion,
    Highlight,
    Doing,
    Person,
    Animal,
    Baby,
    Emotion,
    Relic,
    Occlusion,
    Pov,
    Places,
    DedupFeatures,
    VoiceActivity
}

/// <summary>
/// Sampling values copied from the mobile SampleConfig constructor and
/// tc2_interval_process. Each value is measured in frontend input samples.
/// </summary>
public static class MobileSamplingProfile
{
    public const double InputSamplesPerSecond = 5.0;

    public static int GetInterval(MobileFrontendHandler handler, bool isTc2Mode) => handler switch
    {
        MobileFrontendHandler.DofMotion => 3,
        MobileFrontendHandler.Highlight => isTc2Mode ? 10 : 5,
        MobileFrontendHandler.Doing => isTc2Mode ? 10 : 5,
        MobileFrontendHandler.Person => isTc2Mode ? 10 : 5,
        MobileFrontendHandler.Animal => isTc2Mode ? 6 : 3,
        MobileFrontendHandler.Baby => isTc2Mode ? 6 : 3,
        MobileFrontendHandler.Emotion => isTc2Mode ? 6 : 3,
        MobileFrontendHandler.Relic => isTc2Mode ? 6 : 3,
        MobileFrontendHandler.Occlusion => 3,
        MobileFrontendHandler.Pov => isTc2Mode ? 6 : 3,
        MobileFrontendHandler.Places => isTc2Mode ? 6 : 3,
        MobileFrontendHandler.DedupFeatures => 3,
        MobileFrontendHandler.VoiceActivity => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(handler), handler, null)
    };
}
