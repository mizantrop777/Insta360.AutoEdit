namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>2.34.7 OneShotInterface constructor4644288 normalization of bva_model_variant.
/// This differs from legacy ExtractVersion, including alias priority and case-preserving hex keys.</summary>
public static class MobileApeiOneShotModelVariant
{
    public static string Normalize(string variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        if (variant.Length == 8)
            return variant.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F')
                ? variant : string.Empty;
        if (variant.Contains("aQQrPMoVVPCXCQXrOePe9Mb_", StringComparison.Ordinal) ||
            variant.Contains("abW9TiznoMWzErnVNzWq2VN", StringComparison.Ordinal)) return "0d04d87f";
        if (variant.Contains("anoMWzVUY5zMMNZmZQO", StringComparison.Ordinal)) return "ee692947";
        if (variant.Contains("anoMWzVUY5zYCUNVXNm", StringComparison.Ordinal)) return "50361d62";
        return string.Empty;
    }
}
