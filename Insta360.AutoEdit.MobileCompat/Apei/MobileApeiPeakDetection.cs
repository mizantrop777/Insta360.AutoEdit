namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiProminence(float Value, int Left, int Right);
public readonly record struct MobileApeiPeakWidth(float Width, float Height, float Left, float Right);
public readonly record struct MobileApeiPeak(int Index, float Prominence, int LeftBase, int RightBase,
    float Width, float Height, float Left, float Right);

/// <summary>Current FindPeaks466b010 and its float primitives. The second filter is minimum WIDTH;
/// widths are always computed at relative height .5, as in the original caller.</summary>
public static class MobileApeiPeakDetection
{
    public static int[][] LocalMaxima(IReadOnlyList<float> values)
    {
        var peaks = new List<int>(); var left = new List<int>(); var right = new List<int>();
        int i = 1;
        while (i < values.Count - 1)
        {
            if (values[i - 1] < values[i])
            {
                int next = i + 1;
                while (next < values.Count - 1 && values[next] == values[i]) next++;
                if (values[next] < values[i])
                {
                    left.Add(i); right.Add(next - 1); peaks.Add((i + next - 1) / 2); i = next + 1; continue;
                }
            }
            i++;
        }
        return [peaks.ToArray(), left.ToArray(), right.ToArray()];
    }
    public static MobileApeiProminence[] Prominences(IReadOnlyList<float> values, IReadOnlyList<int> peaks, int window = -1)
    {
        var result = new MobileApeiProminence[peaks.Count];
        for (int k = 0; k < peaks.Count; k++)
        {
            int peak = peaks[k], left = peak, right = peak;
            int first = window >= 2 ? Math.Max(0, peak - window / 2) : 0;
            int last = window >= 2 ? Math.Min(values.Count - 1, peak + window / 2) : values.Count - 1;
            float height = values[peak], l = height, r = height;
            for (int i = peak; i >= first; i--)
            {
                float value = values[i]; if (value < l) { l = value; left = i; }
                if (!(value <= height)) break;
            }
            for (int i = peak; i <= last; i++)
            {
                float value = values[i]; if (value < r) { r = value; right = i; }
                if (!(value <= height)) break;
            }
            result[k] = new(height - (l < r ? r : l), left, right);
        }
        return result;
    }
    public static MobileApeiPeakWidth[] Widths(IReadOnlyList<float> values, IReadOnlyList<int> peaks,
        IReadOnlyList<MobileApeiProminence> prominences, float relativeHeight)
    {
        var result = new MobileApeiPeakWidth[peaks.Count];
        for (int k = 0; k < peaks.Count; k++)
        {
            int peak = peaks[k]; var prominence = prominences[k];
            float height = values[peak] - prominence.Value * relativeHeight, left = peak, right = peak;
            int i = peak;
            while (i > prominence.Left)
            {
                float value = values[i];
                if (value < height)
                {
                    left = i; float delta = values[i + 1] - value;
                    if (delta != 0) left += (height - value) / delta;
                    break;
                }
                i--;
            }
            i = peak;
            while (i < prominence.Right)
            {
                float value = values[i];
                if (value < height)
                {
                    right = i;
                    if (i > 0) { float delta = values[i - 1] - value; if (delta != 0) right -= (height - value) / delta; }
                    break;
                }
                i++;
            }
            // Original leaves an endpoint at the peak when the scan reaches its base without crossing.
            result[k] = new(right - left, height, left, right);
        }
        return result;
    }
    public static int[] FilterProminence(IReadOnlyList<int> peaks, IReadOnlyList<MobileApeiProminence> data, float threshold)
    {
        var result = new List<int>(); for (int i = 0; i < peaks.Count; i++) if (data[i].Value >= threshold) result.Add(peaks[i]);
        return result.ToArray();
    }
    public static int[] FilterWidth(IReadOnlyList<int> peaks, IReadOnlyList<MobileApeiPeakWidth> data, float threshold)
    {
        var result = new List<int>(); for (int i = 0; i < peaks.Count; i++) if (data[i].Width >= threshold) result.Add(peaks[i]);
        return result.ToArray();
    }
    public static MobileApeiPeak[] Find(IReadOnlyList<float> values, float prominence, float minimumWidth)
    {
        int[] peaks = LocalMaxima(values)[0]; var data = Prominences(values, peaks);
        int[] selected = FilterProminence(peaks, data, prominence);
        if (selected.Length == 0) return [];
        var selectedData = data.Where(v => v.Value >= prominence).ToArray();
        var widths = Widths(values, selected, selectedData, .5f);
        var result = new List<MobileApeiPeak>();
        foreach (int index in FilterWidth(selected, widths, minimumWidth))
        {
            int i = Array.IndexOf(selected, index); var p = selectedData[i]; var w = widths[i];
            result.Add(new(index, p.Value, p.Left, p.Right, w.Width, w.Height, w.Left, w.Right));
        }
        return result.ToArray();
    }
}
