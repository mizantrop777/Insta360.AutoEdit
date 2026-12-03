namespace Insta360.AutoEdit.MobileCompat.AutoFrame;

// Numeric ModelState fields used by Target's RecorderSection path. Angles80/84
// are kept numbered until their exact downstream semantics are established.
public sealed record MobileTargetRecorderState(double TimeMilliseconds, float Field16, float Field20,
    float RotationX, float RotationY, float RotationZ, float RotationW, float PreRoll,
    float Angle80, float Angle84, float Auxiliary92);

/// <summary>TargetCtor's RecorderSection with both interpolation flags false.
/// This is separate from CameraAnimation's Euler/Bezier evaluator.</summary>
public sealed class MobileTargetRecorderSection
{
    private readonly MobileTargetRecorderState[] _states;
    public double BeginTimeMilliseconds { get; }
    public double EndTimeMilliseconds { get; }

    public MobileTargetRecorderSection(IEnumerable<MobileTargetRecorderState> states)
    {
        ArgumentNullException.ThrowIfNull(states);
        _states = states.ToArray();
        if (_states.Length == 0) throw new ArgumentException("Пустой RecorderSection.", nameof(states));
        BeginTimeMilliseconds = _states[0].TimeMilliseconds;
        EndTimeMilliseconds = _states[^1].TimeMilliseconds;
        if (!double.IsFinite(BeginTimeMilliseconds) || !double.IsFinite(EndTimeMilliseconds) || EndTimeMilliseconds < BeginTimeMilliseconds)
            throw new ArgumentException("Некорректные границы RecorderSection.");
        for (int i = 0; i < _states.Length; i++)
        {
            var s = _states[i];
            if (!double.IsFinite(s.TimeMilliseconds) || i > 0 && s.TimeMilliseconds <= _states[i - 1].TimeMilliseconds ||
                new[] { s.Field16, s.Field20, s.RotationX, s.RotationY, s.RotationZ, s.RotationW,
                    s.PreRoll, s.Angle80, s.Angle84, s.Auxiliary92 }.Any(v => !float.IsFinite(v)))
                throw new ArgumentException("Некорректные или неупорядоченные ModelState.", nameof(states));
        }
    }

    public MobileTargetRecorderState Evaluate(double timeMilliseconds)
    {
        if (!double.IsFinite(timeMilliseconds)) throw new ArgumentOutOfRangeException(nameof(timeMilliseconds));
        if (timeMilliseconds < BeginTimeMilliseconds) return _states[0] with { TimeMilliseconds = timeMilliseconds };
        if (timeMilliseconds > EndTimeMilliseconds) return _states[^1] with { TimeMilliseconds = timeMilliseconds };
        if (timeMilliseconds <= _states[0].TimeMilliseconds) return _states[0];
        if (timeMilliseconds >= _states[^1].TimeMilliseconds) return _states[^1];
        int lo = 0, hi = _states.Length - 1;
        while (lo + 1 < hi) { int mid = lo + (hi - lo) / 2; if (_states[mid].TimeMilliseconds < timeMilliseconds) lo = mid; else hi = mid; }
        var left = _states[lo]; var right = _states[hi];
        if (timeMilliseconds == right.TimeMilliseconds) return right;
        if (Math.Abs(right.TimeMilliseconds - left.TimeMilliseconds) < 1e-7) return left;
        float ratio = (float)((float)(timeMilliseconds - left.TimeMilliseconds) / (right.TimeMilliseconds - left.TimeMilliseconds));
        float[] a = [left.RotationX, left.RotationY, left.RotationZ, left.RotationW];
        float[] b = [right.RotationX, right.RotationY, right.RotationZ, right.RotationW];
        float[] products = [a[0] * b[0], a[1] * b[1], a[2] * b[2], a[3] * b[3]];
        float dot = (products[1] + products[0]) + (products[2] + products[3]);
        if (dot < 0) for (int i = 0; i < 4; i++) b[i] = -b[i];
        dot = MathF.Abs(dot);
        float[] rotation = new float[4];
        if (dot > BitConverter.UInt32BitsToSingle(0x3f7ffffe))
            for (int i = 0; i < 4; i++) rotation[i] = MathF.FusedMultiplyAdd(b[i] - a[i], ratio, a[i]);
        else
        {
            // These boundaries match the oracle's explicitly declared host libm
            // shims. They are not a claim of Android libm bit equivalence.
            float angle = (float)Math.Acos(dot);
            float first = (float)Math.Sin((1f - ratio) * angle);
            float second = (float)Math.Sin(ratio * angle);
            float divisor = (float)Math.Sin(angle);
            for (int i = 0; i < 4; i++) rotation[i] = (a[i] * first + b[i] * second) / divisor;
        }
        float preRoll = MathF.Abs(left.PreRoll - right.PreRoll) > Math.PI ? left.PreRoll : Lerp(left.PreRoll, right.PreRoll, ratio);
        float angle80 = Circular(left.Angle80, right.Angle80, ratio);
        if (MathF.Abs(left.Angle84 - right.Angle84) > Math.PI / 2 && MathF.Abs(left.PreRoll - right.PreRoll) > Math.PI)
            angle80 = left.Angle80;
        return new(timeMilliseconds, Lerp(left.Field16, right.Field16, ratio), Lerp(left.Field20, right.Field20, ratio),
            rotation[0], rotation[1], rotation[2], rotation[3], preRoll, angle80,
            Circular(left.Angle84, right.Angle84, ratio), Lerp(left.Auxiliary92, right.Auxiliary92, ratio));
    }

    private static float Lerp(float a, float b, float ratio) => MathF.FusedMultiplyAdd(b - a, ratio, a);

    private static float Circular(float a, float b, float ratio)
    {
        if (MathF.Abs(b - a) <= Math.PI) return Lerp(a, b, ratio);
        const double turn = Math.PI * 2;
        double left = a % turn; if (left < 0) left += turn; else if (left >= turn) left -= turn;
        double right = b % turn; if (right < 0) right += turn; else if (right >= turn) right -= turn;
        double start = Math.Abs(right - left) <= Math.PI ? left : left < right ? left + turn : turn - left;
        return (float)Math.FusedMultiplyAdd(right - start, ratio, start);
    }
}
