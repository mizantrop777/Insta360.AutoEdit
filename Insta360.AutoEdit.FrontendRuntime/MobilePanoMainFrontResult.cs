namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>AutoPanoCutFrontAnalyze::GetResult before serialization: scale every
/// raw result (including global -5), group by id, convert and retain >=2s.</summary>
public static class MobilePanoMainFrontResult
{
    public static IReadOnlyDictionary<int,MobilePanoMainProposal> Assemble(IEnumerable<MobilePanoMainProposalResult> results,
        string videoName,int assetWidth,int assetHeight,int framesPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(assetWidth);ArgumentOutOfRangeException.ThrowIfNegativeOrZero(assetHeight);
        int width=assetWidth==assetHeight ? checked(assetWidth*2):assetWidth;
        var grouped=new Dictionary<int,MobilePanoMainProposalResult>();
        foreach(var raw in results)
        {
            var scaled=raw with {Positions=Array.AsReadOnly(raw.Positions.Select(p=>p with
                {Box=new(p.Box.X*width,p.Box.Y*assetHeight,p.Box.Width*width,p.Box.Height*assetHeight)}).ToArray())};
            grouped[raw.Id]=grouped.TryGetValue(raw.Id,out var prior) ? MobilePanoMainResultMerger.Merge(scaled,prior):scaled;
        }
        var output=new Dictionary<int,MobilePanoMainProposal>();
        foreach(var result in grouped.Values)
        {
            var proposal=MobilePanoMainResultConverter.ToProposal(result,videoName,width,assetHeight,framesPerSecond);
            if(MobilePanoMainResultConverter.Duration(proposal)<2f) continue;
            MobilePanoMainResultConverter.CompressHistogram(proposal,4);output.Add(proposal.Id,proposal);
        }
        return new System.Collections.ObjectModel.ReadOnlyDictionary<int,MobilePanoMainProposal>(output);
    }
}
