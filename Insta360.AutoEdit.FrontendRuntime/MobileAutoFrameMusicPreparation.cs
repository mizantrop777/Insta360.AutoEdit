using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Insta360.AutoEdit.MediaRuntime;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFramePreparedMusic(string SourcePath,string WavPath,float[] Samples,int SampleRate,string SourceSha256,string WavSha256);
/// <summary>Observed WavConverter route: mono22050 signed PCM16 and original
/// ReadWave normalization. Default BGM requests152seconds; converter emits1024
/// sample blocks until the requested duration is reached.</summary>
public static class MobileAutoFrameMusicPreparation
{
    public static string DefaultBgmPath=>Path.Combine(AppContext.BaseDirectory,"assets","auto_frame","Rocker Trap.mp3");
    public static string ModelPath=>Path.Combine(AppContext.BaseDirectory,"assets","auto_frame",MobileAutoFrameWaveBeatModel.FileName);
    public static MobileAutoFramePreparedMusic Prepare(string sourcePath,string workspace,double requestedDurationSeconds=0,CancellationToken cancellationToken=default)
    {
        sourcePath=Path.GetFullPath(sourcePath);cancellationToken.ThrowIfCancellationRequested();string sourceHash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(sourcePath)));
        var decoded=NativeAudioPcm.ReadMono22050(sourcePath);cancellationToken.ThrowIfCancellationRequested();int count=decoded.Samples.Count;
        if(!double.IsFinite(requestedDurationSeconds)||requestedDurationSeconds<0)throw new ArgumentOutOfRangeException(nameof(requestedDurationSeconds));
        if(requestedDurationSeconds>0)
        {
            long desired=checked((long)Math.Ceiling(requestedDurationSeconds*22050/1024)*1024);
            if(desired>count)decoded=NativeAudioPcm.ReadMono22050Repeated(sourcePath,desired);
            cancellationToken.ThrowIfCancellationRequested();
            count=checked((int)desired);
        }
        string key=sourceHash+"-"+count;string directory=Path.Combine(Path.GetFullPath(workspace),"music");Directory.CreateDirectory(directory);string path=Path.Combine(directory,key+".wav");
        if(!File.Exists(path))
        {
            using(var stream=File.Create(path+".tmp"))using(var writer=new BinaryWriter(stream))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(checked(36+count*2));writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(22050);writer.Write(44100);writer.Write((short)2);writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(checked(count*2));for(int i=0;i<count;i++)writer.Write(decoded.Samples[i]);
            }
            cancellationToken.ThrowIfCancellationRequested();File.Move(path+".tmp",path,true);
        }
        string wavHash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));var samples=new float[count];for(int i=0;i<count;i++)samples[i]=(float)decoded.Samples[i]/32767f;
        File.WriteAllText(path+".json",new JObject{["Recipe"]="original WavConverter parameters and ReadWave scale; Windows FFmpeg decode, no phone sample identity assertion",["SourcePath"]=sourcePath,["SourceSha256"]=sourceHash,["WavSha256"]=wavHash,["SampleRate"]=22050,["Channels"]=1,["Format"]="s16",["BlockSamples"]=1024,["Samples"]=count,["RequestedDurationSeconds"]=requestedDurationSeconds,["NormalizationDivisor"]=32767}.ToString(Formatting.None));
        return new(sourcePath,path,samples,22050,sourceHash,wavHash);
    }
}
