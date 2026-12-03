namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiRateIntervalGroup(int TrackId,(int First,int Last)[] Ranges);

/// <summary>Current Rate ordering468fcac, Deduplication4687af4 and PackSection4688a90.
/// Ranges remain half-open here; inclusive conversion belongs to final smoothing.</summary>
public static class MobileApeiRateSectionPacking
{
    public static MobileApeiTrajectorySection[] Order(IReadOnlyList<MobileApeiTrajectorySection> sections)
    {
        int[] indices=Enumerable.Range(0,sections.Count).ToArray();
        Sort(indices,0,indices.Length,new int[indices.Length],0,sections);
        return indices.Select(i=>sections[i]).ToArray();
    }
    private static bool Before(int left,int right,IReadOnlyList<MobileApeiTrajectorySection> sections)
    {
        var a=sections[left];var b=sections[right];
        if(a.Score!=b.Score)return a.Score-b.Score>.000001;
        if(a.TrackId!=b.TrackId)return a.TrackId>b.TrackId;
        if(a.First!=b.First)return a.First>b.First;
        return a.Last>b.Last;
    }
    public static MobileApeiTrajectorySection[] Deduplicate(IReadOnlyList<MobileApeiTrajectorySection> sections,
        IReadOnlyDictionary<int,IReadOnlyList<int>> labels,int minimum)
    {
        if(labels.Count==0)return sections.ToArray();
        int count=labels[0].Count;
        var masks=new Dictionary<int,int[]>();
        foreach(var section in sections)
        {
            if(!masks.TryGetValue(section.TrackId,out var mask))masks[section.TrackId]=mask=new int[count];
            for(int i=Math.Max(0,section.First);i<Math.Min(count,section.Last);i++)mask[i]=1;
        }
        var shared=Enumerable.Repeat(1,count).ToArray();
        foreach(var mask in masks)for(int i=0;i<count;i++)
        {
            // Connected trajectories may be shorter than track0 (actual Riding:36 vs40).
            // No candidate covers indices past its score vector: occupancy is zero there.
            // Zero annihilates the native product without reading past that track's labels.
            if(shared[i]==0 || mask.Value[i]==0){shared[i]=0;continue;}
            shared[i]=unchecked(shared[i]*mask.Value[i]*labels[mask.Key][i]);
        }
        var removed=new HashSet<MobileApeiTrajectorySection>();var added=new HashSet<MobileApeiTrajectorySection>();
        for(int i=0;i<count;)
        {
            if(shared[i]<1){i++;continue;}
            int first=i;while(i+1<count && shared[i+1]>=1)i++;
            int last=i++; // Original GroupByIndexDiff stores (index,value) pairs; final value, no +1.
            if(last-first<=minimum)continue;
            var candidates=sections.Where(s=>s.First<=first && first<s.Last || s.First<last && last<=s.Last || first<=s.First && last>=s.Last).ToArray();
            if(candidates.Length==0)continue;
            var chosen=candidates[0];
            foreach(var s in candidates.Skip(1))
                if(chosen.Score-s.Score>.000001 || chosen.Score==s.Score && Lexicographic(s,chosen)<0)chosen=s;
            removed.Add(chosen);
            if(chosen.First<first)added.Add(chosen with { Last=first });
            if(last<chosen.Last)added.Add(chosen with { First=last });
        }
        return sections.Where(s=>!removed.Contains(s)).Concat(added.OrderBy(s=>s.TrackId).ThenBy(s=>s.Score).ThenBy(s=>s.First).ThenBy(s=>s.Last)).ToArray();
    }
    private static int Lexicographic(MobileApeiTrajectorySection a,MobileApeiTrajectorySection b)
    {
        int result=a.TrackId.CompareTo(b.TrackId);if(result!=0)return result;
        result=a.First.CompareTo(b.First);return result!=0?result:a.Last.CompareTo(b.Last);
    }
    public static MobileApeiRateIntervalGroup[] Pack(IReadOnlyList<MobileApeiTrajectorySection> sections,int minimum)
    {
        var groups=new Dictionary<int,List<(int First,int Last)>>();
        foreach(var section in sections)
        {
            if(section.Last-section.First<minimum)continue;
            if(!groups.TryGetValue(section.TrackId,out var ranges))groups[section.TrackId]=ranges=[];
            ranges.Add((section.First,section.Last));
        }
        return groups.Reverse().Select(g=>new MobileApeiRateIntervalGroup(g.Key,Merge(g.Value))).ToArray();
    }
    private static (int First,int Last)[] Merge(List<(int First,int Last)> ranges)
    {
        var result=new List<(int First,int Last)>();
        foreach(var range in ranges.OrderBy(v=>v.First).ThenBy(v=>v.Last))
        {
            if(result.Count>0 && result[^1].Last>range.First)result[^1]=(result[^1].First,Math.Max(result[^1].Last,range.Last));
            else result.Add(range);
        }
        return result.ToArray();
    }
    private static void Sort(int[] data, int start, int count, int[] buffer, int bufferStart, IReadOnlyList<MobileApeiTrajectorySection> scores)
    {
        if (count <= 128) { Insert(data, start, count, scores); return; }
        int left = count / 2;
        MoveSort(data, start, left, buffer, bufferStart, scores);
        MoveSort(data, start + left, count - left, buffer, bufferStart + left, scores);
        Merge(buffer, bufferStart, left, count - left, data, start, scores);
    }

    private static void MoveSort(int[] data, int start, int count, int[] buffer, int bufferStart, IReadOnlyList<MobileApeiTrajectorySection> scores)
    {
        if (count <= 8)
        {
            Array.Copy(data, start, buffer, bufferStart, count);
            Insert(buffer, bufferStart, count, scores);
            return;
        }
        int left = count / 2;
        Sort(data, start, left, buffer, bufferStart, scores);
        Sort(data, start + left, count - left, buffer, bufferStart + left, scores);
        Merge(data, start, left, count - left, buffer, bufferStart, scores);
    }

    private static void Insert(int[] data, int start, int count, IReadOnlyList<MobileApeiTrajectorySection> scores)
    {
        for (int i = start + 1; i < start + count; i++)
        {
            int value = data[i], position = i;
            while (position > start && Before(value, data[position - 1], scores))
            {
                data[position] = data[position - 1]; position--;
            }
            data[position] = value;
        }
    }

    private static void Merge(int[] source, int start, int leftCount, int rightCount,
        int[] target, int targetStart, IReadOnlyList<MobileApeiTrajectorySection> scores)
    {
        int left = start, middle = start + leftCount, right = middle, end = middle + rightCount;
        int position = targetStart;
        while (left < middle && right < end)
            target[position++] = Before(source[right], source[left], scores) ? source[right++] : source[left++];
        while (left < middle) target[position++] = source[left++];
        while (right < end) target[position++] = source[right++];
    }
}
