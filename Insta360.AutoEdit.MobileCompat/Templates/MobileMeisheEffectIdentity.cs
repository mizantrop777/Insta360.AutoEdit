namespace Insta360.AutoEdit.MobileCompat.Templates;
/// <summary>MeisheConvertUtilKt.b: final slash component with case-sensitive .lic suffix removed.</summary>
public static class MobileMeisheEffectIdentity
{
    public static string PackageUuidFromLicensePath(string licensePath)
    {
        string file=licensePath[(licensePath.LastIndexOf('/')+1)..];
        return file.EndsWith(".lic",StringComparison.Ordinal)?file[..^4]:file;
    }
}
