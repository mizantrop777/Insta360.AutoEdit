using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Templates;
using Newtonsoft.Json.Linq;
internal static class TemplateMusicOffsetNativeCheck
{
    internal static async Task<int> Run(string cacheRoot,string moviePath,string videoPath,string destination)
    {
        var paths=new TemplateCachePaths(cacheRoot);var cache=new TemplateCacheRepository(paths);
        var item=await cache.LoadServerDataAsync(685)??throw new InvalidDataException("Missing original cached SunnyDays item.");
        var details=await cache.LoadDetailsAsync(685)??throw new InvalidDataException("Missing original cached SunnyDays descriptor.");
        long selected=item.UsedMusicId??throw new InvalidDataException("Missing actual selected music ID.");
        var music=await cache.LoadMusicInfoAsync(685,selected)??throw new InvalidDataException("Missing selected music cache.");
        if(selected!=660||details.BackgroundMusic?.MusicId!=629||details.BackgroundMusic.StartTimeMilliseconds!=70000||music.Duration!=63)
            throw new InvalidDataException("Cache no longer contains the reported 660/629/70000/63 regression input.");
        var original=MobileAutoFrameTimeline.CreateFinal(MobileAutoFrameMovieCodec.Read(File.ReadAllBytes(moviePath)));
        string before=original.Movie.Raw.CompactJson();
        var bundle=new MobileTemplateBundle(685,0,details,music,paths.GetBgmPath(685,selected),null);
        var result=MobileMontageSoundtracks.ApplyTemplate(original,bundle);
        var track=MobileMontageSoundtracks.Read(result.Movie)??throw new InvalidDataException("Missing selected soundtrack.");
        if(track.StartSeconds!=0||track.SourceDurationSeconds!=63||track.MusicId!=660||before!=original.Movie.Raw.CompactJson())
            throw new InvalidDataException("Alternative-track timing or source immutability differs.");
        Directory.CreateDirectory(destination);
        using var input=NativeMediaFile.Open(videoPath);double duration=input.Info.Duration.TotalSeconds;
        if(duration<66)throw new InvalidDataException("Control video must cross the63second music loop.");
        string output=Path.Combine(destination,"sunny-days-660-native.mp4");
        await NativeAudioMux.AddSelectedMusicAsync(videoPath,track.Path,output,track.SourceDurationSeconds,track.StartSeconds,duration,track.Gain);
        using var rendered=NativeMediaFile.Open(output);
        if(!rendered.Info.HasAudio||Math.Abs(rendered.Info.Duration.TotalSeconds-duration)>.08)throw new InvalidDataException("Mux duration/audio differs.");
        foreach(double t in new[]{0d,20d,64d})if(!input.ReadRgb24(TimeSpan.FromSeconds(t),180,320).SequenceEqual(rendered.ReadRgb24(TimeSpan.FromSeconds(t),180,320)))throw new InvalidDataException("Music mux changed video pixels.");
        var pcm=NativeAudioPcm.ReadMono22050(output).Samples;var source=NativeAudioPcm.ReadMono22050(track.Path).Samples;
        var correlations=new JArray();
        foreach(int second in new[]{1,64})
        {
            int a0=second*22050,b0=(second%63)*22050;double aa=0,bb=0,ab=0;
            for(int i=0;i<22050;i++){double a=pcm[a0+i],b=source[b0+i];aa+=a*a;bb+=b*b;ab+=a*b;}
            double correlation=ab/Math.Sqrt(aa*bb);if(!double.IsFinite(correlation)||correlation<.98)throw new InvalidDataException("Selected BGM start/loop differs from source.");
            correlations.Add(new JObject{["outputSecond"]=second,["sourceSecond"]=second%63,["correlation"]=correlation});
        }
        var report=new JObject{["templateId"]=685,["descriptorMusicId"]=629,["selectedMusicId"]=660,["descriptorOffsetSeconds"]=70,["actualOffsetSeconds"]=track.StartSeconds,["catalogDurationSeconds"]=track.SourceDurationSeconds,["videoDurationSeconds"]=duration,["output"]=Path.GetFullPath(output),["correlations"]=correlations,["sourceProjectUnchanged"]=true,["sampledVideoPixelsUnchanged"]=true};
        await File.WriteAllBytesAsync(Path.Combine(destination,"sunny-days-offset-validation.json"),report.Utf8Json());
        Console.WriteLine(report.CompactJson());return 0;
    }
}