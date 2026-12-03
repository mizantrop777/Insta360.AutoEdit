namespace Insta360.AutoEdit.FrontendRuntime;

/// <summary>Individual predicates in original ProcessAPEI0x36582bc. This is
/// not the complete association/priority/deduplication pipeline.</summary>
public static class MobilePanoApeiAssociationRules
{
    // Original float values are compared with double literals and epsilon.
    public static bool HasEnoughOverlap(MobilePanoApeiViewOverlapResult overlap) =>
        (overlap.Seconds > 2.5 || Math.Abs((double)overlap.Seconds - 2.5) < .000001 ||
         overlap.Coverage > .8 || Math.Abs((double)overlap.Coverage - .8) < .000001) &&
        overlap.Similarity > .6;

    /// <summary>The Forward candidate in round3 requires key7 to be near1
    /// in at least half of the entire APEI frame interval. OnChest does not
    /// bypass this particular predicate.</summary>
    public static bool CanAssociateForward(MobilePanoFilterShot apei,MobilePanoFilterShot forward)
    {
        var input=apei.Proposal.Positions;var source=forward.Proposal.Positions;
        if(input.Count==0)return false;
        if(source.Count==0)throw new InvalidDataException("Forward association requires a dense covering track.");
        int first=input[0].FrameIndex,last=input[^1].FrameIndex,ones=0;
        for(int frame=first;frame<=last;frame++)
        {
            int index=unchecked(frame-source[0].FrameIndex);
            if(index<0||index>=source.Count||source[index].FrameIndex!=frame)
                throw new InvalidDataException("Forward association requires a dense covering track.");
            if(source[index].Weights.TryGetValue(7,out float value)&&Math.Abs((double)(value-1f))<.000001)ones++;
        }
        return (float)ones/unchecked(last-first+1)>=.5 && HasEnoughOverlap(MobilePanoApeiViewOverlap.Compare(apei,forward));
    }

    /// <summary>Hero round reads native position+130 (Forward in our model),
    /// not Usable or SourceFlag. Its window is the entire APEI interval.</summary>
    public static bool CanAssociateHero(MobilePanoFilterShot apei, MobilePanoFilterShot hero, bool onChest)
    {
        if (onChest || apei.Proposal.Positions.Count == 0) return false;
        int first = apei.Proposal.Positions[0].FrameIndex;
        int last = apei.Proposal.Positions[^1].FrameIndex;
        int flagged = 0;
        var positions = hero.Proposal.Positions;
        if (positions.Count == 0) throw new InvalidDataException("Hero association requires a dense covering track.");
        for (int frame = first; frame <= last; frame++)
        {
            int index = unchecked(frame - positions[0].FrameIndex);
            if (index < 0 || index >= positions.Count || positions[index].FrameIndex != frame)
                throw new InvalidDataException("Hero association requires a dense covering track.");
            if (positions[index].Forward) flagged++;
        }
        return (float)flagged / unchecked(last - first + 1) >= .6 &&
            MobilePanoApeiViewOverlap.Compare(apei, hero).Similarity > .6;
    }
}
