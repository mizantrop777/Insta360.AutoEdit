using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Google.Protobuf;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.Stitching;
using Insta360.AutoEdit.MobileCompat.Apei;
using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobileApeiFrontendRunResult(
    ApeiFrontEndResult Result,
    FrontendSourceIdentity SourceIdentity,
    string CachePath,
    bool LoadedFromCache)
{
    public int AnalyzedFrameCount => Result.ResultMap?.Entries.Count ?? 0;
}

public sealed record MobileApeiModelFiles(
    MobileApeiAlgorithmType ModelType,
    string PrimaryModelPath)
{
    public string ModelVersion => Path.GetFileName(PrimaryModelPath);

    public string Fingerprint
    {
        get
        {
            var info = new FileInfo(PrimaryModelPath);
            string identity = string.Join(
                '\n',
                ModelType.ToString(),
                MobileApeiModelPathIdentity.CanonicalPath(info.FullName).ToUpperInvariant(),
                info.Length.ToString(CultureInfo.InvariantCulture),
                info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).ToLowerInvariant();
        }
    }
}

public static class MobileApeiModelLocator
{
    public static MobileApeiModelFiles? FindStandard(string startDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(startDirectory);

        string? configured = Environment.GetEnvironmentVariable("INSTA360_MODEL_DIRECTORY");
        if (TryCreate(configured, out MobileApeiModelFiles? configuredFiles))
        {
            return configuredFiles;
        }

        for (DirectoryInfo? directory = new(Path.GetFullPath(startDirectory));
             directory is not null;
             directory = directory.Parent)
        {
            string[] candidates =
            [
                Path.Combine(directory.FullName, "models"),
                Path.Combine(directory.FullName, "research", "jadx-resources", "resources", "assets", "model")
            ];
            foreach (string candidate in candidates)
            {
                if (TryCreate(candidate, out MobileApeiModelFiles? files))
                {
                    return files;
                }
            }
        }

        return null;
    }

    private static bool TryCreate(string? directory, out MobileApeiModelFiles? files)
    {
        files = null;
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        string primary = Path.Combine(
            Path.GetFullPath(directory),
            MobileApeiAndroidModelCatalog.StandardPrimaryModelFileName);
        if (!File.Exists(primary))
        {
            return false;
        }

        files = new MobileApeiModelFiles(MobileApeiAlgorithmType.Standard, primary);
        return true;
    }
}

public sealed class MobileApeiFrontendSession : IDisposable
{
    private readonly MobileApeiModelFiles _models;
    private readonly FrontendResultCache _cacheKeys;
    private MobileApeiModelRunner? _runner;
    private volatile bool _disposed;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private readonly CancellationTokenSource _lifetime = new();

