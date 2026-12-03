namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiPrimaryMapResult(IReadOnlyDictionary<int,MobileApeiSmoothView[]> FrameViews,
    int[] Assignments,int[] SelectedTrackIds,MobileApeiTrajectorySection[] UnfilteredMissingSections);

/// <summary>Primary (branch0) MergeFrameToDets connection/map stage.
/// Remaining-section angular filtering is a separate downstream stage.</summary>
public static class MobileApeiViewGraphPrimaryMap
{
    public static MobileApeiPrimaryMapResult Build(IReadOnlyList<int> frameIds,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        IReadOnlyList<MobileApeiTrajectorySection> sections,int minimumContinuousSamples,
        int asteroidFragmentThreshold,int asteroidLimit,int maximumSpan,int finalFrameId,
        IReadOnlyCollection<int>? previouslySelected=null)
    {
        ArgumentNullException.ThrowIfNull(frameIds);ArgumentNullException.ThrowIfNull(tracks);ArgumentNullException.ThrowIfNull(sections);
        int count=frameIds.Count;
        if(count==0 || frameIds[0]!=0 || frameIds[^1]>finalFrameId)
            throw new NotSupportedException("Primary map requires samples starting at zero and not beyond the final video frame.");
        if(tracks.Values.Any(v=>v.Count<count))throw new NotSupportedException("Primary graph track vectors must cover sample positions.");
        var flags=tracks.ToDictionary(p=>p.Key,p=>(IReadOnlyList<bool>)p.Value.Select(v=>v.IsAsteroid).ToArray());
        var connected=MobileApeiViewGraphSectionConnections.ConnectForMergeFrameToDets(sections,count,flags,
            minimumContinuousSamples,asteroidFragmentThreshold,asteroidLimit,maximumSpan);
        var map=new Dictionary<int,int>();
        for(int i=0;i<count;i++)foreach(var link in connected.Connections)
            if(i>=link.First && i<link.Last)map[frameIds[i]]=link.TrackId;
        if(map.Count==0)throw new ArgumentException("MergeFrameToDets requires a nonempty selected section map.",nameof(sections));
        int first=0;while(!map.ContainsKey(frameIds[first]))first++;
        int firstTrack=map[frameIds[first]];for(int i=0;i<first;i++)map[frameIds[i]]=firstTrack;
        if(!map.ContainsKey(finalFrameId))map[finalFrameId]=map.OrderBy(p=>p.Key).Last().Value;
        var free=frameIds.Select(id=>map.ContainsKey(id)?0:1).ToArray();
        foreach(var gap in MobileApeiViewGraphOccupancy.FindContinuousPositions(free,0,count,1))
        {
            // With a final video key beyond the last sample, the terminal interval has the
            // same selected track at both ends. Native fills it before materializing assignments.
            if(gap.End==count){Accept(map[finalFrameId],gap.Start,gap.End);continue;}
            int left=map[frameIds[gap.Start-1]],right=map[frameIds[gap.End]];
            bool leftAsteroid=tracks[left][gap.Start-1].IsAsteroid,rightAsteroid=tracks[right][gap.End].IsAsteroid;
            for(int i=gap.Start;i<gap.End;i++){leftAsteroid|=tracks[left][i].IsAsteroid;rightAsteroid|=tracks[right][i].IsAsteroid;}
            if(rightAsteroid && !leftAsteroid){Accept(left,gap.Start,gap.End);continue;}
            if(leftAsteroid && !rightAsteroid){Accept(right,gap.Start,gap.End);continue;}
            var wins=new double[gap.End-gap.Start];
            for(int i=gap.Start;i<gap.End;i++)
                if(tracks[left][i].Score*tracks[left][i].ViewScore>tracks[right][i].Score*tracks[right][i].ViewScore)wins[i-gap.Start]=1;
            var filtered=MobileApeiSectionSignals.UniformFilter(wins,3);int prefix=0;
            while(prefix<filtered.Length && filtered[prefix]>=1)prefix++;
            Accept(left,gap.Start,gap.Start+prefix);Accept(right,gap.Start+prefix,gap.End);
        }
        var selected=previouslySelected?.ToHashSet()??new HashSet<int>();var views=new Dictionary<int,MobileApeiSmoothView[]>();
        foreach(var pair in map.OrderBy(p=>p.Key))
        {
            selected.Add(pair.Value);
            var copies=tracks[pair.Value].Where(v=>v.FrameIndex==pair.Key).Select(Clone).ToArray();
            // Native emits an empty frame vector when no trajectory view has this key (e.g. final video frame after the last sample).
            if(copies.Length>0)copies[0]=copies[0] with {DetectionIndex=pair.Value};views.Add(pair.Key,copies);
        }
        return new(views,frameIds.Select(id=>map[id]).ToArray(),selected.Order().ToArray(),connected.Missing);
        void Accept(int id,int begin,int end){for(int i=begin;i<end;i++)map[frameIds[i]]=id;}
    }
    private static MobileApeiSmoothView Clone(MobileApeiSmoothView view)=>view with
        {Sfovs=(double[])view.Sfovs.Clone(),AttributeIndices=(int[])view.AttributeIndices.Clone()};
}
