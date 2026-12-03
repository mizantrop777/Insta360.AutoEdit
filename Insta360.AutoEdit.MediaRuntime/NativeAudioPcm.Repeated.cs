using System.Runtime.InteropServices;
namespace Insta360.AutoEdit.MediaRuntime;
public static partial class NativeAudioPcm
{
    /// <summary>Reopen source decoders while retaining a continuous resampler;
    /// return the exact requested number of complete1024sample blocks.</summary>
    public static NativeMonoPcm16 ReadMono22050Repeated(string path,long sampleCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if(sampleCount<=0||sampleCount>int.MaxValue||sampleCount%1024!=0)throw new ArgumentOutOfRangeException(nameof(sampleCount));
        if(!File.Exists(path))throw new FileNotFoundException("Audio source does not exist.",path);
        IntPtr pointer=DecodeRepeated(Path.GetFullPath(path),22050,sampleCount);
        if(pointer==IntPtr.Zero)
        {
            nuint length=GetError(IntPtr.Zero,IntPtr.Zero,0);IntPtr data=Marshal.AllocHGlobal(checked((int)length));
            try{GetError(IntPtr.Zero,data,length);throw new NativeMediaException(Marshal.PtrToStringUTF8(data)??"Repeated audio decode failed.");}
            finally{Marshal.FreeHGlobal(data);}
        }
        using var handle=new AudioHandle(pointer);long count=Count(handle);
        if(count!=sampleCount)throw new NativeMediaException("Repeated audio returned a different sample count.");
        var samples=new short[(int)count];if(Copy(handle,samples,(nuint)samples.Length)!=0)throw new NativeMediaException("Cannot copy repeated audio samples.");
        return new(22050,Array.AsReadOnly(samples));
    }
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_audio_decode_mono_s16_repeated",StringMarshalling=StringMarshalling.Utf8)]
    private static partial IntPtr DecodeRepeated(string path,int rate,long samples);
}