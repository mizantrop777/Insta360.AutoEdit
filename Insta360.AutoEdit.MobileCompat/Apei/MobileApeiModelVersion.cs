namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>ExtractVersion0x3b72c14, including native alias iteration priority.</summary>
public static class MobileApeiModelVersion
{
    public static string Extract(string modelPath)
    {
        ArgumentNullException.ThrowIfNull(modelPath);
        // The original unordered_map visits the newer alias first, regardless
        // of where either substring occurs in the incoming model path.
        if (modelPath.Contains("anoMWzVUY5zYCUNVXNm", StringComparison.Ordinal)) return "50361d62";
        if (modelPath.Contains("anoMWzVUY5zMMNZmZQO", StringComparison.Ordinal)) return "ee692947";
        return string.Empty;
    }
}
