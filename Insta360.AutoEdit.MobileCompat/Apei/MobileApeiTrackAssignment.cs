namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiTrackMatch(int Row, int Column);
public sealed record MobileApeiTrackAssignmentResult(MobileApeiTrackMatch[] Matches,
    int[] UnmatchedRows, int[] UnmatchedColumns);

/// <summary>Native HungarianAssignment0x3bc5b08 and its dense LAPJV routines.</summary>
public static class MobileApeiTrackAssignment
{
    public static MobileApeiTrackAssignmentResult Solve(IReadOnlyList<double[]> costs, int columnCount, double threshold)
    {
        ArgumentNullException.ThrowIfNull(costs);
        if (columnCount < 0) throw new ArgumentOutOfRangeException(nameof(columnCount));
        if (!double.IsFinite(threshold) || threshold < 0 || threshold >= 2_000_000)
            throw new ArgumentOutOfRangeException(nameof(threshold));
        int rows = costs.Count, columns = columnCount;
        if (costs.Any(row => row is null || row.Length != columns || row.Any(value => !double.IsFinite(value) || value >= 1_000_000)))
            throw new ArgumentException("Assignment requires a rectangular finite cost matrix.", nameof(costs));
        if (rows == 0 || columns == 0)
            return new([], Enumerable.Range(0, rows).ToArray(), Enumerable.Range(0, columns).ToArray());
        int n = checked(rows + columns);
        var matrix = new double[n][];
        for (int i = 0; i < n; i++)
        {
            matrix[i] = new double[n];
            for (int j = 0; j < n; j++)
                matrix[i][j] = i < rows && j < columns ? costs[i][j] : i >= rows && j >= columns ? 0 : threshold * .5;
        }
        int[] x = Enumerable.Repeat(-1, n).ToArray(), y = new int[n], free = new int[n];
        double[] prices = Enumerable.Repeat(1_000_000d, n).ToArray();
        int freeCount = ColumnReduction(matrix, prices, free, x, y);
        for (int pass = 0; pass < 2 && freeCount > 0; pass++)
            freeCount = RowReduction(matrix, prices, free, x, y, freeCount);
        for (int i = 0; i < freeCount; i++)
        {
            int first = free[i];
            var predecessors = new int[n];
            int end = FindPath(matrix, prices, y, predecessors, first);
            int row;
            do
            {
                row = predecessors[end];
                y[end] = row;
                (x[row], end) = (end, x[row]);
            } while (row != first);
        }
        var matches = new List<MobileApeiTrackMatch>();
        var unmatchedRows = new List<int>();
        for (int i = 0; i < rows; i++)
            if (x[i] < columns && x[i] >= 0) matches.Add(new(i, x[i])); else unmatchedRows.Add(i);
        int[] unmatchedColumns = Enumerable.Range(0, columns).Where(j => y[j] < 0 || y[j] >= rows).ToArray();
        return new(matches.ToArray(), unmatchedRows.ToArray(), unmatchedColumns);
    }

    private static int ColumnReduction(double[][] costs, double[] prices, int[] free, int[] x, int[] y)
    {
        int n = costs.Length;
        var unique = Enumerable.Repeat(true, n).ToArray();
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                if (costs[i][j] < prices[j]) { prices[j] = costs[i][j]; y[j] = i; }
        for (int j = n - 1; j >= 0; j--)
        {
            int row = y[j];
            if (x[row] < 0) x[row] = j;
            else { y[j] = -1; unique[row] = false; }
        }
        int count = 0;
        for (int i = 0; i < n; i++)
        {
            int column = x[i];
            if (column < 0) free[count++] = i;
            else if (unique[i])
            {
                double minimum = 1_000_000;
                for (int j = 0; j < n; j++)
                    if (j != column && costs[i][j] - prices[j] < minimum) minimum = costs[i][j] - prices[j];
                prices[column] -= minimum;
            }
        }
        return count;
    }

    private static int RowReduction(double[][] costs, double[] prices, int[] free, int[] x, int[] y, int freeCount)
    {
        int current = 0, count = 0, reductions = 0, n = costs.Length;
        while (current < freeCount)
        {
            int row = free[current++], best = 0, second = -1;
            double smallest = costs[row][0] - prices[0], next = 1_000_000;
            for (int j = 1; j < n; j++)
            {
                double value = costs[row][j] - prices[j];
                if (value >= next) continue;
                if (value >= smallest) { next = value; second = j; }
                else { next = smallest; smallest = value; second = best; best = j; }
            }
            int displaced = y[best];
            if (++reductions < current * n)
            {
                double lowered = prices[best] - (next - smallest);
                bool lowers = lowered < prices[best];
                if (lowers) prices[best] = lowered;
                else if (displaced >= 0 && second >= 0) { best = second; displaced = y[best]; }
                if (displaced >= 0)
                {
                    if (lowers) free[--current] = displaced;
                    else free[count++] = displaced;
                }
            }
            else if (displaced >= 0) free[count++] = displaced;
            x[row] = best;
            y[best] = row;
        }
        return count;
    }

    private static int FindPath(double[][] costs, double[] prices, int[] y, int[] predecessors, int first)
    {
        int n = costs.Length, lo = 0, hi = 0, ready = 0, end = -1;
        int[] columns = Enumerable.Range(0, n).ToArray();
        double[] distance = new double[n];
        for (int j = 0; j < n; j++) { distance[j] = costs[first][j] - prices[j]; predecessors[j] = first; }
        double minimum = 0;
        while (end < 0)
        {
            if (lo == hi)
            {
                ready = lo;
                hi = lo + 1;
                minimum = distance[columns[lo]];
                for (int k = hi; k < n; k++)
                {
                    int j = columns[k];
                    double value = distance[j];
                    if (value > minimum) continue;
                    if (value < minimum) { hi = lo; minimum = value; }
                    (columns[k], columns[hi]) = (columns[hi], j);
                    hi++;
                }
                // Native deliberately chooses the last free column in this equal-cost range.
                for (int k = lo; k < hi; k++) if (y[columns[k]] < 0) end = columns[k];
                if (end >= 0) break;
            }
            do
            {
                int column = columns[lo++], row = y[column];
                double baseValue = costs[row][column] - prices[column] - distance[column];
                for (int k = hi; k < n; k++)
                {
                    int j = columns[k];
                    double value = costs[row][j] - prices[j] - baseValue;
                    if (value >= distance[j]) continue;
                    distance[j] = value;
                    predecessors[j] = row;
                    if (value != distance[column]) continue;
                    if (y[j] < 0) { end = j; break; }
                    (columns[k], columns[hi]) = (columns[hi], j);
                    hi++;
                }
            } while (end < 0 && lo != hi);
        }
        for (int k = 0; k < ready; k++)
        {
            int j = columns[k];
            prices[j] = distance[j] - minimum + prices[j];
        }
        return end;
    }
}
