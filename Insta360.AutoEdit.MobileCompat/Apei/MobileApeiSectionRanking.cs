namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>FrameGraph argsort0x3be3b1c and verified current Rate argsort0x46872b0.
/// Uses a literal score epsilon and descending original indices for ties.</summary>
public static class MobileApeiSectionRanking
{
    public static int[] DescendingIndices(IReadOnlyList<double> scores)
    {
        ArgumentNullException.ThrowIfNull(scores);
        int[] indices = Enumerable.Range(0, scores.Count).ToArray();
        var buffer = new int[indices.Length];
        Sort(indices, 0, indices.Length, buffer, 0, scores);
        return indices;
    }

    private static bool Before(int left, int right, IReadOnlyList<double> scores)
    {
        double a = scores[left], b = scores[right];
        if (a - b > .000001) return true;
        if (b - a > .000001) return false;
        return left > right;
    }

    private static void Sort(int[] data, int start, int count, int[] buffer, int bufferStart, IReadOnlyList<double> scores)
    {
        if (count <= 128) { Insert(data, start, count, scores); return; }
        int left = count / 2;
        MoveSort(data, start, left, buffer, bufferStart, scores);
        MoveSort(data, start + left, count - left, buffer, bufferStart + left, scores);
        Merge(buffer, bufferStart, left, count - left, data, start, scores);
    }

    private static void MoveSort(int[] data, int start, int count, int[] buffer, int bufferStart, IReadOnlyList<double> scores)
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

    private static void Insert(int[] data, int start, int count, IReadOnlyList<double> scores)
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
        int[] target, int targetStart, IReadOnlyList<double> scores)
    {
        int left = start, middle = start + leftCount, right = middle, end = middle + rightCount;
        int position = targetStart;
        while (left < middle && right < end)
            target[position++] = Before(source[right], source[left], scores) ? source[right++] : source[left++];
        while (left < middle) target[position++] = source[left++];
        while (right < end) target[position++] = source[right++];
    }
}
