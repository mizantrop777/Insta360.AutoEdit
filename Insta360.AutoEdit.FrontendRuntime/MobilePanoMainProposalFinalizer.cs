namespace Insta360.AutoEdit.FrontendRuntime;
public sealed record MobilePanoMainProposalResult(int Id,int TrackerId,bool SaveFlag,bool RunEndFlag,
    string StopReason,IReadOnlyList<int> PathProposalIds,IReadOnlyList<MobilePanoMainPosition> Positions)
{
    public bool OnChest { get; init; }
    // Unidentified native integer vector at ProposalResult+96. Preserve it
    // through merges without assigning a guessed meaning.
    public IReadOnlyList<int> UnknownIntegers96 { get; init; }=Array.Empty<int>();
}

/// <summary>Original ProposalPano::GetFinalResult: mutates the temporary source
/// positions to normalized coordinates, then strips score annotations only in
/// the copied output. The first native integer argument is unused in2.34.7.</summary>
public static class MobilePanoMainProposalFinalizer
{
    private static readonly string[] Reasons=["SUCCEED","REPLACE","END_TRACK","NEAR_CFO","END_VID","TOO_SMALL","TOO_LARGE","LOW_WEIGHT","NONE","UNMATCH"];
    public static MobilePanoMainProposalResult GetFinalResult(MobilePanoMainProposal source,int nativeArgument1,int sourceWidth,int sourceHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceWidth);ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);
        _=nativeArgument1;
        if (source.FirstLastFlag && source.Positions.Count>0) source.RemoveFirstPosition();
        float width=sourceWidth,height=sourceHeight;
        source.TransformPositions(p=>p with {Box=new(p.Box.X/width,p.Box.Y/height,p.Box.Width/width,p.Box.Height/height)});
        var output=source.Positions.Select(p=>p with {DisplayName=ClassNames(p.DisplayName)}).ToArray();
        string reason=(uint)source.StopStatus<(uint)Reasons.Length ? Reasons[source.StopStatus]:"NONE";
        return new(source.Id,source.TrackerId,source.SaveFlag,source.RunEndFlag,reason,
            Array.AsReadOnly(source.PathProposalIds.ToArray()),Array.AsReadOnly(output));
    }
    private static string ClassNames(string text)
    {
        int start=0;string names="";
        for (int i=0;i<text.Length;i++)
        {
            if (text[i]=='(')
            {
                string name=text[start..i];
                // The native check is substring search in the accumulated text,
                // not a set of full tokens (Personality can suppress Person).
                if (name.Length>0 && !names.Contains(name,StringComparison.Ordinal)) names+=name+",";
            }
            if (text[i]==',') start=i+1;
        }
        return names.Length==0 ? text:names.TrimEnd(',');
    }
}
