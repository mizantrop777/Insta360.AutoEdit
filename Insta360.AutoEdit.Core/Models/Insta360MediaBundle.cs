namespace Insta360.AutoEdit.Core.Models;

public sealed record Insta360MediaBundle(
    string ClipId,
    string? ProxyPath,
    string[] OriginalPaths)
{
    // Mobile InsFileUrl.b() scopes a recording's filename identity by its parent.
    public string RecordingKey => Path.Combine(
        Path.GetDirectoryName(OriginalPaths.FirstOrDefault() ?? ProxyPath ?? string.Empty) ?? string.Empty,
        ClipId);

    // RecordingKey is an absolute source identity, never a relative cache path.
    public string CacheDirectoryName => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(RecordingKey).ToUpperInvariant()))).ToLowerInvariant();

    public bool HasProxy => ProxyPath is not null;
    public bool HasCompleteDualLensOriginal => OriginalPaths.Length == 2;

    public string? PreferredAnalysisPath => ProxyPath ?? OriginalPaths.FirstOrDefault();

    public IReadOnlyList<string> AllPaths => ProxyPath is null
        ? OriginalPaths
        : [ProxyPath, .. OriginalPaths];
}
