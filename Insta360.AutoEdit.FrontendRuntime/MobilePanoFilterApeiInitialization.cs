using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>WHOLE ProcessAPEI0x36582bc empty-segment branch. It initializes
/// APEI category slots even for captured useApei=false, then returns. Nonempty
/// association is a separate pipeline and is not implemented by this method.</summary>
public static class MobilePanoFilterApeiInitialization
{
    public static MobilePanoFilterShotCoreResult WithoutSegments(MobilePanoFilterShotCoreResult core)
    {
        static (IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Values,MobilePanoNativeCategoryMapOrder? Order) Clear(
            IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> source,MobilePanoNativeCategoryMapOrder? native)
        {
            var values=new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>(source,StringComparer.Ordinal);var order=native?.Copy();
            // Actual native insertion order: landscape first, focus second.
            foreach(string category in new[]{"apei_landscape","apei_focus"})
            {values[category]=Array.Empty<MobilePanoFilterShot>();order?.Insert(category);}
            if(order is not null&&!order.Snapshot().ToHashSet(StringComparer.Ordinal).SetEquals(values.Keys))
                throw new InvalidDataException("Native category context differs from the source map.");
            return(new ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>>(values),order);
        }
        var primary=Clear(core.Primary,core.NativePrimaryOrder);var secondary=Clear(core.Secondary,core.NativeSecondaryOrder);
        return core with{Primary=primary.Values,Secondary=secondary.Values,NativePrimaryOrder=primary.Order,NativeSecondaryOrder=secondary.Order};
    }
}
