using System.Runtime.InteropServices;
namespace Insta360.AutoEdit.MediaRuntime;
/// <summary>Eigen KissFFT real transform, the implementation used by native audio features.</summary>
public static partial class NativeAudioFourier
{
    public static float[] RealTransform(float[] input)
    {
        ArgumentNullException.ThrowIfNull(input);int n=input.Length;
        if(n<4 || n>65536 || (n&(n-1))!=0) throw new ArgumentException("Expected power-of-two FFT length.");
        var output=new float[(n/2+1)*2];
        if(Transform(input,(nuint)n,output,(nuint)output.Length)!=0) throw new NativeMediaException("Audio FFT failed.");
        return output;
    }
    [LibraryImport("Insta360MediaBridge",EntryPoint="insta360_audio_real_fft")]
    private static partial int Transform(float[] input,nuint count,[Out] float[] output,nuint outputCount);
}
