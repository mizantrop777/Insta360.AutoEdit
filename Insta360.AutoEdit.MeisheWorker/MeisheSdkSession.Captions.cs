using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Insta360.AutoEdit.MobileCompat.Templates;
internal sealed unsafe partial class MeisheSdkSession
{
    [StructLayout(LayoutKind.Sequential)]private struct CaptionResolution{public int Width,Height;public Rational PixelAspect;}
    [StructLayout(LayoutKind.Sequential)]private struct CaptionColor{public float R,G,B,A;}
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate nint CaptionCreate(nint self,nint package,long start,long duration,nint aspect,[MarshalAs(UnmanagedType.I1)]bool panoramic);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate nint CaptionRegisterFont(nint self,nint output,nint path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate nint CaptionGetString(nint self,nint output,int index);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate nint CaptionGetColor(nint self,nint output,int index);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate int CaptionCount(nint self);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate void CaptionSetFloat(nint self,float value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate void CaptionSetPointer(nint self,nint value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate void CaptionSetBool(nint self,int index,[MarshalAs(UnmanagedType.I1)]bool value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)][return:MarshalAs(UnmanagedType.I1)]private delegate bool CaptionSetString(nint self,int index,nint value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)][return:MarshalAs(UnmanagedType.I1)]private delegate bool CaptionSetColor(nint self,int index,nint value);
    [StructLayout(LayoutKind.Sequential)]private struct CaptionVector{public nint Begin,End,Capacity;}
    [StructLayout(LayoutKind.Sequential)]private struct CaptionPoint{public float X,Y;}
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate void CaptionBounds(nint self,int type,nint motion,nint output);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]private delegate nint CaptionPointGet(nint self,nint output);
    private sealed record CaptionDefaults(string Text,string FontFamily,CaptionColor Color);
    private readonly Dictionary<string,string> _registeredCaptionFonts=new(StringComparer.Ordinal);
    private readonly Dictionary<string,CaptionDefaults[]> _captionDefaults=new(StringComparer.Ordinal);
    private bool _captionAbiChecked;
    private string ReadCaptionStringValue(nint value)=>Marshal.PtrToStringUni(Fn<GetPointer>("?constData@CNvString@@QEBAPEBVCNvChar@@XZ")(value))??string.Empty;
    private string ReadCaptionString(nint caption,string export,int index)
    {
        nint output=Marshal.AllocHGlobal(8);Marshal.WriteIntPtr(output,0);
        Fn<CaptionGetString>(export)(caption,output,index);try{return ReadCaptionStringValue(output);}finally{Drop(output);}
    }
    private string RegisterCaptionFont(string path)
    {
        if(_registeredCaptionFonts.TryGetValue(path,out string? existing))return existing;
        if(!File.Exists(path))throw new FileNotFoundException("Caption font is missing.",path);
        nint file=Nv(path),output=Marshal.AllocHGlobal(8);Marshal.WriteIntPtr(output,0);
        try
        {
            Fn<CaptionRegisterFont>("?RegisterFontByFilePath@CNvsEffectSdkContext@@QEAA?AVCNvString@@AEBV2@@Z")(_context,output,file);
            return _registeredCaptionFonts[path]=ReadCaptionStringValue(output);
        }
        finally{Drop(file);Drop(output);}
    }
    private nint CreateCaption(string package,long start,long duration,int ratioWidth,int ratioHeight)
    {
        nint name=Nv(package);Rational ratio=new(){Num=ratioWidth,Den=ratioHeight};
        try{return Fn<CaptionCreate>("?CreateCompoundCaption@CNvsEffectSdkContext@@QEAAPEAVCNvsCompoundCaption@@AEBVCNvString@@_J1AEBUSNvRational@@_N@Z")(_context,name,start,duration,(nint)(&ratio),false);}
        finally{Drop(name);}
    }
    private CaptionDefaults[] GetCaptionDefaults(string package,string path)
    {
        if(_captionDefaults.TryGetValue(path,out var cached))return cached;
        // MeiSheTextParse reads the package's defaults through a temporary16:9 caption.
        nint temporary=CreateCaption(package,0,long.MaxValue,16,9);
        if(temporary==0)throw new InvalidOperationException("Could not read package caption defaults.");
        try
        {
            int count=Fn<CaptionCount>("?GetCaptionCount@CNvsCompoundCaption@@QEBAHXZ")(temporary);
            if(count<0||count>256)throw new InvalidDataException("Invalid package caption count.");
            var items=new CaptionDefaults[count];
            for(int i=0;i<count;i++)
            {
                CaptionColor original=default;
                Fn<CaptionGetColor>("?GetTextColor@CNvsCompoundCaption@@QEBA?AUSNvColor@@H@Z")(temporary,(nint)(&original),i);
                float Quantize(float value)=>((int)(value*255f))/255f;
                CaptionColor color=new(){R=Quantize(original.R),G=Quantize(original.G),B=Quantize(original.B),A=Quantize(original.A)};
                items[i]=new(ReadCaptionString(temporary,"?GetText@CNvsCompoundCaption@@QEBA?AVCNvString@@H@Z",i),
                    ReadCaptionString(temporary,"?GetFontFamily@CNvsCompoundCaption@@QEBA?AVCNvString@@H@Z",i),color);
            }
            return _captionDefaults[path]=items;
        }
        finally{_destroy!(temporary);}
    }
    private void LoadCaption(MeisheFilterStreamEffect effect)
    {
        if(!_captionAbiChecked)
        {
            if(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(_sdkPath)))!="C1EDED4D7C92024C4CC37EF755B475CFE868ABE481B1707480833493B8681EFA")
                throw new NotSupportedException("This Studio SDK caption ABI has not been verified.");
            _captionAbiChecked=true;
        }
        string package=InstallPackage(effect.PackagePath,effect.LicensePath,7);
        var defaults=GetCaptionDefaults(package,effect.PackagePath);
        string[] fonts=MobileMeisheCaptionFonts.Resolve(defaults.Select(d=>d.FontFamily).ToArray(),effect.Caption!.FontPaths,RegisterCaptionFont);
        long start=checked((long)(effect.StartMilliseconds*1000)),end=checked((long)(effect.EndMilliseconds*1000));
        long createStart=start>=0&&end>start?start:0,createDuration=start>=0&&end>start?end-start:10_000_000;
        nint caption=CreateCaption(package,createStart,createDuration,9,16);
        if(caption==0)throw new InvalidOperationException("Meishe could not create compound caption.");_effects.Add(effect.InstanceId,caption);
        CaptionResolution resolution=new(){Width=_outputWidth,Height=_outputHeight,PixelAspect=new(){Num=1,Den=1}};
        Fn<CaptionSetPointer>("?SetVideoResolution@CNvsCompoundCaption@@QEAAXAEBUSNvVideoResolution@@@Z")(caption,(nint)(&resolution));
        foreach(string name in new[]{"?SetOpacity@CNvsCompoundCaption@@QEAAXM@Z","?SetScaleX@CNvsCompoundCaption@@QEAAXM@Z","?SetScaleY@CNvsCompoundCaption@@QEAAXM@Z"})Fn<CaptionSetFloat>(name)(caption,1);
        Fn<CaptionSetFloat>("?SetRotationZ@CNvsCompoundCaption@@QEAAXM@Z")(caption,0);
        // GetText's reviewed Windows wrapper delegates through this project object.
        nint project=Marshal.ReadIntPtr(caption,16)+240;
        int actual=Fn<CaptionCount>("?GetCaptionCount@CNvsCompoundCaption@@QEBAHXZ")(caption);
        if(actual!=defaults.Length||Fn<CaptionCount>("?GetCaptionCount@CNvProjCompoundCaption@@QEBAHXZ")(project)!=actual)
            throw new InvalidDataException("Studio project-caption ABI/count does not match the package.");
        for(int i=0;i<actual;i++)
        {
            nint text=Nv(defaults[i].Text);
            try{if(!Fn<CaptionSetString>("?SetText@CNvsCompoundCaption@@QEAA_NHAEBVCNvString@@@Z")(caption,i,text))throw new InvalidDataException("Caption text could not be applied.");}finally{Drop(text);}
            string family=fonts[i].Length==0?string.Empty:RegisterCaptionFont(fonts[i]);
            nint font=Nv(family);
            try{if(!Fn<CaptionSetString>("?SetFontFamily@CNvsCompoundCaption@@QEAA_NHVCNvString@@@Z")(caption,i,font))throw new InvalidDataException("Caption font could not be applied.");}
            finally{Marshal.FreeHGlobal(font);} // native by-value argument consumed
            CaptionColor color=defaults[i].Color;
            if(!Fn<CaptionSetColor>("?SetTextColor@CNvsCompoundCaption@@QEAA_NHAEBUSNvColor@@@Z")(caption,i,(nint)(&color)))throw new InvalidDataException("Caption color could not be applied.");
            Fn<CaptionSetBool>("?SetItalic@CNvProjCompoundCaption@@QEAAXH_N@Z")(project,i,false);
            Fn<CaptionSetBool>("?SetDisableElegantTextHeight@CNvProjCompoundCaption@@QEAAXH_N@Z")(project,i,true);
        }
        CorrectCaptionBounds(caption);
    }
    private void CorrectCaptionBounds(nint caption)
    {
        // The SHA-pinned SDK uses MSVC std::vector<CNvPointF> (two float32s),
        // standard small allocations and the imported UCRT heap (reviewed binary).
        CaptionVector vector=default;
        Fn<CaptionBounds>("?GetCompoundBoundingVertices@CNvsCompoundCaption@@QEBAXW4BoundingType@CNvProjCompoundCaption@@PEAUMotionParameters@CNvProjCaption@@AEAV?$vector@VCNvPointF@@V?$allocator@VCNvPointF@@@std@@@std@@@Z")(caption,1,0,(nint)(&vector));
        long size=vector.End-vector.Begin,capacity=vector.Capacity-vector.Begin;
        if(size<0||size%8!=0||size>512||capacity<size||capacity>=4096)throw new InvalidDataException("Unexpected SDK caption vertex vector.");
        var vertices=new List<MobileMeishePoint>((int)(size/8));
        try
        {
            for(int i=0;i<size/8;i++){var point=((CaptionPoint*)vector.Begin)[i];vertices.Add(new(point.X,point.Y));}
        }
        finally
        {
            if(vector.Begin!=0)
            {
                nint crt=NativeLibrary.Load("ucrtbase.dll");
                try{Marshal.GetDelegateForFunctionPointer<OnePointer>(NativeLibrary.GetExport(crt,"free"))(vector.Begin);}
                finally{NativeLibrary.Free(crt);}
            }
        }
        var correction=MobileMeisheCaptionBounds.Correction(_outputWidth,_outputHeight,vertices,_captionBoundaryMargin);
        if(correction.X==0&&correction.Y==0)return;
        CaptionPoint current=default;
        Fn<CaptionPointGet>("?GetCaptionTranslation@CNvsCompoundCaption@@QEBA?AVCNvPointF@@XZ")(caption,(nint)(&current));
        current.X+=correction.X;current.Y+=correction.Y;
        Fn<CaptionSetPointer>("?SetCaptionTranslation@CNvsCompoundCaption@@QEAAXAEBVCNvPointF@@@Z")(caption,(nint)(&current));
    }
}
