using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

/// <summary>SectionGetCandidateViewFovs0x3bd0038. Returns original candidate slots in native order.</summary>
public static class MobileApeiSotCandidateSelector
{
    public static int[] Select(IReadOnlyList<ApeiModelResult> candidates, double scoreThreshold,
        ApeiModelResult seed, bool asteroid, bool portrait)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(seed);
        if (seed.Sfovs.Count < 6) throw new ArgumentException("Seed requires six SFOV components.", nameof(seed));
        bool forward = MobileApeiOneShotCandidatePreprocessor.PrepareAttributes(seed).Indices.Contains(7);
        var slots = new List<int>();
        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (!(candidate.Scores > scoreThreshold)) continue;
            if (asteroid)
            {
                if (!MobileApeiViewKindClassifier.IsAsteroid(candidate.Sfovs, portrait)) continue;
                if (Math.Abs(candidate.Sfovs[1] - seed.Sfovs[1]) >= 90) continue;
                double yaw = candidate.Sfovs[0], seedYaw = seed.Sfovs[0];
                double delta = Math.Abs(yaw - seedYaw);
                if (delta > 180) delta = yaw < seedYaw ? yaw + 360 - seedYaw : Math.Abs(yaw - (seedYaw + 360));
                if (!(delta < 40)) continue;
            }
            else if (forward && !MobileApeiOneShotCandidatePreprocessor.PrepareAttributes(candidate).Indices.Contains(7)) continue;
            slots.Add(i);
        }
        return slots.ToArray();
    }
}
