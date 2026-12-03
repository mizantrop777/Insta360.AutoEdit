using System.Collections.Frozen;

namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Default Editor/FineShotsPlanner scene configuration, observed by
/// executing the original 2.34.7 constructor and Plan prefix (0x4b0efcc/0x4b122f0).
/// Caller configuration effects and on-chest routing require separate verification.
/// Primary APEI affects this profile; it does not enable the APEI selection route.</summary>
public sealed class MobileAutoFrameFineSceneConfiguration
{
    public string Activity {get;}
    public float MinimumSeconds=>30;
    public float MaximumSeconds {get;}
    public float OrdinaryDeduplicationThreshold=>.62f;
    public float FocusDeduplicationThreshold=>Activity is "ski" or "sport"?.95f:.8f;
    public IReadOnlySet<string> FocusDeduplicationBypassCategories {get;}
    public bool InsertsForwardFragments=>Activity is "riding" or "ski" or "travel" or "sport";
    public bool KeepsForwardSpeed=>Activity=="ski";
    public int HeroBudget {get;}
    public int ForwardBudget {get;}
    public int GenericBudget {get;}
    public IReadOnlyDictionary<string,int> CategoryLimits {get;}
    public IReadOnlySet<string> FocusCategories {get;}

    private MobileAutoFrameFineSceneConfiguration(string activity,bool hasPrimaryApei)
    {
        Activity=activity;
        bool riding=activity=="riding",ski=activity=="ski";
        MaximumSeconds=activity is "riding" or "ski" or "travel" or "sport"?75:80;
        HeroBudget=riding?(hasPrimaryApei?2:6):activity is "animal" or "baby_kid"?5:activity is "ski" or "sport"?50:3;
        ForwardBudget=ski?0:riding?6:3;
        GenericBudget=riding?2:20;
        CategoryLimits=new Dictionary<string,int>(StringComparer.Ordinal)
        {
            ["landscape"]=ski?1:riding?3:2,
            ["special_building"]=ski?0:riding?3:2
        }.ToFrozenDictionary(StringComparer.Ordinal);
        string[] focus=["hero","doing_highlight","baby_kid","baby_kid_interaction","animal","animal_interaction"];
        FocusCategories=(riding?focus.Append("landscape"):focus).ToFrozenSet(StringComparer.Ordinal);
        FocusDeduplicationBypassCategories=(ski?new[]{"doing_highlight"}:Array.Empty<string>()).ToFrozenSet(StringComparer.Ordinal);
    }

    public static MobileAutoFrameFineSceneConfiguration CreateDefault(string activity,bool hasPrimaryApei=false)
    {
        ArgumentNullException.ThrowIfNull(activity);
        return new(activity,hasPrimaryApei);
    }
}
