namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobileAutoFrameSourcePools(IReadOnlyList<MobilePanoFilterShot> Primary,
    IReadOnlyList<MobilePanoFilterShot> PrimaryApei,IReadOnlyList<MobilePanoFilterShot> Secondary,IReadOnlyList<MobilePanoFilterShot> SecondaryApei);
/// <summary>Original Editor::PickSrcShots4af199c, ordinary and associated APEI pools.
/// On-chest raw sources must already have passed FilterRes normalization.
/// First cut consumes eligible raw category sources, not only ProjectShots.
/// Re-edit consumes picked primary sources and bypasses secondary sources.
/// Source priority promotion mutates original shared shots, outputs are copies.</summary>
public static class MobileAutoFrameSourceSelector
{
    public static MobileAutoFrameSourcePools WithoutApei(MobilePanoFilterShotCoreResult core,bool firstCut,bool onChest)
    {
        // OnChest remaps the two APEI output vectors by AssociatedCategory.
        // With empty APEI sources it does not alter these ordinary pools.
        if(core.Primary.Concat(core.Secondary).Any(p=>p.Key.Contains("apei",StringComparison.Ordinal)&&p.Value.Count>0))throw new InvalidDataException("Nonempty APEI source selection requires the associated APEI route.");
        return Select(core,firstCut,onChest);
    }
    public static MobileAutoFrameSourcePools Select(MobilePanoFilterShotCoreResult core,bool firstCut,bool onChest)
    {
        var primary=new List<MobilePanoFilterShot>();var secondary=new List<MobilePanoFilterShot>();
        var primaryApei=new List<MobilePanoFilterShot>();var secondaryApei=new List<MobilePanoFilterShot>();
        static MobilePanoFilterShot Copy(MobilePanoFilterShot shot)=>shot with{Proposal=shot.Proposal.Copy()};
        foreach(string category in MobilePanoFilterShotCore.CategoryOrder)
        {
            if(category=="scene"||!core.Primary.TryGetValue(category,out var shots))continue;
            if(!firstCut&&category=="cutted_forward"&&core.Primary.TryGetValue("forward_orient",out var forward)&&forward.Count>0&&!forward[0].Picked)continue;
            foreach(var shot in shots)
            {
                if(!shot.Picked&&(!firstCut||category is "forward_orient" or "other"))continue;
                if(firstCut&&shot.Priority<1)shot.Priority=1;
                (category.Contains("apei",StringComparison.Ordinal)?primaryApei:primary).Add(Copy(shot));
            }
        }
        if(firstCut)foreach(string category in MobilePanoFilterShotCore.CategoryOrder)
        {
            if(category=="scene"||!core.Secondary.TryGetValue(category,out var shots))continue;
            foreach(var shot in shots)
                if(shot.Picked||category is not ("main_role_and_partners" or "forward_orient" or "other"))(category.Contains("apei",StringComparison.Ordinal)?secondaryApei:secondary).Add(Copy(shot));
        }
        if(onChest)
        {
            primaryApei.RemoveAll(s=>s.AssociatedCategory!="forward_orient");
            secondaryApei.RemoveAll(s=>s.AssociatedCategory!="forward_orient");
        }
        return new(primary.AsReadOnly(),primaryApei.AsReadOnly(),secondary.AsReadOnly(),secondaryApei.AsReadOnly());
    }
}
