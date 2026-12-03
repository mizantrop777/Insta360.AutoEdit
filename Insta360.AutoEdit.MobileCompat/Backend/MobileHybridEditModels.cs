namespace Insta360.AutoEdit.MobileCompat.Backend;

public enum MobileHybridTaskType
{
    First = 0,
    Add = 1,
    AdjustDuration = 2,
    SwitchMusic = 3,
    SwitchTemplate = 4
}

public enum MobileHybridMoveType
{
    Normal = 0,
    AsteroidToFocus = 1,
    AsteroidToLandscape = 2,
    AsteroidToForward = 3,
    FocusToFocus = 4,
    FocusToLandscape = 5,
    FocusToForward = 6,
    FocusToAsteroid = 7,
    LandscapeToFocus = 8,
    LandscapeToLandscape = 9,
    LandscapeToForward = 10,
    LandscapeToAsteroid = 11,
    ForwardToFocus = 12,
    ForwardToLandscape = 13,
    ForwardToAsteroid = 14
}

public sealed record MobileHybridClipSpeedInfo(
    double StartTimeMs,
    double EndTimeMs,
    double Scale,
    double Factor);

public sealed record MobileHybridAdjustClipInfo(
    string HashId,
    string AnimationJsonName,
    double ClipStartTimeMs,
    double ClipEndTimeMs,
    int FileManTrimStart,
    int FileManTrimEnd,
    string InputVideoName,
    string MediaFileName,
    double Fps,
    int PanoSectionId,
    MobileHybridMoveType MoveType,
    double AdjustStartTimeMs,
    double AdjustEndTimeMs,
    IReadOnlyList<MobileHybridClipSpeedInfo> SpeedList);

public sealed record MobileHybridEditResult(
    MobileHybridTaskType TaskType,
    string VideoGroupScene,
    float DefaultDurationMs,
    float MaxOutputDurationMs,
    float MaxOutputDurationAllowDuplicateMs,
    float DedupStrength,
    int LoopTime,
    double MusicRepeatStartMs,
    double MusicRepeatEndMs,
    double FinalMusicStartTimeMs,
    double FinalMusicEndTimeMs,
    string MusicId,
    string MusicPath,
    int CutPointNum,
    IReadOnlyList<MobileHybridAdjustClipInfo> AdjustClipInfos,
    string SectionsOptType,
    IReadOnlyDictionary<string, object> CacheUsage,
    string AnalysisVideoScene,
    string MaxRatioVideoGroupScene);
