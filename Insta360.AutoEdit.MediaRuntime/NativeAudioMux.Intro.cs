using System.Runtime.InteropServices;
namespace Insta360.AutoEdit.MediaRuntime;
public static partial class NativeAudioMux
{
    /// <summary>The insert keeps its own sound; BGM starts at the end of its video,
    /// with the selected source offset and no invented crossfade.</summary>
    public static async Task AddIntroAndMusicAsync(string videoPath,string introPath,string musicPath,string outputPath,
        double introDurationSeconds,double musicStartSeconds,double musicDurationSeconds,
        float introGain,float musicGain=0.7f,CancellationToken cancellationToken=default)
    {
        string Input(string path)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);string full=Path.GetFullPath(path);
            if(!File.Exists(full))throw new FileNotFoundException("Audio/video source does not exist.",full);return full;
        }
        string video=Input(videoPath),intro=Input(introPath),music=Input(musicPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);string output=Path.GetFullPath(outputPath);
        if(new[]{video,intro,music}.Contains(output,StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Output must differ from every input.",nameof(outputPath));
        if(!double.IsFinite(introDurationSeconds)||introDurationSeconds<=0||!double.IsFinite(musicStartSeconds)||musicStartSeconds<0||musicStartSeconds>86400||
            !double.IsFinite(musicDurationSeconds)||musicDurationSeconds<=0||introDurationSeconds+musicDurationSeconds>86400)
            throw new ArgumentOutOfRangeException(nameof(musicDurationSeconds));
        if(!float.IsFinite(introGain)||introGain<0||introGain>4||!float.IsFinite(musicGain)||musicGain<0||musicGain>4)
            throw new ArgumentOutOfRangeException(nameof(introGain));
        await MuxAtomicAsync(output,partial=>MuxIntro(video,intro,music,partial,introDurationSeconds,musicStartSeconds,musicDurationSeconds,introGain,musicGain),cancellationToken).ConfigureAwait(false);
    }
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_media_mux_intro_bgm",StringMarshalling=StringMarshalling.Utf8)]
    private static partial int MuxIntro(string video,string intro,string music,string output,double introDuration,double musicStart,double musicDuration,float introGain,float musicGain);
}
