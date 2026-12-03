using Insta360.AutoEdit.Core.Services;
using System.Collections.ObjectModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Bundled Auto Pano camera templates. The 26-byte XOR wrapper is
/// verified against original EncryptUtil and JSON parsing for every asset.
/// These assets retain their extracted-package provenance.</summary>
public static class MobileAutoFrameTransitionTemplates
{
    private const string Prefix="Insta360.AutoEdit.AutoPanoTemplates.";
    public const int WrapperPrefixLength=26;
    private static readonly Lazy<IReadOnlyDictionary<string,JToken>> Bundled=new(Load);
    public static IReadOnlyDictionary<string,JToken> OriginalAssets=>Bundled.Value;
    private static readonly Lazy<IReadOnlyDictionary<string,MobileAutoFrameCameraTemplate>> Parsed=new(()=>new ReadOnlyDictionary<string,MobileAutoFrameCameraTemplate>(OriginalAssets.ToDictionary(pair=>pair.Key,pair=>MobileAutoFrameCameraTemplateParser.Parse(pair.Value),StringComparer.Ordinal)));
    public static IReadOnlyDictionary<string,MobileAutoFrameCameraTemplate> ParsedAssets=>Parsed.Value;
    public static byte[] ReadEncodedAsset(string fileName)
    {
        if(Path.GetFileName(fileName)!=fileName||!fileName.EndsWith(".json",StringComparison.Ordinal))throw new ArgumentException("Expected a template file name.",nameof(fileName));
        using var stream=typeof(MobileAutoFrameTransitionTemplates).Assembly.GetManifestResourceStream(Prefix+fileName)??throw new FileNotFoundException("Camera template is absent.",fileName);
        using var output=new MemoryStream();stream.CopyTo(output);return output.ToArray();
    }
    public static byte[] Decode(ReadOnlySpan<byte> bytes)
    {
        if(bytes.Length<=WrapperPrefixLength||bytes.Length>4*1024*1024)throw new InvalidDataException("Invalid camera template length.");
        var plain=new byte[bytes.Length-WrapperPrefixLength];for(int i=0;i<plain.Length;i++)plain[i]=(byte)(bytes[i+WrapperPrefixLength]^bytes[i%WrapperPrefixLength]);
        var parsed=StrictJson.Parse(plain);if(parsed.Type!=JTokenType.Object)throw new InvalidDataException("Camera template must be an object.");
        return plain;
    }
    private static IReadOnlyDictionary<string,JToken> Load()
    {
        var result=new Dictionary<string,JToken>(StringComparer.Ordinal);
        foreach(string resource in typeof(MobileAutoFrameTransitionTemplates).Assembly.GetManifestResourceNames().Where(n=>n.StartsWith(Prefix,StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            string file=resource[Prefix.Length..];var parsed=StrictJson.Parse(Decode(ReadEncodedAsset(file)));string name=parsed.Required("transName").StringValue()??throw new InvalidDataException("Missing camera template name.");
            result.Add(name,parsed.DeepClone());
        }
        return new ReadOnlyDictionary<string,JToken>(result);
    }
}
