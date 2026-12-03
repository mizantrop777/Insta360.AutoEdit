using System.Numerics;

namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Android libc++19 Bigboom descending sort, including equal-key ordering.</summary>
public static class MobileApeiNativeSort
{
    // Algorithm adapted from LLVM libc++19 __algorithm/sort.h (Apache-2.0 WITH LLVM-exception).
    // https://github.com/llvm/llvm-project/blob/llvmorg-19.1.0/libcxx/include/__algorithm/sort.h
    // Android non-arithmetic Bigboom uses the non-bitset, non-branchless path.
    public static int[] DescendingIndices(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Any(value => !double.IsFinite(value))) throw new ArgumentException("Native sort requires finite keys.");
        var worker = new Sorter(values.ToArray());
        worker.Sort(0, values.Count, values.Count == 0 ? 0 : 2 * BitOperations.Log2((uint)values.Count), true);
        return worker.Indices;
    }

    /// <summary>BeatDetector SearchPeaks uses the original non-strict >= comparator.
    /// Native large equal-key partitions are undefined; no replacement tie heuristic is used.</summary>
    public static int[] DescendingOrEqualIndices(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if(values.Any(value=>!double.IsFinite(value))) throw new ArgumentException("Native sort requires finite keys.");
        var worker=new Sorter(values.ToArray(),true);
        try{worker.Sort(0,values.Count,values.Count==0?0:2*BitOperations.Log2((uint)values.Count),true);}
        catch(IndexOutOfRangeException exception){throw new NotSupportedException("Original non-strict peak comparator reaches an invalid partition.",exception);}
        return worker.Indices;
    }

    internal sealed class Sorter(double[] values,bool equal=false)
    {
        public int[] Indices { get; } = Enumerable.Range(0, values.Length).ToArray();
        private bool Before(int a, int b) => values[a] > values[b] || equal && values[a] == values[b];
        private bool AtBefore(int a, int b) => Before(Indices[a], Indices[b]);
        private void Swap(int a, int b) => (Indices[a], Indices[b]) = (Indices[b], Indices[a]);

        private void Three(int x, int y, int z)
        {
            if (!AtBefore(y, x))
            {
                if (!AtBefore(z, y)) return;
                Swap(y, z);
                if (AtBefore(y, x)) Swap(x, y);
            }
            else if (AtBefore(z, y)) Swap(x, z);
            else
            {
                Swap(x, y);
                if (AtBefore(z, y)) Swap(y, z);
            }
        }

        private void Small(int first, int last)
        {
            int count = last - first;
            if (count < 2) return;
            if (count == 2) { if (AtBefore(first + 1, first)) Swap(first, first + 1); return; }
            Three(first, first + 1, first + 2);
            for (int i = first + 3; i < last; i++)
                for (int j = i; j > first && AtBefore(j, j - 1); j--) Swap(j, j - 1);
        }

        private bool Insertion(int first, int last, bool incomplete)
        {
            if (last - first <= 5) { Small(first, last); return true; }
            int moves = 0;
            int start = first + 1;
            if (incomplete) { Three(first, first + 1, first + 2); start = first + 3; }
            for (int i = start; i < last; i++)
            {
                if (!AtBefore(i, i - 1)) continue;
                int value = Indices[i], j = i;
                do { Indices[j] = Indices[j - 1]; j--; }
                while (j != first && Before(value, Indices[j - 1]));
                Indices[j] = value;
                if (incomplete && ++moves == 8) return i + 1 == last;
            }
            return true;
        }

        private (int Pivot, bool AlreadyPartitioned) RightPartition(int first, int last)
        {
            int begin = first, pivot = Indices[first];
            do { first++; } while (Before(Indices[first], pivot));
            if (begin == first - 1)
            {
                while (first < last && !Before(Indices[--last], pivot)) { }
            }
            else { do { last--; } while (!Before(Indices[last], pivot)); }
            bool already = first >= last;
            while (first < last)
            {
                Swap(first, last);
                do { first++; } while (Before(Indices[first], pivot));
                do { last--; } while (!Before(Indices[last], pivot));
            }
            int position = first - 1;
            if (begin != position) Indices[begin] = Indices[position];
            Indices[position] = pivot;
            return (position, already);
        }

        private int LeftPartition(int first, int last)
        {
            int begin = first, pivot = Indices[first];
            if (Before(pivot, Indices[last - 1]))
            { do { first++; } while (!Before(pivot, Indices[first])); }
            else { while (++first < last && !Before(pivot, Indices[first])) { } }
            if (first < last) { do { last--; } while (Before(pivot, Indices[last])); }
            while (first < last)
            {
                Swap(first, last);
                do { first++; } while (!Before(pivot, Indices[first]));
                do { last--; } while (Before(pivot, Indices[last]));
            }
            int position = first - 1;
            if (begin != position) Indices[begin] = Indices[position];
            Indices[position] = pivot;
            return first;
        }

        private void SiftDown(int first, int count, int start)
        {
            int child = 2 * start + 1;
            if (child >= count) return;
            if (child + 1 < count && AtBefore(first + child, first + child + 1)) child++;
            if (AtBefore(first + child, first + start)) return;
            int top = Indices[first + start];
            do
            {
                Indices[first + start] = Indices[first + child];
                start = child;
                child = 2 * child + 1;
                if (child >= count) break;
                if (child + 1 < count && AtBefore(first + child, first + child + 1)) child++;
            } while (!Before(Indices[first + child], top));
            Indices[first + start] = top;
        }

        private void HeapSort(int first, int last)
        {
            int count = last - first;
            for (int parent = (count - 2) / 2; parent >= 0; parent--) SiftDown(first, count, parent);
            while (count > 1)
            {
                int top = Indices[first], hole = 0;
                while (hole <= (count - 2) / 2)
                {
                    int child = hole * 2 + 1;
                    if (child + 1 < count && AtBefore(first + child, first + child + 1)) child++;
                    Indices[first + hole] = Indices[first + child];
                    hole = child;
                }
                count--;
                if (hole == count) Indices[first + hole] = top;
                else
                {
                    int value = Indices[first + count];
                    Indices[first + count] = top;
                    while (hole > 0)
                    {
                        int parent = (hole - 1) / 2;
                        if (!Before(Indices[first + parent], value)) break;
                        Indices[first + hole] = Indices[first + parent];
                        hole = parent;
                    }
                    Indices[first + hole] = value;
                }
            }
        }

        public void Sort(int first, int last, int depth, bool leftmost)
        {
            while (true)
            {
                int length = last - first;
                if (length <= 5) { Small(first, last); return; }
                if (length < 24) { Insertion(first, last, false); return; }
                if (depth == 0) { HeapSort(first, last); return; }
                depth--;
                int middle = first + length / 2;
                if (length > 128)
                {
                    Three(first, middle, last - 1);
                    Three(first + 1, middle - 1, last - 2);
                    Three(first + 2, middle + 1, last - 3);
                    Three(middle - 1, middle, middle + 1);
                    Swap(first, middle);
                }
                else Three(middle, first, last - 1);
                if (!leftmost && !AtBefore(first - 1, first))
                { first = LeftPartition(first, last); continue; }
                var (pivot, already) = RightPartition(first, last);
                if (already)
                {
                    bool leftSorted = Insertion(first, pivot, true);
                    if (Insertion(pivot + 1, last, true))
                    {
                        if (leftSorted) return;
                        last = pivot;
                        continue;
                    }
                    if (leftSorted) { first = pivot + 1; continue; }
                }
                Sort(first, pivot, depth, leftmost);
                leftmost = false;
                first = pivot + 1;
            }
        }
    }
}
