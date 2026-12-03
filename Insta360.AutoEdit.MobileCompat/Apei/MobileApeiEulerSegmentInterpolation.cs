namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current SegmentInterpolate4615d54. Endpoints are INCLUSIVE and clamped;
/// each region reads the original angles, including overlapping regions.</summary>
public static class MobileApeiEulerSegmentInterpolation
{
    public static double[][] Apply(IReadOnlyList<double[]> angles, IReadOnlyList<int[]> groups, string method)
    {
        var result = angles.Select(v => (double[])v.Clone()).ToArray();
        if (method is not ("mean" or "slerp" or "rotation_mean")) return result;
        foreach (var group in groups)
        {
            int first = Math.Max(0, group[0]), last = Math.Min(angles.Count - 1, group[1]);
            if (last - first < 2) continue;
            if (method == "slerp")
            {
                var a = Quaternion(angles[first]); var b = Quaternion(angles[last]);
                for (int i = first; i <= last; i++)
                    result[i] = MobileApeiEulerSmoothing.ToEuler(Slerp(a, b, (double)(i - first) / (last - first)));
            }
            else
            {
                var region = new double[last - first + 1][];
                for (int i = first; i <= last; i++) region[i - first] = Quaternion(angles[i]);
                var mean = MobileApeiEulerSmoothing.ToEuler(MobileApeiQuaternionAverage.Average(region));
                // Original rotation_mean computes and discards this mean without scattering it.
                if (method == "mean") for (int i = first; i <= last; i++) result[i] = (double[])mean.Clone();
            }
        }
        return result;
    }
    private static double[] Quaternion(double[] angles) =>
        MobileApeiEulerSmoothing.ConvertQuaternion(angles);

    // QuaternionSlerp460ace0: normalized inputs and result, double fraction (not frame interpolation's float).
    private static double[] Slerp(double[] left, double[] right, double t)
    {
        var a = Normalize(left); var b = Normalize(right);
        double dot = (a[2] * b[2] + a[0] * b[0]) + (a[3] * b[3] + a[1] * b[1]);
        if (dot < 0) for (int i = 0; i < 4; i++) a[i] = -a[i];
        dot = Math.Abs(dot); var q = new double[4];
        if (dot > (double).995f)
        {
            for (int i = 0; i < 4; i++) q[i] = b[i] * t + a[i] * (1 - t);
        }
        else
        {
            double angle = Math.Acos(dot), sine = Math.Sin(angle);
            if (sine < (double).000001f) return a;
            double l = Math.Sin((1 - t) * angle) / sine, r = Math.Sin(angle * t) / sine;
            for (int i = 0; i < 4; i++) q[i] = Math.FusedMultiplyAdd(a[i], l, b[i] * r);
        }
        return Normalize(q);
    }
    private static double[] Normalize(double[] q)
    {
        double norm = Math.Sqrt((q[0] * q[0] + q[2] * q[2]) + (q[1] * q[1] + q[3] * q[3]));
        return norm > 0 ? q.Select(v => v / norm).ToArray() : (double[])q.Clone();
    }
}
