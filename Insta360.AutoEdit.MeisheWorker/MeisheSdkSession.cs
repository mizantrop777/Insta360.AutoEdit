using System.Runtime.InteropServices;
using Insta360.AutoEdit.MobileCompat.Templates;

internal sealed unsafe partial class MeisheSdkSession:IDisposable
{
    [StructLayout(LayoutKind.Sequential)] private struct Rational { public int Num,Den; }
    [StructLayout(LayoutKind.Sequential)] private struct Host
    {
        public fixed long Data[4];public fixed int Pitch[4];
        public int Width,Height,Format,Color0,Color1;public byte Flip;private byte Pad0,Pad1,Pad2;
        public int Orientation,Rotation,Color2,Color3;
    }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint StringCtor(nint self,nint text);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void OnePointer(nint value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void NoArguments();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint Init(nint license,int flags);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint GetPointer(nint self);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SetRoot(nint self,nint root,[MarshalAs(UnmanagedType.I1)]bool create);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int FileVersion(nint manager,nint path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int InstalledVersion(nint manager,nint package,int type);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Install(nint manager,nint path,nint license,int type,[MarshalAs(UnmanagedType.I1)]bool synchronous,nint uuid,nint info);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] private delegate bool Initialize(nint self,int flags);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint CreateTransition(nint self,nint name,nint aspect);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SetTransitionDuration(nint self,long duration);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint CreateFx(nint self,nint name,nint aspect,[MarshalAs(UnmanagedType.I1)]bool builtin);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Render(nint self,nint effect,nint inputs,uint count,nint output,long time,int flags);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] private delegate nint Delete(nint self,uint flags);
    private nint _library,_context,_core,_manager;private MeisheWgl? _gl;
    private StringCtor? _stringCtor;private OnePointer? _stringDtor,_destroy,_cleanup;private NoArguments? _close;
    private Render? _render;private CreateFx? _create;private Install? _install;
    private readonly Dictionary<string,nint> _effects=new(StringComparer.Ordinal);

