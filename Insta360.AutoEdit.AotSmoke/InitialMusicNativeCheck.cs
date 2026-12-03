using System.Net;
using System.Text;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.FrontendRuntime;
using Insta360.AutoEdit.MediaRuntime;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
using Insta360.AutoEdit.MobileCompat.Templates;
using Newtonsoft.Json.Linq;
internal static class InitialMusicNativeCheck
{
    internal static async Task<int> Run(string fixture,string video,string destination)
    {
        destination=Path.GetFullPath(destination);Directory.CreateDirectory(destination);
        string source=Path.Combine(destination,"controlled-source.wav");
        using(var w=new BinaryWriter(File.Create(source)))
        {
            int count=159*22050;w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(22050);w.Write(44100);w.Write((short)2);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(count*2);
            for(int i=0;i<count;i++)w.Write((short)(Math.Sin(2*Math.PI*(i<100*22050?220:880)*i/22050)*12000));
        }
        var handler=new Handler(File.ReadAllText(fixture),File.ReadAllBytes(source));using var http=new HttpClient(handler);var api=new MusicLibraryApiClient(http);
        var repository=new MusicLibraryRepository(Path.Combine(destination,"cache"),api,http);
        var selection=await MobileAutoFrameInitialMusic.ResolveAsync("riding_autoedit",api,repository,"unused-default.wav",true,choose:_=>0);
        if(!selection.IsRecommended||selection.StartSeconds!=100||selection.RequestedDurationSeconds!=159||selection.Gain!=.6f)throw new InvalidDataException("Selection metadata differs.");
        var cached=await MobileAutoFrameInitialMusic.ResolveAsync("riding_autoedit",api,repository,"unused-default.wav",true,choose:_=>0);
        if(cached.Path!=selection.Path||handler.Requests!=5)throw new InvalidDataException("Fresh URL/cache policy differs.");
        var prepared=MobileAutoFrameMusicPreparation.Prepare(selection.Path,Path.Combine(destination,"analysis"),selection.RequestedDurationSeconds);
        if(prepared.Samples.Length!=(int)Math.Ceiling(159d*22050/1024)*1024)throw new InvalidDataException("Catalog-duration conversion differs.");
        var proposal=new MobilePanoMainProposal(7,1280,640,30){VideoName="input.insv"};
        for(int frame=120;frame<300;frame++)proposal.Append(frame,new(200,100,100,100),"input.insv",3,new Dictionary<int,float>{{6,1},{7,8}},false,[]);
        var shot=new MobilePanoFilterShot(4,proposal,"riding","landscape",2,6){FineShotId=0,TransitionName="no_movement-normal"};shot.Pick();
        var animation=MobileAutoFrameSingleTransition.Apply("no_movement-normal",proposal,null,"riding","landscape",center:false,renderFactor:.32f).Animation!;
        var plan=new MobileAutoFrameTransitionPlan([new(shot,animation)],0,new HashSet<string>());
        float[] times=Enumerable.Range(0,160).Select(i=>(float)i).ToArray();
        var features=new MobileAutoFrameMusicFeatureSet(Enumerable.Repeat(1f,160).ToArray(),times,[],times,Enumerable.Repeat(1f,160).ToArray());
        var rhythm=new MobileAutoFrameWaveBeatSectionsResult(0,times,times.Where(t=>(int)t%2==0).ToArray());
        var beats=MobileAutoFrameMusicBeatCutter.Select(plan,features,rhythm,prepared.Samples.Length,prepared.SampleRate,(float)selection.StartSeconds);
        if(beats.Start!=100||beats.Beats.Count<2||beats.Beats[0]<100)throw new InvalidDataException("Audition offset was not supplied to beat cutter.");
        var edited=MobileAutoFrameMusicEditing.Apply(plan,beats,new Dictionary<int,MobilePanoFilterShot>{{4,shot}},null,randomize:false);
        var movie=MobileAutoFrameDesktopProject.CreateMovie(edited,selection.Path,prepared.WavPath);
        string animations=movie.Raw.Required("fine_shots").CompactJson(),music=movie.Raw.Required("music_template").CompactJson();
        movie=MobileAutoFrameInitialMusic.AttachMetadata(movie,selection);
        string project=Path.Combine(destination,"project.json");File.WriteAllBytes(project,movie.Raw.Utf8Json());movie=MobileAutoFrameMovieCodec.Read(File.ReadAllBytes(project));
        var track=MobileMontageSoundtracks.Read(movie)!;
        if(track.StartSeconds!=movie.MusicStartSeconds||track.Gain!=.6f||track.SourceDurationSeconds!=159||animations!=movie.Raw.Required("fine_shots").CompactJson()||music!=movie.Raw.Required("music_template").CompactJson())throw new InvalidDataException("Persistence changed initial audio or montage.");
        using var original=NativeMediaFile.Open(video);double duration=original.Info.Duration.TotalSeconds;
        string output=Path.Combine(destination,"audition-offset-native.mp4");
        await NativeAudioMux.AddSelectedMusicAsync(video,track.Path,output,track.SourceDurationSeconds,track.StartSeconds,duration,track.Gain);
        using var rendered=NativeMediaFile.Open(output);
        if(!rendered.Info.HasAudio||Math.Abs(rendered.Info.Duration.TotalSeconds-duration)>.08)throw new InvalidDataException("Mux output differs.");
        if(!original.ReadRgb24(TimeSpan.FromSeconds(1),180,320).SequenceEqual(rendered.ReadRgb24(TimeSpan.FromSeconds(1),180,320)))throw new InvalidDataException("Audio mux changed video.");
        var actual=NativeAudioPcm.ReadMono22050(output).Samples;var expected=NativeAudioPcm.ReadMono22050(track.Path).Samples;
        int offset=(int)((track.StartSeconds+1)*22050);double aa=0,bb=0,ab=0;
        for(int i=0;i<22050;i++){double a=actual[22050+i],b=expected[offset+i];aa+=a*a;bb+=b*b;ab+=a*b;}
        double correlation=ab/Math.Sqrt(aa*bb),gain=Math.Sqrt(aa/bb);
        if(correlation<.99||Math.Abs(gain-.6)>.02)throw new InvalidDataException($"Audition offset/gain differs: {correlation}, {gain}.");
        var report=new JObject{["selection"]=selection.Manifest(),["httpRequests"]=handler.Requests,["beatStart"]=beats.Start,["preparedSamples"]=prepared.Samples.Length,["musicAfterPersistence"]=movie.Raw.Required("music_template").DeepClone(),["sourceAudioIsControlledFixture"]=true,["sourceIsActualRecommendedTrack"]=false,["mobilePcmParityClaimed"]=false,["output"]=output,["correlation"]=correlation,["measuredGain"]=gain,["videoPixelsUnchanged"]=true};
        File.WriteAllBytes(Path.Combine(destination,"initial-music-validation.json"),report.Utf8Json());Console.WriteLine(report.CompactJson());return 0;
    }
    private sealed class Handler(string recommendations,byte[] audio):HttpMessageHandler
    {
        internal int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            Requests++;token.ThrowIfCancellationRequested();string path=request.RequestUri!.AbsolutePath;
            if(path=="/track")return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(audio)});
            string body=path.EndsWith("getMusicUrl")?"""{"code":0,"data":{"musicUrl":{"bgmUrl":"https://example.test/track"}}}""":recommendations;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(body,Encoding.UTF8,"application/json")});
        }
    }
}
