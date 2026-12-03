using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original stateful FineShotsPlanner::CheckShot category budgets.
/// Rejected excess Hero shots remain available for the final duration fallback.</summary>
public sealed class MobileAutoFrameFineAdmission
{
    private readonly Dictionary<string,int> _limits;
    private readonly List<MobilePanoFilterShot> _deferred=[];
    public IReadOnlyDictionary<string,int> Limits=>new ReadOnlyDictionary<string,int>(_limits);
    public IReadOnlyList<MobilePanoFilterShot> Deferred=>_deferred.AsReadOnly();
    public int RemainingHero {get;private set;}
    public int RemainingForward {get;private set;}
    public int RemainingGeneric {get;private set;}
    public MobileAutoFrameFineAdmission(MobileAutoFrameFineSceneConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _limits=configuration.CategoryLimits.ToDictionary(p=>p.Key,p=>p.Value,StringComparer.Ordinal);
        RemainingHero=configuration.HeroBudget;RemainingForward=configuration.ForwardBudget;RemainingGeneric=configuration.GenericBudget;
    }
    public MobileAutoFrameFineAdmission(bool riding,IEnumerable<string>? limitedCategories=null)
        :this(MobileAutoFrameFineSceneConfiguration.CreateDefault(riding?"riding":"travel"))
    {
        if(limitedCategories is not null)
            _limits=limitedCategories.Distinct(StringComparer.Ordinal).ToDictionary(s=>s,_=>riding?3:2,StringComparer.Ordinal);
    }
    public bool Check(MobilePanoFilterShot shot)
    {
        bool focus=shot.Category=="apei_focus";
        string key=shot.Category=="apei_landscape"?"landscape":focus?shot.AssociatedCategory:shot.Category;
        if(_limits.TryGetValue(key,out int remaining))
        {if(remaining<1)return false;_limits[key]=remaining-1;return true;}
        if(shot.Category=="apei_landscape"){_limits[key]=0;return false;}
        if(key=="hero")
        {
            if(RemainingHero>0){RemainingHero--;return true;}
            _deferred.Add(shot with{Proposal=shot.Proposal.Copy()});return false;
        }
        if(key=="cutted_forward"||(focus&&key=="forward_orient"))
        {if(RemainingForward<1)return false;RemainingForward--;return true;}
        if(focus&&key.Length==0){if(RemainingGeneric<1)return false;RemainingGeneric--;return true;}
        return true;
    }
}
