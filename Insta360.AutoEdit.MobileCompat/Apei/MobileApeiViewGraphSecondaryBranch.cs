namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiSecondaryBranchResult(IReadOnlyDictionary<int,MobileApeiSmoothView[]> FrameViews,
    int[] Assignments,int[] SelectedTrackIds,MobileApeiTrajectorySection[] MissingSections,
    MobileApeiTrajectoryLink[] PreparedConnections);

/// <summary>Current prepared secondary (-1) MergeFrameToDets branch.
/// The primary assignment/reference context is retained while the secondary output can have gaps.</summary>
public static class MobileApeiViewGraphSecondaryBranch
{
    public static MobileApeiSecondaryBranchResult Build(IReadOnlyList<int> frameIds,IReadOnlyList<int> assignments,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> referenceFrames,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,IReadOnlyList<int> trackIds,
        IReadOnlyDictionary<int,IReadOnlyList<double>> scores,IReadOnlyList<MobileApeiTrajectorySection> sections,
        int minimumContinuousSamples,int asteroidFragmentThreshold,int asteroidLimit,int maximumSpan,
        int finalFrameId,int shortSectionSamples,int angularThreshold,bool connectMissingFrames,
        IReadOnlyCollection<int>? previouslySelected=null,IReadOnlyList<MobileApeiTrajectorySection>? previouslyMissing=null)
    {
        ArgumentNullException.ThrowIfNull(frameIds);ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(referenceFrames);ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(trackIds);ArgumentNullException.ThrowIfNull(scores);ArgumentNullException.ThrowIfNull(sections);
        int count=frameIds.Count;
        if(count<2 || frameIds[0]!=0 || frameIds[^1]>finalFrameId || assignments.Count<count || tracks.Values.Any(v=>v.Count<count))
            throw new NotSupportedException("Secondary map requires the prepared primary context and complete graph positions.");
        var flags=tracks.ToDictionary(p=>p.Key,p=>(IReadOnlyList<bool>)p.Value.Select(v=>v.IsAsteroid).ToArray());
        var connected=MobileApeiViewGraphSectionConnections.ConnectForMergeFrameToDets(sections,count,flags,
            minimumContinuousSamples,asteroidFragmentThreshold,asteroidLimit,maximumSpan);
        var prepared=MobileApeiViewGraphSecondaryConnections.Filter(connected.Connections,frameIds,tracks,
            referenceFrames,scores,shortSectionSamples,angularThreshold).Connections;
        var map=new Dictionary<int,int>();
        for(int i=0;i<count;i++)foreach(var link in prepared)if(i>=link.First && i<link.Last)map[frameIds[i]]=link.TrackId;
        if(map.Count==0)throw new ArgumentException("Secondary connection map must be nonempty.",nameof(sections));
        int first=0,last=count-1;while(!map.ContainsKey(frameIds[first]))first++;while(!map.ContainsKey(frameIds[last]))last--;
        int edgeDistance=unchecked((frameIds[1]-frameIds[0])*shortSectionSamples);
        if(frameIds[first]<=edgeDistance)Accept(map[frameIds[first]],0,first);
        else
        {
            var found=MobileApeiViewGraphAlternateTracks.FindBest(frameIds,assignments,referenceFrames,tracks,trackIds,scores,
                0,first,shortSectionSamples,angularThreshold,map);
            map=found.FrameTracks.ToDictionary(p=>p.Key,p=>p.Value);
            Accept(map[frameIds[found.First]],0,found.First);
        }
        if(finalFrameId-frameIds[last]<=edgeDistance)Accept(map[frameIds[last]],last+1,count);
        else
        {
            // Native includes the original last selected sample in this search.
            var found=MobileApeiViewGraphAlternateTracks.FindBest(frameIds,assignments,referenceFrames,tracks,trackIds,scores,
                last,count,shortSectionSamples,angularThreshold,map);
            map=found.FrameTracks.ToDictionary(p=>p.Key,p=>p.Value);
            if(found.Last!=count)
            {
                if(found.Last<=0)throw new NotSupportedException("Original secondary suffix has no predecessor sample.");
                Accept(map[frameIds[found.Last-1]],found.Last,count);
            }
        }
        if(!map.ContainsKey(finalFrameId))map[finalFrameId]=map.OrderBy(p=>p.Key).Last().Value;
        if(connectMissingFrames)
            map=MobileApeiViewGraphMissingFrames.ConnectPreparedGraph(frameIds,assignments,referenceFrames,tracks,trackIds,scores,
                map,shortSectionSamples,angularThreshold).ToDictionary(p=>p.Key,p=>p.Value);
        var selected=previouslySelected?.ToHashSet()??new HashSet<int>();var views=new Dictionary<int,MobileApeiSmoothView[]>();
        foreach(var pair in map.OrderBy(p=>p.Key))
        {
            selected.Add(pair.Value);
            var copies=tracks[pair.Value].Where(v=>v.FrameIndex==pair.Key).Select(v=>v with
                {Sfovs=(double[])v.Sfovs.Clone(),AttributeIndices=(int[])v.AttributeIndices.Clone()}).ToArray();
            // The original retains a terminal frame entry even when no sampled view matches it.
            if(copies.Length>0)copies[0]=copies[0] with {DetectionIndex=pair.Value};views.Add(pair.Key,copies);
        }
        // Unlike branch0, native -1 neither replaces the primary assignment vector nor emits residual candidates.
        return new(views,assignments.ToArray(),selected.Order().ToArray(),previouslyMissing?.ToArray()??[],prepared);
        void Accept(int id,int begin,int end){for(int i=begin;i<end;i++)map[frameIds[i]]=id;}
    }
}
