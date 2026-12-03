using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateEffectData
{
    [JsonProperty("bgm")]
    public TemplateBgmData? BackgroundMusic { get; init; }

    [JsonProperty("cropType")]
    public string? CropType { get; init; }

    [JsonProperty("rules")]
    public List<TemplateEffectRuleData>? Rules { get; init; }

    [JsonProperty("transition")]
    public TemplateEffectRuleData? Transition { get; init; }

    [JsonProperty("version")]
    public string? Version { get; init; }

    [JsonProperty("templateRatio")]
    public string? TemplateRatio { get; init; }

    [JsonProperty("fixedClipNum")]
    public int FixedClipCount { get; init; }
}

public sealed class TemplateBgmData
{
    [JsonProperty("musicID")]
    public long? MusicId { get; init; }

    [JsonProperty("ratio")]
    public double? Ratio { get; init; }

    [JsonProperty("startTimeInMS")]
    public int? StartTimeMilliseconds { get; init; }

    [JsonProperty("duration")]
    public int? Duration { get; init; }

    [JsonProperty("author")]
    public string? Author { get; init; }
}

public sealed class TemplateEffectRuleData
{
    [JsonProperty("applyToClipIndex")]
    public int? ApplyToClipIndex { get; init; }

    [JsonProperty("durationMS")]
    public double? DurationMilliseconds { get; init; }

    [JsonProperty("effects")]
    public List<TemplateResourceData>? Effects { get; init; }

    [JsonProperty("lensTotalFrame")]
    public int? LensTotalFrame { get; init; }

    [JsonProperty("path")]
    public string? Path { get; init; }

    [JsonProperty("rule")]
    public string? Rule { get; init; }

    [JsonProperty("startTimeInMS")]
    public double? StartTimeMilliseconds { get; init; }

    [JsonProperty("endTimeInMS")]
    public double? EndTimeMilliseconds { get; init; }

    [JsonProperty("paragraph")]
    public int? Paragraph { get; init; }

    [JsonProperty("contentMode")]
    public string? ContentMode { get; init; }

    [JsonProperty("beauty")]
    public JToken? Beauty { get; init; }

    [JsonProperty("tune")]
    public JToken? Tune { get; init; }

    [JsonProperty("timeScaleArray")]
    public List<TemplateTimeScale>? TimeScaleArray { get; init; }

    [JsonProperty("type")]
    public int? Type { get; init; }

    [JsonProperty("mm3DLutFilterRatio")]
    public double? Mm3DLutFilterRatio { get; init; }

    [JsonProperty("mm3DLutFilterType")]
    public string? Mm3DLutFilterType { get; init; }

    [JsonProperty("mm3DLutFilterFileName")]
    public string? Mm3DLutFilterFileName { get; init; }

    [JsonProperty("isLTMOn")]
    public bool? IsLtmOn { get; init; }

    [JsonProperty("colorPlusIntensity")]
    public double? ColorPlusIntensity { get; init; }

    [JsonProperty("isUnderWaterOn")]
    public bool? IsUnderWaterOn { get; init; }

    [JsonProperty("isLUTON")]
    public bool? IsLutOn { get; init; }

    [JsonProperty("transitionType")]
    public string? TransitionType { get; init; }

    [JsonProperty("transitionDurationInMS")]
    public int? TransitionDurationMilliseconds { get; init; }

    [JsonProperty("normalTransitionFxFileName")]
    public string? NormalTransitionFxFileName { get; init; }

    [JsonProperty("normalTransitionDurationInMS")]
    public int? NormalTransitionDurationMilliseconds { get; init; }

    [JsonProperty("isBlurON")]
    public bool? IsBlurOn { get; init; }

    [JsonProperty("blurSpread")]
    public int? BlurSpread { get; init; }

    [JsonProperty("blurIntensity")]
    public int? BlurIntensity { get; init; }

    [JsonProperty("multiViewArray")]
    public List<JToken>? MultiViewArray { get; init; }

    [JsonProperty("pano")]
    public List<JToken>? Pano { get; init; }

    [JsonProperty("beautifyFilterType")]
    public int? BeautifyFilterType { get; init; }

    [JsonProperty("volumn")]
    public float? Volume { get; init; }
}

public sealed class TemplateResourceData
{
    [JsonProperty("items")]
    public List<TemplateResourceItemData>? Items { get; init; }

    [JsonProperty("path")]
    public string? Path { get; init; }

    [JsonProperty("type")]
    public string? Type { get; init; }

    [JsonProperty("effect")]
    public TemplateResourceItemData? CutsceneEffect { get; init; }

    [JsonProperty("applyToClipIndex")]
    public int? ApplyToClipIndex { get; init; }
}

public sealed class TemplateResourceItemData
{
    [JsonProperty("durationMS")]
    public int? DurationMilliseconds { get; init; }

    [JsonProperty("fonts")]
    public List<TemplateEffectFontData>? Fonts { get; init; }

    [JsonProperty("fxFileName")]
    public string? FxFileName { get; init; }

    [JsonProperty("packageId")]
    public string? PackageId { get; init; }

    [JsonProperty("verifyId")]
    public string? VerifyId { get; init; }

    [JsonProperty("spacePosition")]
    public JToken? SpacePosition { get; init; }

    [JsonProperty("rightOpen")]
    public int? RightOpen { get; init; }

    [JsonProperty("leftOpen")]
    public int? LeftOpen { get; init; }

    [JsonProperty("opacity")]
    public int? Opacity { get; init; }

    [JsonProperty("animationPosition")]
    public JToken? AnimationPosition { get; init; }

    [JsonProperty("font")]
    public List<string>? Font { get; init; }
}

public sealed class TemplateEffectFontData
{
    [JsonProperty("font")]
    public string? Font { get; init; }

    [JsonProperty("fontFileName")]
    public string? FontFileName { get; init; }

    [JsonProperty("italic")]
    public bool? Italic { get; init; }

    [JsonProperty("weight")]
    public int? Weight { get; init; }

    [JsonProperty("text")]
    public string? Text { get; init; }

    [JsonProperty("textColorA")]
    public float? TextColorAlpha { get; init; }

    [JsonProperty("textColorB")]
    public float? TextColorBlue { get; init; }

    [JsonProperty("textColorR")]
    public float? TextColorRed { get; init; }

    [JsonProperty("textColorG")]
    public float? TextColorGreen { get; init; }
}

public sealed class TemplateTimeScale
{
    [JsonProperty("startTimeInMS")]
    public double? StartTimeMilliseconds { get; init; }

    [JsonProperty("endTimeInMS")]
    public double? EndTimeMilliseconds { get; init; }

    [JsonProperty("factor")]
    public double? Factor { get; init; }

    [JsonProperty("factorEnd")]
    public double? FactorEnd { get; init; }
}
