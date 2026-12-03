using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public enum MobileHybridBusiness
{
    Unknown = -1,
    Playback = 0,
    Gallery = 1,
    Editing = 2
}

public enum MobileHybridClipStatus
{
    AddMaterial = 0,
    UserAddClip = 1,
    UserOldClip = 2
}

public enum MobileHybridSourceType
{
    Plane = 0,
    Panorama = 1,
    SingleFisheye = 2
}

public enum MobileHybridShootingMode
{
    VideoNormal = 0,
    VideoBulletTime = 1,
    VideoTimelapse = 2,
    PhotoNormal = 3,
    PhotoHdr = 4,
    PhotoIntervalShooting = 5,
    VideoHdr = 6,
    PhotoBurst = 7,
    VideoStaticTimelapse = 8,
    VideoTimeshift = 9,
    PhotoAebNightMode = 10,
    VideoSuperNormal = 11,
    VideoLoopRecording = 12,
    PhotoStarlapse = 13,
    PhotoPanoMode = 14,
    VideoFpv = 15,
    VideoMovie = 16,
    VideoSlowMotion = 17,
    VideoSelfie = 18,
    PureShotPlus = 19,
    VideoPure = 20,
    VideoStarlapse = 21,
    PhotoStarTrail = 22,
    VideoDashCam = 23,
    VideoVirtualPtz = 24,
    VideoIev = 27,
    VideoConcert = 33,
    FolderTypeIntervalVideo = 100,
    PhotoLive = 101,
    VideoPrerecord = 102,
    VideoMobilePhone = 103,
    PhotoMobilePhone = 104
}

public sealed class MobileHybridAnalyzeConfig
{
    [JsonProperty("abTestConfig")]
    public MobileHybridAbTestConfig? AbTestConfig { get; init; }

    [JsonProperty("allowDuplicateSection")]
    public bool AllowDuplicateSection { get; init; }

    [JsonProperty("business")]
    public int Business { get; init; } = (int)MobileHybridBusiness.Unknown;

    [JsonProperty("configList")]
    public List<MobileHybridSingleConfig>? ConfigList { get; init; }

    [JsonProperty("currentSessionDir")]
    public string? CurrentSessionDir { get; init; }

    [JsonProperty("editorModelIDPathList")]
    public MobileHybridModelPath[]? EditorModelIdPathList { get; init; }

    [JsonProperty("hybridEditMusicJson")]
    public string? HybridEditMusicJson { get; init; }

    [JsonProperty("hybridEditRootDir")]
    public string? HybridEditRootDir { get; init; }

    [JsonProperty("inputClipList")]
    public List<MobileHybridInputClip>? InputClipList { get; init; }

    [JsonProperty("lastStartTimeMs")]
    public double LastStartTimeMs { get; init; }

    [JsonProperty("maxOutputDuration")]
    public float MaxOutputDuration { get; init; }

    [JsonProperty("minOutputDuration")]
    public float MinOutputDuration { get; init; }

    [JsonProperty("needRunSceneAnalyze")]
    public bool NeedRunSceneAnalyze { get; init; }

    [JsonProperty("returnMaxDuration")]
    public bool ReturnMaxDuration { get; init; }

    [JsonProperty("useLastSelectedResult")]
    public bool UseLastSelectedResult { get; init; }
}

public sealed class MobileHybridAbTestConfig
{
    [JsonProperty("applyTimeFix")]
    public bool ApplyTimeFix { get; init; }

    [JsonProperty("enableStartEndingOptimization")]
    public bool EnableStartEndingOptimization { get; init; }

    [JsonProperty("selectBest")]
    public bool SelectBest { get; init; }
}

public sealed class MobileHybridSingleConfig
{
    [JsonProperty("assetParams")]
    public MobileHybridAssetParams? AssetParams { get; init; }

    [JsonProperty("fps")]
    public double Fps { get; init; }

    [JsonProperty("frameCount")]
    public int FrameCount { get; init; }

    [JsonProperty("hasCameraFrontResult")]
    public bool HasCameraFrontResult { get; init; }

