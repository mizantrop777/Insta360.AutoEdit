using Insta360.AutoEdit.Core.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Templates;
namespace Insta360.AutoEdit.FrontendRuntime;

public sealed record MobileMontageSoundtrack(string Path,string Name,double SourceDurationSeconds,double StartSeconds,float Gain,long? MusicId=null,long? TemplateId=null);
/// <summary>Soundtrack selection for an already edited montage. This does not
/// claim to rerun PanoAutoFrame's separate beat-driven regenerate-film operation.
/// Template BGM precedence follows OneClickFilmViewModel.applyTemplate; source
/// offset and full duration follow TemplateRepository, looping OffsetConnectBgmCreator.</summary>
public static class MobileMontageSoundtracks
{
    public static MobileMontageSoundtrack? Read(MobileAutoFrameMovie movie)
    {
        if(!movie.Raw.TryProperty("desktop_soundtrack",out var value))return null;
        var result=AnalysisJsonContracts.ReadMobileMontageSoundtrack(value)??throw new InvalidDataException("Invalid soundtrack metadata.");
        Validate(result);
        if(!string.Equals(System.IO.Path.GetFullPath(result.Path),System.IO.Path.GetFullPath(movie.MusicPath),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Soundtrack and movie paths differ.");
        return result;
    }
    public static MobileAutoFrameTimeline ApplyTemplate(MobileAutoFrameTimeline timeline,MobileTemplateBundle bundle,string? name=null)
    {
        if(!bundle.IsUsable)throw new InvalidDataException("Template resources are not ready.");
        if(bundle.MusicPath is null||bundle.Music is null)return timeline;
        // Original TemplateRepository.tryLoadCacheTemplate compares the selected music ID
        // with descriptor bgm.musicID before applying its offset. Alternative tracks start at zero.
        var bgm=bundle.Details?.BackgroundMusic;
        double start=bgm?.MusicId==bundle.Music.Id?(bgm.StartTimeMilliseconds??0)/1000d:0;
        double duration=Math.Max(bundle.Music.Duration*1000d,bundle.Music.LocalDurationMilliseconds)/1000d;
        var track=new MobileMontageSoundtrack(System.IO.Path.GetFullPath(bundle.MusicPath),bundle.Music.Name??name??"Музыка шаблона",
            duration,start,1,bundle.Music.Id,bundle.TemplateId);
        return Apply(timeline,track);
    }
    public static MobileAutoFrameTimeline Apply(MobileAutoFrameTimeline timeline,MobileMontageSoundtrack soundtrack)
    {
        Validate(soundtrack);
        if(!File.Exists(soundtrack.Path))throw new FileNotFoundException("Музыка недоступна.",soundtrack.Path);
        var root=(JObject)timeline.Movie.Raw.DeepClone();
        root["edit_configs"]!["music_path"]=System.IO.Path.GetFullPath(soundtrack.Path);
        root["desktop_soundtrack"]=AnalysisJsonContracts.Write(soundtrack);
        // These beat markers describe the previous music. Do not present them as
        // measured boundaries of the newly selected soundtrack.
        root["music_template"]=new JObject{["start"]=soundtrack.StartSeconds,["end"]=soundtrack.StartSeconds+timeline.DurationSeconds,["loop_times"]=1,["beats"]=new JArray()};
        root.Remove("desktop_analysis_music_path");
        root["desktop_audio"]=new JObject{["music_gain"]=soundtrack.Gain,["source_audio_gain"]=0f};
        return MobileAutoFrameTimeline.CreateFinal(MobileAutoFrameMovieCodec.Read(root.Utf8Json()));
    }
    private static void Validate(MobileMontageSoundtrack track)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(track.Path);
        if(!double.IsFinite(track.SourceDurationSeconds)||track.SourceDurationSeconds<=0||track.SourceDurationSeconds>86400||
           !double.IsFinite(track.StartSeconds)||track.StartSeconds<0||track.StartSeconds>=track.SourceDurationSeconds||
           !float.IsFinite(track.Gain)||track.Gain<0||track.Gain>4)throw new InvalidDataException("Некорректный интервал музыки.");
    }
}
