namespace Insta360.AutoEdit.Stitching;

/// <summary>Effect SDK files shipped with this application. No installed Studio lookup.</summary>
public sealed record BundledMeisheRuntime(string LibraryPath, string LicensePath)
{
    public static BundledMeisheRuntime FromApplicationDirectory(string applicationDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationDirectory);
        string directory = Path.Combine(Path.GetFullPath(applicationDirectory), "runtime", "meishe-sdk");
        return new(Path.Combine(directory, "NvEffectSdkCore.dll"), Path.Combine(directory, "meishesdk.lic"));
    }
}
