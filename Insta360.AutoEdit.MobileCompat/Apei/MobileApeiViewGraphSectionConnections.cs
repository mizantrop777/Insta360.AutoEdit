namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiTrajectoryLink(int TrackId,int First,int Last);
public sealed record MobileApeiSectionConnectionResult(MobileApeiTrajectoryLink[] Connections,
    MobileApeiTrajectorySection[] Missing);

/// <summary>MultiConnectTrajFromTrackSection45cbbc4 as called by MergeFrameToDets (literal final flag=false).
/// Uses sample positions in the graph's unique-frame vector, not source frame numbers or finalFrameId.</summary>
public static class MobileApeiViewGraphSectionConnections
{
    public static MobileApeiSectionConnectionResult ConnectForMergeFrameToDets(
        IReadOnlyList<MobileApeiTrajectorySection> sections,int frameCount,
        IReadOnlyDictionary<int,IReadOnlyList<bool>> asteroidFlags,int minimumContinuousSamples,
        int asteroidFragmentThreshold,int asteroidLimit,int maximumSpan)
    {
        ArgumentNullException.ThrowIfNull(sections);ArgumentNullException.ThrowIfNull(asteroidFlags);
        // Native one-section fast path bypasses occupancy, asteroid and span checks.
        if(sections.Count==1)return new([new(sections[0].TrackId,sections[0].First,sections[0].Last)],[]);
        if(frameCount<0)throw new ArgumentOutOfRangeException(nameof(frameCount));
        var order=sections.Select(s=>s.TrackId).Distinct().ToArray();
        var ranges=order.ToDictionary(id=>id,_=>new List<MobileApeiSampleRange>());
        var free=Enumerable.Repeat(1,frameCount).ToArray();
        var assigned=new int[frameCount]; // Original initial sentinel is0, not-1.
        var missing=new List<MobileApeiTrajectorySection>();int asteroidCount=0;
        for(int index=0;index<sections.Count;index++)
        {
            var section=sections[index];int id=section.TrackId,first=section.First,last=section.Last;
            if(first<0 || last<first || last>frameCount)throw new ArgumentOutOfRangeException(nameof(sections));
            int left=first;
            if(left<frameCount)
                while(assigned[left]==id){if(left--<=0){left=-1;break;}}
            int right=left;
            if(last<frameCount)
            {
                right=last-1;int cursor=last;
                do{right++;if(assigned[cursor]!=id)break;cursor++;}while(cursor<frameCount);
            }
            if(right-left>maximumSpan)continue;
            bool asteroid=false;var flags=asteroidFlags[id];
            for(int i=first;i<last;i++)if(flags[i]){asteroid=true;break;}
            if(asteroid && asteroidCount>=asteroidLimit)continue;
            int length=last-first,available=0;for(int i=first;i<last;i++)available+=free[i];
            if(index==0 && length<maximumSpan || available==length)
            {
                Accept(first,last);continue;
            }
            if(available==0){missing.Add(section);continue;}
            var freeRanges=MobileApeiViewGraphOccupancy.FindContinuousPositions(free,first,last,minimumContinuousSamples);
            if(freeRanges.Length==0){missing.Add(section);continue;}
            var occupied=free.Select(v=>1-v).ToArray();
            var occupiedRanges=MobileApeiViewGraphOccupancy.FindContinuousPositions(occupied,first,last,minimumContinuousSamples);
            foreach(var range in freeRanges)
                if(!asteroid || range.End-range.Start>asteroidFragmentThreshold)Accept(range.Start,range.End);
            foreach(var range in occupiedRanges)missing.Add(section with {First=range.Start,Last=range.End});

            void Accept(int begin,int end)
            {
                ranges[id].Add(new(begin,end));
                for(int i=begin;i<end;i++){free[i]=0;assigned[i]=id;}
                if(asteroid)asteroidCount++;
            }
        }
        return new(order.SelectMany(id=>ranges[id].Select(r=>new MobileApeiTrajectoryLink(id,r.Start,r.End))).ToArray(),missing.ToArray());
    }
}

