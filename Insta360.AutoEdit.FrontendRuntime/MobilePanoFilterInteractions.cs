namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original BabyKidInteraction and AnimalInteraction handlers. These
/// classify combined labels on a tracked object, not distances to other boxes.</summary>
public static class MobilePanoFilterInteractions
{
    public static bool BabyKidPosition(MobilePanoMainPosition position,bool acceptedMainRole)
    {
        if(!acceptedMainRole)return false;
        var labels=MobilePanoFilterClassNames.Parse(position);
        return labels.Contains("person",StringComparer.Ordinal)&&MobilePanoFilterGroups.AnyOf("baby_kid_group",labels);
    }
    public static bool AnimalPosition(MobilePanoMainPosition position)
    {
        var labels=MobilePanoFilterClassNames.Parse(position);
        return MobilePanoFilterGroups.AnyOf("animal_group",labels)&&MobilePanoFilterGroups.AnyOf("person_group",labels);
    }
    public static bool Result(IReadOnlyList<int> frames,int fps,IReadOnlyList<int> flags,
        float minimumDuration,float highFraction,float minimumFraction)
    {
        int sum=0;foreach(int f in flags)sum=unchecked(sum+f);
        double fraction=flags.Count>0?(float)sum/flags.Count:0;
        float duration=MobilePanoFilterPositiveDuration.Calculate(frames,fps,flags);
        return minimumFraction-fraction<=0.000001
            &&(fraction-highFraction>0.000001||(double)(duration-minimumDuration)>0.000001);
    }
}
