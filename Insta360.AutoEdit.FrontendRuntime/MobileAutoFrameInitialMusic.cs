using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Templates;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameInitialMusicSelection(string Path,double RequestedDurationSeconds,double StartSeconds,float Gain,
    MusicInfo? Recommendation,string SceneTag,string? FallbackReason)
{
    public bool IsRecommended=>Recommendation is not null;
    public JToken Manifest()=>new JObject{["Kind"]=IsRecommended?"recommended":RequestedDurationSeconds>0?"default":"user",
        ["SceneTag"]=SceneTag,["Path"]=Path,["RequestedDurationSeconds"]=RequestedDurationSeconds,["StartSeconds"]=StartSeconds,["Gain"]=Gain,
        ["MusicIdString"]=Recommendation?.MusicIdString,["MusicSource"]=Recommendation?.MusicSource,["FallbackReason"]=FallbackReason};
}
/// <summary>Original AutoFrameGenerator/AutoFrameBgmSceneTask initial BGM route:
/// scene tag,10second recommendation+fresh URL+download deadline, uniform choice,
/// audition offset/catalog duration/.6gain, default152second/.7gain fallback.</summary>
public static class MobileAutoFrameInitialMusic
{
    public static readonly TimeSpan ResolutionTimeout=TimeSpan.FromSeconds(10);
    public static string SceneTag(bool newEditor,IReadOnlyList<string?> displayScenes,IReadOnlyList<string?> rawScenes)
    {
        var scenes=newEditor?displayScenes:rawScenes;
        return scenes.Count==0?"Travel":(scenes[0]??"null")+"_autoedit";
    }
    public static async Task<MobileAutoFrameInitialMusicSelection> ResolveAsync(string tag,MusicLibraryApiClient api,MusicLibraryRepository downloads,
        string defaultPath,bool networkAvailable,CancellationToken cancellationToken=default,Func<int,int>? choose=null)
    {
        MobileAutoFrameInitialMusicSelection Fallback(string reason)=>new(System.IO.Path.GetFullPath(defaultPath),152,0,.7f,null,tag,reason);
        cancellationToken.ThrowIfCancellationRequested();
        if(!networkAvailable)return Fallback("Network unavailable");
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);deadline.CancelAfter(ResolutionTimeout);
        try
        {
            var recommendations=await api.RecommendedAsync(tag,token:deadline.Token).ConfigureAwait(false);
            if(recommendations.Items is null||recommendations.Items.Count==0)return Fallback("Empty recommendation list");
            int index=choose?.Invoke(recommendations.Items.Count)??Random.Shared.Next(recommendations.Items.Count);
            var selected=recommendations.Items[index];double duration=selected.Duration??0,start=selected.AuditionBegin??0;
            if(duration<=0||!double.IsFinite(duration)||!double.IsFinite(start)||start>=duration)throw new InvalidDataException("Recommended music interval is invalid.");
            // Original fetchBgmInfoStruct runs even if this track is already cached.
            var uri=await api.MediaUrlAsync(selected,deadline.Token).ConfigureAwait(false);
            string path=await downloads.DownloadResolvedAsync(selected,uri,token:deadline.Token).ConfigureAwait(false);
            return new(path,duration,start,.6f,selected,tag,null);
        }
        catch(Exception error)when(!cancellationToken.IsCancellationRequested&&error is not OutOfMemoryException)
        {return Fallback(error.Message);}
    }
    public static MobileAutoFrameMovie AttachMetadata(MobileAutoFrameMovie movie,MobileAutoFrameInitialMusicSelection selection)
    {
        if(!selection.IsRecommended)return movie;
        if(!string.Equals(System.IO.Path.GetFullPath(movie.MusicPath),System.IO.Path.GetFullPath(selection.Path),StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Initial music metadata belongs to a different soundtrack.");
        var track=new MobileMontageSoundtrack(System.IO.Path.GetFullPath(selection.Path),MusicLibraryText.Name(selection.Recommendation!),selection.RequestedDurationSeconds,
            movie.MusicStartSeconds,selection.Gain,selection.Recommendation!.MusicId);
        var root=(JObject)movie.Raw.DeepClone();root["desktop_soundtrack"]=AnalysisJsonContracts.Write(track);
        root["desktop_audio"]=new JObject{["music_gain"]=selection.Gain,["source_audio_gain"]=0f};root["desktop_initial_bgm"]=selection.Manifest();
        return MobileAutoFrameMovieCodec.Read(root.Utf8Json());
    }
}