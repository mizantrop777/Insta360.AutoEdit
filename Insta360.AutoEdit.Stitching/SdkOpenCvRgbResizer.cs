using System.Runtime.InteropServices;

namespace Insta360.AutoEdit.Stitching;

/// <summary>RGB24 INTER_LINEAR through the same OpenCV4.7 C API supplied with
/// MediaSDK. Opaque headers avoid depending on cv::Mat's private C++ ABI.</summary>
public sealed class SdkOpenCvRgbResizer : IDisposable
{
    [DllImport("kernel32.dll",EntryPoint="LoadLibraryExW",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern IntPtr LoadLibrarySystemDependencies(string path,IntPtr file,uint flags);
    private static IntPtr LoadSdkLibrary(string path)
    {
        IntPtr handle = LoadLibrarySystemDependencies(path,IntPtr.Zero,0x800); // LOAD_LIBRARY_SEARCH_SYSTEM32
        if (handle == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastPInvokeError(),"Cannot load SDK OpenCV: " + path);
        return handle;
    }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr CreateHeader(int rows,int columns,int type);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SetData(IntPtr header,IntPtr pixels,int step);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void ReleaseHeader(ref IntPtr header);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void ResizeImage(IntPtr source,IntPtr destination,int interpolation);
    private IntPtr _core,_imgproc;
    private readonly List<IntPtr> _motionLibraries=[];
    private IntPtr _video;
    private readonly CreateHeader _create;
    private readonly SetData _setData;
    private readonly ReleaseHeader _release;
    private readonly ResizeImage _resize;
    private bool _disposed;

    public SdkOpenCvRgbResizer(MediaSdkOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        string runtime = Path.GetFullPath(options.RuntimeDirectory);
        _runtimeDirectory=runtime;
        try
        {
            // The SDK ships an older MSVC runtime. Loading dependencies from its
            // directory first poisons later MNN session creation (native AV).
            // Resolve CRT dependencies from installed System32; core is already
            // loaded by absolute path when imgproc resolves its OpenCV import.
            _core = LoadSdkLibrary(Path.Combine(runtime,"opencv_core470.dll"));
            _imgproc = LoadSdkLibrary(Path.Combine(runtime,"opencv_imgproc470.dll"));
            _create = Marshal.GetDelegateForFunctionPointer<CreateHeader>(NativeLibrary.GetExport(_core,"cvCreateMatHeader"));
            _setData = Marshal.GetDelegateForFunctionPointer<SetData>(NativeLibrary.GetExport(_core,"cvSetData"));
            _release = Marshal.GetDelegateForFunctionPointer<ReleaseHeader>(NativeLibrary.GetExport(_core,"cvReleaseMat"));
            _resize = Marshal.GetDelegateForFunctionPointer<ResizeImage>(NativeLibrary.GetExport(_imgproc,"cvResize"));
        }
        catch { Dispose(); throw; }
    }

    public byte[] Resize(ReadOnlySpan<byte> source,int width,int height,int targetWidth,int targetHeight)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        static int Count(int w,int h)
        {
            if (w is < 1 or > 8192 || h is < 1 or > 8192) throw new ArgumentOutOfRangeException(nameof(w),"Unsupported RGB dimensions.");
            return checked(w * h * 3);
        }
        int count = Count(width,height), targetCount = Count(targetWidth,targetHeight);
        if (source.Length != count) throw new ArgumentException("Incomplete RGB24 image.",nameof(source));
        if (width == targetWidth && height == targetHeight) return source.ToArray();
        byte[] input = source.ToArray(), output = new byte[targetCount];
        GCHandle inputPin = default,outputPin = default;
        IntPtr a = IntPtr.Zero,b = IntPtr.Zero;
        try
        {
            inputPin = GCHandle.Alloc(input,GCHandleType.Pinned);outputPin = GCHandle.Alloc(output,GCHandleType.Pinned);
            a = _create(height,width,16);b = _create(targetHeight,targetWidth,16);
            if (a == IntPtr.Zero || b == IntPtr.Zero) throw new InvalidOperationException("OpenCV image header allocation failed.");
            _setData(a,inputPin.AddrOfPinnedObject(),width * 3);_setData(b,outputPin.AddrOfPinnedObject(),targetWidth * 3);
            _resize(a,b,1);
            return output;
        }
        finally
        {
            if (b != IntPtr.Zero) _release(ref b);
            if (a != IntPtr.Zero) _release(ref a);
            if (outputPin.IsAllocated) outputPin.Free();if (inputPin.IsAllocated) inputPin.Free();
        }
    }

    [DllImport("Insta360CvBridge",CallingConvention=CallingConvention.Cdecl)]
    private static extern int ia_cv_resize_rgb_fx(IntPtr core,IntPtr imgproc,IntPtr source,int width,int height,IntPtr output,int targetWidth,int targetHeight,double fx,double fy);
    [DllImport("Insta360CvBridge",CallingConvention=CallingConvention.Cdecl)]
    private static extern int ia_cv_rgb_to_hsv(IntPtr core,IntPtr imgproc,IntPtr source,int width,int height,IntPtr output);

    [DllImport("Insta360CvBridge",CallingConvention=CallingConvention.Cdecl)]
    private static extern int ia_cv_recovery_patch_similarity(IntPtr core,IntPtr imgproc,IntPtr current,IntPtr initial,int width,int height,out double result);
    public double RecoveryPatchSimilarity(ReadOnlySpan<byte> current,ReadOnlySpan<byte> initial,int width,int height)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (width is <1 or >512 || height is <1 or >512 || current.Length!=checked(width*height*3) || initial.Length!=current.Length) throw new ArgumentException("Incomplete recovery patches.");
        byte[] a=current.ToArray(),b=initial.ToArray();GCHandle pa=default,pb=default;
        try
        {
            pa=GCHandle.Alloc(a,GCHandleType.Pinned);pb=GCHandle.Alloc(b,GCHandleType.Pinned);
            int code=ia_cv_recovery_patch_similarity(_core,_imgproc,pa.AddrOfPinnedObject(),pb.AddrOfPinnedObject(),width,height,out double result);
            if (code!=0) throw new InvalidOperationException("SDK recovery correlation failed: "+code);
            return result;
        }
        finally { if (pb.IsAllocated) pb.Free();if (pa.IsAllocated) pa.Free(); }
    }

