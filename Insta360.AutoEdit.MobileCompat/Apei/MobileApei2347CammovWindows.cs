using Insta360.AutoEdit.MobileCompat.AutoFrame;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiCammovWindowSum(int FirstStart, int FirstEnd,
    int SecondStart, int SecondEnd, double Score);

/// <summary>Current mobile Cammov window preparation. This does not implement
/// GetCammov or apply camera movements to a complete selection.</summary>
public static class MobileApei2347CammovWindows
{
    public static int TwoSecondWindow(double videoFps)
    {
        if (!double.IsFinite(videoFps) || videoFps <= 0)
            throw new ArgumentOutOfRangeException(nameof(videoFps));
        // GetCammovListFromtVertical narrows FPS before its original rounding.
        return checked(2 * MobilePanoViewTransformer.OriginalRound((float)videoFps));
    }

    /// <summary>Original ComputeWindowSums 0x46cec60 (2.35.5: 0x4a910f4).
    /// Score arrays are relative to their respective minimum bounds. First
    /// bound is exclusive; second bound is inclusive. Out-of-array terms are
    /// skipped. Arithmetic outside the proven int32 domain throws explicitly.</summary>
    public static MobileApeiCammovWindowSum Select(IReadOnlyList<double> firstScores,
        IReadOnlyList<double> secondScores, int firstLength, int gap, int secondLength,
        int firstMinimum, int firstEndExclusive, int secondMinimum, int secondEndInclusive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(firstScores);
        ArgumentNullException.ThrowIfNull(secondScores);
        int lastStart = checked(firstEndExclusive - firstLength);
        var best = new MobileApeiCammovWindowSum(-1, -1, -1, -1, double.NegativeInfinity);
        for (long position = firstMinimum; position <= lastStart; position++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int start = (int)position;
            int next = checked(checked(start + firstLength) + gap);
            int nextEndExclusive = checked(next + secondLength);
            int end = checked(nextEndExclusive - 1);
            if (next < secondMinimum || next > secondEndInclusive ||
                nextEndExclusive <= secondMinimum || end > secondEndInclusive) continue;
            double first = 0, second = 0;
            for (int i = 0; i < firstLength; i++)
            {
                long index = position - firstMinimum + i;
                if (index >= 0 && index < firstScores.Count) first += firstScores[(int)index];
            }
            for (int i = 0; i < secondLength; i++)
            {
                long index = (long)next - secondMinimum + i;
                if (index >= 0 && index < secondScores.Count) second += secondScores[(int)index];
            }
            double score = first + second;
            if (score > best.Score)
                best = new(start, checked(start + firstLength - 1), next, end, score);
        }
        // Native -1 sentinel normalizes all four bounds even if a controlled
        // negative-coordinate candidate produced a finite winning score.
        return best.FirstStart == -1 ? new(-1, -1, -1, -1, best.Score) : best;
    }
}
