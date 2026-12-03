namespace Insta360.AutoEdit.MobileCompat.Templates;
/// <summary>MeisheConvertUtilKt.d: match empty font paths first by file stem,
/// then by registered family. Selection is separate from font registration.</summary>
public static class MobileMeisheCaptionFonts
{
    public static string[] Resolve(IReadOnlyList<string> defaultFontNames,IReadOnlyList<string> paths,Func<string,string> register)
    {
        var result=new string[defaultFontNames.Count];Array.Fill(result,string.Empty);
        foreach(string path in paths)
        {
            string stem=path.Replace('\\','/');stem=stem[(stem.LastIndexOf('/')+1)..];
            if(stem.EndsWith(".otf",StringComparison.Ordinal))stem=stem[..^4];
            if(stem.EndsWith(".ttf",StringComparison.Ordinal))stem=stem[..^4];
            var matches=Enumerable.Range(0,result.Length).Where(i=>result[i].Length==0&&defaultFontNames[i].Contains(stem,StringComparison.OrdinalIgnoreCase)).ToArray();
            if(matches.Length==0)
            {
                string family=register(path);
                matches=Enumerable.Range(0,result.Length).Where(i=>result[i].Length==0&&defaultFontNames[i].Contains(family,StringComparison.Ordinal)).ToArray();
            }
            foreach(int i in matches)result[i]=path;
        }
        return result;
    }
}
