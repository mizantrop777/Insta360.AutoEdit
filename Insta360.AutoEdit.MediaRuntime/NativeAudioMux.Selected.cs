using System.Runtime.InteropServices;
namespace Insta360.AutoEdit.MediaRuntime;
public static partial class NativeAudioMux
{
    public static async Task AddSelectedMusicAsync(string videoPath,string musicPath,string outputPath,
        double sourceDurationSeconds,double startSeconds,double durationSeconds,float gain=1,
        string? introPath=null,double introDurationSeconds=0,float introGain=1,CancellationToken cancellationToken=default)
    {
        string Input(string path){ArgumentException.ThrowIfNullOrWhiteSpace(path);string full=Path.GetFullPath(path);if(!File.Exists(full))throw new FileNotFoundException("Audio/video source does not exist.",full);return full;}
        string video=Input(videoPath),music=Input(musicPath);string? intro=introPath is null?null:Input(introPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);string output=Path.GetFullPath(outputPath);
        if(new[]{video,music,intro}.Contains(output,StringComparer.OrdinalIgnoreCase))throw new ArgumentException("Output must differ from inputs.");
        if(!double.IsFinite(sourceDurationSeconds)||sourceDurationSeconds<=0||sourceDurationSeconds>86400||!double.IsFinite(startSeconds)||startSeconds<0||startSeconds>=sourceDurationSeconds||
           !double.IsFinite(durationSeconds)||durationSeconds<=0||durationSeconds>86400||!double.IsFinite(introDurationSeconds)||introDurationSeconds<0||introDurationSeconds+durationSeconds>86400||
           (intro is null?introDurationSeconds!=0:introDurationSeconds<=0)||!float.IsFinite(gain)||gain<0||gain>4||!float.IsFinite(introGain)||introGain<0||introGain>4)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        await MuxAtomicAsync(output,partial=>MuxSelected(video,intro,music,partial,introDurationSeconds,startSeconds,durationSeconds,sourceDurationSeconds,introGain,gain),cancellationToken).ConfigureAwait(false);
    }
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_media_mux_selected_bgm",StringMarshalling=StringMarshalling.Utf8)]
    private static partial int MuxSelected(string video,string? intro,string music,string output,double introDuration,double start,double duration,double sourceDuration,float introGain,float gain);
}
