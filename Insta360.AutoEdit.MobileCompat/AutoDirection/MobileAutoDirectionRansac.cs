namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public sealed record MobileAutoDirectionRansacResult(int Count, MobileAutoDirectionVector Direction, byte[] Inliers)
{
    public bool Success => Count >= 0;
}

/// <summary>TwoPointRansac 0x3f70cf8. The least-squares child is supplied by
/// the numeric backend; sampling, stopping and inlier selection stay here.</summary>
public static class MobileAutoDirectionRansac
{
    public delegate MobileAutoDirectionVector TranslationSolver(IReadOnlyList<MobileAutoDirectionVector> first, IReadOnlyList<MobileAutoDirectionVector> second);

    public static MobileAutoDirectionRansacResult Run(IReadOnlyList<MobileAutoDirectionVector> first,
        IReadOnlyList<MobileAutoDirectionVector> second, double threshold) =>
        Run(first,second,threshold,(a,b)=>MobileAutoDirectionTranslation.Solve(a,b,MobileAutoDirectionJacobiSvd.SmallestRightSingularVector));

    public static MobileAutoDirectionRansacResult Run(IReadOnlyList<MobileAutoDirectionVector> first,
        IReadOnlyList<MobileAutoDirectionVector> second, double threshold, TranslationSolver solve,
        MobileAutoDirectionVector initialDirection = default)
    {
        ArgumentNullException.ThrowIfNull(solve);
        int count = first.Count;
        if (second.Count != count) throw new ArgumentException("Direction correspondence counts differ.");
        if (count < 2) return new(-1, initialDirection, []);
        var inliers = new byte[count];
        int stillCount = 0;
        for (int i = 0; i < count; i++)
            if (Distance(first[i], second[i]) < threshold) { stillCount++; inliers[i] = 1; }
        if (stillCount > (int)(count * .7d))
        {
            for (int i = 0; i < count; i++) if (Distance(first[i], second[i]) < threshold + threshold) inliers[i] = 1;
            return new(-2, default, inliers);
        }
        var normals = new MobileAutoDirectionVector[count];
        for (int i = 0; i < count; i++) normals[i] = NormalizedCross(first[i], second[i]);
        // Original local multiply-with-carry generator, reset for every call.
        ulong state = uint.MaxValue;
        int bestCount = 0, iterations = 1000, iteration = 0;
        MobileAutoDirectionVector best = default;
        do
        {
            state = (state >> 32) + 4164903690UL * (uint)state;
            int left, offset;
            if (count - 1 == 1) { left = 0; offset = 1; }
            else
            {
                left = (int)((uint)state % (uint)(count - 1));
                state = (state >> 32) + 4164903690UL * (uint)state;
                offset = (int)((uint)state % (uint)(count - 2)) + 1;
            }
            int right = left + offset;
            if (right >= count) right -= count;
            var candidate = NormalizedCross(normals[left], normals[right]);
            var difference = Subtract(first[left], second[left]);
            if (Dot(candidate, difference) < 0) candidate = Negate(candidate);
            int found = 0;
            for (int i = 0; i < count; i++) if (Error(first[i], second[i], candidate) < threshold + threshold) found++;
            if (found > bestCount)
            {
                bestCount = found; best = candidate;
                double ratio = (double)found / count;
                int required = (int)(-6.90775528d / Math.Log(1d - ratio * ratio));
                if (iterations >= required) iterations = required;
            }
            iteration++;
        } while (iteration < iterations);
        Array.Clear(inliers);
        var selectedFirst = new List<MobileAutoDirectionVector>();
        var selectedSecond = new List<MobileAutoDirectionVector>();
        for (int i = 0; i < count; i++)
            if (Error(first[i], second[i], best) < threshold + threshold)
            { inliers[i] = 1; selectedFirst.Add(first[i]); selectedSecond.Add(second[i]); }
        return new(bestCount, solve(selectedFirst, selectedSecond), inliers);
    }

    private static double Error(MobileAutoDirectionVector a, MobileAutoDirectionVector b, MobileAutoDirectionVector t)
    {
        double x = Math.FusedMultiplyAdd(t.Y, b.Z, Math.FusedMultiplyAdd(-t.Z, b.Y, 0d * b.X));
        double y = Math.FusedMultiplyAdd(-t.X, b.Z, Math.FusedMultiplyAdd(0d, b.Y, t.Z * b.X));
        double z = (t.X * b.Y + b.Z * 0d) - t.Y * b.X;
        return Math.Abs(a.Z * z + (x * a.X + y * a.Y)) / Math.Sqrt((x * x + y * y) + z * z);
    }
    private static MobileAutoDirectionVector NormalizedCross(MobileAutoDirectionVector a, MobileAutoDirectionVector b)
    {
        var v = new MobileAutoDirectionVector(Math.FusedMultiplyAdd(b.Z, a.Y, b.Y * -a.Z),
            Math.FusedMultiplyAdd(b.X, a.Z, b.Z * -a.X), a.X * b.Y - a.Y * b.X);
        double square = v.Z * v.Z + (v.X * v.X + v.Y * v.Y);
        if (square > 0) { double length = Math.Sqrt(square); return new(v.X / length, v.Y / length, v.Z / length); }
        return v;
    }
    private static double Distance(MobileAutoDirectionVector a, MobileAutoDirectionVector b)
    { var d = Subtract(a, b); return Math.Sqrt(d.Z * d.Z + (d.X * d.X + d.Y * d.Y)); }
    private static double Dot(MobileAutoDirectionVector a, MobileAutoDirectionVector b) => a.Z * b.Z + (a.X * b.X + a.Y * b.Y);
    private static MobileAutoDirectionVector Subtract(MobileAutoDirectionVector a, MobileAutoDirectionVector b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    private static MobileAutoDirectionVector Negate(MobileAutoDirectionVector v) => new(-v.X, -v.Y, -v.Z);
}
