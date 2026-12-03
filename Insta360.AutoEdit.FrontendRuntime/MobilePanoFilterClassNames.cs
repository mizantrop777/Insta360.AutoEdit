using System.Text.RegularExpressions;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Whole original Filter classname helper47db9ec. Do not trim labels,
/// split on semicolons or apply Unicode case folding: native code does none.</summary>
public static class MobilePanoFilterClassNames
{
    private static readonly Regex Parentheses=new(@"\([^)]*\)",RegexOptions.CultureInvariant);
    internal static string LowerAscii(string value)
    {
        var chars=value.ToCharArray();for(int i=0;i<chars.Length;i++)if(chars[i]>='A'&&chars[i]<='Z')chars[i]=(char)(chars[i]+32);
        return new string(chars);
    }
    public static IReadOnlyList<string> Parse(MobilePanoMainPosition position)=>Parse(position.DisplayName,position.DecayCount);
    public static IReadOnlyList<string> Parse(string displayName,int decayCount)
    {
        if(decayCount>=2)return Array.Empty<string>();
        var text=Parentheses.Replace(displayName,string.Empty).ToCharArray();
        for(int i=0;i<text.Length;i++)if(text[i]>='A'&&text[i]<='Z')text[i]=(char)(text[i]+32);
        var value=new string(text);
        // getline reads an empty item between delimiters, but no final item
        // after a trailing delimiter and none for an empty stream.
        if(value.Length==0)return Array.Empty<string>();
        var labels=value.Split(',').ToList();
        if(value[^1]==',')labels.RemoveAt(labels.Count-1);
        if(decayCount==1)labels.RemoveAll(v=>MobilePanoFilterGroups.Get("special_name_list").Contains(v,StringComparer.Ordinal));
        return labels.AsReadOnly();
    }
}
