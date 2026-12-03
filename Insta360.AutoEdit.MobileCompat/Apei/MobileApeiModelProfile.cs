namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiModelProfile
{
    public const string InputName = "images";
    public const string CacheName = "cache";
    public const string SfovsOutputName = "pred_view_sfovs";
    public const string LogitsOutputName = "pred_view_logits";
    public const string AttributesOutputName = "pred_view_attrs";
    public const string ScoresOutputName = "pred_view_scores";

    public const int InputWidth = 896;
    public const int InputHeight = 448;
    public const int InputChannels = 3;
    public const int CandidateCount = 100;
    public const int AttributeCount = 8;
    public const int SfovCount = 6;
    public const int CacheChannels = 2048;
    public const int CacheHeight = 14;
    public const int CacheWidth = 28;
    public const float DefaultScoreThreshold = 0.5f;

    public static int GetLogitCount(MobileApeiAlgorithmType modelType) => modelType switch
    {
        MobileApeiAlgorithmType.Standard => 256,
        MobileApeiAlgorithmType.Light => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(modelType), modelType, null)
    };
}