    private readonly int _thread=Environment.CurrentManagedThreadId;
    private readonly int _outputWidth,_outputHeight;
    private readonly float _captionBoundaryMargin;
    private readonly string _sdkPath;
    private bool _disposed;
    private string[] _activeIds=[];
    private T Fn<T>(string name)where T:Delegate=>Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_library,name));
    private nint Nv(string text)
    {
        nint value=Marshal.AllocHGlobal(IntPtr.Size),utf8=Marshal.StringToCoTaskMemUTF8(text);Marshal.WriteIntPtr(value,0);
        try{_stringCtor!(value,utf8);return value;}catch{Marshal.FreeHGlobal(value);throw;}finally{Marshal.FreeCoTaskMem(utf8);}
    }
    private void Drop(nint value){if(value!=0){_stringDtor!(value);Marshal.FreeHGlobal(value);}}
    public MeisheSdkSession(MeisheFilterStreamJob job)
    {
        _outputWidth=job.Width;_outputHeight=job.Height;_sdkPath=job.SdkLibraryPath;_captionBoundaryMargin=job.CaptionBoundaryMarginPixels;
        if(IntPtr.Size!=8||sizeof(Host)!=88)throw new PlatformNotSupportedException("Meishe host-buffer ABI requires x64/88bytes.");
        if(!File.Exists(job.SdkLibraryPath)||!File.Exists(job.SdkLicensePath))throw new FileNotFoundException("Bundled Meishe SDK or license is missing.");
        try
        {
            Directory.CreateDirectory(job.WorkDirectory);_library=NativeLibrary.Load(Path.GetFullPath(job.SdkLibraryPath), typeof(MeisheSdkSession).Assembly, DllImportSearchPath.UseDllDirectoryForDependencies | DllImportSearchPath.System32);
            _stringCtor=Fn<StringCtor>("??0CNvString@@QEAA@PEBD@Z");_stringDtor=Fn<OnePointer>("??1CNvString@@QEAA@XZ");
            _close=Fn<NoArguments>("?Close@CNvsEffectSdkContext@@SAXXZ");
            nint root=Nv(Path.GetFullPath(job.WorkDirectory));
            try{Fn<OnePointer>("?SetWritableRootLocation@CNvsEffectSdkContext@@SAXVCNvString@@@Z")(root);}
            finally{Marshal.FreeHGlobal(root);} // Callee destroys its by-value CNvString.
            nint lic=Nv(Path.GetFullPath(job.SdkLicensePath));
            try{_context=Fn<Init>("?Init@CNvsEffectSdkContext@@SAPEAV1@AEBVCNvString@@H@Z")(lic,0);}finally{Drop(lic);}
            if(_context==0)throw new InvalidOperationException("Meishe context initialization failed.");
            _manager=Fn<GetPointer>("?AssetPackageManager@CNvsEffectSdkContext@@QEBAPEAVCNvAssetPackageManager@@XZ")(_context);
            if(_manager==0)throw new InvalidOperationException("Meishe asset manager is unavailable.");
            nint packages=Nv(Path.Combine(Path.GetFullPath(job.WorkDirectory),"packages"));
            try{Fn<SetRoot>("?SetAssetPackageRootDir@CNvAssetPackageManager@@QEAAXAEBVCNvString@@_N@Z")(_manager,packages,true);}finally{Drop(packages);}
            _install=Fn<Install>("?InstallAssetPackage@CNvAssetPackageManager@@QEAA?AW4AssetPackageError@1@AEBVCNvString@@0W4AssetType@1@_NPEAV3@PEAUSNvTemplateAssetInfo@@@Z");
            _create=Fn<CreateFx>("?CreateVideoFx@CNvsEffectSdkContext@@QEAAPEAVCNvsVideoFx@@AEBVCNvString@@AEBUSNvRational@@_N@Z");
            _render=Fn<Render>("?RenderWithHostBuffer@CNvsEffectRenderCore@@QEAAJPEAVCNvsVideoEffect@@QEBUHostBufferInfo@1@IPEBU31@_JH@Z");
            _destroy=Fn<OnePointer>("?Destroy@CNvsVideoEffect@@UEAAXXZ");_cleanup=Fn<OnePointer>("?CleanUp@CNvsEffectRenderCore@@QEAAXXZ");
            _gl=new MeisheWgl();_core=Fn<GetPointer>("?CreateEffectRenderCore@CNvsEffectSdkContext@@QEAAPEAVCNvsEffectRenderCore@@XZ")(_context);
            if(_core==0||!Fn<Initialize>("?Initialize@CNvsEffectRenderCore@@QEAA_NH@Z")(_core,0))throw new InvalidOperationException("Meishe render core initialization failed.");

        }
        catch{Dispose();throw;}
    }
    public void Synchronize(IReadOnlyList<MeisheFilterStreamEffect> effects,MeisheStreamTransition? transition)
    {
        string[] identities=(transition is null?Enumerable.Empty<string>():[transition.InstanceId]).Concat(effects.Select(e=>e.InstanceId)).ToArray();
        if(_activeIds.SequenceEqual(identities,StringComparer.Ordinal))return;
        foreach(nint effect in _effects.Values)_destroy!.Invoke(effect);_effects.Clear();_activeIds=[];
        if(transition is not null)LoadTransition(transition);
        foreach(var effect in effects)Load(effect);
        _activeIds=identities;
    }
    private string InstallPackage(string packagePath,string licensePath,int type)
    {
        if(!File.Exists(packagePath)||!File.Exists(licensePath))throw new FileNotFoundException("Template package or license is missing.");
        nint path=Nv(Path.GetFullPath(packagePath)),license=Nv(Path.GetFullPath(licensePath)),uuid=Nv("");
        try
        {
            int status=_install!(_manager,path,license,type,true,uuid,0);
            if(status==2)
            {
                nint fileName=Nv(Path.GetFileName(packagePath));
                try
                {
                    int available=Fn<FileVersion>("?GetAssetPackageVersionFromAssetPackageFilePath@CNvAssetPackageManager@@QEBAHAEBVCNvString@@@Z")(_manager,path);
                    int installed=Fn<InstalledVersion>("?GetAssetPackageVersion@CNvAssetPackageManager@@QEAAHAEBVCNvString@@W4AssetType@1@@Z")(_manager,fileName,type);
                    if(available>installed)status=12;
                }
                finally{Drop(fileName);}
            }
            if(status==12)status=Fn<Install>("?UpgradeAssetPackage@CNvAssetPackageManager@@QEAA?AW4AssetPackageError@1@AEBVCNvString@@0W4AssetType@1@_NPEAV3@PEAUSNvTemplateAssetInfo@@@Z")(_manager,path,license,type,true,uuid,0);
            if(status is not (0 or 2))throw new InvalidDataException($"Meishe package installation failed ({status}): {Path.GetFileName(packagePath)}");
            string installedId=Marshal.PtrToStringUni(Fn<GetPointer>("?constData@CNvString@@QEBAPEBVCNvChar@@XZ")(uuid))??string.Empty;
            if(string.IsNullOrWhiteSpace(installedId))throw new InvalidDataException("Meishe returned an empty installed package identifier.");
            return installedId;
        }
        finally{Drop(path);Drop(license);Drop(uuid);}
    }
    private void Load(MeisheFilterStreamEffect effect)
    {
        if(effect.Caption is not null){LoadCaption(effect);return;}
        if(_effects.ContainsKey(effect.InstanceId))return;
        if(!File.Exists(effect.PackagePath)||!File.Exists(effect.LicensePath))throw new FileNotFoundException("Template filter resource is missing.");
        string packageId=InstallPackage(effect.PackagePath,effect.LicensePath,0);
        nint name=Nv(packageId);Rational aspect=new(){Num=9,Den=16};nint instance;
        try{instance=_create!(_context,name,(nint)(&aspect),false);}finally{Drop(name);}
        if(instance==0)throw new InvalidOperationException("Meishe could not create filter "+effect.PackageId);
        _effects.Add(effect.InstanceId,instance);
    }
    private void LoadTransition(MeisheStreamTransition transition)
    {
        if(_effects.ContainsKey(transition.InstanceId))throw new InvalidDataException("Duplicate Meishe instance identifier.");
        string packageId=InstallPackage(transition.PackagePath,transition.LicensePath,1);
        nint name=Nv(packageId);Rational aspect=new(){Num=9,Den=16};nint instance;
        try{instance=Fn<CreateTransition>("?CreateVideoTransition@CNvsEffectSdkContext@@QEAAPEAVCNvsVideoTransition@@AEBVCNvString@@AEBUSNvRational@@@Z")(_context,name,(nint)(&aspect));}
        finally{Drop(name);}
        if(instance==0)throw new InvalidOperationException("Meishe could not create transition "+transition.PackageId);
        _effects.Add(transition.InstanceId,instance);
        Fn<SetTransitionDuration>("?SetTransitionDuration@CNvsVideoTransition@@QEAAX_J@Z")(instance,checked((long)transition.DurationMilliseconds*1000));
    }
    public void ApplyTransition(MeisheStreamTransition transition,byte[] outgoing,byte[] incoming,byte[] output,int width,int height,long relativeMicroseconds)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);if(Environment.CurrentManagedThreadId!=_thread)throw new InvalidOperationException("Meishe context changed threads.");
        fixed(byte* a=outgoing,b=incoming,c=output)
        {
            Host* inputs=stackalloc Host[2];Host destination=default;
            inputs[0]=default;inputs[1]=default;
            inputs[0].Data[0]=(long)a;inputs[1].Data[0]=(long)b;destination.Data[0]=(long)c;
            for(int i=0;i<2;i++){inputs[i].Pitch[0]=width*4;inputs[i].Width=width;inputs[i].Height=height;inputs[i].Format=11;}
            destination.Pitch[0]=width*4;destination.Width=width;destination.Height=height;destination.Format=11;
            int hr=_render!(_core,_effects[transition.InstanceId],(nint)inputs,2,(nint)(&destination),relativeMicroseconds,0);
            if(hr!=0)throw new InvalidOperationException($"Meishe transition render failed: 0x{unchecked((uint)hr):X8} ({transition.PackageId})");
        }
    }
    public void Apply(MeisheFilterStreamEffect effect,byte[] input,byte[] output,int width,int height,long relativeMicroseconds)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);if(Environment.CurrentManagedThreadId!=_thread)throw new InvalidOperationException("Meishe context changed threads.");
        fixed(byte* a=input,b=output)
        {
            Host source=default,destination=default;source.Data[0]=(long)a;destination.Data[0]=(long)b;
            source.Pitch[0]=destination.Pitch[0]=width*4;source.Width=destination.Width=width;source.Height=destination.Height=height;
            source.Format=destination.Format=11;
            int hr=_render!(_core,_effects[effect.InstanceId],(nint)(&source),1,(nint)(&destination),relativeMicroseconds,0);
            if(hr!=0)throw new InvalidOperationException($"Meishe render failed: 0x{unchecked((uint)hr):X8} ({effect.PackageId})");
        }
    }
    public void Dispose()
    {
        if(_disposed)return;_disposed=true;
        try
        {
            foreach(nint effect in _effects.Values)_destroy?.Invoke(effect);_effects.Clear();
            if(_core!=0)
            {
                _cleanup?.Invoke(_core);nint vtable=Marshal.ReadIntPtr(_core);
                Marshal.GetDelegateForFunctionPointer<Delete>(Marshal.ReadIntPtr(vtable))(_core,1);_core=0;
            }
            if(_context!=0){_close?.Invoke();_context=0;}
        }
        finally{_gl?.Dispose();_gl=null;if(_library!=0){NativeLibrary.Free(_library);_library=0;}}
    }
}
