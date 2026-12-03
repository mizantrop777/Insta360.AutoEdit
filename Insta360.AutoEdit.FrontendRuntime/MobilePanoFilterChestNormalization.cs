using System.Collections.ObjectModel;
using Insta360.AutoEdit.MobileCompat.AutoFrame;
namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoFilterChestNormalizationResult(MobilePanoFilterShotCoreResult Core,
    IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Display,int Status);
/// <summary>Original FilterRes::ProcessHeroForwardOnChest0x3657550 after display
/// construction. Preserves map keys and shared shot/proposal identity. Does not
/// implement subsequent project selection or APEI/source remapping.</summary>
public static class MobilePanoFilterChestNormalization
{
    public static MobilePanoFilterChestNormalizationResult Apply(MobilePanoFilterShotCoreResult core,
        IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> display,bool onChest)
    {
        if(!onChest)return new(core,display,0);
        static IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Keep(
            IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> source,Func<string,bool> allowed)
            =>new ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>>(source.ToDictionary(p=>p.Key,
                p=>allowed(p.Key)?p.Value:(IReadOnlyList<MobilePanoFilterShot>)Array.Empty<MobilePanoFilterShot>(),StringComparer.Ordinal));
        var primary=Keep(core.Primary,k=>k is "scene" or "apei_focus" or "apei_landscape" or "forward_orient");
        var output=Keep(display,k=>k=="forward_orient");
        var secondary=Keep(core.Secondary,k=>k=="cutted_forward");
        var result=core with{Primary=primary,Secondary=secondary};
        // Original clears the maps before reporting absent required keys.
        if(!primary.TryGetValue("forward_orient",out var forward)||!secondary.TryGetValue("cutted_forward",out var cutted))return new(result,output,361);
        if(forward.Count>0)
        {
            static void Transform(MobilePanoMainProposal proposal)=>proposal.TransformPositions(position=>
            {
                var box=position.Box;
                var center=MobilePanoTargetGeometry.BoundingBoxCenter(box.X,box.Y,box.Width,box.Height,
                    proposal.SourceWidth,proposal.SourceHeight,false,.2f);
                float width=(float)box.Width,height=(float)box.Height;
                var shifted=new MobilePanoMainCropBox(center.X-width*.5f,center.Y-height*.5f,width,height);
                return position with{Box=MobilePanoMainObjectCrop.ResizeBox(shifted,.3f,false)};
            });
            Transform(forward[0].Proposal);
            foreach(var shot in cutted)Transform(shot.Proposal);
        }
        return new(result,output,0);
    }
}
