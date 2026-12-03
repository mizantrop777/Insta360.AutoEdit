namespace Insta360.AutoEdit.MobileCompat.Templates;

public static class MobileTemplateStatus
{
    public const int Usable = 0;
    public const int DownloadMeisheFailed = -33059;
    public const int TemplateFileMissing = -33061;
    public const int TemplateZipMissing = -35018;
}

public sealed record MobileTemplateBundle(
    long TemplateId,
    int Status,
    TemplateEffectData? Details,
    MusicItemResult? Music,
    string? MusicPath,
    string? ZipPath)
{
    public bool IsUsable => Status == MobileTemplateStatus.Usable && Details is not null;
}
