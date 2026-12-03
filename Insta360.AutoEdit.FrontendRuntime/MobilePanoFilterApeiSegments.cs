using System.Collections.ObjectModel;
namespace Insta360.AutoEdit.FrontendRuntime;
/// <summary>Inputs of original ExtractAPEISegments after SetAPEIResult. The two
/// flags are named from original Shot2Json0x369d578, not inferred from models.</summary>
public sealed record MobilePanoApeiSegmentInput(MobilePanoMainProposal Proposal,string Category,bool IsAsteroid,bool IsLowScore);
/// <summary>Native extraction envelope. Keeps APEI-only flags separate until
/// ProcessAPEI has established the final associated-category/source mapping.</summary>
public sealed record MobilePanoExtractedApeiShot(MobilePanoFilterShot Shot,bool IsCompose,bool IsApeiShot,bool IsAsteroid,bool IsLowScore);
public sealed record MobilePanoApeiSegmentExtractionResult(IReadOnlyList<MobilePanoExtractedApeiShot> Landscape,
    IReadOnlyList<MobilePanoExtractedApeiShot> Focus,IReadOnlyDictionary<int,MobilePanoMainProposal> RawProposals,
    IReadOnlyDictionary<int,MobilePanoExtractedApeiShot> RawShots,int NextShotId);
/// <summary>Original FilterController::ExtractAPEISegments0x47f9924 through
/// return. This consumes decoded context segments, not images or apei.pb bytes;
/// it does not substitute the nonempty-APEI route for captured useApei=false.</summary>
public static class MobilePanoFilterApeiSegments
{
    public static MobilePanoApeiSegmentExtractionResult Extract(IReadOnlyList<MobilePanoApeiSegmentInput> inputs,string activity,int firstShotId)
    {
        ArgumentNullException.ThrowIfNull(inputs);ArgumentNullException.ThrowIfNull(activity);
        var landscape=new List<MobilePanoExtractedApeiShot>();var focus=new List<MobilePanoExtractedApeiShot>();
        var proposals=new Dictionary<int,MobilePanoMainProposal>();var shots=new Dictionary<int,MobilePanoExtractedApeiShot>();int next=firstShotId;
        foreach(var input in inputs)
        {
            // Native low-score proposals are allowed only in the riding scene.
            if(input.IsLowScore&&activity!="riding")continue;
            proposals[input.Proposal.Id]=input.Proposal.Copy();
            var shot=new MobilePanoFilterShot(next,input.Proposal.Copy(),activity,input.Category,0,MobilePanoFilterShotCore.Duration(input.Proposal)){NativeApeiFlags=new(true,true,input.IsAsteroid,input.IsLowScore)};
            var extracted=new MobilePanoExtractedApeiShot(shot,true,true,input.IsAsteroid,input.IsLowScore);
            shots[next]=extracted;next=unchecked(next+1);
            (input.Category=="apei_landscape"?landscape:focus).Add(extracted);
        }
        return new(landscape.AsReadOnly(),focus.AsReadOnly(),new ReadOnlyDictionary<int,MobilePanoMainProposal>(proposals),
            new ReadOnlyDictionary<int,MobilePanoExtractedApeiShot>(shots),next);
    }
}
