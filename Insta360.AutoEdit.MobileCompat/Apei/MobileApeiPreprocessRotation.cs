namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>Current Preprocess rotation helpers: radians, column-major 3x3 matrices.
/// EulerAnglesToMatrix460bfa4 ignores its order argument and always composes Z(angle0)*Y(angle1)*X(angle2).</summary>
public static class MobileApeiPreprocessRotation
{
    public static double[][] AxisMatrices(IReadOnlyList<double> angles, char axis) => angles.Select(v => Axis(v, axis)).ToArray();
    public static double[][] EulerMatrices(IReadOnlyList<double[]> angles, string order = "ZYX")
    {
        _ = order;
        return angles.Select(v => Multiply(Multiply(Axis(v[0], 'Z'), Axis(v[1], 'Y'), true), Axis(v[2], 'X'), false)).ToArray();
    }
    private static double[] Axis(double angle, char axis)
    {
        double s = Math.Sin(angle), c = Math.Cos(angle);
        return axis switch
        {
            'Z' => [c, s, 0, -s, c, 0, 0, 0, 1],
            'Y' => [c, 0, -s, 0, 1, 0, s, 0, c],
            'X' => [1, 0, 0, 0, c, s, 0, -s, c],
            _ => throw new ArgumentOutOfRangeException(nameof(axis), "Only original X/Y/Z rotation axes are supported.")
        };
    }
    private static double[] Multiply(double[] a, double[] b, bool first)
    {
        var result = new double[9];
        for (int col = 0; col < 3; col++) for (int row = 0; row < 3; row++)
        {
            double x = a[row] * b[col * 3], y = a[3 + row] * b[col * 3 + 1], z = a[6 + row] * b[col * 3 + 2];
            result[col * 3 + row] = row < 2
                ? Math.FusedMultiplyAdd(a[6 + row], b[col * 3 + 2], Math.FusedMultiplyAdd(a[3 + row], b[col * 3 + 1], x))
                : first ? x + (y + z) : (x + y) + z;
        }
        return result;
    }

    /// <summary>Whole So3RelativeAngle460cbd0. Invalid trace returns the partially populated cosine buffer,
    /// including untouched zeros, before angle conversion; it does not clamp invalid matrices.</summary>
    public static double[] RelativeAngles(IReadOnlyList<double[]> first, IReadOnlyList<double[]> second,
        bool cosineOnly, double epsilon1, double epsilon2)
    {
        if (second.Count < first.Count) throw new ArgumentException("Second matrix sequence must cover the first.", nameof(second));
        var result = new double[first.Count];
        for (int i = 0; i < result.Length; i++)
        {
            var a = first[i]; var b = second[i];
            if (a.Length != 9 || b.Length != 9) throw new ArgumentException("Relative rotation requires 3x3 matrices.");
            double d0 = Math.FusedMultiplyAdd(a[6], b[6], Math.FusedMultiplyAdd(a[3], b[3], a[0] * b[0]));
            double d1 = Math.FusedMultiplyAdd(a[7], b[7], Math.FusedMultiplyAdd(a[4], b[4], a[1] * b[1]));
            double d2 = a[2] * b[2] + (a[5] * b[5] + a[8] * b[8]);
            double trace = (d0 + d1) + d2;
            if (trace < -1 - epsilon2 || trace > 3 + epsilon2) return result;
            result[i] = (trace - 1) * .5;
        }
        if (cosineOnly) return result;
        return epsilon1 > 0 ? AcosExtrapolation(result, -(1 - epsilon1), 1 - epsilon1) : result.Select(Math.Acos).ToArray();
    }

    /// <summary>Whole AcosLinearExtrapolation460c680. Invalid bounds preserve original values.</summary>
    public static double[] AcosExtrapolation(IReadOnlyList<double> values, double lower, double upper)
    {
        if (lower > upper || lower <= -1 || upper >= 1) return values.ToArray();
        double ls = -1 / Math.Sqrt(Math.FusedMultiplyAdd(-lower, lower, 1));
        double us = -1 / Math.Sqrt(Math.FusedMultiplyAdd(-upper, upper, 1));
        var result = new double[values.Count];
        for (int i = 0; i < result.Length; i++)
        {
            double x = values[i];
            result[i] = x >= upper ? Math.FusedMultiplyAdd(x - upper, us, Math.Acos(upper))
                : x <= lower ? Math.FusedMultiplyAdd(x - lower, ls, Math.Acos(lower)) : Math.Acos(x);
        }
        return result;
    }
}
