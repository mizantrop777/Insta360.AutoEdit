namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateIntegrityValidator(TemplateCachePaths paths)
{
    public int Validate(TemplateItemData template, TemplateEffectData details)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(details);

        bool isUgc = string.Equals(template.NewTemplateType, "ugc", StringComparison.Ordinal);
        if (!isUgc && (string.IsNullOrWhiteSpace(template.ResourceZipUrl) ||
            !File.Exists(paths.GetTemplateZipPath(template.Id, template.ResourceZipUrl))))
        {
            return MobileTemplateStatus.TemplateZipMissing;
        }

        if (!HasMeisheFiles(details) || !HasStartAndEndVideos(template))
        {
            return MobileTemplateStatus.DownloadMeisheFailed;
        }

        if (!HasStickerFiles(template))
        {
            return MobileTemplateStatus.TemplateFileMissing;
        }

        return MobileTemplateStatus.Usable;
    }

    public IReadOnlyList<string> GetMissingMeisheFiles(TemplateEffectData details)
    {
        ArgumentNullException.ThrowIfNull(details);
        var missing=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var item in EnumerateMeisheItems(details))
        {
                foreach(string path in new[]{TemplateResourceOverrides.Resolve(paths,item.PackageId,item.FxFileName),TemplateResourceOverrides.ResolveLicense(paths,item.PackageId,item.FxFileName,item.VerifyId)})
                    if(!IsUsableResourceFile(path))missing.Add(path);
                foreach(var font in item.Fonts??[])
                {
                    string path=paths.GetMeisheFontPath(font.Font);
                    if(!IsUsableResourceFile(path))missing.Add(path);
                }
        }
        return missing.Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public static IEnumerable<TemplateResourceItemData> EnumerateMeisheItems(TemplateEffectData details)
    {
        foreach(var rule in (details.Rules??[]).Concat(details.Transition is {} transition?new[]{transition}:Array.Empty<TemplateEffectRuleData>()))
        foreach(var effect in rule.Effects??[])
        {
            if(effect.Type is null)continue;
            foreach(var item in effect.Items??[])
                if(effect.Type!="transition"||item.DurationMilliseconds is not <=0)yield return item;
            // The scheduler represents a zero-duration transition as a hard cut:
            // it never opens or installs its package. Do not require that unused file.
            if(effect.CutsceneEffect is {} cutscene&&(effect.Type!="transition"||cutscene.DurationMilliseconds is not <=0))yield return cutscene;
        }
    }
    private bool HasMeisheFiles(TemplateEffectData details)=>GetMissingMeisheFiles(details).Count==0;

    private bool HasStartAndEndVideos(TemplateItemData template)
    {
        foreach (TemplateStartEndVideoData video in EnumerateVideos(template))
        {
            if (video.VideoUrl is not null && !File.Exists(paths.GetVideoPath(template.Id, video.VideoUrl)))
            {
                return false;
            }
        }

        return true;
    }

    private bool HasStickerFiles(TemplateItemData template)
    {
        foreach (TemplateStickerData sticker in template.StickerList ?? [])
        {
            bool needsResources = sticker.StickerType is "transition" or "sticker" or
                "compoundCaption" or "videoFilter";
            if (!needsResources)
            {
                continue;
            }

            if (!IsUsableResourceFile(ResolveStickerLicensePath(sticker)) ||
                !IsUsableResourceFile(ResolveStickerPath(sticker.StickerUrl)))
            {
                return false;
            }

            if (sticker.StickerType != "compoundCaption")
            {
                continue;
            }

            foreach (string fontUrl in sticker.StickerFonts ?? [])
            {
                if (!IsUsableResourceFile(paths.GetMeisheFontPath(GetRemoteFileName(fontUrl))))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private string ResolveStickerLicensePath(TemplateStickerData sticker)
    {
        string package=GetRemoteFileName(sticker.StickerUrl),license=GetRemoteFileName(sticker.StickerFile);
        return TemplateResourceOverrides.ResolveLicense(paths,package.Split('.')[0],package,license);
    }
    private string ResolveStickerPath(string? remotePath)
    {
        string name=GetRemoteFileName(remotePath);return TemplateResourceOverrides.Resolve(paths,name.Split('.')[0],name);
    }
    public static bool IsUsableResourceFile(string path)
    {
        if(!File.Exists(path)||new FileInfo(path).Length==0)return false;
        using var stream=File.OpenRead(path);Span<byte> buffer=stackalloc byte[2048];int count=stream.Read(buffer);
        string prefix=System.Text.Encoding.UTF8.GetString(buffer[..count]).TrimStart('\uFEFF',' ','\r','\n','\t');
        return !(prefix.StartsWith("<",StringComparison.Ordinal)&&prefix.Contains("<Error",StringComparison.OrdinalIgnoreCase)&&prefix.Contains("<Code>",StringComparison.OrdinalIgnoreCase))&&
            !prefix.StartsWith("<!DOCTYPE html",StringComparison.OrdinalIgnoreCase)&&!prefix.StartsWith("<html",StringComparison.OrdinalIgnoreCase);
    }
    private string GetStickerResourcePath(string? remotePath)
    {
        string fileName = GetRemoteFileName(remotePath);
        return paths.GetMeisheResourcePath(fileName.Split('.')[0], fileName);
    }

    internal static IEnumerable<TemplateStartEndVideoData> EnumerateVideos(TemplateItemData template) =>
        (template.StartVideos ?? []).Concat(template.EndVideos ?? []);

    internal static string GetRemoteFileName(string? remotePath)
    {
        if (string.IsNullOrEmpty(remotePath))
        {
            return string.Empty;
        }

        return Uri.TryCreate(remotePath, UriKind.Absolute, out Uri? uri)
            ? Uri.UnescapeDataString(Path.GetFileName(uri.AbsolutePath))
            : Uri.UnescapeDataString(Path.GetFileName(remotePath.Replace('\\', '/')));
    }
}
