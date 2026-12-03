namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

/// <summary>Original basic_trans::SlerpWithCubicBazier and FCPSolveCubic.
/// Mixed float/double boundaries and root preference are intentional.</summary>
public static class MobileAutoFrameBezierEvaluator
{
    public static double Evaluate(MobileAutoFrameBezier curve, double x)
    {
        if (!double.IsFinite(x) || new[] { curve.X1, curve.Y1, curve.X2, curve.Y2 }.Any(v => !double.IsFinite(v)))
            throw new ArgumentException("Нефинитная кривая камеры.");
        double t = x <= 0 ? 0 : 1;
        if (x > 0 && x < 1)
        {
            double c = Math.FusedMultiplyAdd(curve.X1, 3, 0);
            double b = Math.FusedMultiplyAdd(curve.X2, 3, Math.FusedMultiplyAdd(curve.X1, -6, 0));
            double a = Math.FusedMultiplyAdd(curve.X2, -3, c) + 1;
            t = Solve(a, b, c, -x);
            if (t == -1) return -1;
        }
        double remaining = 1 - t;
        double first = curve.Y1 * 3;
        first *= t; first *= remaining; first *= remaining;
        double second = curve.Y2 * 3;
        second *= t; second = t * second; second = remaining * second;
        // Native also adds a zero endpoint term before the remaining terms.
        first += 0;
        return t * (t * t) + (second + first);
    }

    private static bool Unit(double value) => value >= 0 && value <= 1;
    private static double SignedCubeRoot(double value)
    {
        float input = (float)value;
        float exponent = BitConverter.UInt32BitsToSingle(0x3eaaaaab);
        return value < 0 ? -(double)(float)Math.Pow(-input, exponent) : (float)Math.Pow(input, exponent);
    }
    private static double Solve(double a, double b, double c, double d)
    {
        if (a == 0)
        {
            double square = c * c;
            double discriminant = Math.FusedMultiplyAdd(b * -4, d, square);
            double root = MathF.Sqrt((float)discriminant);
            double denominator = b + b;
            double first = (root - c) / denominator;
            if (Unit(first)) return first;
            double second = (-c - root) / denominator;
            return Unit(second) ? second : -1;
        }
        if (d == 0) return 0;
        b /= a; c /= a; d /= a;
        double squareB = b * b;
        double p = Math.FusedMultiplyAdd(c, 3, -squareB) / 9;
        double q = Math.FusedMultiplyAdd(d, -27, b * Math.FusedMultiplyAdd(c, 9, squareB * -2)) / 54;
        double offset = b / 3;
        double squareP = p * p;
        double discriminant2 = p * squareP + q * q;
        if (discriminant2 > 0)
        {
            double root = MathF.Sqrt((float)discriminant2);
            double result = (SignedCubeRoot(q + root) - offset) + SignedCubeRoot(q - root);
            return Unit(result) ? result : -1;
        }
        if (discriminant2 == 0)
        {
            double root = SignedCubeRoot(q);
            double result = Math.FusedMultiplyAdd(root, 2, -offset);
            if (Unit(result)) return result;
            double other = offset + root;
            return other <= 0 && other >= -1 ? -other : -1;
        }
        double denominator2 = MathF.Sqrt((float)(-(p * squareP)));
        double angle = (float)Math.Acos((float)(q / denominator2));
        double amplitude = MathF.Sqrt((float)-p);
        amplitude += amplitude;
        double firstRoot = Math.FusedMultiplyAdd(amplitude, Math.Cos(angle / 3), -offset);
        if (Unit(firstRoot)) return firstRoot;
        double secondRoot = Math.FusedMultiplyAdd(amplitude, Math.Cos((angle + Math.PI * 2) / 3), -offset);
        if (Unit(secondRoot)) return secondRoot;
        double thirdRoot = Math.FusedMultiplyAdd(amplitude, Math.Cos((angle + Math.PI * 4) / 3), -offset);
        return Unit(thirdRoot) ? thirdRoot : -1;
    }
}
