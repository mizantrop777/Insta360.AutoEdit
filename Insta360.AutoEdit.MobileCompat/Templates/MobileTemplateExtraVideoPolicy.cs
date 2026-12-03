namespace Insta360.AutoEdit.MobileCompat.Templates;
/// <summary>TemplateApiExtension.setTemplate, verified against original2.34.7 SMALI.
/// Flags say whether to call the setter, including with null to remove an old insert.</summary>
public readonly record struct MobileTemplateExtraVideoPolicy(bool SetStartVideo,bool SetEndVideo)
{
    public static MobileTemplateExtraVideoPolicy Resolve(long? previousTemplateId,long nextTemplateId,
        MobileTemplateExtraVideoPolicy previous,bool checkExistingInserts,
        bool templateHasStart,bool templateHasEnd,bool projectHasStart,bool projectHasEnd)
    {
        var flags=previousTemplateId==nextTemplateId?previous:new(true,true);
        if(checkExistingInserts)return new(flags.SetStartVideo&&templateHasStart&&projectHasStart,
            flags.SetEndVideo&&templateHasEnd&&projectHasEnd);
        return flags;
    }
}
