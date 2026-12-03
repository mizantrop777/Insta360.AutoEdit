namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current MergeStableRegions4618c70 and MergeSegments466db08, distinct interval policies.</summary>
public static class MobileApeiEulerRegions
{
    public static int[][] IntersectStable(IReadOnlyList<int[]> first, IReadOnlyList<int[]> second, int minimum)
    {
        var result = new List<int[]>(); int i = 0, j = 0;
        while (i < first.Count && j < second.Count)
        {
            int start = Math.Max(first[i][0], second[j][0]), end = Math.Min(first[i][1], second[j][1]);
            if (end > start && end - start >= minimum) result.Add([start, end]);
            if (first[i][1] >= second[j][1]) j++; else i++;
        }
        return result.ToArray();
    }
    public static int[][] Merge(IReadOnlyList<int[]> groups, int window)
    {
        if (groups.Count == 0) return [];
        var sorted = groups.Select(g => (int[])g.Clone()).OrderBy(g => g[0]).ThenBy(g => g[1]).ToArray();
        var result = new List<int[]>(); var current = sorted[0];
        for (int i = 1; i < sorted.Length; i++)
        {
            var next = sorted[i];
            if (next[0] <= current[0] && next[1] >= current[1]) current = next;
            else if (next[0] < current[0] || next[1] > current[1]) { result.Add(current); current = next; }
        }
        result.Add(current);
        for (int i = result.Count - 1; i > 0; i--)
        {
            int gap = result[i][0] - result[i - 1][1];
            if (gap <= 0 || gap <= window)
            {
                result[i - 1][1] = Math.Max(result[i - 1][1], result[i][1]); result.RemoveAt(i);
            }
        }
        return result.ToArray();
    }
}
