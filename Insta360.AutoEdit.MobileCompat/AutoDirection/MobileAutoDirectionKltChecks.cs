namespace Insta360.AutoEdit.MobileCompat.AutoDirection;

public readonly record struct MobileAutoDirectionPoint(float X, float Y);

/// <summary>Postprocessing in KLTTracker::track (2.34.7, 0x3f6cbf8).
/// Optical flow and corner refinement are separate native operations. The caller
/// applies flow checks before refinement, then proximity rejection afterwards.</summary>
public static class MobileAutoDirectionKltChecks
{
    public static void ApplyFlowChecks(
        IReadOnlyList<MobileAutoDirectionPoint> previous,
        IReadOnlyList<MobileAutoDirectionPoint> forward,
        IReadOnlyList<MobileAutoDirectionPoint> backward,
        Span<byte> status, ReadOnlySpan<byte> backwardStatus, int imageWidth)
    {
        int count = previous.Count;
        if (count == 0) return; // Original track leaves existing outputs untouched.
        if (forward.Count != count || backward.Count != count || status.Length != count || backwardStatus.Length != count)
            throw new ArgumentException("KLT flow arrays must have equal lengths.");
        var order = new (int Index, float Magnitude)[count];
        for (int i = 0; i < count; i++)
        {
            float x = forward[i].X - previous[i].X, y = forward[i].Y - previous[i].Y;
            float xx = x * x, yy = y * y;
            order[i] = (i, MathF.Sqrt(yy + xx));
        }
        Array.Sort(order, (a, b) => a.Magnitude.CompareTo(b.Magnitude));
        double gap = (imageWidth / 30) * 1.41421356d;
        int start = 0;
        for (int i = 1; i <= count; i++)
        {
            if (i < count && !(gap < MathF.Abs(order[i - 1].Magnitude - order[i].Magnitude))) continue;
            if (i - start <= 9)
                for (int j = start; j < i; j++) status[order[j].Index] = 0;
            start = i;
        }
        for (int i = 0; i < count; i++)
        {
            if (status[i] == 0) continue;
            float x = backward[i].X - previous[i].X, y = backward[i].Y - previous[i].Y;
            float xx = x * x, yy = y * y;
            if (backwardStatus[i] == 0 || (double)(yy + xx) > .8d) status[i] = 0;
        }
    }

    public static void RejectNearbyRefinedPoints(IReadOnlyList<MobileAutoDirectionPoint> refined, Span<byte> status, double minDistance)
    {
        if (refined.Count != status.Length) throw new ArgumentException("KLT point/status arrays must have equal lengths.");
        // Native stores this double product back into a FLOAT before comparison.
        float minimumSquared = (float)(minDistance * minDistance);
        for (int i = 0; i < refined.Count; i++)
        {
            if (status[i] == 0) continue;
            for (int j = 0; j < i; j++)
            {
                if (status[j] == 0) continue;
                float x = refined[i].X - refined[j].X, y = refined[i].Y - refined[j].Y;
                float xx = x * x, yy = y * y;
                if (yy + xx < minimumSquared) { status[i] = 0; break; }
            }
        }
    }
}
