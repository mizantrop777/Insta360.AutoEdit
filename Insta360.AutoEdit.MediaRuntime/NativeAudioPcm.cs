using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
namespace Insta360.AutoEdit.MediaRuntime;
public sealed record NativeMonoPcm16(int SampleRate,IReadOnlyList<short> Samples)
{
    public float[] ToWaveBeatSamples()=>Samples.Select(v=>(float)v/32767f).ToArray();
}
/// <summary>In-process FFmpeg music decode/resample to the original mono22050
/// PCM16 input representation. Original ReadWave divides each sample by32767.</summary>
public static partial class NativeAudioPcm
{
    public static NativeMonoPcm16 ReadMono22050(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);if(!File.Exists(path))throw new FileNotFoundException("Audio source does not exist.",path);
        var pointer=Decode(Path.GetFullPath(path),22050);
        if(pointer==IntPtr.Zero)
        {
            nuint length=GetError(IntPtr.Zero,IntPtr.Zero,0);IntPtr data=Marshal.AllocHGlobal(checked((int)length));
            try{GetError(IntPtr.Zero,data,length);throw new NativeMediaException(Marshal.PtrToStringUTF8(data)??"Audio decode failed.");}finally{Marshal.FreeHGlobal(data);}
        }
        using var handle=new AudioHandle(pointer);long count=Count(handle);if(count<=0||count>int.MaxValue)throw new NativeMediaException("Invalid decoded audio sample count.");
        var samples=new short[(int)count];if(Copy(handle,samples,(nuint)samples.Length)!=0)throw new NativeMediaException("Cannot copy decoded audio samples.");
        return new(22050,Array.AsReadOnly(samples));
    }
    private sealed class AudioHandle:SafeHandleZeroOrMinusOneIsInvalid
    {
        public AudioHandle(IntPtr value):base(true)=>SetHandle(value);
        protected override bool ReleaseHandle(){NativeAudioPcm.Close(handle);return true;}
    }
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_audio_decode_mono_s16",StringMarshalling=StringMarshalling.Utf8)]
    private static partial IntPtr Decode(string path,int rate);
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_audio_sample_count")]
    private static partial long Count(AudioHandle handle);
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_audio_copy_s16")]
    private static partial int Copy(AudioHandle handle,[Out] short[] output,nuint count);
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_audio_close")]
    private static partial void Close(IntPtr handle);
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_media_get_last_error")]
    private static partial nuint GetError(IntPtr handle,IntPtr output,nuint capacity);
}
