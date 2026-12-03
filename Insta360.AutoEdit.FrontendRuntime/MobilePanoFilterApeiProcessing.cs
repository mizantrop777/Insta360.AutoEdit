using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Original FilterRes::ProcessAPEI0x36582bc. Consumes extracted
/// segments and fresh native category-container context, not image inference.
/// The caller's raw-shot registry retains the same mutable shared shots.</summary>
public static class MobilePanoFilterApeiProcessing
{
    public static MobilePanoFilterShotCoreResult Process(MobilePanoFilterShotCoreResult core,
        MobilePanoApeiSegmentExtractionResult segments,bool onChest)
    {
        ArgumentNullException.ThrowIfNull(core);ArgumentNullException.ThrowIfNull(segments);
        var initialized=MobilePanoFilterApeiInitialization.WithoutSegments(core);
        if(segments.Landscape.Count==0&&segments.Focus.Count==0)return initialized;
        var primaryOrder=initialized.NativePrimaryOrder??throw new InvalidDataException("Nonempty APEI requires native category-container history.");
        var secondaryOrder=initialized.NativeSecondaryOrder??throw new InvalidDataException("Nonempty APEI requires native category-container history.");
        var primary=initialized.Primary.ToDictionary(v=>v.Key,v=>v.Value.ToList(),StringComparer.Ordinal);
        var secondary=initialized.Secondary.ToDictionary(v=>v.Key,v=>v.Value.ToList(),StringComparer.Ordinal);
        List<MobilePanoFilterShot> Category(string category)=>primary.TryGetValue(category,out var shots)?shots:[];
        var hero=onChest?new List<MobilePanoFilterShot>():Category("hero").ToList();
        var doing=new List<MobilePanoFilterShot>();var landscape=new List<MobilePanoFilterShot>();
        var other=new List<MobilePanoFilterShot>();var rest=new List<MobilePanoFilterShot>();
        foreach(string category in primaryOrder.Snapshot())
        {
            var shots=Category(category);
            switch(category)
            {
                case "hero":case "scene":break;
                case "landscape":landscape.AddRange(shots);break;
                case "doing_highlight":doing.AddRange(shots);break;
                case "other":other.AddRange(shots);break;
                default:rest.AddRange(shots);break;
            }
        }
        var allApei=segments.Focus.Concat(segments.Landscape).Select(v=>v.Shot).ToArray();
        var allOrdinary=hero.Concat(doing).Concat(landscape).Concat(other).Concat(rest).ToArray();
        var statuses=MobilePanoApeiViewOverlap.BuildStatusMap(allApei,allOrdinary);
        MobilePanoApeiViewOverlapResult Status(MobilePanoFilterShot left,MobilePanoFilterShot right)=>
            statuses.TryGetValue(left.Id,out var row)&&row.TryGetValue(right.Id,out var value)?value:default;
        var marks=new Dictionary<string,HashSet<int>>(StringComparer.Ordinal);var markOrder=new MobilePanoNativeCategoryMapOrder();
        void Mark(MobilePanoFilterShot shot)
        {
            if(!marks.TryGetValue(shot.Category,out var ids)){marks[shot.Category]=ids=[];markOrder.Insert(shot.Category);}ids.Add(shot.Id);
        }
        void AppendRanked(string category,IReadOnlyList<MobilePanoFilterShot> shots)
        {
            var ranked=MobilePanoApeiRanking.SplitTopThree(shots);primary[category].AddRange(ranked.Primary);secondary[category].AddRange(ranked.Secondary);
        }
        var unmatchedLandscape=new List<MobilePanoFilterShot>();
        foreach(var envelope in segments.Landscape)
        {
            var apei=envelope.Shot;apei.AssociatedCategory="landscape";bool matched=false;
            foreach(var ordinary in landscape.OrderBy(v=>v.Id))
                if(MobilePanoApeiAssociationRules.HasEnoughOverlap(Status(apei,ordinary))){Mark(ordinary);matched=true;}
            // Original first preserves all landscape-associated inputs in order;
            // only unmatched landscape inputs compete for the top-three slots.
            if(matched)primary["apei_landscape"].Add(apei);else unmatchedLandscape.Add(apei);
        }
        AppendRanked("apei_landscape",unmatchedLandscape);
        var remaining=new List<MobilePanoExtractedApeiShot>();
        foreach(var envelope in segments.Focus)
        {
            bool associated=false;
            foreach(var ordinary in doing.OrderBy(v=>v.Id))
                if(MobilePanoApeiAssociationRules.HasEnoughOverlap(Status(envelope.Shot,ordinary))){Mark(ordinary);associated=true;}
            if(associated){envelope.Shot.AssociatedCategory="doing_highlight";primary["apei_focus"].Add(envelope.Shot);}
            else remaining.Add(envelope);
        }
        var heroApei=new List<MobilePanoFilterShot>();var restApei=new List<MobilePanoExtractedApeiShot>();
        foreach(var envelope in remaining)
        {
            if(hero.Any(v=>MobilePanoApeiAssociationRules.CanAssociateHero(envelope.Shot,v,false)))
            {envelope.Shot.AssociatedCategory="hero";heroApei.Add(envelope.Shot);}
            else restApei.Add(envelope);
        }
        AppendRanked("apei_focus",heroApei);
        // insert_with_size(&rest, rest.begin(), landscape...) inserts at BEGIN.
        var restCandidates=landscape.Concat(rest).ToArray();var forwardApei=new List<MobilePanoFilterShot>();
        foreach(var envelope in restApei)
        {
            var apei=envelope.Shot;float best=0;MobilePanoFilterShot? selected=null;
            foreach(var ordinary in restCandidates)
            {
                if(ordinary.Category=="forward_orient"&&!MobilePanoApeiAssociationRules.CanAssociateForward(apei,ordinary))continue;
                var overlap=Status(apei,ordinary);
                if(!MobilePanoApeiAssociationRules.HasEnoughOverlap(overlap))continue;
                if(overlap.Similarity>best){best=overlap.Similarity;selected=ordinary;}
                if(!envelope.IsLowScore)Mark(ordinary);
            }
            if(selected is not null)apei.AssociatedCategory=selected.Category;
            if(selected?.Category=="forward_orient")forwardApei.Add(apei);else primary["apei_focus"].Add(apei);
        }
        AppendRanked("apei_focus",forwardApei);
        var lowScores=segments.Focus.ToDictionary(v=>v.Shot.Id,v=>v.IsLowScore);
        foreach(var apei in primary["apei_focus"])
        {
            if(lowScores[apei.Id])continue;
            foreach(var ordinary in restCandidates.Concat(other))
                if(MobilePanoApeiAssociationRules.HasEnoughOverlap(Status(apei,ordinary)))Mark(ordinary);
        }
        foreach(string category in markOrder.Snapshot())
        {
            // Native intentionally keeps the original Forward track in primary.
            if(category=="forward_orient")continue;
            if(!primary.TryGetValue(category,out var shots)){primary[category]=shots=[];primaryOrder.Insert(category);}
            var removed=shots.Where(v=>marks[category].Contains(v.Id)).ToArray();
            if(removed.Length>0)
            {
                if(!secondary.TryGetValue(category,out var reserve)){secondary[category]=reserve=[];secondaryOrder.Insert(category);}
                reserve.AddRange(removed);
            }
            primary[category]=shots.Where(v=>!marks[category].Contains(v.Id)).ToList();
        }
        IReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>> Freeze(Dictionary<string,List<MobilePanoFilterShot>> map,MobilePanoNativeCategoryMapOrder order)=>
            new ReadOnlyDictionary<string,IReadOnlyList<MobilePanoFilterShot>>(order.Snapshot().ToDictionary(k=>k,k=>(IReadOnlyList<MobilePanoFilterShot>)map[k].AsReadOnly(),StringComparer.Ordinal));
        return initialized with{Primary=Freeze(primary,primaryOrder),Secondary=Freeze(secondary,secondaryOrder)};
    }
}
