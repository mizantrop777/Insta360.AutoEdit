using Insta360.AutoEdit.FrontendRuntime;
using System.Text;
using Insta360.AutoEdit.Core.Services;
using Insta360.AutoEdit.MediaRuntime;
using Newtonsoft.Json.Linq;
internal static class RepeatedAudioNativeCheck
{
    internal static int Run(string destination,string realTrack)
    {
        destination=Path.GetFullPath(destination);Directory.CreateDirectory(destination);var results=new JArray();const int wanted=74*1024;
        void WriteWave(string path,int rate,short[] samples,int copies)
        {
            using var file=File.Create(path);using var writer=new BinaryWriter(file);
            int bytes=checked(samples.Length*copies*2);writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+bytes);writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(bytes);
            for(int repeat=0;repeat<copies;repeat++)foreach(short sample in samples)writer.Write(sample);
        }
        foreach(var (rate,length) in new[]{(22050,27001),(44100,50005),(48000,73001)})
        {
            short[] samples=Enumerable.Range(0,length).Select(i=>(short)Math.Round(12000*Math.Sin(2*Math.PI*343*i/rate)+4000*Math.Sin(2*Math.PI*997*i/rate))).ToArray();
            string source=Path.Combine(destination,$"source-{rate}.wav"),reference=Path.Combine(destination,$"continuous-reference-{rate}.wav");
            WriteWave(source,rate,samples,1);WriteWave(reference,rate,samples,5);
            var repeated=NativeAudioPcm.ReadMono22050Repeated(source,wanted);var uninterrupted=NativeAudioPcm.ReadMono22050(reference);
            if(repeated.Samples.Count!=wanted||uninterrupted.Samples.Count<wanted)throw new InvalidDataException("Repeated conversion sample count differs.");
            int differences=0;for(int i=0;i<wanted;i++)if(repeated.Samples[i]!=uninterrupted.Samples[i])differences++;
            if(differences!=0)throw new InvalidDataException($"Continuous resampler differs at {differences} samples for {rate}Hz.");
            results.Add(new JObject{["inputRate"]=rate,["inputSamples"]=length,["outputSamples"]=wanted,["sampleDifferencesFromContinuousInput"]=differences});
        }
        string tiny=Path.Combine(destination,"too-short.wav");WriteWave(tiny,48000,Enumerable.Repeat((short)200,500).ToArray(),1);
        bool rejected=false;try{_=NativeAudioPcm.ReadMono22050Repeated(tiny,1024);}catch(NativeMediaException error){rejected=error.Message.Contains("no complete output frame",StringComparison.Ordinal);}
        if(!rejected)throw new InvalidDataException("No-progress input was not rejected.");
        var original=NativeAudioPcm.ReadMono22050(realTrack);long target=(long)Math.Ceiling(65d*22050/1024)*1024;
        var actual=NativeAudioPcm.ReadMono22050Repeated(realTrack,target);
        if(original.Samples.Count>=target)throw new InvalidDataException("Real track no longer exercises repeated EOF.");
        if(!actual.Samples.Take(22050).SequenceEqual(original.Samples.Take(22050)))throw new InvalidDataException("Repeated conversion changed first second.");
        if(!actual.Samples.Skip(64*22050).Take(22050).Any(s=>Math.Abs((int)s)>100))throw new InvalidDataException("Real track has no decoded music after repetition.");
        var normalPrepared=MobileAutoFrameMusicPreparation.Prepare(realTrack,Path.Combine(destination,"prepared"));
        string normalReference=Path.Combine(destination,"normal-legacy-reference.wav");WriteWave(normalReference,22050,original.Samples.ToArray(),1);
        if(!File.ReadAllBytes(normalReference).SequenceEqual(File.ReadAllBytes(normalPrepared.WavPath)))throw new InvalidDataException("Normal preparation changed legacy WAV bytes.");
        var loopPrepared=MobileAutoFrameMusicPreparation.Prepare(realTrack,Path.Combine(destination,"prepared"),65);
        var storedLoop=NativeAudioPcm.ReadMono22050(loopPrepared.WavPath);
        if(!storedLoop.Samples.SequenceEqual(actual.Samples)||loopPrepared.Samples.Length!=target)throw new InvalidDataException("Prepared repeated WAV payload differs.");
        var report=new JObject{["controls"]=results,["noProgressRejected"]=rejected,["realTrack"]=Path.GetFullPath(realTrack),["realSourceSamples"]=original.Samples.Count,["repeatedSamples"]=actual.Samples.Count,["firstSecondUnchanged"]=true,["musicAfter64Seconds"]=true,["normalPreparationWavBytesUnchanged"]=true,["preparedRepeatedWavPayloadMatches"]=true,["androidPcmIdentityClaimed"]=false};
        File.WriteAllBytes(Path.Combine(destination,"repeated-audio-validation.json"),report.Utf8Json());Console.WriteLine(report.CompactJson());return 0;
    }
}