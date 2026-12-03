using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Insta360.AutoEdit.MediaRuntime;

public sealed partial class NativeVideoWriter : IVideoFrameWriter
{
    private readonly NativeVideoWriterHandle _handle;
    private bool _finished;
    private bool _disposed;

    public NativeVideoWriter(string outputPath, int width, int height, int frameRate, long bitRate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(frameRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bitRate);

        string fullPath = Path.GetFullPath(outputPath);
        string? directory = Path.GetDirectoryName(fullPath);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        IntPtr pointer = NativeMethods.Open(fullPath, width, height, frameRate, bitRate);
        if (pointer == IntPtr.Zero)
        {
            throw new NativeMediaException(ReadLastError(IntPtr.Zero));
        }

        _handle = new NativeVideoWriterHandle(pointer);
        Width = width;
        Height = height;
        FrameRate = frameRate;
    }

    public int Width { get; }
    public int Height { get; }
    public int FrameRate { get; }

    public void WriteRgb24(byte[] rgb24)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_finished)
        {
            throw new InvalidOperationException("Video writer is already finalized.");
        }

        int required = checked(Width * Height * 3);
        if (rgb24.Length != required)
        {
            throw new ArgumentException($"Expected exactly {required} RGB bytes.", nameof(rgb24));
        }

        if (NativeMethods.WriteRgb24(_handle, rgb24, (nuint)rgb24.Length) != 0)
        {
            throw new NativeMediaException(ReadLastError(_handle.DangerousGetHandle()));
        }
    }

    public void Finish()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_finished)
        {
            return;
        }

        if (NativeMethods.Finish(_handle) != 0)
        {
            throw new NativeMediaException(ReadLastError(_handle.DangerousGetHandle()));
        }
        _finished = true;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            if (!_finished)
            {
                Finish();
            }
        }
        finally
        {
            _handle.Dispose();
            _disposed = true;
        }
    }

    private static string ReadLastError(IntPtr handle)
    {
        nuint required = NativeMethods.GetLastError(handle, IntPtr.Zero, 0);
        if (required <= 1 || required > int.MaxValue)
        {
            return "Native video writer failed without diagnostic details.";
        }

        IntPtr buffer = Marshal.AllocHGlobal(checked((int)required));
        try
        {
            NativeMethods.GetLastError(handle, buffer, required);
            return Marshal.PtrToStringUTF8(buffer) ?? "Native video writer failed.";
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private sealed class NativeVideoWriterHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public NativeVideoWriterHandle(IntPtr handle)
            : base(true) => SetHandle(handle);

        protected override bool ReleaseHandle()
        {
            NativeMethods.Close(handle);
            return true;
        }
    }

    private static partial class NativeMethods
    {
        private const string LibraryName = "Insta360MediaBridge";

        [LibraryImport(LibraryName, EntryPoint = "insta360_video_writer_open", StringMarshalling = StringMarshalling.Utf8)]
        public static partial IntPtr Open(string path, int width, int height, int frameRate, long bitRate);

        [LibraryImport(LibraryName, EntryPoint = "insta360_video_writer_write_rgb24")]
        public static partial int WriteRgb24(NativeVideoWriterHandle handle, byte[] input, nuint inputSize);

        [LibraryImport(LibraryName, EntryPoint = "insta360_video_writer_finish")]
        public static partial int Finish(NativeVideoWriterHandle handle);

        [LibraryImport(LibraryName, EntryPoint = "insta360_video_writer_close")]
        public static partial void Close(IntPtr handle);

        [LibraryImport(LibraryName, EntryPoint = "insta360_video_writer_get_last_error")]
        public static partial nuint GetLastError(IntPtr handle, IntPtr output, nuint outputCapacity);
    }
}
