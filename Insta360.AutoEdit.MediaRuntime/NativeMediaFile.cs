using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Insta360.AutoEdit.MediaRuntime;

public sealed record NativeMediaInfo(
    TimeSpan Duration,
    int Width,
    int Height,
    double FrameRate,
    bool HasAudio,
    int RotationDegrees);

public sealed class NativeMediaException(string message) : InvalidOperationException(message);

/// <summary>
/// AOT-compatible owner for a native FFmpeg demuxer and video decoder.
/// </summary>
public sealed partial class NativeMediaFile : IDisposable
{
    private readonly NativeMediaHandle _handle;
    private bool _disposed;

    private NativeMediaFile(NativeMediaHandle handle, NativeMediaInfo info)
    {
        _handle = handle;
        Info = info;
    }

    public NativeMediaInfo Info { get; }

    public static NativeMediaFile Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Видеофайл не найден.", path);
        }

        IntPtr pointer = NativeMethods.Open(path);
        if (pointer == IntPtr.Zero)
        {
            throw new NativeMediaException(ReadLastError(IntPtr.Zero));
        }

        var handle = new NativeMediaHandle(pointer);
        try
        {
            if (NativeMethods.GetInfo(handle, out NativeMediaInfoNative nativeInfo) != 0)
            {
                throw new NativeMediaException(ReadLastError(handle.DangerousGetHandle()));
            }

            var info = new NativeMediaInfo(
                TimeSpan.FromTicks(checked(nativeInfo.DurationMicroseconds * 10)),
                nativeInfo.Width,
                nativeInfo.Height,
                nativeInfo.FrameRate,
                nativeInfo.HasAudio != 0,
                nativeInfo.RotationDegrees);
            return new NativeMediaFile(handle, info);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    public byte[] ReadRgb24(TimeSpan position, int width, int height)
    {
        return ReadRgb24(position, width, height, FrameScaleMode.Stretch);
    }

    public byte[] ReadRgb24CenterCrop(TimeSpan position, int width, int height)
    {
        return ReadRgb24(position, width, height, FrameScaleMode.CenterCrop);
    }

    public byte[] ReadRgb24Fit(TimeSpan position, int width, int height) =>
        ReadRgb24(position, width, height, FrameScaleMode.Fit);

    private byte[] ReadRgb24(TimeSpan position, int width, int height, FrameScaleMode scaleMode = FrameScaleMode.Stretch)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        int length = checked(width * height * 3);
        var pixels = new byte[length];
        long positionMicroseconds = Math.Max(0, position.Ticks / 10);
        int result = scaleMode switch
        {
            FrameScaleMode.CenterCrop => NativeMethods.ReadRgb24CenterCrop(
                _handle,
                positionMicroseconds,
                width,
                height,
                pixels,
                (nuint)pixels.Length),
            FrameScaleMode.Fit => NativeMethods.ReadRgb24Fit(
                _handle,
                positionMicroseconds,
                width,
                height,
                pixels,
                (nuint)pixels.Length),
            _ => NativeMethods.ReadRgb24(
                _handle,
                positionMicroseconds,
                width,
                height,
                pixels,
                (nuint)pixels.Length)
        };
        if (result != 0)
        {
            throw new NativeMediaException(ReadLastError(_handle.DangerousGetHandle()));
        }

        return pixels;
    }

    private enum FrameScaleMode
    {
        Stretch,
        CenterCrop,
        Fit
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _handle.Dispose();
        _disposed = true;
    }

    private static string ReadLastError(IntPtr handle)
    {
        nuint required = NativeMethods.GetLastError(handle, IntPtr.Zero, 0);
        if (required <= 1 || required > int.MaxValue)
        {
            return "Native media operation failed without diagnostic details.";
        }

        IntPtr buffer = Marshal.AllocHGlobal(checked((int)required));
        try
        {
            nuint written = NativeMethods.GetLastError(handle, buffer, required);
            return written == required
                ? Marshal.PtrToStringUTF8(buffer) ?? string.Empty
                : "Native media bridge returned an inconsistent error buffer size.";
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMediaInfoNative
    {
        public long DurationMicroseconds;
        public int Width;
        public int Height;
        public double FrameRate;
        public int HasAudio;
        public int RotationDegrees;
    }

    private sealed class NativeMediaHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public NativeMediaHandle(IntPtr handle)
            : base(true)
        {
            SetHandle(handle);
        }

        protected override bool ReleaseHandle()
        {
            NativeMethods.Close(handle);
            return true;
        }
    }

    private static partial class NativeMethods
    {
        private const string LibraryName = "Insta360MediaBridge";

        [LibraryImport(LibraryName, EntryPoint = "insta360_media_open", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr Open(string path);

        [LibraryImport(LibraryName, EntryPoint = "insta360_media_close")]
        public static partial void Close(IntPtr handle);

        [LibraryImport(LibraryName, EntryPoint = "insta360_media_get_info")]
        public static partial int GetInfo(NativeMediaHandle handle, out NativeMediaInfoNative output);

        [LibraryImport(LibraryName, EntryPoint = "insta360_media_read_rgb24")]
        public static partial int ReadRgb24(
            NativeMediaHandle handle,
            long targetMicroseconds,
            int outputWidth,
            int outputHeight,
            byte[] output,
            nuint outputSize);

        [LibraryImport(LibraryName, EntryPoint = "insta360_media_read_rgb24_center_crop")]
        public static partial int ReadRgb24CenterCrop(
            NativeMediaHandle handle,
            long targetMicroseconds,
            int outputWidth,
            int outputHeight,
            byte[] output,
            nuint outputSize);

        [LibraryImport(LibraryName, EntryPoint = "insta360_media_read_rgb24_fit")]
        public static partial int ReadRgb24Fit(
            NativeMediaHandle handle,
            long targetMicroseconds,
            int outputWidth,
            int outputHeight,
            byte[] output,
            nuint outputSize);

        [LibraryImport(LibraryName, EntryPoint = "insta360_media_get_last_error")]
        public static partial nuint GetLastError(IntPtr handle, IntPtr output, nuint outputCapacity);
    }
}

