using Insta360.AutoEdit.Core.Services;
using System.Security.Cryptography;
using Newtonsoft.Json;

using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record DesktopMontageFileStamp(string Path,long Length,long LastWriteUtcTicks);
public sealed record DesktopMontageCacheManifest(int Version,string Recipe,StitchCalibrationSelection Calibration,
    string PreviewName,string PreviewSha256,string MovieSha256,IReadOnlyList<DesktopMontageFileStamp> Sources,MobileMeisheTemplatePlan? Template=null,string? MovieName=null,string? AnalysisRevision=null);
public sealed record DesktopMontageCachedPreview(MobileAutoFrameTimeline Timeline,string PreviewPath,MobileMeisheTemplatePlan? Template=null,string? AnalysisRevision=null);
/// <summary>Our completed camera/music preview cache, separate from phone movie references.
/// Source length/mtime are cache invalidation hints; generated artifacts are SHA256 checked.</summary>
public static class DesktopMontagePreviewCache
{
    private const string TemplateRecipe="accepted-mobile-originals/camera-object-sphere-v1/aiflow-fusion-v1/meishe-template-v1";
    private const string Recipe="accepted-mobile-originals/camera-object-sphere-v1/aiflow-fusion-v1/no-template-effects";
    public static async Task SaveAsync(string folder,Insta360MediaBundle bundle,StitchCalibrationSelection calibration,
        MobileAutoFrameTimeline timeline,string preview,CancellationToken token=default,MobileMeisheTemplatePlan? template=null,string? analysisRevision=null)
    {
        Directory.CreateDirectory(folder);string fullFolder=Path.GetFullPath(folder);
        if(!string.Equals(Path.GetDirectoryName(Path.GetFullPath(preview)),fullFolder,StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Preview must be inside the application cache folder.");
        byte[] movie=System.Text.Encoding.UTF8.GetBytes(timeline.Movie.Raw.CompactJson());
        var sources=SourcePaths(bundle,timeline.Movie.MusicPath,template).Select(Stamp).ToArray();
        string hash=await HashAsync(preview,token);
        string movieName="desktop-project-"+Guid.NewGuid().ToString("N")+".json";
        var manifest=new DesktopMontageCacheManifest(4,template is null?Recipe:TemplateRecipe,calibration,Path.GetFileName(preview),hash,
            Convert.ToHexString(SHA256.HashData(movie)),sources,template,movieName,analysisRevision);
        string newMoviePath=Path.Combine(folder,movieName);bool committed=false;
        try
        {
            await AtomicWriteAsync(newMoviePath,movie,token);
            await AtomicWriteAsync(Path.Combine(folder,"completed-preview.json"),
                AnalysisJsonContracts.Bytes(AnalysisJsonContracts.Write(manifest)),token);
            committed=true;
        }
        finally{if(!committed&&File.Exists(newMoviePath))File.Delete(newMoviePath);}
    }
    public static async Task<DesktopMontageCachedPreview?> TryLoadAsync(string folder,Insta360MediaBundle bundle,
        StitchCalibrationSelection calibration,string selectedMusic,CancellationToken token=default,string? requiredAnalysisRevision=null)
    {
        string manifestPath=Path.Combine(folder,"completed-preview.json"),moviePath=Path.Combine(folder,"desktop-project.json");
        if(!File.Exists(manifestPath))return null;
        try
        {
            var manifest=AnalysisJsonContracts.ReadManifest(await File.ReadAllTextAsync(manifestPath,token));
            // Opening old projects stays supported. A new Auto Edit run explicitly
            // requires the analysis revision so a pre-APEI movie cannot bypass it.
            if(requiredAnalysisRevision is not null&&manifest?.AnalysisRevision!=requiredAnalysisRevision)return null;
            if(manifest is null||!((manifest.Version==1&&manifest.Recipe==Recipe&&manifest.Template is null)||(manifest.Version is 2 or 3&&manifest.Recipe==TemplateRecipe&&manifest.Template is not null)||(manifest.Version==4&&manifest.Recipe==(manifest.Template is null?Recipe:TemplateRecipe)))||manifest.Calibration!=calibration||
                manifest.PreviewName!=Path.GetFileName(manifest.PreviewName)||Path.GetExtension(manifest.PreviewName)!=".mp4")return null;
            string preview=Path.Combine(folder,manifest.PreviewName);if(!File.Exists(preview))return null;
            if(manifest.Version==4)
            {
                if(string.IsNullOrWhiteSpace(manifest.MovieName)||manifest.MovieName!=Path.GetFileName(manifest.MovieName)||Path.GetExtension(manifest.MovieName)!=".json")return null;
                moviePath=Path.Combine(folder,manifest.MovieName);
            }
            if(!File.Exists(moviePath))return null;
            byte[] json=await File.ReadAllBytesAsync(moviePath,token);
            if(Convert.ToHexString(SHA256.HashData(json))!=manifest.MovieSha256)return null;
            var movie=MobileAutoFrameMovieCodec.Read(json);
            if(MobileAutoFrameDesktopProject.HasLegacyInvertedMusicSpeed(movie.Raw))return null;
            _=MobileMontageSoundtracks.Read(movie);
            if(!string.IsNullOrWhiteSpace(selectedMusic)&&!string.Equals(Path.GetFullPath(selectedMusic),Path.GetFullPath(movie.MusicPath),StringComparison.OrdinalIgnoreCase))return null;
            string[] sources=SourcePaths(bundle,movie.MusicPath,manifest.Template).ToArray();
            if(sources.Length!=manifest.Sources.Count)return null;
            for(int i=0;i<sources.Length;i++)if(!File.Exists(sources[i])||Stamp(sources[i])!=manifest.Sources[i])return null;
            if(await HashAsync(preview,token)!=manifest.PreviewSha256)return null;
            return new(MobileAutoFrameTimeline.CreateFinal(movie),preview,manifest.Template?.WithProtectedLicenses(),manifest.AnalysisRevision);
        }
        catch(JsonException){return null;}
        catch(InvalidDataException){return null;}
    }
    private static IEnumerable<string> SourcePaths(Insta360MediaBundle bundle,string music,MobileMeisheTemplatePlan? template)
    {
        foreach(string path in bundle.OriginalPaths)yield return path;
        yield return music;
        if(template?.StartVideo is {} intro)yield return intro.Path;
    }
    private static DesktopMontageFileStamp Stamp(string path)
    {var file=new FileInfo(Path.GetFullPath(path));return new(file.FullName,file.Length,file.LastWriteTimeUtc.Ticks);}
    private static async Task<string> HashAsync(string path,CancellationToken token)
    {await using var stream=File.OpenRead(path);return Convert.ToHexString(await SHA256.HashDataAsync(stream,token));}
    private static async Task AtomicWriteAsync(string path,byte[] bytes,CancellationToken token)
    {
        string partial=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{await File.WriteAllBytesAsync(partial,bytes,token);File.Move(partial,path,true);}
        finally{if(File.Exists(partial))File.Delete(partial);}
    }
}
