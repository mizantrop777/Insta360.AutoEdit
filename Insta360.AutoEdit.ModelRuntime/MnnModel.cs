using System.Runtime.InteropServices;
using Insta360.AutoEdit.ModelCompat;
using Microsoft.Win32.SafeHandles;

namespace Insta360.AutoEdit.ModelRuntime;

public sealed record MnnTensorInfo(
    string Name,
    string DimensionType,
    string ScalarType,
    int TypeCode,
    int TypeBits,
    int Lanes,
    long Bytes,
    int[] Shape)
{
    public int ElementCount => Shape.Aggregate(1, checked((count, length) => count * length));
}

public sealed record MnnModelDescription(
    bool Ok,
    MnnTensorInfo[] Inputs,
    MnnTensorInfo[] Outputs,
    int? RequestedBackend = null,
    int? RequestedPrecision = null,
    int[]? ExecutionBackends = null,
    int? RequestedGpuMode = null);

/// <summary>
/// Managed owner for one MNN interpreter and session (CPU by default).
/// </summary>
public sealed partial class MnnModel : IDisposable
{
    private readonly MnnModelHandle _handle;
    private bool _disposed;

    private MnnModel(MnnModelHandle handle)
    {
        _handle = handle;
        Description = DeserializeDescription(ReadNativeString(
            (buffer, capacity) => NativeMethods.DescribeModel(_handle, buffer, capacity)));
    }

    public MnnModelDescription Description { get; private set; }

    public static MnnModel Load(ReadOnlySpan<byte> modelData, int threadCount = 1)
        => Load(modelData, threadCount, null);

    public static MnnModel Load(ReadOnlySpan<byte> modelData, int threadCount, MnnExecutionOptions? execution)
    {
        if (modelData.IsEmpty)
        {
            throw new ArgumentException("Model data must not be empty.", nameof(modelData));
        }

        byte[] ownedData = modelData.ToArray();
        IntPtr pointer = execution is null
            ? NativeMethods.CreateModel(ownedData, (nuint)ownedData.Length, threadCount)
            : NativeMethods.CreateConfiguredModel(ownedData, (nuint)ownedData.Length, threadCount,
                (int)execution.Backend, (int)execution.Precision, execution.OpenClPlatformId);
        if (pointer == IntPtr.Zero)
        {
            throw new MnnRuntimeException(ReadLastError(null));
        }

        return new MnnModel(new MnnModelHandle(pointer));
    }

    public static MnnModel LoadInsta360Model(string path, int threadCount = 1, MnnExecutionOptions? execution = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        byte[] modelData = new Insta360ModelDecryptor().DecryptFile(path);
        return Load(modelData, threadCount, execution);
    }

    /// <summary>Resize a dynamic input and its session before supplying data.
    /// WaveBeat uses original [1,1,1,audioSampleCount] input lengths.</summary>
    public void ResizeInput(ReadOnlySpan<int> dimensions,string? inputName=null)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if(dimensions.Length==0||dimensions.Length>16||dimensions.ContainsAnyExceptInRange(1,int.MaxValue))throw new ArgumentOutOfRangeException(nameof(dimensions));
        int[] owned=dimensions.ToArray();ThrowOnFailure(NativeMethods.ResizeInput(_handle,inputName,owned,(nuint)owned.Length));
        Description=DeserializeDescription(ReadNativeString((buffer,capacity)=>NativeMethods.DescribeModel(_handle,buffer,capacity)));
    }

    public void SetInput(ReadOnlySpan<float> values, string? inputName = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        float[] ownedValues = values.ToArray();
        int result = NativeMethods.SetInputFloat(
            _handle,
            inputName,
            ownedValues,
            (nuint)ownedValues.Length);
        ThrowOnFailure(result);
    }

    public void Run()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ThrowOnFailure(NativeMethods.Run(_handle));
    }

    public float[] GetOutput(string? outputName = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        long count = NativeMethods.GetOutputFloatCount(_handle, outputName);
        if (count < 0 || count > int.MaxValue)
        {
            throw new MnnRuntimeException(ReadLastError(_handle));
        }

        float[] values = new float[count];
        int result = NativeMethods.CopyOutputFloat(
            _handle,
            outputName,
            values,
            (nuint)values.Length);
        ThrowOnFailure(result);
        return values;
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

    private void ThrowOnFailure(int result)
    {
        if (result != 0)
        {
            throw new MnnRuntimeException(ReadLastError(_handle));
        }
    }

    private static MnnModelDescription DeserializeDescription(string json)
    {
        MnnModelDescription? description = MnnModelDescriptionJson.Parse(json);
        if (description is null || !description.Ok)
        {
            throw new MnnRuntimeException($"MNN returned an invalid model description: {json}");
        }

        return description;
    }


    private static string ReadLastError(MnnModelHandle? handle) => ReadNativeString(
        (buffer, capacity) => handle is null
            ? NativeMethods.GetGlobalLastError(IntPtr.Zero, buffer, capacity)
            : NativeMethods.GetLastError(handle, buffer, capacity));

    private static string ReadNativeString(Func<IntPtr, nuint, nuint> nativeCall)
    {
        nuint required = nativeCall(IntPtr.Zero, 0);
        if (required <= 1 || required > int.MaxValue)
        {
            return "MNN operation failed without diagnostic details.";
        }

        IntPtr buffer = Marshal.AllocHGlobal(checked((int)required));
        try
        {
            nuint written = nativeCall(buffer, required);
            if (written != required)
            {
                return "MNN returned an inconsistent diagnostic buffer size.";
            }

            return Marshal.PtrToStringUTF8(buffer) ?? string.Empty;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private sealed class MnnModelHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public MnnModelHandle(IntPtr handle)
            : base(true)
        {
            SetHandle(handle);
        }

        protected override bool ReleaseHandle()
        {
            NativeMethods.DestroyModel(handle);
            return true;
        }
    }

    private static partial class NativeMethods
    {
        private const string LibraryName = "Insta360MnnBridge";

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_create_model")]
        public static partial IntPtr CreateModel(byte[] data, nuint size, int threadCount);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_create_model_configured")]
        public static partial IntPtr CreateConfiguredModel(byte[] data, nuint size, int threadCount,
            int backend, int precision, int platformId);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_destroy_model")]
        public static partial void DestroyModel(IntPtr handle);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_get_last_error")]
        public static partial nuint GetLastError(MnnModelHandle? handle, IntPtr output, nuint outputCapacity);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_get_last_error")]
        public static partial nuint GetGlobalLastError(IntPtr handle, IntPtr output, nuint outputCapacity);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_describe_model")]
        public static partial nuint DescribeModel(MnnModelHandle handle, IntPtr output, nuint outputCapacity);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_resize_input", StringMarshalling = StringMarshalling.Utf8)]
        public static partial int ResizeInput(MnnModelHandle handle,string? inputName,int[] dimensions,nuint dimensionCount);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_set_input_float", StringMarshalling = StringMarshalling.Utf8)]
        public static partial int SetInputFloat(
            MnnModelHandle handle,
            string? inputName,
            float[] values,
            nuint valueCount);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_run")]
        public static partial int Run(MnnModelHandle handle);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_get_output_float_count", StringMarshalling = StringMarshalling.Utf8)]
        public static partial long GetOutputFloatCount(MnnModelHandle handle, string? outputName);

        [LibraryImport(LibraryName, EntryPoint = "insta360_mnn_copy_output_float", StringMarshalling = StringMarshalling.Utf8)]
        public static partial int CopyOutputFloat(
            MnnModelHandle handle,
            string? outputName,
            float[] values,
            nuint valueCapacity);
    }
}
