namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>2.34.7 MulGetCandidateViewFovs46a3814. Inputs are post-PreDeal BigboomTracks views.
/// Unlike SectionSot, an ordinary seed excludes both forward and asteroid candidates.</summary>
public static class MobileApeiMultiSotCandidateSelector
{
    public static int[] Select(IReadOnlyList<MobileApeiSotView> candidates, double scoreThreshold,
        MobileApeiSotView seed, bool asteroid, bool portrait)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(seed);
        if (seed.Sfovs.Length < 6) throw new ArgumentException("Seed requires six SFOV components.", nameof(seed));
        bool forward = seed.AttributeIndices.Contains(7);
        var slots = new List<int>();
        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (!(candidate.Score > scoreThreshold)) continue;
            bool candidateForward = candidate.AttributeIndices.Contains(7);
            if (asteroid)
            {
                if (!MobileApeiViewKindClassifier.IsAsteroid(candidate.Sfovs, portrait) ||
                    Math.Abs(candidate.Sfovs[1] - seed.Sfovs[1]) >= 90) continue;
                double yaw = candidate.Sfovs[0], seedYaw = seed.Sfovs[0];
                double delta = Math.Abs(yaw - seedYaw);
                if (delta > 180) delta = yaw < seedYaw ? yaw + 360 - seedYaw : Math.Abs(yaw - (seedYaw + 360));
                if (!(delta < 40)) continue;
            }
            else if (forward)
            {
                if (!candidateForward) continue;
            }
            else if (candidateForward || MobileApeiViewKindClassifier.IsAsteroid(candidate.Sfovs, portrait)) continue;
            slots.Add(i);
        }
        return slots.ToArray();
    }
}
