namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current ConnectMissFrameT0bak for a graph prepared by MergeFrameToDets.
/// Both endpoint samples must already be present and track vectors must cover graph positions.</summary>
public static class MobileApeiViewGraphMissingFrames
{
    public static IReadOnlyDictionary<int,int> ConnectPreparedGraph(
        IReadOnlyList<int> frameIds,IReadOnlyList<int> assignments,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> referenceFrames,
        IReadOnlyDictionary<int,IReadOnlyList<MobileApeiSmoothView>> tracks,
        IReadOnlyList<int> trackIds,IReadOnlyDictionary<int,IReadOnlyList<double>> scores,
        IReadOnlyDictionary<int,int> frameTracks,int minimumSamples,int angularThreshold)
    {
        ArgumentNullException.ThrowIfNull(frameIds);ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(referenceFrames);ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(trackIds);ArgumentNullException.ThrowIfNull(scores);ArgumentNullException.ThrowIfNull(frameTracks);
        int count=frameIds.Count;
        if(count==0)return frameTracks.ToDictionary(p=>p.Key,p=>p.Value);
        if(!frameTracks.ContainsKey(frameIds[0]) || !frameTracks.ContainsKey(frameIds[^1]))
            throw new ArgumentException("MergeFrameToDets must prepare both endpoint samples before connecting gaps.",nameof(frameTracks));
        if(assignments.Count<count || tracks.Values.Any(v=>v.Count<count))
            throw new NotSupportedException("Prepared graph requires complete track vectors at graph sample positions.");
        var output=frameTracks.ToDictionary(p=>p.Key,p=>p.Value);
        var reference=frameIds.Select(id=>MobileApeiViewGraphRotation.FromView(referenceFrames[id][0].Sfovs)).ToArray();
        var rotations=tracks.ToDictionary(p=>p.Key,p=>p.Value.Take(count).Select(v=>MobileApeiViewGraphRotation.FromView(v.Sfovs)).ToArray());
        var initial=Missing();
        foreach(var range in initial)
        {
            if(range.End-range.Start<minimumSamples)continue;
            int left=output[frameIds[range.Start-1]],right=output[frameIds[range.End]];
            bool rejectLeft=tracks[left][range.Start-1].IsAsteroid || AnyAsteroid(left,range)
                || CloseCount(left,range)>minimumSamples;
            // Original first pass checks the left boundary flag, but not the right boundary flag.
            bool rejectRight=AnyAsteroid(right,range) || CloseCount(right,range)>minimumSamples;
            if(rejectLeft && rejectRight)
                output=MobileApeiViewGraphAlternateTracks.FindBest(frameIds,assignments,referenceFrames,tracks,trackIds,scores,
                    range.Start,range.End,minimumSamples,angularThreshold,output).FrameTracks.ToDictionary(p=>p.Key,p=>p.Value);
            // This second pass runs inside each eligible original gap and visits all remaining gaps,
            // including short gaps. It is not an independent global pass after the outer loop.
            foreach(var gap in Missing())
            {
                left=output[frameIds[gap.Start-1]];right=output[frameIds[gap.End]];
                bool leftAsteroid=tracks[left][gap.Start-1].IsAsteroid || AnyAsteroid(left,gap);
                bool rightAsteroid=tracks[right][gap.End].IsAsteroid || AnyAsteroid(right,gap);
                int leftClose=CloseCount(left,gap),rightClose=CloseCount(right,gap);
                if(rightAsteroid && !leftAsteroid){Accept(left,gap.Start,gap.End);continue;}
                if(leftAsteroid && !rightAsteroid){Accept(right,gap.Start,gap.End);continue;}
                if(leftClose>=2 || rightClose>=2)
                {
                    if(leftAsteroid && rightAsteroid)
                        for(int i=gap.Start;i<gap.End;i++)output[frameIds[i]]=assignments[i];
                    else Accept(leftClose<rightClose?left:right,gap.Start,gap.End);
                    continue;
                }
                var wins=new double[gap.End-gap.Start];
                for(int i=gap.Start;i<gap.End;i++)
                    if(tracks[left][i].Score*tracks[left][i].ViewScore>tracks[right][i].Score*tracks[right][i].ViewScore)wins[i-gap.Start]=1;
                var filtered=MobileApeiSectionSignals.UniformFilter(wins,3);int prefix=0;
                while(prefix<filtered.Length && filtered[prefix]>=1.0)prefix++;
                Accept(left,gap.Start,gap.Start+prefix);Accept(right,gap.Start+prefix,gap.End);
            }
        }
        return output;
        MobileApeiSampleRange[] Missing()
        {
            var mask=frameIds.Select(id=>output.ContainsKey(id)?0:1).ToArray();
            return MobileApeiViewGraphOccupancy.FindContinuousPositions(mask,0,count,1);
        }
        bool AnyAsteroid(int id,MobileApeiSampleRange range)
        {
            for(int i=range.Start;i<range.End;i++)if(tracks[id][i].IsAsteroid)return true;
            return false;
        }
        int CloseCount(int id,MobileApeiSampleRange range)
        {
            int result=0;
            for(int i=range.Start;i<range.End;i++)
                if(MobileApeiViewGraphRotation.RelativeAngle(rotations[id][i],reference[i])*180.0/Math.PI<angularThreshold)result++;
            return result;
        }
        void Accept(int id,int first,int last){for(int i=first;i<last;i++)output[frameIds[i]]=id;}
    }
}
