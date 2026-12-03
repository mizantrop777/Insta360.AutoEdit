using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Hybrid;

public static class MobileHybridConfigSerializer
{
    public static string Serialize2347(MobileHybrid2347AnalyzeConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HybridNativeJsonWriter.Write(config).ToString(Formatting.None);
    }
    public static string Serialize(MobileHybridAnalyzeConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HybridNativeJsonWriter.Write(config).ToString(Formatting.None);
    }
}

