using Google.Protobuf;
using Insta360.AutoEdit.MobileCompat.HybridProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Backend;

/// <summary>
/// Reproduces HybridEditAnalyzedTask.transferAnalyzedResult from Insta360 2.21.1.
/// </summary>
public static class MobileHybridResultConverter
{
    public static MobileHybridEditResult Parse(
        ReadOnlySpan<byte> backendResultPbBytes,
        MobileHybridTaskType taskType,
        IReadOnlyDictionary<string, object> cacheUsage)
    {
        ArgumentNullException.ThrowIfNull(cacheUsage);

        HybridEditBackendResultPb protobuf;
        try
        {
            protobuf = HybridEditBackendResultPb.Parser.ParseFrom(backendResultPbBytes.ToArray());
        }
        catch (InvalidProtocolBufferException exception)
        {
            throw new InvalidDataException("Invalid HybridEditBackendResultPb payload.", exception);
        }

        return Convert(protobuf, taskType, cacheUsage);
    }

    public static MobileHybridEditResult Convert(
        HybridEditBackendResultPb protobuf,
        MobileHybridTaskType taskType,
        IReadOnlyDictionary<string, object> cacheUsage)
    {
        ArgumentNullException.ThrowIfNull(protobuf);
        ArgumentNullException.ThrowIfNull(cacheUsage);

        HybridEditBackendSceneResult scene = protobuf.SceneResult ?? new HybridEditBackendSceneResult();
        HybridEditBackendMusicResult music = protobuf.MusicResult ?? new HybridEditBackendMusicResult();
        MobileHybridAdjustClipInfo[] clips = music.VideoAdjustInfo
            .Select(ConvertClip)
            .ToArray();

        return new MobileHybridEditResult(
            taskType,
            scene.VideoGroupScene,
            scene.CurrOutputDurationMs,
            scene.CurrMaxOutputDurationMs,
            scene.CurrMaxOutputDurationAllowDuplicateMs,
            scene.DedupStrength,
            music.LoopTime,
            music.MusicRepeatStartInMs,
            music.MusicRepeatEndInMs,
            music.FinalMusicStartTimeInMs,
            music.FinalMusicEndTimeInMs,
            music.MusicID,
            music.MusicPath,
            music.CutPointNum,
            clips,
            music.SelectedMode,
            cacheUsage,
            scene.AnalysisVideoScene,
            scene.MaxRatioVideoGroupScene);
    }

    private static MobileHybridAdjustClipInfo ConvertClip(VideoAdjustInfo videoAdjustInfo)
    {
        SceneSection source = videoAdjustInfo.FromSceneSection ?? new SceneSection();
        CommonClipInfo sourceClip = source.ClipInfo ?? new CommonClipInfo();
        SrcTimeRange sourceRange = sourceClip.TimeRange ?? new SrcTimeRange();
        AppInputInfo input = source.InputInfo ?? new AppInputInfo();
        AnalyzeMediaContextInfo media = source.MediaContext ?? new AnalyzeMediaContextInfo();
        CommonClipInfo adjustedClip = videoAdjustInfo.CommonClipInfo ?? new CommonClipInfo();
        SrcTimeRange adjustedRange = adjustedClip.TimeRange ?? new SrcTimeRange();

        MobileHybridClipSpeedInfo[] speeds = adjustedClip.SpeedList
            .Select(speed =>
            {
                SrcTimeRange range = speed.SpeedTimeRange ?? new SrcTimeRange();
                return new MobileHybridClipSpeedInfo(
                    range.StartTimeMs,
                    range.EndTimeMs,
                    speed.Scale,
                    speed.Factor);
            })
            .ToArray();

        return new MobileHybridAdjustClipInfo(
            source.HashId,
            source.AnimationJsonName,
            sourceRange.StartTimeMs,
            sourceRange.EndTimeMs,
            input.FileManTrimStart,
            input.FileManTrimEnd,
            input.InputVideoName,
            media.MediaFileName,
            media.Fps,
            source.PanoSectionId,
            ConvertMoveType(videoAdjustInfo.MoveType),
            adjustedRange.StartTimeMs,
            adjustedRange.EndTimeMs,
            speeds);
    }

    private static MobileHybridMoveType ConvertMoveType(int value) => value switch
    {
        >= 0 and <= 14 => (MobileHybridMoveType)value,
        _ => throw new InvalidDataException($"Unknown APEI move type {value}.")
    };
}
