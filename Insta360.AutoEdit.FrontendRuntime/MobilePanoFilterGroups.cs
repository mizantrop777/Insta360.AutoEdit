namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Exact current FilterGroup data extracted after original ELF initializer
/// 366b470. Some native groups are vectors, others unordered sets; retain each
/// actual group instead of inferring categories from English class names.</summary>
public static class MobilePanoFilterGroups
{
    private static readonly IReadOnlyDictionary<string,IReadOnlyList<string>> Groups=new Dictionary<string,IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        ["baby_kid_group"] = Array.AsReadOnly(new string[]{"baby","kids"}),
        ["sport_equipment_group"] = Array.AsReadOnly(new string[]{"surfboard","skateboard","ski","parachute","racket","bow and arrow"}),
        ["pos_dedup_name_list"] = Array.AsReadOnly(new string[]{"doing_highlight","highlight","imu_highlight"}),
        ["special_name_list"] = Array.AsReadOnly(new string[]{"sculpture","kids"}),
        ["sport_equipment_set"] = Array.AsReadOnly(new string[]{"surfboard","skateboard","parachute","racket","bow and arrow"}),
        ["animal_group"] = Array.AsReadOnly(new string[]{"bird","mammal","reptile","aquatic animal"}),
        ["naive_dedup_name_list"] = Array.AsReadOnly(new string[]{"special_building","landscape"}),
        ["all_hl_group"] = Array.AsReadOnly(new string[]{"surfboard","skateboard","ski","parachute","racket","bow and arrow","rider","bicycle","motorcycle","snowmobile","jet ski"}),
        ["exclude_name_list"] = Array.AsReadOnly(new string[]{"forward_orient","hero"}),
        ["available_scene_names"] = Array.AsReadOnly(new string[]{"snow","inthesky","underwater","onroad","others","waterside"}),
        ["special_building_set"] = Array.AsReadOnly(new string[]{"art building","tower","lighthouse","skyscraper","ancient building","sculpture","castle"}),
        ["aqua_animal_group"] = Array.AsReadOnly(new string[]{"reptile","aquatic animal"}),
        ["person_group"] = Array.AsReadOnly(new string[]{"camholder","kids","rider","baby","person"}),
        ["person_animal_group"] = Array.AsReadOnly(new string[]{"aquatic animal","reptile","bird","camholder","kids","mammal","rider","baby","person"}),
    };
    public static IReadOnlyList<string> Get(string name)=>Groups.TryGetValue(name,out var group)?group:throw new ArgumentException("Unknown mobile FilterGroup: "+name);
    /// <summary>Original group intersection47dc140, exact ordinal class comparison.</summary>
    public static bool AnyOf(string name,IReadOnlyList<string> labels)
    {var members=Get(name).ToHashSet(StringComparer.Ordinal);return labels.Any(members.Contains);}
}
