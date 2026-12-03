using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Insta360.AutoEdit.FrontendRuntime;

internal static partial class MobileApeiModelPathIdentity
{
    // Opening through a parent junction does not make FileInfo.ResolveLinkTarget
    // resolve that parent. Ask for the final path of the actual open model.
    internal static unsafe string CanonicalPath(string path)
    {
        string full = Path.GetFullPath(path);
        if (!OperatingSystem.IsWindows()) return full;
        using var handle = File.OpenHandle(full, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        char[] buffer = new char[512];
        while (true)
        {
            uint length;
            fixed (char* pointer = buffer)
                length = GetFinalPathNameByHandle(handle, pointer, (uint)buffer.Length, 0);
            if (length == 0)
                throw new IOException("Cannot resolve the opened APEI model path.",
                    new Win32Exception(Marshal.GetLastPInvokeError()));
            if (length >= buffer.Length)
            {
                buffer = new char[checked((int)length + 1)];
                continue;
            }
            string result = new(buffer, 0, checked((int)length));
            if (result.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
                return @"\\" + result[8..];
            return result.StartsWith(@"\\?\", StringComparison.Ordinal) ? result[4..] : result;
        }
    }

    [LibraryImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", SetLastError = true)]
    private static unsafe partial uint GetFinalPathNameByHandle(
        SafeFileHandle file, char* path, uint capacity, uint flags);
}