    public (byte[] Pixels,int Width,int Height) ResizeByFactors(ReadOnlySpan<byte> source,int width,int height,double fx,double fy)
    {
        if (!double.IsFinite(fx) || !double.IsFinite(fy) || fx<=0 || fy<=0) throw new ArgumentOutOfRangeException(nameof(fx));
        int tw=checked((int)Math.Round(width*fx,MidpointRounding.ToEven)),th=checked((int)Math.Round(height*fy,MidpointRounding.ToEven));
        byte[] result=Transform(source,width,height,tw,th,(a,b)=>ia_cv_resize_rgb_fx(_core,_imgproc,a,width,height,b,tw,th,fx,fy));
        return (result,tw,th);
    }
    public byte[] RgbToHsv(ReadOnlySpan<byte> source,int width,int height)=>
        Transform(source,width,height,width,height,(a,b)=>ia_cv_rgb_to_hsv(_core,_imgproc,a,width,height,b));

    private byte[] Transform(ReadOnlySpan<byte> source,int width,int height,int tw,int th,Func<IntPtr,IntPtr,int> operation)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if (width is <1 or >8192 || height is <1 or >8192 || tw is <1 or >8192 || th is <1 or >8192 || source.Length!=checked(width*height*3)) throw new ArgumentException("Invalid OpenCV transform dimensions.");
        byte[] input=source.ToArray(),output=new byte[checked(tw*th*3)];
        GCHandle a=default,b=default;
        try
        {
            a=GCHandle.Alloc(input,GCHandleType.Pinned);b=GCHandle.Alloc(output,GCHandleType.Pinned);
            int code=operation(a.AddrOfPinnedObject(),b.AddrOfPinnedObject());
            if (code!=0) throw new InvalidOperationException("SDK OpenCV transform failed: "+code);
            return output;
        }
        finally { if (b.IsAllocated) b.Free();if (a.IsAllocated) a.Free(); }
    }

    [DllImport("Insta360CvBridge",CallingConvention=CallingConvention.Cdecl)]
    private static extern int ia_cv_klt_flow(IntPtr core,IntPtr video,[In] byte[] previous,[In] byte[] next,int width,int height,
        [In] float[] previousPoints,int count,[Out] float[] nextPoints,[Out] byte[] status,[Out] float[] error);
    [DllImport("Insta360CvBridge",CallingConvention=CallingConvention.Cdecl)]
    private static extern int ia_cv_forward_gray(IntPtr core,IntPtr imgproc,[In] byte[] source,int width,int height,[Out] byte[] output);
    public byte[] ForwardGray(byte[] rgb,int width,int height)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if(width is <1 or >8192 || height is <1 or >8192 || rgb.Length!=checked(width*height*3))throw new ArgumentException("Incomplete Forward RGB frame.");
        byte[] output=new byte[512*256];
        int status=ia_cv_forward_gray(_core,_imgproc,rgb,width,height,output);
        if(status!=0)throw new InvalidOperationException("SDK Forward grayscale failed: "+status);
        return output;
    }
    private readonly string _runtimeDirectory;
    public (float[] Points,byte[] Status,float[] Error) KltFlow(byte[] previous,byte[] next,int width,int height,float[] points)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if(width<1 || height<1 || width>8192 || height>8192 || previous.Length!=checked(width*height) || next.Length!=previous.Length || points.Length%2!=0 || points.Any(p=>!float.IsFinite(p))) throw new ArgumentException("Invalid KLT flow inputs.");
        int count=points.Length/2;
        if(count==0) return ([],[],[]);
        EnsureMotionLibraries();
        float[] output=new float[points.Length],error=new float[count];byte[] status=new byte[count];
        int code=ia_cv_klt_flow(_core,_video,previous,next,width,height,points,count,output,status,error);
        if(code!=0) throw new InvalidOperationException("SDK KLT flow failed: "+code);
        return (output,status,error);
    }

    private void EnsureMotionLibraries()
    {
        if(_video==IntPtr.Zero)
        {
            try
            {
                foreach(string name in new[]{"flann","features2d","calib3d","dnn","video"})
                    _motionLibraries.Add(LoadSdkLibrary(Path.Combine(_runtimeDirectory,"opencv_"+name+"470.dll")));
                _video=_motionLibraries[^1];
            }
            catch { foreach(var module in _motionLibraries.AsEnumerable().Reverse()) NativeLibrary.Free(module);_motionLibraries.Clear();throw; }
        }
    }
    [DllImport("Insta360CvBridge",CallingConvention=CallingConvention.Cdecl)]
    private static extern int ia_cv_klt_fast(IntPtr core,IntPtr features,[In] byte[] source,int width,int height,[Out] SdkOpenCvKeyPoint[] output,int capacity,out int count);
    [DllImport("Insta360CvBridge",CallingConvention=CallingConvention.Cdecl)]
    private static extern int ia_cv_klt_good_features(IntPtr core,IntPtr imgproc,[In] byte[] source,[In] byte[]? mask,int width,int height,[Out] float[] output,int capacity,out int count);
    public SdkOpenCvKeyPoint[] FastFeatures(byte[] gray,int width,int height)
    {
        ValidateFeatureImage(gray,width,height);EnsureMotionLibraries();
        var output=new SdkOpenCvKeyPoint[checked(width*height)];
        int code=ia_cv_klt_fast(_core,_motionLibraries[1],gray,width,height,output,output.Length,out int count);
        if(code!=0) throw new InvalidOperationException("SDK FAST extraction failed: "+code);
        return output.AsSpan(0,count).ToArray();
    }
    public float[] GoodFeatures(byte[] gray,int width,int height,byte[]? mask)
    {
        ValidateFeatureImage(gray,width,height);
        if(mask!=null && mask.Length!=gray.Length) throw new ArgumentException("Invalid feature mask.");
        float[] output=new float[360];
        int code=ia_cv_klt_good_features(_core,_imgproc,gray,mask,width,height,output,180,out int count);
        if(code!=0) throw new InvalidOperationException("SDK corner extraction failed: "+code);
        return output.AsSpan(0,count*2).ToArray();
    }
    private void ValidateFeatureImage(byte[] gray,int width,int height)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        if(width<1 || height<1 || width>2048 || height>2048 || gray.Length!=checked(width*height)) throw new ArgumentException("Invalid feature gray image.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach(var module in _motionLibraries.AsEnumerable().Reverse()) NativeLibrary.Free(module);
        _motionLibraries.Clear();_video=IntPtr.Zero;
        if (_imgproc != IntPtr.Zero) { NativeLibrary.Free(_imgproc);_imgproc = IntPtr.Zero; }
        if (_core != IntPtr.Zero) { NativeLibrary.Free(_core);_core = IntPtr.Zero; }
    }
}

[StructLayout(LayoutKind.Sequential)]
public struct SdkOpenCvKeyPoint
{
    public float X,Y,Size,Angle,Response;
    public int Octave,ClassId;
}