    [JsonProperty("index")]
    public int Index { get; init; }

    [JsonProperty("isStitched")]
    public bool IsStitched { get; init; }

    [JsonProperty("rootDir")]
    public string? RootDir { get; init; }

    [JsonProperty("shootingMode")]
    public int ShootingMode { get; init; }

    [JsonProperty("shouldBvaTrimForApei")]
    public bool ShouldBvaTrimForApei { get; init; }

    [JsonProperty("speedFactor")]
    public double SpeedFactor { get; init; }

    [JsonProperty("srcType")]
    public int SourceType { get; init; }

    [JsonProperty("stabilizerPath")]
    public string? StabilizerPath { get; init; }

    [JsonProperty("stitchOffset")]
    public string? StitchOffset { get; init; }

    [JsonProperty("trimEndInMsArray")]
    public double[]? TrimEndInMsArray { get; init; }

    [JsonProperty("trimStartInMsArray")]
    public double[]? TrimStartInMsArray { get; init; }

    [JsonProperty("urls")]
    public string[]? Urls { get; init; }

    [JsonProperty("videoMediaDuration")]
    public double VideoMediaDuration { get; init; }

    [JsonProperty("videoName")]
    public string? VideoName { get; init; }
}

public sealed class MobileHybridInputClip
{
    [JsonProperty("clipCurrentInfo")]
    public MobileHybridClipCurrentInfo? ClipCurrentInfo { get; init; }

    [JsonProperty("clipStatus")]
    public int ClipStatus { get; init; }

    [JsonProperty("videoName")]
    public string? VideoName { get; init; }
}

public sealed class MobileHybridClipCurrentInfo
{
    [JsonProperty("adjustEndMs")]
    public double AdjustEndMs { get; init; }

    [JsonProperty("adjustStartMs")]
    public double AdjustStartMs { get; init; }

    [JsonProperty("hashId")]
    public string HashId { get; init; } = string.Empty;

    [JsonProperty("speedList")]
    public List<MobileHybridConfigSpeedInfo>? SpeedList { get; init; }
}

public sealed class MobileHybridConfigSpeedInfo
{
    [JsonProperty("endTimeMs")]
    public double EndTimeMs { get; init; }

    [JsonProperty("factor")]
    public double Factor { get; init; }

    [JsonProperty("scale")]
    public double Scale { get; init; }

    [JsonProperty("startTimeMs")]
    public double StartTimeMs { get; init; }
}

public sealed class MobileHybridModelPath
{
    [JsonProperty("modelID")]
    public int ModelId { get; init; }

    [JsonProperty("modelPath")]
    public string? ModelPath { get; init; }

    [JsonProperty("nnapiPath")]
    public string? NnapiPath { get; init; }

    [JsonProperty("snpePath")]
    public string? SnpePath { get; init; }

    [JsonProperty("tunningPath")]
    public string? TunningPath { get; init; }

    [JsonProperty("xmlPath")]
    public string? XmlPath { get; init; }
}

public sealed class MobileHybridAssetParams
{
    [JsonProperty("cameraTypeName")]
    public string? CameraTypeName { get; init; }

    [JsonProperty("durationMS")]
    public double DurationMs { get; init; }

    [JsonProperty("firstFrameTimeOffsetMs")]
    public double FirstFrameTimeOffsetMs { get; init; }

    [JsonProperty("fps")]
    public double Fps { get; init; }

    [JsonProperty("height")]
    public int Height { get; init; }

    [JsonProperty("isImage")]
    public bool IsImage { get; init; }

    [JsonProperty("isReverseTrack")]
    public bool IsReverseTrack { get; init; }

    [JsonProperty("isStitched")]
    public bool IsStitched { get; init; }

    [JsonProperty("resolvedOffset")]
    public string? ResolvedOffset { get; init; }

    [JsonProperty("rotate")]
    public int Rotate { get; init; }

    [JsonProperty("totalFrameCount")]
    public int TotalFrameCount { get; init; }

    [JsonProperty("trackCount")]
    public int TrackCount { get; init; }

    [JsonProperty("width")]
    public int Width { get; init; }
}
