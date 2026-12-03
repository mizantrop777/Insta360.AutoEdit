namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original per-position gates for six native categories.
/// These are intermediate classification flags, not final shot selection.</summary>
public static class MobilePanoFilterBasicCategories
{
    public static bool Animal(IReadOnlyList<string> labels,string scene,bool excludedProposal)
        =>!(scene=="underwater"&&excludedProposal)&&MobilePanoFilterGroups.AnyOf("animal_group",labels);
    public static bool SpecialBuilding(IReadOnlyList<string> labels)
        =>MobilePanoFilterGroups.AnyOf("special_building_set",labels);
    public static bool Landscape(IReadOnlyList<string> labels)=>labels.Contains("landscape",StringComparer.Ordinal);
    // Original47dc7f4 searches substrings, rather than exact group membership.
    public static bool TravelPartners(IReadOnlyList<string> labels)
        =>labels.Any(v=>v.Contains("person",StringComparison.Ordinal)||v.Contains("kids",StringComparison.Ordinal));
    public static bool SkiingPartners(IReadOnlyList<string> labels)
        =>TravelPartners(labels)&&labels.Any(v=>v.Contains("ski",StringComparison.Ordinal));
    // Constructor-local diving group is the actual [reptile,aquatic animal].
    public static bool DivingPartners(IReadOnlyList<string> labels)
        =>TravelPartners(labels)||MobilePanoFilterGroups.AnyOf("aqua_animal_group",labels);
    /// <summary>Original47dc280 label helper, not RidingPartnersFilter's raw-name gate.</summary>
    public static bool RidingLabels(IReadOnlyList<string> labels)
        =>labels.Any(v=>v.Contains("rider",StringComparison.Ordinal))
          ||(TravelPartners(labels)&&labels.Any(v=>v.Contains("bicycle",StringComparison.Ordinal)||v.Contains("motorcycle",StringComparison.Ordinal)));
}


