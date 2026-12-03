namespace Insta360.AutoEdit.Core.Models;

/// <summary>
/// Native strategy identifiers used by Insta360 AutoeditorGeneralBackendImpl.
/// The numeric values are part of the mobile/native contract.
/// </summary>
public enum MobileAutoEditStrategy
{
    None = 0,
    Automatic = None,
    Highlight = 1,
    FlashbackStory = 2,
    Story = 3,
    BurnCut = 4
}

public enum MobileMaterialType
{
    Video = 0,
    Image = 1
}

public enum MobileEffectType
{
    Normal = 0,
    Special = 1
}

public sealed record FrontendSourceIdentity(
    string FullPath,
    long Length,
    long LastWriteTimeUtcTicks,
    int FrameCount,
    double FrameRate,
    int Width,
    int Height,
    string ModelSetFingerprint);

public readonly record struct AutoEditFrameRange(int Start, int End);

public sealed record MobileFrontendSection(
    int Start,
    int End,
    string VideoName,
    float Score,
    string[] Tags,
    AutoEditFrameRange[] AudioDuckSections,
    MobileMaterialType Type = MobileMaterialType.Video,
    float ImageDurationSeconds = -1,
    string? SpeedEffectType = null,
    MobileTimeScale[]? TimeScales = null);

/// <summary>
/// AI speed interval emitted by AutoClipV3. Start and End are seconds in the
/// selected source section; FactorEnd is preserved even though the recovered
/// Android editor currently applies Factor only.
/// </summary>
public readonly record struct MobileTimeScale(
    float StartSeconds,
    float EndSeconds,
    float Factor,
    float FactorEnd);

/// <summary>
/// A resumable frontend result. Buffer contains the native frontend payload; the
/// mobile-compatible project owns its protobuf and FlatBuffers codecs.
/// </summary>
public sealed record MobilePartialFrontendResult(
    int StartFrameId,
    int StartFrameIndex,
    byte[] Buffer);

/// <summary>
/// Per-source result passed from AutoClipV3 frontend to the general backend.
/// </summary>
public sealed record MobileMiddleResult(
    string VideoName,
    byte[] Buffer,
    AutoEditFrameRange[] TrimSections,
    string? FilePath = null,
    MobileMaterialType Type = MobileMaterialType.Video,
    bool IsEncrypted = false);

public readonly record struct MobileMusicInterval(float StartSeconds, float EndSeconds);

public readonly record struct MobileEffectInfo(float TimeSeconds, MobileEffectType Type);

public sealed record MobileBackendInput(
    string? MusicPath,
    string? DebugPath,
    string? MusicType,
    MobileMiddleResult[] MiddleResults,
    float RequiredDurationSeconds,
    MobileAutoEditStrategy Strategy,
    MobileMusicInterval? MusicInterval,
    bool IsTc2Mode);

public sealed record MobileBackendResult(
    MobileAutoEditStrategy Strategy,
    MobileFrontendSection[] VideoSections,
    MobileFrontendSection[] AudioSections,
    MobileMusicInterval? MusicInterval,
    MobileEffectInfo[] Effects);