    public MobileApeiFrontendSession(MobileApeiModelFiles models, string cacheDirectory)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        _models = models;
        _cacheKeys = new FrontendResultCache(cacheDirectory);
    }

    public async Task<MobileApeiFrontendRunResult> AnalyzeAsync(
        string panoramaPath,
        IProgress<MobileApeiFrontendProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (Path.GetExtension(panoramaPath).Equals(".lrv", StringComparison.OrdinalIgnoreCase) ||
            Path.GetExtension(panoramaPath).Equals(".insv", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Физический файл X3 нельзя анализировать как готовую панораму. Передайте логическую запись с обоими оригиналами.", nameof(panoramaPath));
        return await AnalyzeSourceAsync(panoramaPath, null, null, progress, cancellationToken).ConfigureAwait(false);
    }

    public async Task<MobileApeiFrontendRunResult> AnalyzeAsync(
        Insta360MediaBundle bundle, StitchCalibrationSelection calibration,
        IProgress<MobileApeiFrontendProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        string[] inputs = MediaSdkApeiPanoramaSource.GetInputPaths(bundle);
        return await AnalyzeSourceAsync(inputs[0], bundle, calibration, progress, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>APEI with the accepted Windows frame recipe. Research calls remain
    /// fresh by default; production may reuse a complete cache with matching provenance.</summary>
    public Task<MobileApeiFrontendRunResult> AnalyzeAcceptedAsync(
        Insta360MediaBundle bundle, StitchCalibrationSelection calibration, MediaSdkOptions inputOptions,
        IProgress<MobileApeiFrontendProgress>? progress = null, CancellationToken cancellationToken = default,
        bool forceFresh = true, MobileApeiFrontendRoute route = MobileApeiFrontendRoute.Standalone2346)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        ArgumentNullException.ThrowIfNull(inputOptions);
        if (!bundle.HasCompleteDualLensOriginal)
            throw new ArgumentException("Принятый рецепт требует оба оригинала.", nameof(bundle));
        if (string.IsNullOrWhiteSpace(inputOptions.FrameWorkspaceDirectory))
            throw new ArgumentException("Нужна явная рабочая папка кадров приложения.", nameof(inputOptions));
        return AnalyzeSourceAsync(bundle.OriginalPaths[0], bundle, calibration, progress, cancellationToken, inputOptions, forceFresh, route);
    }

    private async Task<MobileApeiFrontendRunResult> AnalyzeSourceAsync(
        string panoramaPath, Insta360MediaBundle? bundle, StitchCalibrationSelection? calibration,
        IProgress<MobileApeiFrontendProgress>? progress, CancellationToken cancellationToken, MediaSdkOptions? acceptedOptions = null,
        bool forceFresh = false, MobileApeiFrontendRoute route = MobileApeiFrontendRoute.Standalone2346)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
        await _operationGate.WaitAsync(linked.Token).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return await AnalyzeSourceCoreAsync(panoramaPath, bundle, calibration, progress, linked.Token, acceptedOptions, forceFresh, route)
                .ConfigureAwait(false);
        }
        finally
        {
            if (_disposed) _runner?.Dispose();
            _operationGate.Release();
        }
    }

    private async Task<MobileApeiFrontendRunResult> AnalyzeSourceCoreAsync(
        string panoramaPath, Insta360MediaBundle? bundle, StitchCalibrationSelection? calibration,
        IProgress<MobileApeiFrontendProgress>? progress, CancellationToken cancellationToken, MediaSdkOptions? acceptedOptions = null,
        bool forceFresh = false, MobileApeiFrontendRoute route = MobileApeiFrontendRoute.Standalone2346)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(panoramaPath);

        string fullPath = Path.GetFullPath(panoramaPath);
        FileInfo file = new(fullPath);
        if (!file.Exists)
        {
            throw new FileNotFoundException("APEI source was not found.", fullPath);
        }

        NativeMediaInfo mediaInfo = await Task.Run(() =>
        {
            using var media = NativeMediaFile.Open(fullPath);
            return media.Info;
        }, cancellationToken).ConfigureAwait(false);

        // Fingerprint the actual input(s) and preparation, including LRV selection.
        string inputIdentity = bundle is null ? "equirectangular-input-v1" :
            (acceptedOptions is null ? "MediaSDK-3.1.5-mobile1280-hwdecode-fisheye-nv12-flags-dynamic-opencv470-linear896-v6|" : MediaSdkFrameBatch.AcceptedPreparationId + "|") + calibration!.Source + "|" + calibration.Profile + "|" +
            string.Join("|", (acceptedOptions is null ? MediaSdkApeiPanoramaSource.GetInputPaths(bundle) : bundle.OriginalPaths).Select(path =>
            {
                var original = new FileInfo(path);
                if (!original.Exists) throw new FileNotFoundException("Не найден оригинал X3.", path);
                return FormattableString.Invariant($"{original.FullName.ToUpperInvariant()}:{original.Length}:{original.LastWriteTimeUtc.Ticks}");
            }));
        string modelFingerprint=_models.Fingerprint;
        string Fingerprint(string contract)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            modelFingerprint+"|"+MobileApeiPostprocessor.AlgorithmRevision+"|"+contract+"|"+inputIdentity))).ToLowerInvariant();
        string legacyFingerprint=Fingerprint(MobileApeiVideoInfoFactory.AlgorithmRevision+"|"+MobileApeiFrameIndexCalculator.AlgorithmRevision);
        string fingerprint=route==MobileApeiFrontendRoute.PanoHighlight2347?Fingerprint(MobilePanoApeiFrontendContract.AlgorithmRevision):legacyFingerprint;
        MobileApeiAnalysisSampling sampling = MobileApeiAnalysisSampling.Create(mediaInfo.Duration, mediaInfo.FrameRate,route);

        var identity = new FrontendSourceIdentity(
            fullPath,
            file.Length,
            file.LastWriteTimeUtc.Ticks,
            sampling.VideoInfo.TotalFrameCount,
            mediaInfo.FrameRate,
            mediaInfo.Width,
            mediaInfo.Height,
            fingerprint);
        string cacheDirectory = Path.Combine(_cacheKeys.RootDirectory, _cacheKeys.GetCacheKey(identity));
        string cachePath = Path.Combine(cacheDirectory, MobileApeiFrontendResultCodec.CacheFileName);

        progress?.Report(new MobileApeiFrontendProgress(0, sampling.FrameIndices.Count, sampling.FrameIndices[0]));
        // Cache identity includes both originals, calibration, preparation and model
        // revisions; the completeness check rejects interrupted and foreign results.
        ApeiFrontEndResult? cached = forceFresh ? null : TryLoad(cachePath);
        if (cached is not null && sampling.IsComplete(cached, _models.ModelVersion))
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new MobileApeiFrontendProgress(sampling.FrameIndices.Count,
                sampling.FrameIndices.Count, sampling.FrameIndices[^1]));
            return new MobileApeiFrontendRunResult(cached, identity, cachePath, true);
        }

        if(!forceFresh&&route==MobileApeiFrontendRoute.PanoHighlight2347)
        {
            var previousSampling=MobileApeiAnalysisSampling.Create(mediaInfo.Duration,mediaInfo.FrameRate);
            var previousIdentity=identity with {FrameCount=previousSampling.VideoInfo.TotalFrameCount,ModelSetFingerprint=legacyFingerprint};
            string previousPath=Path.Combine(_cacheKeys.RootDirectory,_cacheKeys.GetCacheKey(previousIdentity),MobileApeiFrontendResultCodec.CacheFileName);
            var previous=TryLoad(previousPath);
            var adapted=previous is null?null:MobilePanoApeiFrontendContract.AdaptVerifiedLegacyCache(previous,previousSampling,sampling,_models.ModelVersion);
            if(adapted is not null)
            {
                string rowsHash=ModelEntriesHash(previous!);
                if(rowsHash!=ModelEntriesHash(adapted))throw new InvalidDataException("Migration changed actual model entries.");
                await SaveCompletedAsync(cacheDirectory,cachePath,adapted,cancellationToken).ConfigureAwait(false);
                var receipt=new JObject { ["contract"]=MobilePanoApeiFrontendContract.AlgorithmRevision,
                    ["sourceCache"]=previousPath,["sourceModelFingerprint"]=modelFingerprint,["targetCache"]=cachePath,
                    ["sampleCount"]=sampling.FrameIndices.Count,["modelEntriesSha256"]=rowsHash,["modelEntriesUnchanged"]=true,
                    ["oldTotalFrames"]=previous!.VideoInfo.TotalFrameCount,["newTotalFrames"]=adapted.VideoInfo.TotalFrameCount,
                    ["oldComeFrom"]=previous.ResultMap.ComeFrom,["newComeFrom"]=adapted.ResultMap.ComeFrom,
                    ["oldModelVersion"]=previous.ResultMap.ModelVersion,["newModelVersion"]=adapted.ResultMap.ModelVersion };
                await File.WriteAllTextAsync(Path.Combine(cacheDirectory,"profile-migration.json"),receipt.ToString(Newtonsoft.Json.Formatting.Indented),cancellationToken).ConfigureAwait(false);
                progress?.Report(new(sampling.FrameIndices.Count,sampling.FrameIndices.Count,sampling.FrameIndices[^1]));
                return new(adapted,identity,cachePath,true);
            }
        }

        _runner ??= await Task.Run(() => MobileApeiModelRunner.LoadPrimary(
            _models.ModelType, _models.PrimaryModelPath, Math.Clamp(Environment.ProcessorCount / 2, 1, 4)),
            cancellationToken).ConfigureAwait(false);
        using IMobileApeiPanoramaSource source = bundle is null
            ? new NativeMediaApeiPanoramaSource(fullPath)
            : new MediaSdkApeiPanoramaSource(bundle, calibration!, acceptedOptions, acceptedRecipe: acceptedOptions is not null);
        var analyzer = new MobileApeiFrontendAnalyzer(_runner);
        ApeiFrontEndResult result = await analyzer.AnalyzeAsync(
            source,
            _models.ModelVersion,
            progress,
            cancellationToken,route).ConfigureAwait(false);

        if (!sampling.IsComplete(result, _models.ModelVersion))
            throw new InvalidDataException("Анализ не покрыл все ожидаемые кадры; неполный apei.pb не сохранён как готовый.");
        await SaveCompletedAsync(cacheDirectory,cachePath,result,cancellationToken).ConfigureAwait(false);
        return new MobileApeiFrontendRunResult(result, identity, cachePath, false);
    }

    private static string ModelEntriesHash(ApeiFrontEndResult result)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length=stackalloc byte[4];
        foreach(var entry in result.ResultMap.Entries)
        {
            byte[] data=entry.ToByteArray();
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(length,data.Length);
            hash.AppendData(length);hash.AppendData(data);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static async Task SaveCompletedAsync(string cacheDirectory,string cachePath,ApeiFrontEndResult result,CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(cacheDirectory);
        string temporaryPath = cachePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporaryPath, MobileApeiFrontendResultCodec.Serialize(result), cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, cachePath, true);
        }
        finally { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _lifetime.Cancel();
        // A native MNN Run cannot be disposed while it is executing. The active
        // operation releases the runner in its finally after cancellation.
        if (_operationGate.Wait(0))
        {
            try { _runner?.Dispose(); }
            finally { _operationGate.Release(); }
        }
    }

    private static ApeiFrontEndResult? TryLoad(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return MobileApeiFrontendResultCodec.Load(path);
        }
        catch (InvalidProtocolBufferException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

}
