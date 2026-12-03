using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Globalization;
namespace Insta360.AutoEdit.MobileCompat.Templates;
internal static partial class TemplateExplicitContracts
{
    internal static ApiRandomTemplateData? ReadApiRandomTemplateData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new ApiRandomTemplateData
        {
            Item = o.TryGetValue("item", out var n0) ? ReadTemplateItemData(n0) : null,
            AlgorithmRecommended = o.TryGetValue("algo_recommend", out var n1) ? (n1 is null || n1.Type == JTokenType.Null ? null : ReadBool(n1)) : null,
        };
    }
    internal static JToken Write(ApiRandomTemplateData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["item"] = Write(v.Item),
            ["algo_recommend"] = new JValue(v.AlgorithmRecommended),
        };
    }
    internal static ApiTemplateCategory? ReadApiTemplateCategory(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new ApiTemplateCategory
        {
            Categories = o.TryGetValue("categories", out var n0) ? ReadList(n0, x => ReadTemplateCategory(x)!) : null,
        };
    }
    internal static JToken Write(ApiTemplateCategory? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["categories"] = (v.Categories is null ? JValue.CreateNull() : new JArray(v.Categories.Select(x => Write(x)))),
        };
    }
    internal static ApiTemplateList? ReadApiTemplateList(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new ApiTemplateList
        {
            Items = o.TryGetValue("list", out var n0) ? ReadList(n0, x => ReadTemplateItemData(x)!) : null,
            PageNumber = o.TryGetValue("page_number", out var n1) ? (n1 is null || n1.Type == JTokenType.Null ? null : ReadInt(n1)) : null,
            PageSize = o.TryGetValue("page_size", out var n2) ? (n2 is null || n2.Type == JTokenType.Null ? null : ReadInt(n2)) : null,
            TotalCount = o.TryGetValue("total_count", out var n3) ? (n3 is null || n3.Type == JTokenType.Null ? null : ReadInt(n3)) : null,
            TotalPages = o.TryGetValue("total_page", out var n4) ? (n4 is null || n4.Type == JTokenType.Null ? null : ReadInt(n4)) : null,
        };
    }
    internal static JToken Write(ApiTemplateList? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["list"] = (v.Items is null ? JValue.CreateNull() : new JArray(v.Items.Select(x => Write(x)))),
            ["page_number"] = new JValue(v.PageNumber),
            ["page_size"] = new JValue(v.PageSize),
            ["total_count"] = new JValue(v.TotalCount),
            ["total_page"] = new JValue(v.TotalPages),
        };
    }
    internal static TemplateCategory? ReadTemplateCategory(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateCategory
        {
            Id = o.TryGetValue("id", out var n0) ? ReadInt(n0) : default!,
            Name = o.TryGetValue("name", out var n1) ? ReadString(n1)! : string.Empty,
            Icon = o.TryGetValue("icon", out var n2) ? ReadString(n2)! : string.Empty,
            OrderIndex = o.TryGetValue("order_index", out var n3) ? ReadInt(n3) : default!,
            Count = o.TryGetValue("count", out var n4) ? ReadInt(n4) : default!,
        };
    }
    internal static JToken Write(TemplateCategory? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["id"] = new JValue(v.Id),
            ["name"] = new JValue(v.Name),
            ["icon"] = new JValue(v.Icon),
            ["order_index"] = new JValue(v.OrderIndex),
            ["count"] = new JValue(v.Count),
        };
    }
    internal static TemplateItemData? ReadTemplateItemData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateItemData
        {
            AppPlatform = o.TryGetValue("app_platform", out var n0) ? ReadString(n0) : null,
            CategoryId = o.TryGetValue("category_id", out var n1) ? ReadInt(n1) : default!,
            Cover = o.TryGetValue("cover", out var n2) ? ReadString(n2) : null,
            VerticalCover = o.TryGetValue("vertical_cover", out var n3) ? ReadString(n3) : null,
            DemoVideoUrl = o.TryGetValue("demo_video_url", out var n4) ? ReadString(n4) : null,
            DemoWebpUrl = o.TryGetValue("demo_webp_url", out var n5) ? ReadString(n5) : null,
            Description = o.TryGetValue("description", out var n6) ? ReadString(n6) : null,
            Enabled = o.TryGetValue("enabled", out var n7) ? (n7 is null || n7.Type == JTokenType.Null ? null : ReadBool(n7)) : null,
            EndVideos = o.TryGetValue("end_videos", out var n8) ? ReadList(n8, x => ReadTemplateStartEndVideoData(x)!) : null,
            Id = o.TryGetValue("id", out var n9) ? ReadLong(n9) : default!,
            ModifyTime = o.TryGetValue("modify_time", out var n10) ? (n10 is null || n10.Type == JTokenType.Null ? null : ReadLong(n10)) : null,
            Name = o.TryGetValue("name", out var n11) ? ReadString(n11) : null,
            TemplateFileUrl = o.TryGetValue("template_file_url", out var n12) ? ReadString(n12) : null,
            NewTemplateType = o.TryGetValue("new_template_type", out var n13) ? ReadString(n13) : null,
            TemplateMaterialCount = o.TryGetValue("template_material_count", out var n14) ? (n14 is null || n14.Type == JTokenType.Null ? null : ReadInt(n14)) : null,
            OrderIndex = o.TryGetValue("order_index", out var n15) ? (n15 is null || n15.Type == JTokenType.Null ? null : ReadInt(n15)) : null,
            RecommendScore = o.TryGetValue("recommend_score", out var n16) ? (n16 is null || n16.Type == JTokenType.Null ? null : ReadDouble(n16)) : null,
            StartVideos = o.TryGetValue("start_videos", out var n17) ? ReadList(n17, x => ReadTemplateStartEndVideoData(x)!) : null,
            StickerList = o.TryGetValue("sticker_list", out var n18) ? ReadList(n18, x => ReadTemplateStickerData(x)!) : null,
            Subhead = o.TryGetValue("subhead", out var n19) ? ReadString(n19) : null,
            ResourceLibraryId = o.TryGetValue("resLibId", out var n20) ? (n20 is null || n20.Type == JTokenType.Null ? null : ReadInt(n20)) : null,
            ResourceZipUrl = o.TryGetValue("resourceZipUrl", out var n21) ? ReadString(n21) : null,
            MusicIds = o.TryGetValue("musicIds", out var n22) ? ReadString(n22) : null,
            UserNickname = o.TryGetValue("user_nickname", out var n23) ? ReadString(n23) : null,
            FixedRatioEnabled = o.TryGetValue("fixed_ratio_enabled", out var n24) ? (n24 is null || n24.Type == JTokenType.Null ? null : ReadBool(n24)) : null,
            UsedMusicId = o.TryGetValue("usedMusicId", out var n25) ? (n25 is null || n25.Type == JTokenType.Null ? null : ReadLong(n25)) : null,
            UserScene = o.TryGetValue("userScene", out var n26) ? ReadString(n26) : null,
            StyleTags = o.TryGetValue("style_tags", out var n27) ? ReadString(n27) : null,
            AlgorithmRecommended = o.TryGetValue("algo_recommend", out var n28) ? (n28 is null || n28.Type == JTokenType.Null ? null : ReadBool(n28)) : null,
        };
    }
    internal static JToken Write(TemplateItemData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["app_platform"] = new JValue(v.AppPlatform),
            ["category_id"] = new JValue(v.CategoryId),
            ["cover"] = new JValue(v.Cover),
            ["vertical_cover"] = new JValue(v.VerticalCover),
            ["demo_video_url"] = new JValue(v.DemoVideoUrl),
            ["demo_webp_url"] = new JValue(v.DemoWebpUrl),
            ["description"] = new JValue(v.Description),
            ["enabled"] = new JValue(v.Enabled),
            ["end_videos"] = (v.EndVideos is null ? JValue.CreateNull() : new JArray(v.EndVideos.Select(x => Write(x)))),
            ["id"] = new JValue(v.Id),
            ["modify_time"] = new JValue(v.ModifyTime),
            ["name"] = new JValue(v.Name),
            ["template_file_url"] = new JValue(v.TemplateFileUrl),
            ["new_template_type"] = new JValue(v.NewTemplateType),
            ["template_material_count"] = new JValue(v.TemplateMaterialCount),
            ["order_index"] = new JValue(v.OrderIndex),
            ["recommend_score"] = (v.RecommendScore is null ? JValue.CreateNull() : Number(v.RecommendScore.Value)),
            ["start_videos"] = (v.StartVideos is null ? JValue.CreateNull() : new JArray(v.StartVideos.Select(x => Write(x)))),
            ["sticker_list"] = (v.StickerList is null ? JValue.CreateNull() : new JArray(v.StickerList.Select(x => Write(x)))),
            ["subhead"] = new JValue(v.Subhead),
            ["resLibId"] = new JValue(v.ResourceLibraryId),
            ["resourceZipUrl"] = new JValue(v.ResourceZipUrl),
            ["musicIds"] = new JValue(v.MusicIds),
            ["user_nickname"] = new JValue(v.UserNickname),
            ["fixed_ratio_enabled"] = new JValue(v.FixedRatioEnabled),
            ["usedMusicId"] = new JValue(v.UsedMusicId),
            ["userScene"] = new JValue(v.UserScene),
            ["style_tags"] = new JValue(v.StyleTags),
            ["algo_recommend"] = new JValue(v.AlgorithmRecommended),
        };
    }
    internal static TemplateStartEndVideoData? ReadTemplateStartEndVideoData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateStartEndVideoData
        {
            VideoRatio = o.TryGetValue("video_ratio", out var n0) ? ReadString(n0) : null,
            VideoUrl = o.TryGetValue("video_url", out var n1) ? ReadString(n1) : null,
        };
    }
    internal static JToken Write(TemplateStartEndVideoData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["video_ratio"] = new JValue(v.VideoRatio),
            ["video_url"] = new JValue(v.VideoUrl),
        };
    }
    internal static TemplateStickerData? ReadTemplateStickerData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateStickerData
        {
            Id = o.TryGetValue("id", out var n0) ? (n0 is null || n0.Type == JTokenType.Null ? null : ReadInt(n0)) : null,
            ItemId = o.TryGetValue("item_id", out var n1) ? (n1 is null || n1.Type == JTokenType.Null ? null : ReadInt(n1)) : null,
            StickerFile = o.TryGetValue("sticker_file", out var n2) ? ReadString(n2) : null,
            StickerFonts = o.TryGetValue("sticker_fonts", out var n3) ? ReadList(n3, x => ReadString(x)!) : null,
            StickerType = o.TryGetValue("sticker_type", out var n4) ? ReadString(n4) : null,
            StickerUrl = o.TryGetValue("sticker_url", out var n5) ? ReadString(n5) : null,
            SmallCover = o.TryGetValue("cover_small", out var n6) ? ReadString(n6) : null,
            StickerCategory = o.TryGetValue("sticker_category", out var n7) ? ReadTemplateLocalizedName(n7) : null,
            StickerName = o.TryGetValue("sticker_name", out var n8) ? ReadTemplateLocalizedName(n8) : null,
            IsOnlyFilterEffect = o.TryGetValue("is_only_filter_effect", out var n9) ? ReadBool(n9) : default!,
        };
    }
    internal static JToken Write(TemplateStickerData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["id"] = new JValue(v.Id),
            ["item_id"] = new JValue(v.ItemId),
            ["sticker_file"] = new JValue(v.StickerFile),
            ["sticker_fonts"] = (v.StickerFonts is null ? JValue.CreateNull() : new JArray(v.StickerFonts.Select(x => new JValue(x)))),
            ["sticker_type"] = new JValue(v.StickerType),
            ["sticker_url"] = new JValue(v.StickerUrl),
            ["cover_small"] = new JValue(v.SmallCover),
            ["sticker_category"] = Write(v.StickerCategory),
            ["sticker_name"] = Write(v.StickerName),
            ["is_only_filter_effect"] = new JValue(v.IsOnlyFilterEffect),
        };
    }
    internal static TemplateLocalizedName? ReadTemplateLocalizedName(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateLocalizedName
        {
            Italian = o.TryGetValue("it_IT", out var n0) ? ReadString(n0) : null,
            Russian = o.TryGetValue("ru_RU", out var n1) ? ReadString(n1) : null,
            TraditionalChinese = o.TryGetValue("zh_TW", out var n2) ? ReadString(n2) : null,
            Korean = o.TryGetValue("ko_KR", out var n3) ? ReadString(n3) : null,
            English = o.TryGetValue("en_US", out var n4) ? ReadString(n4) : null,
            Spanish = o.TryGetValue("es_ES", out var n5) ? ReadString(n5) : null,
            SimplifiedChinese = o.TryGetValue("zh_CN", out var n6) ? ReadString(n6) : null,
            French = o.TryGetValue("fr_FR", out var n7) ? ReadString(n7) : null,
            Japanese = o.TryGetValue("ja_JP", out var n8) ? ReadString(n8) : null,
            German = o.TryGetValue("de_DE", out var n9) ? ReadString(n9) : null,
        };
    }
    internal static JToken Write(TemplateLocalizedName? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["it_IT"] = new JValue(v.Italian),
            ["ru_RU"] = new JValue(v.Russian),
            ["zh_TW"] = new JValue(v.TraditionalChinese),
            ["ko_KR"] = new JValue(v.Korean),
            ["en_US"] = new JValue(v.English),
            ["es_ES"] = new JValue(v.Spanish),
            ["zh_CN"] = new JValue(v.SimplifiedChinese),
            ["fr_FR"] = new JValue(v.French),
            ["ja_JP"] = new JValue(v.Japanese),
            ["de_DE"] = new JValue(v.German),
        };
    }
    internal static TemplateEffectData? ReadTemplateEffectData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateEffectData
        {
            BackgroundMusic = o.TryGetValue("bgm", out var n0) ? ReadTemplateBgmData(n0) : null,
            CropType = o.TryGetValue("cropType", out var n1) ? ReadString(n1) : null,
            Rules = o.TryGetValue("rules", out var n2) ? ReadList(n2, x => ReadTemplateEffectRuleData(x)!) : null,
            Transition = o.TryGetValue("transition", out var n3) ? ReadTemplateEffectRuleData(n3) : null,
            Version = o.TryGetValue("version", out var n4) ? ReadString(n4) : null,
            TemplateRatio = o.TryGetValue("templateRatio", out var n5) ? ReadString(n5) : null,
            FixedClipCount = o.TryGetValue("fixedClipNum", out var n6) ? ReadInt(n6) : default!,
        };
    }
    internal static JToken Write(TemplateEffectData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["bgm"] = Write(v.BackgroundMusic),
            ["cropType"] = new JValue(v.CropType),
            ["rules"] = (v.Rules is null ? JValue.CreateNull() : new JArray(v.Rules.Select(x => Write(x)))),
            ["transition"] = Write(v.Transition),
            ["version"] = new JValue(v.Version),
            ["templateRatio"] = new JValue(v.TemplateRatio),
            ["fixedClipNum"] = new JValue(v.FixedClipCount),
        };
    }
    internal static TemplateBgmData? ReadTemplateBgmData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateBgmData
        {
            MusicId = o.TryGetValue("musicID", out var n0) ? (n0 is null || n0.Type == JTokenType.Null ? null : ReadLong(n0)) : null,
            Ratio = o.TryGetValue("ratio", out var n1) ? (n1 is null || n1.Type == JTokenType.Null ? null : ReadDouble(n1)) : null,
            StartTimeMilliseconds = o.TryGetValue("startTimeInMS", out var n2) ? (n2 is null || n2.Type == JTokenType.Null ? null : ReadInt(n2)) : null,
            Duration = o.TryGetValue("duration", out var n3) ? (n3 is null || n3.Type == JTokenType.Null ? null : ReadInt(n3)) : null,
            Author = o.TryGetValue("author", out var n4) ? ReadString(n4) : null,
        };
    }
    internal static JToken Write(TemplateBgmData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["musicID"] = new JValue(v.MusicId),
            ["ratio"] = (v.Ratio is null ? JValue.CreateNull() : Number(v.Ratio.Value)),
            ["startTimeInMS"] = new JValue(v.StartTimeMilliseconds),
            ["duration"] = new JValue(v.Duration),
            ["author"] = new JValue(v.Author),
        };
    }
    internal static TemplateEffectRuleData? ReadTemplateEffectRuleData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateEffectRuleData
        {
            ApplyToClipIndex = o.TryGetValue("applyToClipIndex", out var n0) ? (n0 is null || n0.Type == JTokenType.Null ? null : ReadInt(n0)) : null,
            DurationMilliseconds = o.TryGetValue("durationMS", out var n1) ? (n1 is null || n1.Type == JTokenType.Null ? null : ReadDouble(n1)) : null,
            Effects = o.TryGetValue("effects", out var n2) ? ReadList(n2, x => ReadTemplateResourceData(x)!) : null,
            LensTotalFrame = o.TryGetValue("lensTotalFrame", out var n3) ? (n3 is null || n3.Type == JTokenType.Null ? null : ReadInt(n3)) : null,
            Path = o.TryGetValue("path", out var n4) ? ReadString(n4) : null,
            Rule = o.TryGetValue("rule", out var n5) ? ReadString(n5) : null,
            StartTimeMilliseconds = o.TryGetValue("startTimeInMS", out var n6) ? (n6 is null || n6.Type == JTokenType.Null ? null : ReadDouble(n6)) : null,
            EndTimeMilliseconds = o.TryGetValue("endTimeInMS", out var n7) ? (n7 is null || n7.Type == JTokenType.Null ? null : ReadDouble(n7)) : null,
            Paragraph = o.TryGetValue("paragraph", out var n8) ? (n8 is null || n8.Type == JTokenType.Null ? null : ReadInt(n8)) : null,
            ContentMode = o.TryGetValue("contentMode", out var n9) ? ReadString(n9) : null,
            Beauty = o.TryGetValue("beauty", out var n10) ? Raw(n10) : null,
            Tune = o.TryGetValue("tune", out var n11) ? Raw(n11) : null,
            TimeScaleArray = o.TryGetValue("timeScaleArray", out var n12) ? ReadList(n12, x => ReadTemplateTimeScale(x)!) : null,
            Type = o.TryGetValue("type", out var n13) ? (n13 is null || n13.Type == JTokenType.Null ? null : ReadInt(n13)) : null,
            Mm3DLutFilterRatio = o.TryGetValue("mm3DLutFilterRatio", out var n14) ? (n14 is null || n14.Type == JTokenType.Null ? null : ReadDouble(n14)) : null,
            Mm3DLutFilterType = o.TryGetValue("mm3DLutFilterType", out var n15) ? ReadString(n15) : null,
            Mm3DLutFilterFileName = o.TryGetValue("mm3DLutFilterFileName", out var n16) ? ReadString(n16) : null,
            IsLtmOn = o.TryGetValue("isLTMOn", out var n17) ? (n17 is null || n17.Type == JTokenType.Null ? null : ReadBool(n17)) : null,
            ColorPlusIntensity = o.TryGetValue("colorPlusIntensity", out var n18) ? (n18 is null || n18.Type == JTokenType.Null ? null : ReadDouble(n18)) : null,
            IsUnderWaterOn = o.TryGetValue("isUnderWaterOn", out var n19) ? (n19 is null || n19.Type == JTokenType.Null ? null : ReadBool(n19)) : null,
            IsLutOn = o.TryGetValue("isLUTON", out var n20) ? (n20 is null || n20.Type == JTokenType.Null ? null : ReadBool(n20)) : null,
            TransitionType = o.TryGetValue("transitionType", out var n21) ? ReadString(n21) : null,
            TransitionDurationMilliseconds = o.TryGetValue("transitionDurationInMS", out var n22) ? (n22 is null || n22.Type == JTokenType.Null ? null : ReadInt(n22)) : null,
            NormalTransitionFxFileName = o.TryGetValue("normalTransitionFxFileName", out var n23) ? ReadString(n23) : null,
            NormalTransitionDurationMilliseconds = o.TryGetValue("normalTransitionDurationInMS", out var n24) ? (n24 is null || n24.Type == JTokenType.Null ? null : ReadInt(n24)) : null,
            IsBlurOn = o.TryGetValue("isBlurON", out var n25) ? (n25 is null || n25.Type == JTokenType.Null ? null : ReadBool(n25)) : null,
            BlurSpread = o.TryGetValue("blurSpread", out var n26) ? (n26 is null || n26.Type == JTokenType.Null ? null : ReadInt(n26)) : null,
            BlurIntensity = o.TryGetValue("blurIntensity", out var n27) ? (n27 is null || n27.Type == JTokenType.Null ? null : ReadInt(n27)) : null,
            MultiViewArray = o.TryGetValue("multiViewArray", out var n28) ? ReadList(n28, x => (x?.DeepClone() ?? JValue.CreateNull())) : null,
            Pano = o.TryGetValue("pano", out var n29) ? ReadList(n29, x => (x?.DeepClone() ?? JValue.CreateNull())) : null,
            BeautifyFilterType = o.TryGetValue("beautifyFilterType", out var n30) ? (n30 is null || n30.Type == JTokenType.Null ? null : ReadInt(n30)) : null,
            Volume = o.TryGetValue("volumn", out var n31) ? (n31 is null || n31.Type == JTokenType.Null ? null : ReadFloat(n31)) : null,
        };
    }
    internal static JToken Write(TemplateEffectRuleData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["applyToClipIndex"] = new JValue(v.ApplyToClipIndex),
            ["durationMS"] = (v.DurationMilliseconds is null ? JValue.CreateNull() : Number(v.DurationMilliseconds.Value)),
            ["effects"] = (v.Effects is null ? JValue.CreateNull() : new JArray(v.Effects.Select(x => Write(x)))),
            ["lensTotalFrame"] = new JValue(v.LensTotalFrame),
            ["path"] = new JValue(v.Path),
            ["rule"] = new JValue(v.Rule),
            ["startTimeInMS"] = (v.StartTimeMilliseconds is null ? JValue.CreateNull() : Number(v.StartTimeMilliseconds.Value)),
            ["endTimeInMS"] = (v.EndTimeMilliseconds is null ? JValue.CreateNull() : Number(v.EndTimeMilliseconds.Value)),
            ["paragraph"] = new JValue(v.Paragraph),
            ["contentMode"] = new JValue(v.ContentMode),
            ["beauty"] = v.Beauty?.DeepClone() ?? JValue.CreateNull(),
            ["tune"] = v.Tune?.DeepClone() ?? JValue.CreateNull(),
            ["timeScaleArray"] = (v.TimeScaleArray is null ? JValue.CreateNull() : new JArray(v.TimeScaleArray.Select(x => Write(x)))),
            ["type"] = new JValue(v.Type),
            ["mm3DLutFilterRatio"] = (v.Mm3DLutFilterRatio is null ? JValue.CreateNull() : Number(v.Mm3DLutFilterRatio.Value)),
            ["mm3DLutFilterType"] = new JValue(v.Mm3DLutFilterType),
            ["mm3DLutFilterFileName"] = new JValue(v.Mm3DLutFilterFileName),
            ["isLTMOn"] = new JValue(v.IsLtmOn),
            ["colorPlusIntensity"] = (v.ColorPlusIntensity is null ? JValue.CreateNull() : Number(v.ColorPlusIntensity.Value)),
            ["isUnderWaterOn"] = new JValue(v.IsUnderWaterOn),
            ["isLUTON"] = new JValue(v.IsLutOn),
            ["transitionType"] = new JValue(v.TransitionType),
            ["transitionDurationInMS"] = new JValue(v.TransitionDurationMilliseconds),
            ["normalTransitionFxFileName"] = new JValue(v.NormalTransitionFxFileName),
            ["normalTransitionDurationInMS"] = new JValue(v.NormalTransitionDurationMilliseconds),
            ["isBlurON"] = new JValue(v.IsBlurOn),
            ["blurSpread"] = new JValue(v.BlurSpread),
            ["blurIntensity"] = new JValue(v.BlurIntensity),
            ["multiViewArray"] = (v.MultiViewArray is null ? JValue.CreateNull() : new JArray(v.MultiViewArray.Select(x => x?.DeepClone() ?? JValue.CreateNull()))),
            ["pano"] = (v.Pano is null ? JValue.CreateNull() : new JArray(v.Pano.Select(x => x?.DeepClone() ?? JValue.CreateNull()))),
            ["beautifyFilterType"] = new JValue(v.BeautifyFilterType),
            ["volumn"] = (v.Volume is null ? JValue.CreateNull() : Number(v.Volume.Value)),
        };
    }
    internal static TemplateResourceData? ReadTemplateResourceData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateResourceData
        {
            Items = o.TryGetValue("items", out var n0) ? ReadList(n0, x => ReadTemplateResourceItemData(x)!) : null,
            Path = o.TryGetValue("path", out var n1) ? ReadString(n1) : null,
            Type = o.TryGetValue("type", out var n2) ? ReadString(n2) : null,
            CutsceneEffect = o.TryGetValue("effect", out var n3) ? ReadTemplateResourceItemData(n3) : null,
            ApplyToClipIndex = o.TryGetValue("applyToClipIndex", out var n4) ? (n4 is null || n4.Type == JTokenType.Null ? null : ReadInt(n4)) : null,
        };
    }
    internal static JToken Write(TemplateResourceData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["items"] = (v.Items is null ? JValue.CreateNull() : new JArray(v.Items.Select(x => Write(x)))),
            ["path"] = new JValue(v.Path),
            ["type"] = new JValue(v.Type),
            ["effect"] = Write(v.CutsceneEffect),
            ["applyToClipIndex"] = new JValue(v.ApplyToClipIndex),
        };
    }
    internal static TemplateResourceItemData? ReadTemplateResourceItemData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateResourceItemData
        {
            DurationMilliseconds = o.TryGetValue("durationMS", out var n0) ? (n0 is null || n0.Type == JTokenType.Null ? null : ReadInt(n0)) : null,
            Fonts = o.TryGetValue("fonts", out var n1) ? ReadList(n1, x => ReadTemplateEffectFontData(x)!) : null,
            FxFileName = o.TryGetValue("fxFileName", out var n2) ? ReadString(n2) : null,
            PackageId = o.TryGetValue("packageId", out var n3) ? ReadString(n3) : null,
            VerifyId = o.TryGetValue("verifyId", out var n4) ? ReadString(n4) : null,
            SpacePosition = o.TryGetValue("spacePosition", out var n5) ? Raw(n5) : null,
            RightOpen = o.TryGetValue("rightOpen", out var n6) ? (n6 is null || n6.Type == JTokenType.Null ? null : ReadInt(n6)) : null,
            LeftOpen = o.TryGetValue("leftOpen", out var n7) ? (n7 is null || n7.Type == JTokenType.Null ? null : ReadInt(n7)) : null,
            Opacity = o.TryGetValue("opacity", out var n8) ? (n8 is null || n8.Type == JTokenType.Null ? null : ReadInt(n8)) : null,
            AnimationPosition = o.TryGetValue("animationPosition", out var n9) ? Raw(n9) : null,
            Font = o.TryGetValue("font", out var n10) ? ReadList(n10, x => ReadString(x)!) : null,
        };
    }
    internal static JToken Write(TemplateResourceItemData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["durationMS"] = new JValue(v.DurationMilliseconds),
            ["fonts"] = (v.Fonts is null ? JValue.CreateNull() : new JArray(v.Fonts.Select(x => Write(x)))),
            ["fxFileName"] = new JValue(v.FxFileName),
            ["packageId"] = new JValue(v.PackageId),
            ["verifyId"] = new JValue(v.VerifyId),
            ["spacePosition"] = v.SpacePosition?.DeepClone() ?? JValue.CreateNull(),
            ["rightOpen"] = new JValue(v.RightOpen),
            ["leftOpen"] = new JValue(v.LeftOpen),
            ["opacity"] = new JValue(v.Opacity),
            ["animationPosition"] = v.AnimationPosition?.DeepClone() ?? JValue.CreateNull(),
            ["font"] = (v.Font is null ? JValue.CreateNull() : new JArray(v.Font.Select(x => new JValue(x)))),
        };
    }
    internal static TemplateEffectFontData? ReadTemplateEffectFontData(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateEffectFontData
        {
            Font = o.TryGetValue("font", out var n0) ? ReadString(n0) : null,
            FontFileName = o.TryGetValue("fontFileName", out var n1) ? ReadString(n1) : null,
            Italic = o.TryGetValue("italic", out var n2) ? (n2 is null || n2.Type == JTokenType.Null ? null : ReadBool(n2)) : null,
            Weight = o.TryGetValue("weight", out var n3) ? (n3 is null || n3.Type == JTokenType.Null ? null : ReadInt(n3)) : null,
            Text = o.TryGetValue("text", out var n4) ? ReadString(n4) : null,
            TextColorAlpha = o.TryGetValue("textColorA", out var n5) ? (n5 is null || n5.Type == JTokenType.Null ? null : ReadFloat(n5)) : null,
            TextColorBlue = o.TryGetValue("textColorB", out var n6) ? (n6 is null || n6.Type == JTokenType.Null ? null : ReadFloat(n6)) : null,
            TextColorRed = o.TryGetValue("textColorR", out var n7) ? (n7 is null || n7.Type == JTokenType.Null ? null : ReadFloat(n7)) : null,
            TextColorGreen = o.TryGetValue("textColorG", out var n8) ? (n8 is null || n8.Type == JTokenType.Null ? null : ReadFloat(n8)) : null,
        };
    }
    internal static JToken Write(TemplateEffectFontData? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["font"] = new JValue(v.Font),
            ["fontFileName"] = new JValue(v.FontFileName),
            ["italic"] = new JValue(v.Italic),
            ["weight"] = new JValue(v.Weight),
            ["text"] = new JValue(v.Text),
            ["textColorA"] = (v.TextColorAlpha is null ? JValue.CreateNull() : Number(v.TextColorAlpha.Value)),
            ["textColorB"] = (v.TextColorBlue is null ? JValue.CreateNull() : Number(v.TextColorBlue.Value)),
            ["textColorR"] = (v.TextColorRed is null ? JValue.CreateNull() : Number(v.TextColorRed.Value)),
            ["textColorG"] = (v.TextColorGreen is null ? JValue.CreateNull() : Number(v.TextColorGreen.Value)),
        };
    }
    internal static TemplateTimeScale? ReadTemplateTimeScale(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new TemplateTimeScale
        {
            StartTimeMilliseconds = o.TryGetValue("startTimeInMS", out var n0) ? (n0 is null || n0.Type == JTokenType.Null ? null : ReadDouble(n0)) : null,
            EndTimeMilliseconds = o.TryGetValue("endTimeInMS", out var n1) ? (n1 is null || n1.Type == JTokenType.Null ? null : ReadDouble(n1)) : null,
            Factor = o.TryGetValue("factor", out var n2) ? (n2 is null || n2.Type == JTokenType.Null ? null : ReadDouble(n2)) : null,
            FactorEnd = o.TryGetValue("factorEnd", out var n3) ? (n3 is null || n3.Type == JTokenType.Null ? null : ReadDouble(n3)) : null,
        };
    }
    internal static JToken Write(TemplateTimeScale? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["startTimeInMS"] = (v.StartTimeMilliseconds is null ? JValue.CreateNull() : Number(v.StartTimeMilliseconds.Value)),
            ["endTimeInMS"] = (v.EndTimeMilliseconds is null ? JValue.CreateNull() : Number(v.EndTimeMilliseconds.Value)),
            ["factor"] = (v.Factor is null ? JValue.CreateNull() : Number(v.Factor.Value)),
            ["factorEnd"] = (v.FactorEnd is null ? JValue.CreateNull() : Number(v.FactorEnd.Value)),
        };
    }
    internal static MusicInfoResponse? ReadMusicInfoResponse(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicInfoResponse
        {
            MusicInfo = o.TryGetValue("musicInfo", out var n0) ? ReadMusicInfo(n0) : null,
        };
    }
    internal static JToken Write(MusicInfoResponse? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["musicInfo"] = Write(v.MusicInfo),
        };
    }
    internal static MusicInfo? ReadMusicInfo(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicInfo
        {
            AuditionBegin = o.TryGetValue("auditionBegin", out var n0) ? (n0 is null || n0.Type == JTokenType.Null ? null : ReadInt(n0)) : null,
            AuditionEnd = o.TryGetValue("auditionEnd", out var n1) ? (n1 is null || n1.Type == JTokenType.Null ? null : ReadInt(n1)) : null,
            BgmUrl = o.TryGetValue("bgmUrl", out var n2) ? ReadString(n2) : null,
            CategoryId = o.TryGetValue("categoryId", out var n3) ? (n3 is null || n3.Type == JTokenType.Null ? null : ReadInt(n3)) : null,
            CoverUrl = o.TryGetValue("coverUrl", out var n4) ? ReadString(n4) : null,
            Duration = o.TryGetValue("duration", out var n5) ? (n5 is null || n5.Type == JTokenType.Null ? null : ReadLong(n5)) : null,
            MusicAuthor = o.TryGetValue("musicAuthor", out var n6) ? ReadDictionary(n6) : null,
            MusicId = o.TryGetValue("musicId", out var n7) ? ReadLong(n7) : default!,
            MusicIdString = o.TryGetValue("musicIdStr", out var n8) ? ReadString(n8) : null,
            MusicName = o.TryGetValue("musicName", out var n9) ? ReadDictionary(n9) : null,
            MusicSource = o.TryGetValue("musicSource", out var n10) ? ReadString(n10) : null,
            Sort = o.TryGetValue("sort", out var n11) ? (n11 is null || n11.Type == JTokenType.Null ? null : ReadInt(n11)) : null,
            WaveUrl = o.TryGetValue("waveUrl", out var n12) ? ReadString(n12) : null,
            StuckPointJson = o.TryGetValue("stuckPointJson", out var n13) ? ReadString(n13) : null,
        };
    }
    internal static JToken Write(MusicInfo? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["auditionBegin"] = new JValue(v.AuditionBegin),
            ["auditionEnd"] = new JValue(v.AuditionEnd),
            ["bgmUrl"] = new JValue(v.BgmUrl),
            ["categoryId"] = new JValue(v.CategoryId),
            ["coverUrl"] = new JValue(v.CoverUrl),
            ["duration"] = new JValue(v.Duration),
            ["musicAuthor"] = (v.MusicAuthor is null ? JValue.CreateNull() : new JObject(v.MusicAuthor.Select(x => new JProperty(x.Key, x.Value)))),
            ["musicId"] = new JValue(v.MusicId),
            ["musicIdStr"] = new JValue(v.MusicIdString),
            ["musicName"] = (v.MusicName is null ? JValue.CreateNull() : new JObject(v.MusicName.Select(x => new JProperty(x.Key, x.Value)))),
            ["musicSource"] = new JValue(v.MusicSource),
            ["sort"] = new JValue(v.Sort),
            ["waveUrl"] = new JValue(v.WaveUrl),
            ["stuckPointJson"] = new JValue(v.StuckPointJson),
        };
    }
    internal static MusicItemResultWrapper? ReadMusicItemResultWrapper(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicItemResultWrapper
        {
            Item = o.TryGetValue("item", out var n0) ? ReadMusicItemResult(n0) : null,
        };
    }
    internal static JToken Write(MusicItemResultWrapper? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["item"] = Write(v.Item),
        };
    }
    internal static MusicItemResult? ReadMusicItemResult(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicItemResult
        {
            Id = o.TryGetValue("id", out var n0) ? ReadLong(n0) : default!,
            IdString = o.TryGetValue("id_str", out var n1) ? ReadLong(n1) : default!,
            Author = o.TryGetValue("author", out var n2) ? ReadString(n2) : null,
            CategoryId = o.TryGetValue("category_id", out var n3) ? ReadLong(n3) : default!,
            Cover = o.TryGetValue("cover", out var n4) ? ReadString(n4) : null,
            Duration = o.TryGetValue("duration", out var n5) ? ReadLong(n5) : default!,
            Name = o.TryGetValue("name", out var n6) ? ReadString(n6) : null,
            OrderIndex = o.TryGetValue("order_index", out var n7) ? ReadInt(n7) : default!,
            Url = o.TryGetValue("url", out var n8) ? ReadString(n8) : null,
            StuckPointJson = o.TryGetValue("stuckPointJson", out var n9) ? ReadString(n9) : null,
            LocalDurationMilliseconds = o.TryGetValue("localDurationMs", out var n10) ? ReadLong(n10) : default!,
        };
    }
    internal static JToken Write(MusicItemResult? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["id"] = new JValue(v.Id),
            ["id_str"] = new JValue(v.IdString),
            ["author"] = new JValue(v.Author),
            ["category_id"] = new JValue(v.CategoryId),
            ["cover"] = new JValue(v.Cover),
            ["duration"] = new JValue(v.Duration),
            ["name"] = new JValue(v.Name),
            ["order_index"] = new JValue(v.OrderIndex),
            ["url"] = new JValue(v.Url),
            ["stuckPointJson"] = new JValue(v.StuckPointJson),
            ["localDurationMs"] = new JValue(v.LocalDurationMilliseconds),
        };
    }
    internal static MusicLibraryCategory? ReadMusicLibraryCategory(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicLibraryCategory
        {
            Id = o.TryGetValue("categoryId", out var n0) ? ReadLong(n0) : default!,
            Names = o.TryGetValue("categoryName", out var n1) ? ReadDictionary(n1) : null,
            Icon = o.TryGetValue("categoryIcon", out var n2) ? ReadString(n2) : null,
            Sort = o.TryGetValue("sort", out var n3) ? ReadInt(n3) : default!,
        };
    }
    internal static JToken Write(MusicLibraryCategory? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["categoryId"] = new JValue(v.Id),
            ["categoryName"] = (v.Names is null ? JValue.CreateNull() : new JObject(v.Names.Select(x => new JProperty(x.Key, x.Value)))),
            ["categoryIcon"] = new JValue(v.Icon),
            ["sort"] = new JValue(v.Sort),
            ["Name"] = new JValue(v.Name),
        };
    }
    internal static MusicLibraryCategories? ReadMusicLibraryCategories(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicLibraryCategories
        {
            Categories = o.TryGetValue("categoryList", out var n0) ? ReadList(n0, x => ReadMusicLibraryCategory(x)!)! : [],
        };
    }
    internal static JToken Write(MusicLibraryCategories? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["categoryList"] = (v.Categories is null ? JValue.CreateNull() : new JArray(v.Categories.Select(x => Write(x)))),
        };
    }
    internal static MusicLibraryItems? ReadMusicLibraryItems(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicLibraryItems
        {
            Items = o.TryGetValue("list", out var n0) ? ReadList(n0, x => ReadMusicInfo(x)!)! : [],
        };
    }
    internal static JToken Write(MusicLibraryItems? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["list"] = (v.Items is null ? JValue.CreateNull() : new JArray(v.Items.Select(x => Write(x)))),
        };
    }
    internal static MusicLibraryRecommendations? ReadMusicLibraryRecommendations(JToken? token)
    {
        if(token is null||token.Type==JTokenType.Null)return null;
        var o=Object(token);
        return new(){Items=o.TryGetValue("musics",out var items)?ReadList(items,x=>ReadMusicInfo(x)!)!:[]};
    }
    internal static JToken Write(MusicLibraryRecommendations? value)=>value is null?JValue.CreateNull():
        new JObject{["musics"]=value.Items is null?JValue.CreateNull():new JArray(value.Items.Select(x=>Write(x)))};
    internal static MusicLibraryUrl? ReadMusicLibraryUrl(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicLibraryUrl
        {
            Media = o.TryGetValue("musicUrl", out var n0) ? ReadMusicLibraryMediaUrl(n0) : null,
        };
    }
    internal static JToken Write(MusicLibraryUrl? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["musicUrl"] = Write(v.Media),
        };
    }
    internal static MusicLibraryMediaUrl? ReadMusicLibraryMediaUrl(JToken? token)
    {
        if (token is null || token.Type == JTokenType.Null) return null;
        var o = Object(token);
        return new MusicLibraryMediaUrl
        {
            Url = o.TryGetValue("bgmUrl", out var n0) ? ReadString(n0) : null,
        };
    }
    internal static JToken Write(MusicLibraryMediaUrl? v)
    {
        if (v is null) return JValue.CreateNull();
        return new JObject
        {
            ["bgmUrl"] = new JValue(v.Url),
        };
    }
    private static JObject Object(JToken t) => t as JObject ?? throw new JsonSerializationException("Expected catalog object.");
    private static JToken? Raw(JToken? t) => t is null || t.Type == JTokenType.Null ? null : t.DeepClone();
    private static string? ReadString(JToken? t) => t is null || t.Type == JTokenType.Null ? null : t.Type == JTokenType.String ? t.Value<string>() : throw new JsonSerializationException("Expected catalog string.");
    private static int ReadInt(JToken? t) => checked((int)ReadLong(t));
    private static long ReadLong(JToken? t) => t?.Type == JTokenType.Integer ? t.Value<long>() : throw new JsonSerializationException("Expected catalog integer.");
    private static double ReadDouble(JToken? t) => t?.Type is JTokenType.Integer or JTokenType.Float && double.IsFinite(t.Value<double>()) ? t.Value<double>() : throw new JsonSerializationException("Expected finite catalog number.");
    private static float ReadFloat(JToken? t) => (float)ReadDouble(t);
    private static bool ReadBool(JToken? t) => t?.Type == JTokenType.Boolean ? t.Value<bool>() : throw new JsonSerializationException("Expected catalog boolean.");
    private static JToken Number(double v) => double.IsFinite(v) ? new JRaw(v.ToString("R", CultureInfo.InvariantCulture)) : throw new JsonSerializationException("Non-finite catalog number.");
    private static JToken Number(float v) => float.IsFinite(v) ? new JRaw(v.ToString("R", CultureInfo.InvariantCulture)) : throw new JsonSerializationException("Non-finite catalog number.");
    private static List<T>? ReadList<T>(JToken? token, Func<JToken,T> read) => token is null || token.Type == JTokenType.Null ? null : token is JArray a ? a.Select(read).ToList() : throw new JsonSerializationException("Expected catalog list.");
    private static Dictionary<string,string>? ReadDictionary(JToken? token) => token is null || token.Type == JTokenType.Null ? null : Object(token).Properties().ToDictionary(p => p.Name,p => ReadString(p.Value)!);
}
