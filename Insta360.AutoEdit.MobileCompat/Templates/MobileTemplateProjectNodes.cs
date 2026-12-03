namespace Insta360.AutoEdit.MobileCompat.Templates;
/// <summary>TemplateApiExtension snapshots ALL existing nodes before parsing;
/// setCutscene subsequently addresses the NEW node list by absolute index.</summary>
public static class MobileTemplateProjectNodes
{
    public static IReadOnlyList<double> ParserDurations(IReadOnlyList<double> normal,double existingStartMilliseconds)
        =>existingStartMilliseconds>0?new[]{existingStartMilliseconds}.Concat(normal).ToArray():normal.ToArray();
    // -1 is the inserted start clip, followed by normal clips0..N-1.
    public static int NormalBoundaryIndex(int absoluteNodeIndex,bool hasAppliedStart)=>absoluteNodeIndex-(hasAppliedStart?1:0);
}
