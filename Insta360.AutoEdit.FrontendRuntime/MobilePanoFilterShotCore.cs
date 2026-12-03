using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
internal readonly record struct MobilePanoNativeApeiFlags(bool IsCompose,bool IsApeiShot,bool IsAsteroid,bool IsLowScore);
public sealed record MobilePanoFilterShot(int Id,MobilePanoMainProposal Proposal,string Activity,string Category,int Priority,float Duration)
{
    internal MobilePanoNativeApeiFlags? NativeApeiFlags {get;init;}
    public int Priority {get;set;}=Priority;
    public bool Picked {get;private set;}
    public int FineShotId {get;init;}=-1;
    public string TransitionName {get;init;}=string.Empty;
    public string AssociatedCategory {get;set;}=string.Empty;
    public bool IsStatic {get;set;}
    public bool IsEdited {get;init;}
    public int ShotType {get;init;}
    public IReadOnlyList<int> MergedFilterIds {get;init;}=Array.Empty<int>();
    public IReadOnlyList<int> TargetToTargetIndices {get;init;}=Array.Empty<int>();
    public void Pick(){Picked=true;Priority=5;}
    public void UnPick(){Picked=false;Priority=0;}
}
public sealed record MobilePanoFilterShotCoreResult(IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Primary,
    IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Secondary)
{
    // Transient native container context from construction, not a project DTO.
    // An older serialized core does not prove its erased-key/bucket history.
    internal int? NativeNextShotId {get;init;}
    internal MobilePanoNativeCategoryMapOrder? NativePrimaryOrder {get;init;}
    internal MobilePanoNativeCategoryMapOrder? NativeSecondaryOrder {get;init;}
}
/// <summary>Actual Proposal2Shot category construction BEFORE ProcessAPEI.
/// Four-second recording-edge gates, special-ID exemptions, original exclusive
/// CopyByFrameId, category-local SameProposalPano and global shot ID ordering.</summary>
public static class MobilePanoFilterShotCore
{
    public static IReadOnlyList<string> CategoryOrder {get;}=Array.AsReadOnly(new[]{"hero","forward_orient","main_role_and_partners","baby_kid","baby_kid_interaction","animal","animal_interaction","doing_highlight","special_building","landscape","cutted_forward","other","scene","apei_focus","apei_landscape"});
    public static float Duration(MobilePanoMainProposal p)=>p.Positions.Count==0?0:(float)unchecked(p.Positions[^1].FrameIndex-p.Positions[0].FrameIndex+1)/p.FramesPerSecond;
    private static bool Same(MobilePanoMainProposal a,MobilePanoMainProposal b)=>a.VideoName==b.VideoName&&
        (a.Positions.Count==0&&b.Positions.Count==0||a.Positions.Count>0&&b.Positions.Count>0&&a.Id==b.Id&&a.Positions[0].FrameIndex==b.Positions[0].FrameIndex&&a.Positions[^1].FrameIndex==b.Positions[^1].FrameIndex);
    private static MobilePanoMainProposal? Prepare(MobilePanoFilterProposalInfo info,int fps,int totalFrames)
    {
        var p=MobilePanoFilterOutputProposal.Create(info).Proposal;if(p.Positions.Count==0)return null;
        if(p.Id is -6 or -5 or -3)return p;
        int first=p.Positions[0].FrameIndex,last=p.Positions[^1].FrameIndex,low=unchecked(4*fps),high=unchecked(totalFrames-low);
        if(last<=low||first>=high)return null;
        if(first<low||last>high)
        {
            int end=first>=low?high:Math.Min(last,high),start=Math.Max(first,low);
            int beginIndex=0;
            for(int i=0;i<p.Positions.Count;i++)if(p.Positions[i].FrameIndex>=start){beginIndex=i;break;}
            int endIndex=-1;
            if(end>start)for(int i=beginIndex;i<p.Positions.Count;i++)if(p.Positions[i].FrameIndex>=end){endIndex=i;break;}
            // Original Copy returns349 on an empty selection, retaining its copy.
            if(endIndex<0||endIndex>beginIndex)p=MobilePanoProposalSegmentation.CopyRange(p,beginIndex,endIndex);
        }
        return Duration(p)>=2f?p:null;
    }
    public static MobilePanoFilterShotCoreResult Build(IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> primary,
        IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> secondary,string activity,int fps,int totalFrames,CancellationToken cancellationToken=default)
    {
        int next=0;
        Dictionary<string,IReadOnlyList<MobilePanoFilterShot>> Convert(IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterProposalInfo>> source)
        {
            var output=new Dictionary<string,IReadOnlyList<MobilePanoFilterShot>>(StringComparer.Ordinal);
            foreach(string category in CategoryOrder)
            {
                cancellationToken.ThrowIfCancellationRequested();if(!source.TryGetValue(category,out var values))continue;
                var shots=new List<MobilePanoFilterShot>();
                foreach(var info in MobilePanoFilterShotMapSort.Sort(category,values))
                {
                    // Native secondary construction compares ORIGINAL proposals against
                    // the same primary category before preparing output/range copies.
                    if(ReferenceEquals(source,secondary) && primary.TryGetValue(category,out var retained) &&
                        retained.Any(v=>Same(v.Proposal,info.Proposal)))continue;
                    var p=Prepare(info,fps,totalFrames);if(p is null||shots.Any(s=>Same(s.Proposal,p)))continue;
                    shots.Add(new(next++,p,activity,category,0,Duration(p)));
                }
                output[category]=shots.AsReadOnly();
            }
            return output;
        }
        var main=Convert(primary);var other=Convert(secondary);
        var primaryOrder=new MobilePanoNativeCategoryMapOrder();foreach(string key in main.Keys)primaryOrder.Insert(key);
        var secondaryOrder=new MobilePanoNativeCategoryMapOrder();foreach(string key in other.Keys)secondaryOrder.Insert(key);
        if(main.Remove("cutted_forward",out var cutted))
        {
            primaryOrder.Remove("cutted_forward");other["cutted_forward"]=cutted;secondaryOrder.Insert("cutted_forward");
        }
        return new(new ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>>(main),new ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>>(other))
            {NativePrimaryOrder=primaryOrder,NativeSecondaryOrder=secondaryOrder,NativeNextShotId=next};
    }
}
