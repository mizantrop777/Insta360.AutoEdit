using System.Security.Cryptography;
using Insta360.AutoEdit.ModelRuntime;
namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Explicit experimental MNN3.0.5 role configuration, isolated from the
/// installed CPU baseline and its cache. Does not promise Adreno kernel parity.</summary>
public sealed class MobilePanoMainExecutionProfile
{
    public const string ValidatedMnn305Sha256="AEEF8B47C9F42216530CD43E2F2A046166EB31DF74298520C134562132FE8C90";
    public int OpenClPlatformId { get; }
    public string OpenClMemory { get; }
    public string Id=>$"mnn305-opencl{OpenClPlatformId}-{OpenClMemory}-observedroles-v2";
    public MnnExecutionOptions Detector { get; }
    public MnnExecutionOptions Cpu { get; }=new(MnnExecutionBackend.Cpu,MnnExecutionPrecision.Low);
    public MobilePanoMainExecutionProfile(int platformId,string openClMemory="auto")
    {
        if(platformId<0)throw new ArgumentOutOfRangeException(nameof(platformId));
        if(openClMemory is not ("auto" or "image" or "buffer"))throw new ArgumentException("Unknown OpenCL memory mode.",nameof(openClMemory));
        OpenClPlatformId=platformId;OpenClMemory=openClMemory;Detector=new(MnnExecutionBackend.OpenCl,MnnExecutionPrecision.Low,platformId);
    }
    public MnnExecutionOptions Score(MobilePanoMainObjectScoreRole role)=>role==MobilePanoMainObjectScoreRole.Highlight?Detector:Cpu;
    public IReadOnlyList<MobilePanoMainAnalysisArtifact> ValidateRuntime(string executableDirectory)
    {
        string memory=Environment.GetEnvironmentVariable("INSTA360_MNN_OPENCL_MEMORY")??"auto";
        if(memory!=OpenClMemory)throw new InvalidOperationException("OpenCL process configuration differs from the requested analysis profile.");
        var files=new[]{"MNN.dll","Insta360MnnBridge.dll"}.Select(name=>new MobilePanoMainAnalysisArtifact(name,
            Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(executableDirectory,name)))))).ToArray();
        if(files[0].Sha256!=ValidatedMnn305Sha256)throw new InvalidDataException("This analysis profile requires the validated MNN3.0.5 runtime; refusing a different DLL.");
        return Array.AsReadOnly(files);
    }
    public void ValidateLoadedRuntime(IReadOnlyList<MobilePanoMainAnalysisArtifact> expected)
    {
        using var process=System.Diagnostics.Process.GetCurrentProcess();
        var modules=process.Modules.Cast<System.Diagnostics.ProcessModule>().ToArray();
        foreach(var file in expected)
        {
            string path=modules.SingleOrDefault(m=>string.Equals(m.ModuleName,file.FileName,StringComparison.OrdinalIgnoreCase))?.FileName
                ??throw new InvalidOperationException("Expected inference module is not loaded: "+file.FileName);
            string hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
            if(hash!=file.Sha256)throw new InvalidDataException("Loaded inference module differs from the analysis cache fingerprint: "+file.FileName);
        }
    }
}
