using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public sealed partial class FrontendResultCache(string rootDirectory)
{
    private const int SchemaVersion = 1;
    private const string ManifestFileName = "manifest.json";
    private const string PayloadFileName = "middle-result.bin";
    private const string PartialManifestFileName = "partial-manifest.json";
    private const string PartialPayloadFileName = "partial-result.bin";

    public string RootDirectory { get; } = Path.GetFullPath(rootDirectory);

    public async Task SaveMiddleResultAsync(
        FrontendSourceIdentity source,
        MobileMiddleResult result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(result);

        var cacheDirectory = GetCacheDirectory(source);
        Directory.CreateDirectory(cacheDirectory);

        var payloadPath = Path.Combine(cacheDirectory, PayloadFileName);
        var manifestPath = Path.Combine(cacheDirectory, ManifestFileName);
        var payloadTempPath = payloadPath + ".tmp";
        var manifestTempPath = manifestPath + ".tmp";

        await File.WriteAllBytesAsync(payloadTempPath, result.Buffer, cancellationToken).ConfigureAwait(false);

        var manifest = new FrontendCacheManifest(
            SchemaVersion,
            source,
            result.VideoName,
            result.TrimSections,
            PayloadFileName,
            result.Buffer.LongLength,
            Convert.ToHexString(SHA256.HashData(result.Buffer)));

        await File.WriteAllTextAsync(manifestTempPath, EncodeManifest(manifest), cancellationToken)
            .ConfigureAwait(false);

        File.Move(payloadTempPath, payloadPath, true);
        File.Move(manifestTempPath, manifestPath, true);
    }

    public async Task<MobileMiddleResult?> TryLoadMiddleResultAsync(
        FrontendSourceIdentity source,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        var cacheDirectory = GetCacheDirectory(source);
        var manifestPath = Path.Combine(cacheDirectory, ManifestFileName);
        if (!File.Exists(manifestPath))
        {
            return null;
        }

        var manifest = DecodeMiddleManifest(await File.ReadAllTextAsync(manifestPath, cancellationToken)
            .ConfigureAwait(false));

        if (manifest is null || manifest.SchemaVersion != SchemaVersion || manifest.Source != source)
        {
            return null;
        }

        var payloadPath = Path.Combine(cacheDirectory, manifest.PayloadFileName);
        if (!File.Exists(payloadPath))
        {
            return null;
        }

        var payload = await File.ReadAllBytesAsync(payloadPath, cancellationToken).ConfigureAwait(false);
        if (payload.LongLength != manifest.PayloadLength ||
            !Convert.ToHexString(SHA256.HashData(payload)).Equals(manifest.PayloadSha256, StringComparison.Ordinal))
        {
            return null;
        }

        return new MobileMiddleResult(manifest.VideoName, payload, manifest.TrimSections);
    }

    public async Task SavePartialResultAsync(
        FrontendSourceIdentity source,
        MobilePartialFrontendResult result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(result);

        var cacheDirectory = GetCacheDirectory(source);
        Directory.CreateDirectory(cacheDirectory);

        var payloadPath = Path.Combine(cacheDirectory, PartialPayloadFileName);
        var manifestPath = Path.Combine(cacheDirectory, PartialManifestFileName);
        var payloadTempPath = payloadPath + ".tmp";
        var manifestTempPath = manifestPath + ".tmp";

        await File.WriteAllBytesAsync(payloadTempPath, result.Buffer, cancellationToken).ConfigureAwait(false);

        var manifest = new PartialFrontendCacheManifest(
            SchemaVersion,
            source,
            result.StartFrameId,
            result.StartFrameIndex,
            PartialPayloadFileName,
            result.Buffer.LongLength,
            Convert.ToHexString(SHA256.HashData(result.Buffer)));

        await File.WriteAllTextAsync(manifestTempPath, EncodeManifest(manifest), cancellationToken)
            .ConfigureAwait(false);

        File.Move(payloadTempPath, payloadPath, true);
        File.Move(manifestTempPath, manifestPath, true);
    }

    public async Task<MobilePartialFrontendResult?> TryLoadPartialResultAsync(
        FrontendSourceIdentity source,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        var cacheDirectory = GetCacheDirectory(source);
        var manifestPath = Path.Combine(cacheDirectory, PartialManifestFileName);
        if (!File.Exists(manifestPath))
        {
            return null;
        }

        var manifest = DecodePartialManifest(await File.ReadAllTextAsync(manifestPath, cancellationToken)
            .ConfigureAwait(false));

        if (manifest is null || manifest.SchemaVersion != SchemaVersion || manifest.Source != source)
        {
            return null;
        }

        var payloadPath = Path.Combine(cacheDirectory, manifest.PayloadFileName);
        if (!File.Exists(payloadPath))
        {
            return null;
        }

        var payload = await File.ReadAllBytesAsync(payloadPath, cancellationToken).ConfigureAwait(false);
        if (payload.LongLength != manifest.PayloadLength ||
            !Convert.ToHexString(SHA256.HashData(payload)).Equals(manifest.PayloadSha256, StringComparison.Ordinal))
        {
            return null;
        }

        return new MobilePartialFrontendResult(manifest.StartFrameId, manifest.StartFrameIndex, payload);
    }

    public string GetCacheKey(FrontendSourceIdentity source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var text = string.Join(
            '\n',
            Path.GetFullPath(source.FullPath).ToUpperInvariant(),
            source.Length.ToString(CultureInfo.InvariantCulture),
            source.LastWriteTimeUtcTicks.ToString(CultureInfo.InvariantCulture),
            source.FrameCount.ToString(CultureInfo.InvariantCulture),
            source.FrameRate.ToString("R", CultureInfo.InvariantCulture),
            source.Width.ToString(CultureInfo.InvariantCulture),
            source.Height.ToString(CultureInfo.InvariantCulture),
            source.ModelSetFingerprint);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    private string GetCacheDirectory(FrontendSourceIdentity source) =>
        Path.Combine(RootDirectory, GetCacheKey(source));

    internal sealed record FrontendCacheManifest(
        int SchemaVersion,
        FrontendSourceIdentity Source,
        string VideoName,
        AutoEditFrameRange[] TrimSections,
        string PayloadFileName,
        long PayloadLength,
        string PayloadSha256);

    internal sealed record PartialFrontendCacheManifest(
        int SchemaVersion,
        FrontendSourceIdentity Source,
        int StartFrameId,
        int StartFrameIndex,
        string PayloadFileName,
        long PayloadLength,
        string PayloadSha256);

}
