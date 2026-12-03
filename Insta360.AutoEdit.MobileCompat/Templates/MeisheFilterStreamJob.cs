using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace Insta360.AutoEdit.MobileCompat.Templates;
public sealed record MeisheStreamCaption(IReadOnlyList<string> FontPaths);
public sealed record MeisheFilterStreamEffect(string InstanceId,string PackageId,string PackagePath,string LicensePath,
    double StartMilliseconds,double EndMilliseconds,bool RightOpen=false,string? ReuseKey=null,MeisheStreamCaption? Caption=null,int Priority=0);
public sealed record MeisheStreamTransition(string InstanceId,string PackageId,string PackagePath,string LicensePath,
    double StartMilliseconds,int DurationMilliseconds,int ClipIndex=-1)
{
    public bool IncludesFrame(int frame,int frameRate) => MobileMeisheEffectTiming.Includes(StartMilliseconds,StartMilliseconds+DurationMilliseconds,frame*1000d/frameRate);
}
public sealed record MeisheFilterStreamJob(int Version,string SdkLibraryPath,string SdkLicensePath,string WorkDirectory,
    string OutputPath,int Width,int Height,int FrameRate,int TotalFrames,long BitRate,
    IReadOnlyList<MeisheFilterStreamEffect> Effects,IReadOnlyList<MeisheStreamTransition>? Transitions=null,float CaptionBoundaryMarginPixels=4);
