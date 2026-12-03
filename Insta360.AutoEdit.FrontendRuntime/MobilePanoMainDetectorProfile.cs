namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Original current Decider::InitModules0x48cd900 thresholds, passed
/// through BaseContext::CreateDetector0x3b7d988. Labels/task/version are read
/// from the original MMDetectionConfig constructors, not inferred from models.</summary>
public sealed record MobilePanoMainDetectorProfile(MobilePanoMainModelRole Role, int NativeTask,
    string VersionKey, float MinimumScore, IReadOnlyList<string> ClassNames)
{
    public const int TopK = 1000;
    public const float ModelNmsThreshold = .5f, PanoramaNmsThreshold = .5f;
    private static MobilePanoMainDetectorProfile Profile(MobilePanoMainModelRole role,int task,string key,float score,params string[] names)
        => new(role,task,key,score,Array.AsReadOnly(names));
    public static IReadOnlyList<MobilePanoMainDetectorProfile> ObservedFull { get; } = Array.AsReadOnly(new[]
    {
        Profile(MobilePanoMainModelRole.Person,30,"94d45304",.45f,"Person","Rider","Baby","Kids","Camholder"),
        Profile(MobilePanoMainModelRole.BuildingSculpture,27,"a6ed42cf",.45f,"Building","Castle","Skyscraper","Tower","Lighthouse","Ancient building","Art building","Sculpture"),
        Profile(MobilePanoMainModelRole.Landscape,26,"41138f9d",.35f,"Landscape"),
        Profile(MobilePanoMainModelRole.Animal,15,"6b2f64e6",.6f,"Bird","Mammal","Reptile","Aquatic animal"),
        Profile(MobilePanoMainModelRole.VehicleSport,31,"3e0ac5c9",.5f,"Surfboard","Skateboard","Ski","Parachute","Racket","Bow and arrow","Car","Bicycle","Motorcycle","Segway","Snowmobile","Boat","Jet ski","Airplane")
    });
    public static MobilePanoMainDetectorProfile For(MobilePanoMainModelRole role) => ObservedFull.Single(p => p.Role == role);
}
