using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public readonly record struct MobileApeiAspectScreenedSlot(int OriginalIndex, int AspectCode, double AspectRatio);

/// <summary>ScreenSpecificAspect vector overload, Android 0x3b8891c.</summary>
public static class MobileApeiAspectScreening
{
    public static MobileApeiAspectScreenedSlot[] Select(IReadOnlyList<ApeiModelResult> candidates,
        IReadOnlyCollection<int> allowedAspectCodes)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(allowedAspectCodes);
        var selected = new List<MobileApeiAspectScreenedSlot>();
        for (int index = 0; index < candidates.Count; index++)
        {
            var classification = MobileApeiAspectClassifier.GetClosestResolution(candidates[index].Sfovs);
            // Native checks exact vector membership, not bit flags or a nearest requested ratio.
            if (allowedAspectCodes.Contains(classification.AspectCode))
                selected.Add(new(index, classification.AspectCode, classification.AspectRatio));
        }
        return selected.ToArray();
    }
}
