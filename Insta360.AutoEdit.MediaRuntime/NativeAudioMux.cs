using System.Runtime.InteropServices;
namespace Insta360.AutoEdit.MediaRuntime;

/// <summary>Copies encoded video and adds playback-quality AAC from the original BGM.
/// The analysis WAV is deliberately not used for playback.</summary>
public static partial class NativeAudioMux
{
    public static async Task AddMusicAsync(string videoPath,string musicPath,string outputPath,
        double startSeconds,double durationSeconds,float gain=0.7f,CancellationToken cancellationToken=default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(videoPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(musicPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        string video=Path.GetFullPath(videoPath),music=Path.GetFullPath(musicPath),output=Path.GetFullPath(outputPath);
        if(!File.Exists(video))throw new FileNotFoundException("Video source does not exist.",video);
        if(!File.Exists(music))throw new FileNotFoundException("Playback music does not exist.",music);
        if(string.Equals(output,video,StringComparison.OrdinalIgnoreCase)||string.Equals(output,music,StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Output must differ from both inputs.",nameof(outputPath));
        if(!double.IsFinite(startSeconds)||startSeconds<0||startSeconds>86400||!double.IsFinite(durationSeconds)||durationSeconds<=0||durationSeconds>86400)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        if(!float.IsFinite(gain)||gain<0||gain>4)throw new ArgumentOutOfRangeException(nameof(gain));
        await MuxAtomicAsync(output,partial=>Mux(video,music,partial,startSeconds,durationSeconds,gain),cancellationToken).ConfigureAwait(false);
    }

    private static async Task MuxAtomicAsync(string output,Func<string,int> mux,CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        string partial=Path.Combine(Path.GetDirectoryName(output)!,Guid.NewGuid().ToString("N")+".partial.mp4");
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Run(()=>
            {
                cancellationToken.ThrowIfCancellationRequested();
                if(mux(partial)!=0)
                {
                    nuint length=GetError(IntPtr.Zero,IntPtr.Zero,0);
                    IntPtr data=Marshal.AllocHGlobal(checked((int)length));
                    try{GetError(IntPtr.Zero,data,length);throw new NativeMediaException(Marshal.PtrToStringUTF8(data)??"BGM mux failed.");}
                    finally{Marshal.FreeHGlobal(data);}
                }
            },cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(partial,output,true);
        }
        finally{if(File.Exists(partial))File.Delete(partial);}
    }
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_media_mux_bgm",StringMarshalling=StringMarshalling.Utf8)]
    private static partial int Mux(string video,string music,string output,double start,double duration,float gain);
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_media_get_last_error")]
    private static partial nuint GetError(IntPtr handle,IntPtr output,nuint capacity);
}
