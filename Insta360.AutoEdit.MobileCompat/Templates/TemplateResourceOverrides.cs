using System.Security.Cryptography;
using Newtonsoft.Json;
namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed record TemplateResourceOverrideReceipt(string PackageId,string RequestedFile,string ActualFile,string PackageSha256,string LicenseSha256,string SourceUrl);
/// <summary>Official UUID-based resource recovery. Keep genuine versioned filenames
/// and hashed provenance; resource substitutions are diagnostic metadata.</summary>
public static class TemplateResourceOverrides
{
    public const string PackageId="35B954E1-8D38-40BC-A567-F6DA1D557950";
    public const string RequestedFile=PackageId+".1.videofx";
    public const string ActualFile=PackageId+".3.videofx";
    public const string LicenseFile=PackageId+".lic";
    public const string Notice="Эффект LazerRider: официальная версия 3 вместо версии 1";
    private static readonly Dictionary<string,int> ApprovedVersions=new(StringComparer.Ordinal)
    {
        [PackageId]=3,["A8A4344D-45DA-460F-A18F-C0E2355FE864"]=5,
        ["989D8284-6168-4F09-BB93-85BBC8DB79A3"]=7,["BCD1FAAD-D5C5-468F-A4F2-1C2138F485C0"]=6,
        ["6CB938B8-D58F-4F54-A122-0DA7563BA010"]=2,["C94516F7-0380-430E-AADC-83D9ED386790"]=11
    };
    public static bool IsApproved(string? id,string? file)=>id is not null&&ApprovedVersions.ContainsKey(id)&&file==id+".1."+Extension(id);
    public static bool IsResourceFile(string? id,string? file)
    {
        if(!Guid.TryParseExact(id,"D",out _)||file is null||!file.StartsWith(id+".",StringComparison.Ordinal))return false;
        string[] parts=file[(id!.Length+1)..].Split('.');
        return parts.Length==2&&int.TryParse(parts[0],System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int version)&&version>0&&parts[1] is "videofx" or "videotransition" or "compoundcaption" or "animatedsticker";
    }
    public static bool IsCompatibleFile(string id,string requested,string? actual)=>IsResourceFile(id,requested)&&IsResourceFile(id,actual)&&System.IO.Path.GetExtension(requested)==System.IO.Path.GetExtension(actual);
    public static string ReceiptPath(TemplateCachePaths paths,string id,string file)=>paths.GetMeisheResourcePath(id,file.StartsWith(id+".1.",StringComparison.Ordinal)?"desktop-resource-override.json":"desktop-resource-override-"+file+".json");
    public static string VersionLicensePath(TemplateCachePaths paths,string id,string actualFile)=>Path.Combine(paths.GetMeisheResourceFolder(id),".licenses",actualFile,id+".lic");
    public static string LicenseForActual(TemplateCachePaths paths,string id,string actualFile)
    {
        string versioned=VersionLicensePath(paths,id,actualFile);
        return File.Exists(versioned)?versioned:paths.GetMeisheResourcePath(id,id+".lic");
    }
    public static string ResolveLicense(TemplateCachePaths paths,string? id,string? requested,string? license)
    {
        if(!IsResourceFile(id,requested)||license!=id+".lic")return paths.GetMeisheResourcePath(id,license);
        return LicenseForActual(paths,id!,Path.GetFileName(Resolve(paths,id,requested)));
    }
    public static void ProtectRecoveredLicenses(TemplateCachePaths paths,TemplateEffectData details)
    {
        foreach(var item in TemplateIntegrityValidator.EnumerateMeisheItems(details))
        {
            if(!IsResourceFile(item.PackageId,item.FxFileName))continue;
            string actual=Path.GetFileName(Resolve(paths,item.PackageId,item.FxFileName));
            if(actual==item.FxFileName)continue; // Alias resolution already verified the receipt hashes.
            string target=VersionLicensePath(paths,item.PackageId!,actual);
            if(File.Exists(target))continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(paths.GetMeisheResourcePath(item.PackageId,item.PackageId+".lic"),target,false);
        }
    }
    public static string ActualFileFor(string id)=>id+"."+ApprovedVersions[id]+"."+Extension(id);
    private static string Extension(string id)=>id is "6CB938B8-D58F-4F54-A122-0DA7563BA010" or "C94516F7-0380-430E-AADC-83D9ED386790"?"videotransition":"videofx";
    public static string Resolve(TemplateCachePaths paths,string? id,string? file)
    {
        string exact=paths.GetMeisheResourcePath(id,file);
        if(TemplateIntegrityValidator.IsUsableResourceFile(exact)||!IsResourceFile(id,file))return exact;
        string receiptPath=ReceiptPath(paths,id!,file!);
        try
        {
            if(!File.Exists(receiptPath)||new FileInfo(receiptPath).Length>8192)return exact;
            var receipt=TemplateJsonCodec.Deserialize(File.ReadAllBytes(receiptPath),TemplateJsonContracts.Default.TemplateResourceOverrideReceipt);
            if(receipt is null||receipt.PackageId!=id||receipt.RequestedFile!=file||!IsCompatibleFile(id!,file!,receipt.ActualFile)||!(IsOfficialUrl(receipt.SourceUrl,receipt.ActualFile)||IsOfficialZipUrl(receipt.SourceUrl,id!)))return exact;
            string actual=paths.GetMeisheResourcePath(id,receipt.ActualFile),license=LicenseForActual(paths,id!,receipt.ActualFile);
            return TemplateIntegrityValidator.IsUsableResourceFile(actual)&&TemplateIntegrityValidator.IsUsableResourceFile(license)&&Hash(actual)==receipt.PackageSha256&&Hash(license)==receipt.LicenseSha256?actual:exact;
        }
        catch(Exception e)when(e is IOException or JsonException or UnauthorizedAccessException){return exact;}
    }
    public static IReadOnlyList<string> Notices(TemplateCachePaths paths,TemplateEffectData details)=>
        TemplateIntegrityValidator.EnumerateMeisheItems(details)
        .Where(i=>IsResourceFile(i.PackageId,i.FxFileName)&&Resolve(paths,i.PackageId,i.FxFileName)!=paths.GetMeisheResourcePath(i.PackageId,i.FxFileName))
        .Select(i=>i.PackageId==PackageId?Notice:$"Ресурс {i.PackageId![..8]}: официальная версия {System.IO.Path.GetFileName(Resolve(paths,i.PackageId,i.FxFileName)).Split('.')[1]} вместо версии {i.FxFileName!.Split('.')[1]}").Distinct().ToArray();
    public static bool IsOfficialZipUrl(string? url,string id)=>Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&uri.Host=="file.insta360.com"&&System.IO.Path.GetFileName(uri.AbsolutePath)==id+".zip";
    public static bool IsOfficialUrl(string? url,string name)=>Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&(uri.Host is "res.insta360.com" or "wassets.insta360.com" or "file.insta360.com")&&Uri.UnescapeDataString(System.IO.Path.GetFileName(uri.AbsolutePath))==name;
    public static string Hash(string path){using var input=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(input));}
}
public sealed class MaterialResourceResponse
{
    [Newtonsoft.Json.JsonProperty("sticker")]
    public TemplateStickerData? Sticker {get;init;}
    [Newtonsoft.Json.JsonProperty("material")]
    public MaterialArchiveResource? Material {get;init;}
}

public sealed class MaterialArchiveResource
{
    [Newtonsoft.Json.JsonProperty("uuid")]
    public string? Uuid {get;init;}
    [Newtonsoft.Json.JsonProperty("remotePackageUrl")]
    public string? RemotePackageUrl {get;init;}
}
