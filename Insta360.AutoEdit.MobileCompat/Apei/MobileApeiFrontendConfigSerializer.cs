using Newtonsoft.Json;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public static class MobileApeiFrontendConfigSerializer
{
    public static string Serialize(MobileApeiFrontendConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ApeiNativeJsonWriter.Write(config).ToString(Formatting.None);
    }
}

public static class MobileApeiModelRuntimeConfigSerializer
{
    public static string Serialize(MobileApeiModelRuntimeConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ApeiNativeJsonWriter.Write(config).ToString(Formatting.None);
    }
}

