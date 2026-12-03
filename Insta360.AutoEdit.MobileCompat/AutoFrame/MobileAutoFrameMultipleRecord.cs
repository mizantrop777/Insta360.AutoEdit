namespace Insta360.AutoEdit.MobileCompat.AutoFrame;
/// <summary>Current Android MultipleRecord.getStatePoint selection rule. The caller
/// evaluates the main track and last subrecord separately; no rotation multiplication here.</summary>
public static class MobileAutoFrameMultipleRecord
{
    public static MobileSmartTrackBaseStatePoint? Select(MobileSmartTrackBaseStatePoint? main,MobileSmartTrackBaseStatePoint? lastSubrecord)
    {
        if(main is { } primary && (lastSubrecord is not { } sub || Math.Abs(primary.TimeMilliseconds-sub.TimeMilliseconds)>10))return primary;
        return lastSubrecord;
    }
}
