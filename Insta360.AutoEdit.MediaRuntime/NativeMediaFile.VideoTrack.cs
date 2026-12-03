using System.Runtime.InteropServices;
namespace Insta360.AutoEdit.MediaRuntime;
public sealed record NativeVideoTrackTiming(TimeSpan Start,TimeSpan Duration,long FrameCount,int RateNumerator,int RateDenominator)
{
    public double FrameRate=>RateDenominator==0?0:(double)RateNumerator/RateDenominator;
}
public sealed partial class NativeMediaFile
{
    public NativeVideoTrackTiming ReadVideoTrackTiming()
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if(NativeMethods.GetVideoTrackTiming(_handle,out var timing)!=0)throw new NativeMediaException(ReadLastError(_handle.DangerousGetHandle()));
        return new(TimeSpan.FromTicks(checked(timing.StartMicroseconds*10)),TimeSpan.FromTicks(checked(timing.DurationMicroseconds*10)),
            timing.FrameCount,timing.RateNumerator,timing.RateDenominator);
    }
    [StructLayout(LayoutKind.Sequential)]private struct VideoTrackTimingNative
    {
        public long StartMicroseconds,DurationMicroseconds,FrameCount;
        public int RateNumerator,RateDenominator;
    }
    private static partial class NativeMethods
    {
        [LibraryImport(LibraryName,EntryPoint="insta360_media_get_video_track_timing")]
        public static partial int GetVideoTrackTiming(NativeMediaHandle handle,out VideoTrackTimingNative timing);
    }
}
