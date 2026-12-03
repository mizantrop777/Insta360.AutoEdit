using System.Globalization;
using System.IO.Compression;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateResourceDownloader(
    HttpClient httpClient,
    TemplateApiClient apiClient,
    TemplateCacheRepository cache,
    TemplateCachePaths paths)
{
    private readonly SemaphoreSlim _downloadGate = new(1, 1);
    private readonly TemplateIntegrityValidator _validator = new(paths);

    public async Task<MobileTemplateBundle?> DownloadAsync(
        TemplateItemData template,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(template);
        await _downloadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            MobileTemplateBundle? cached = await TryLoadCachedAsync(template, cancellationToken)
                .ConfigureAwait(false);
            if (cached?.IsUsable == true)
            {
                progress?.Report(1);
                return cached;
            }

            // An invalid cached bundle must not pin an obsolete descriptor forever.
            TemplateEffectData? details = cached is not null
                ? await apiClient.GetTemplateDetailsAsync(template, cancellationToken).ConfigureAwait(false)
                : await cache.LoadDetailsAsync(template.Id, cancellationToken).ConfigureAwait(false)
                    ?? await apiClient.GetTemplateDetailsAsync(template, cancellationToken).ConfigureAwait(false);
            if (details is null)
            {
                return null;
            }

            await cache.SaveServerDataAsync(template, cancellationToken).ConfigureAwait(false);
            await cache.SaveDetailsAsync(template.Id, details, cancellationToken).ConfigureAwait(false);

            long? musicId = SelectMusicId(template, details);
            if (musicId is null)
            {
                return null;
            }

            template.UsedMusicId = musicId;
            // Persist the chosen variant too: reopening must not choose another
            // random music ID whose resources were never downloaded.
            await cache.SaveServerDataAsync(template, cancellationToken).ConfigureAwait(false);
            MusicItemResult music = await apiClient.GetMusicItemAsync(
                musicId.Value,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            await cache.SaveMusicInfoAsync(template.Id, musicId.Value, music, cancellationToken)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(music.Url))
            {
                return null;
            }

            string musicPath = paths.GetBgmPath(template.Id, musicId.Value);
            await DownloadFileAsync(
                music.Url,
                musicPath,
                value => progress?.Report(value * 0.5),
                cancellationToken).ConfigureAwait(false);

            string? zipPath = null;
            if (!string.IsNullOrWhiteSpace(template.ResourceZipUrl))
            {
                zipPath = paths.GetTemplateZipPath(template.Id, template.ResourceZipUrl);
                await DownloadFileAsync(
                    template.ResourceZipUrl,
                    zipPath,
                    value => progress?.Report(0.5 + (value * 0.5)),
                    cancellationToken).ConfigureAwait(false);
                ExtractTemplateZip(template, zipPath);
                ProtectZipLicenses(zipPath);
            }

            if (string.Equals(template.NewTemplateType, "ugc", StringComparison.Ordinal))
            {
                await DownloadUgcVideosAsync(template, cancellationToken).ConfigureAwait(false);
            }

            await DownloadMissingResourcesAsync(template,details,cancellationToken).ConfigureAwait(false);
            int status = _validator.Validate(template, details);
            progress?.Report(1);
            return new MobileTemplateBundle(
                template.Id,
                status,
                details,
                music,
                musicPath,
                zipPath);
        }
        finally
        {
            _downloadGate.Release();
        }
    }

    public async Task<MobileTemplateBundle?> TryLoadCachedAsync(
        TemplateItemData template,
        CancellationToken cancellationToken = default)
    {
        TemplateEffectData? details = await cache.LoadDetailsAsync(template.Id, cancellationToken)
            .ConfigureAwait(false);
        if (details is null)
        {
            return null;
        }

        var savedItem=await cache.LoadServerDataAsync(template.Id,cancellationToken).ConfigureAwait(false);
        long? musicId=template.UsedMusicId??savedItem?.UsedMusicId??SelectMusicId(template,details);
        MusicItemResult? music = musicId is null
            ? null
            : await cache.LoadMusicInfoAsync(template.Id, musicId.Value, cancellationToken).ConfigureAwait(false);
        string? musicPath = musicId is null ? null : paths.GetBgmPath(template.Id, musicId.Value);
        if (music is null || musicPath is null || !File.Exists(musicPath))
        {
            return null;
        }

        template.UsedMusicId=musicId;
        string? zipPath = string.IsNullOrWhiteSpace(template.ResourceZipUrl)
            ? null
            : paths.GetTemplateZipPath(template.Id, template.ResourceZipUrl);
        if(zipPath is not null&&File.Exists(zipPath))ProtectZipLicenses(zipPath);
        TemplateResourceOverrides.ProtectRecoveredLicenses(paths,details);
        return new MobileTemplateBundle(
            template.Id,
            _validator.Validate(template, details),
            details,
            music,
            musicPath,
            zipPath);
    }

    internal static long? SelectMusicId(TemplateItemData template, TemplateEffectData details)
    {
        if (template.UsedMusicId is not null)
        {
            return template.UsedMusicId;
        }

        long[] candidates = (template.MusicIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long id)
                ? id
                : (long?)null)
            .Where(value => value.HasValue)
            .Select(value => value!.Value)
            .ToArray();
        if (candidates.Length > 0)
        {
            return candidates[Random.Shared.Next(candidates.Length)];
        }

        return details.BackgroundMusic?.MusicId;
    }

    private async Task DownloadMissingResourcesAsync(TemplateItemData template,TemplateEffectData details,CancellationToken token)
    {
        var catalog=(template.StickerList??[]).Where(sticker=>sticker.StickerType is "transition" or "sticker" or "compoundCaption" or "videoFilter").Select(sticker=>
        {
            string name=Uri.TryCreate(sticker.StickerUrl,UriKind.Absolute,out var uri)?Uri.UnescapeDataString(Path.GetFileName(uri.AbsolutePath)):string.Empty;
            string id=name.Split('.')[0];return new TemplateResourceItemData{PackageId=id,FxFileName=name,VerifyId=id+".lic"};
        });
        var items=TemplateIntegrityValidator.EnumerateMeisheItems(details).Concat(catalog)
            .Where(i=>TemplateResourceOverrides.IsResourceFile(i.PackageId,i.FxFileName)&&
                (!TemplateIntegrityValidator.IsUsableResourceFile(TemplateResourceOverrides.Resolve(paths,i.PackageId,i.FxFileName))||
                 !TemplateIntegrityValidator.IsUsableResourceFile(TemplateResourceOverrides.ResolveLicense(paths,i.PackageId,i.FxFileName,i.VerifyId))))
            .DistinctBy(i=>(i.PackageId,i.FxFileName)).ToArray();
        foreach(var item in items)
        {
            string id=item.PackageId!,requested=item.FxFileName!,licenseName=id+".lic";
            if(item.VerifyId!=licenseName)throw new InvalidDataException("Несогласованное имя лицензии ресурса "+id);
            string? expected=TemplateResourceOverrides.IsApproved(id,requested)?TemplateResourceOverrides.ActualFileFor(id):null;
            string? Name(string? url)
            {
                if(!Uri.TryCreate(url,UriKind.Absolute,out var uri))return null;
                string name=Uri.UnescapeDataString(Path.GetFileName(uri.AbsolutePath));
                return TemplateResourceOverrides.IsOfficialUrl(url,name)&&TemplateResourceOverrides.IsCompatibleFile(id,requested,name)&&(expected is null||expected==name)?name:null;
            }
            string? actual=null,source=null;
            // First use this template's actual catalog entry; only identical UUID,
            // resource kind and genuine filenames can enter the shared cache.
            var listed=(template.StickerList??[]).Where(sticker=>Name(sticker.StickerUrl) is not null&&TemplateResourceOverrides.IsOfficialUrl(sticker.StickerFile,licenseName)).OrderByDescending(sticker=>Name(sticker.StickerUrl)==requested).FirstOrDefault();
            if(listed is not null)
            {
                try{actual=Name(listed.StickerUrl)!;await DownloadResourcePairAsync(id,actual,listed.StickerUrl!,listed.StickerFile!,token).ConfigureAwait(false);source=listed.StickerUrl;}
                catch(Exception error)when(error is HttpRequestException or InvalidDataException){actual=null;}
            }
            if(actual is null)
            {
                var response=await apiClient.GetMaterialResourceAsync(id,token).ConfigureAwait(false);
                if(response?.Sticker is {} sticker&&Name(sticker.StickerUrl) is {} file&&TemplateResourceOverrides.IsOfficialUrl(sticker.StickerFile,licenseName))
                {
                    actual=file;source=sticker.StickerUrl!;
                    await DownloadResourcePairAsync(id,actual,source,sticker.StickerFile!,token).ConfigureAwait(false);
                }
                else if(response?.Material is {} archive&&archive.Uuid==id&&TemplateResourceOverrides.IsOfficialZipUrl(archive.RemotePackageUrl,id))
                {
                    source=archive.RemotePackageUrl!;string zipPath=paths.GetMeisheResourcePath(id,"official-resource.zip");
                    await DownloadFileAsync(source,zipPath,null,token,useCache:false).ConfigureAwait(false);
                    using var zip=ZipFile.OpenRead(zipPath);
                    var candidates=zip.Entries.Where(e=>!e.FullName.StartsWith("__MACOSX/",StringComparison.Ordinal)&&TemplateResourceOverrides.IsCompatibleFile(id,requested,e.Name)&&(expected is null||expected==e.Name)).ToArray();
                    var exact=candidates.Where(e=>e.Name==requested).ToArray();if(exact.Length>0)candidates=exact;
                    if(candidates.Length!=1)throw new InvalidDataException("Официальный ZIP не содержит единственный совместимый ресурс "+id);
                    actual=candidates[0].Name;
                    foreach(var name in new[]{actual,licenseName})
                    {
                        var entries=zip.Entries.Where(e=>e.Name==name&&!e.FullName.StartsWith("__MACOSX/",StringComparison.Ordinal)).ToArray();
                        if(entries.Length!=1||entries[0].Length<=0||entries[0].Length>64*1024*1024)throw new InvalidDataException("Неполный официальный ZIP: "+name);
                        string destination=name==licenseName?TemplateResourceOverrides.VersionLicensePath(paths,id,actual):paths.GetMeisheResourcePath(id,name);Directory.CreateDirectory(Path.GetDirectoryName(destination)!);string tmp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try
                        {
                            await using(var input=entries[0].Open())await using(var target=File.Create(tmp))await input.CopyToAsync(target,token).ConfigureAwait(false);
                            if(!TemplateIntegrityValidator.IsUsableResourceFile(tmp))throw new InvalidDataException("Вместо ресурса сервер вернул страницу ошибки.");
                            token.ThrowIfCancellationRequested();File.Move(tmp,destination,true);
                        }
                        finally{if(File.Exists(tmp))File.Delete(tmp);}
                    }
                }
                else throw new InvalidDataException("Официальный API не вернул совместимый ресурс "+id+" ("+requested+")");
            }
            string package=paths.GetMeisheResourcePath(id,actual),license=TemplateResourceOverrides.LicenseForActual(paths,id,actual);
            if(!TemplateIntegrityValidator.IsUsableResourceFile(package)||!TemplateIntegrityValidator.IsUsableResourceFile(license))throw new InvalidDataException("Повреждённый ресурс "+id);
            // Exact-version repairs require no alias. Every actual version change
            // retains a hashed receipt; the descriptor and original ZIP stay intact.
            if(actual==requested)continue;
            var receipt=new TemplateResourceOverrideReceipt(id,requested,actual,TemplateResourceOverrides.Hash(package),TemplateResourceOverrides.Hash(license),source!);
            string path=TemplateResourceOverrides.ReceiptPath(paths,id,requested),temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{await File.WriteAllBytesAsync(temporary,TemplateJsonCodec.SerializeToUtf8Bytes(receipt,TemplateJsonContracts.Default.TemplateResourceOverrideReceipt),token).ConfigureAwait(false);token.ThrowIfCancellationRequested();File.Move(temporary,path,true);}
            finally{if(File.Exists(temporary))File.Delete(temporary);}
        }
        await DownloadMissingFontsAsync(template,details,token).ConfigureAwait(false);
    }
    private async Task DownloadMissingFontsAsync(TemplateItemData template,TemplateEffectData details,CancellationToken token)
    {
        foreach(var item in TemplateIntegrityValidator.EnumerateMeisheItems(details))
        {
            var missing=(item.Fonts??[]).Where(font=>!TemplateIntegrityValidator.IsUsableResourceFile(paths.GetMeisheFontPath(font.Font))).ToArray();
            if(missing.Length==0)continue;
            string[] urls=(template.StickerList??[]).SelectMany(sticker=>sticker.StickerFonts??[]).ToArray();
            if(missing.Any(font=>!urls.Any(url=>TemplateResourceOverrides.IsOfficialUrl(url,font.Font??string.Empty)))&&Guid.TryParseExact(item.PackageId,"D",out _))
            {
                var response=await apiClient.GetMaterialResourceAsync(item.PackageId!,token).ConfigureAwait(false);
                urls=urls.Concat(response?.Sticker?.StickerFonts??[]).ToArray();
            }
            foreach(var font in missing)
            {
                string name=font.Font??string.Empty;
                string? source=urls.FirstOrDefault(url=>TemplateResourceOverrides.IsOfficialUrl(url,name));
                if(name.Length==0||Path.GetFileName(name)!=name||source is null)throw new InvalidDataException("Официальный каталог не содержит шрифт "+name);
                string path=paths.GetMeisheFontPath(name),tmp=path+"."+Guid.NewGuid().ToString("N")+".recovery";
                try
                {
                    await DownloadFileAsync(source,tmp,null,token,useCache:false).ConfigureAwait(false);
                    if(!TemplateIntegrityValidator.IsUsableResourceFile(tmp))throw new InvalidDataException("Сервер вернул повреждённый шрифт "+name);
                    token.ThrowIfCancellationRequested();File.Move(tmp,path,true);
                }
                finally{if(File.Exists(tmp))File.Delete(tmp);}
            }
        }
    }
    private async Task DownloadResourcePairAsync(string id,string file,string packageUrl,string licenseUrl,CancellationToken token)
    {
        string package=paths.GetMeisheResourcePath(id,file),license=TemplateResourceOverrides.VersionLicensePath(paths,id,file);
        string suffix="."+Guid.NewGuid().ToString("N")+".recovery";string p=package+suffix,l=license+suffix;
        try
        {
            await DownloadFileAsync(packageUrl,p,null,token,useCache:false).ConfigureAwait(false);
            await DownloadFileAsync(licenseUrl,l,null,token,useCache:false).ConfigureAwait(false);
            if(!TemplateIntegrityValidator.IsUsableResourceFile(p)||!TemplateIntegrityValidator.IsUsableResourceFile(l))throw new InvalidDataException("Сервер вернул повреждённый комплект ресурса "+id);
            token.ThrowIfCancellationRequested();File.Move(l,license,true);File.Move(p,package,true);
        }
        finally{if(File.Exists(p))File.Delete(p);if(File.Exists(l))File.Delete(l);}
    }

    private async Task DownloadUgcVideosAsync(
        TemplateItemData template,
        CancellationToken cancellationToken)
    {
        foreach (TemplateStartEndVideoData video in TemplateIntegrityValidator.EnumerateVideos(template))
        {
            if (video.VideoUrl is null)
            {
                continue;
            }

            await DownloadFileAsync(
                video.VideoUrl,
                paths.GetVideoPath(template.Id, video.VideoUrl),
                progress: null,
                cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task DownloadFileAsync(
        string url,
        string destination,
        Action<double>? progress,
        CancellationToken cancellationToken,
        bool useCache=true)
    {
        if (useCache&&File.Exists(destination))
        {
            progress?.Invoke(1);
            return;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidDataException($"Invalid mobile resource URL: {url}");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        string temporaryPath = destination + ".download";
        Exception? lastError = null;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                using HttpResponseMessage response = await httpClient.GetAsync(
                    uri,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                long? total = response.Content.Headers.ContentLength;
                {
                    await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken)
                        .ConfigureAwait(false);
                    await using FileStream target = File.Create(temporaryPath);
                    byte[] buffer = new byte[64 * 1024];
                    long copied = 0;
                    while (true)
                    {
                        int read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
                        if (read == 0)
                        {
                            break;
                        }

                        await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                        copied += read;
                        if (total > 0)
                        {
                            progress?.Invoke(Math.Clamp((double)copied / total.Value, 0, 1));
                        }
                    }

                    await target.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

                File.Move(temporaryPath, destination, true);
                progress?.Invoke(1);
                return;
            }
            catch (Exception error) when (error is not OperationCanceledException && attempt == 0)
            {
                lastError = error;
                File.Delete(temporaryPath);
            }
        }

        File.Delete(temporaryPath);
        throw lastError ?? new IOException($"Unable to download {url}.");
    }

    private void ProtectZipLicenses(string zipPath)
    {
        using var zip=ZipFile.OpenRead(zipPath);
        foreach(var entry in zip.Entries)
        {
            string name=entry.Name,id=name.Split('.')[0];
            if(entry.FullName.StartsWith("__MACOSX/",StringComparison.Ordinal)||!TemplateResourceOverrides.IsResourceFile(id,name))continue;
            string target=TemplateResourceOverrides.VersionLicensePath(paths,id,name);
            if(File.Exists(target))continue;
            string package=paths.GetMeisheResourcePath(id,name);
            if(!TemplateIntegrityValidator.IsUsableResourceFile(package))continue;
            using(var content=entry.Open())
                if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content))!=TemplateResourceOverrides.Hash(package))continue;
            string prefix=entry.FullName[..(entry.FullName.LastIndexOf('/')+1)];
            var licenses=zip.Entries.Where(e=>e.FullName==prefix+id+".lic").ToArray();
            if(licenses.Length!=1||licenses[0].Length<=0||licenses[0].Length>1024*1024)continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var input=licenses[0].Open())using(var output=File.Create(tmp))input.CopyTo(output);
                if(TemplateIntegrityValidator.IsUsableResourceFile(tmp))File.Move(tmp,target,true);
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }

    private void ExtractTemplateZip(TemplateItemData template, string zipPath)
    {
        string folder = paths.GetTemplateFolder(template.Id);
        using ZipArchive archive = ZipFile.OpenRead(zipPath);
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            string destination = Path.GetFullPath(Path.Combine(folder, entry.FullName));
            if (!destination.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Template ZIP contains a path outside its cache folder.");
            }

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destination);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            entry.ExtractToFile(destination, true);
        }

        if (!string.Equals(template.NewTemplateType, "ugc", StringComparison.Ordinal))
        {
            MoveMeisheResources(folder);
        }
    }

    private void MoveMeisheResources(string templateFolder)
    {
        foreach (string sourceFolder in Directory.EnumerateDirectories(templateFolder))
        {
            string packageId = Path.GetFileName(sourceFolder);
            foreach (string font in Directory.EnumerateFiles(sourceFolder, "*", SearchOption.AllDirectories)
                .Where(path => path.EndsWith(".otf", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)))
            {
                File.Copy(font, paths.GetMeisheFontPath(Path.GetFileName(font)), true);
            }

            string destinationFolder = paths.GetMeisheResourceFolder(packageId);
            CopyDirectory(sourceFolder, destinationFolder);
            Directory.Delete(sourceFolder, true);
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source))
        {
            string target=Path.Combine(destination,Path.GetFileName(file));
            // Shared legacy license filenames must not invalidate another version.
            // Render plans use the protected version-specific copy instead.
            if(file.EndsWith(".lic",StringComparison.OrdinalIgnoreCase)&&File.Exists(target))continue;
            File.Copy(file,target,true);
        }

        foreach (string folder in Directory.EnumerateDirectories(source))
        {
            CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
        }
    }
}
