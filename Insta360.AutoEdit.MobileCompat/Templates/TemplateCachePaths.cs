using System.Security.Cryptography;
using System.Text;

namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateCachePaths
{
    private readonly string _root;
    private readonly string _meisheResourceRoot;
    private readonly string _meisheFontRoot;

    public TemplateCachePaths(
        string root,
        string? meisheResourceRoot = null,
        string? meisheFontRoot = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        _root = Path.GetFullPath(root);
        _meisheResourceRoot = Path.GetFullPath(
            meisheResourceRoot ?? Path.Combine(_root, "meishe", "resources"));
        _meisheFontRoot = Path.GetFullPath(
            meisheFontRoot ?? Path.Combine(_root, "meishe", "fonts"));
    }

    public string GetCategoriesPath()=>Path.Combine(_root,"categories.json");
    public string GetCategoryItemsPath(int categoryId)=>Path.Combine(_root,$"category-{categoryId}.json");

    public string GetTemplateFolder(long templateId) => Path.Combine(_root, templateId.ToString());

    public string GetDetailJsonPath(long templateId) =>
        Path.Combine(GetTemplateFolder(templateId), "templatestruct.json");

    public string GetServerJsonPath(long templateId) =>
        Path.Combine(GetTemplateFolder(templateId), "templateitem.json");

    public string GetTemplateZipPath(long templateId, string zipUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(zipUrl);
        string normalized = zipUrl.Replace('\\', '/');
        int lastSlash = normalized.LastIndexOf('/');
        int previousSlash = lastSlash > 0 ? normalized.LastIndexOf('/', lastSlash - 1) : -1;
        string parent = previousSlash >= 0 && lastSlash > previousSlash + 1
            ? normalized[(previousSlash + 1)..lastSlash]
            : string.Empty;
        return Path.Combine(GetTemplateFolder(templateId), $"{parent}_{templateId}.zip");
    }

    public string GetBgmPath(long templateId, long musicId) =>
        Path.Combine(GetTemplateFolder(templateId), $"{Md5(musicId.ToString())}_{musicId}.mp4");

    public string GetBgmInfoPath(long templateId, long musicId) =>
        Path.Combine(GetTemplateFolder(templateId), $"{Md5(musicId.ToString())}_{musicId}.json");

    public string GetVideoPath(long templateId, string remoteVideoUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(remoteVideoUrl);
        string fileName;
        if (Uri.TryCreate(remoteVideoUrl, UriKind.Absolute, out Uri? uri))
        {
            fileName = Path.GetFileName(uri.AbsolutePath);
        }
        else
        {
            fileName = Path.GetFileName(remoteVideoUrl.Replace('\\', '/'));
        }

        return Path.Combine(GetTemplateFolder(templateId), Uri.UnescapeDataString(fileName));
    }

    public string GetMeisheResourceFolder(string? packageId) =>
        Path.Combine(_meisheResourceRoot, packageId ?? string.Empty);

    public string GetMeisheResourcePath(string? packageId, string? fileName) =>
        Path.Combine(GetMeisheResourceFolder(packageId), fileName ?? string.Empty);

    public string GetMeisheFontPath(string? fileName) =>
        Path.Combine(_meisheFontRoot, fileName ?? string.Empty);

    public void EnsureTemplateFolder(long templateId)
    {
        Directory.CreateDirectory(GetTemplateFolder(templateId));
        Directory.CreateDirectory(_meisheResourceRoot);
        Directory.CreateDirectory(_meisheFontRoot);
    }

    private static string Md5(string value) =>
        Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(value)));
}
