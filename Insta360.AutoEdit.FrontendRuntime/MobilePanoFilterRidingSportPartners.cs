namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original Riding/Sport partner gates. Null position result means
/// no appended observation. Riding deliberately uses the raw lowercased name,
/// including scores/parentheses and lost-track labels, rather than the parser.</summary>
public static class MobilePanoFilterRidingSportPartners
{
    public static bool? RidingPosition(MobilePanoMainPosition position,bool acceptedMainRole,bool acceptedHolder)
        =>!acceptedMainRole||acceptedHolder?null:MobilePanoFilterBasicCategories.RidingLabels([MobilePanoFilterClassNames.LowerAscii(position.DisplayName)]);
    public static bool? SportPosition(MobilePanoMainPosition position,bool acceptedMainRole,bool acceptedHolder)
        =>!acceptedMainRole||acceptedHolder?null:MobilePanoFilterGroups.AnyOf("sport_equipment_set",MobilePanoFilterClassNames.Parse(position));
    private static bool Timing(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags)
    {
        if(flags.Count==0)return false;
        int sum=0;foreach(int f in flags)sum=unchecked(sum+f);
        float fraction=(float)sum/flags.Count;
        return (double)MobilePanoFilterPositiveDuration.Calculate(frames,fps,flags)-2.0>0.000001
            &&(double)fraction-(double).2f>0.000001;
    }
    // On success original GetResult also appends the source proposal ID to
    // the filter-local result history; the category loop retains that order.
    public static bool RidingResult(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags,
        string activity,bool acceptedMainRole,bool acceptedHolder)
        =>activity=="riding"&&acceptedMainRole&&!acceptedHolder&&Timing(frames,fps,flags);
    public static bool SportResult(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags,
        string activity,bool acceptedMainRole,bool acceptedHolder)
        =>activity is not("ski" or "diving" or "riding")&&acceptedMainRole&&!acceptedHolder&&Timing(frames,fps,flags);
}
