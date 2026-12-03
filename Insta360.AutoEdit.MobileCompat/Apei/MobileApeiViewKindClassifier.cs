using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public enum MobileApeiViewKind { Other, Focus, Forward, Asteroid }

/// <summary>Native IsAsteroid/IsFocus/IsForward and their precedence in PanoFovBigboomWithoutImage.</summary>
public static class MobileApeiViewKindClassifier
{
    public static bool IsAsteroid(IReadOnlyList<double> sfovs, bool forcePortraitRule = false)
    {
        ArgumentNullException.ThrowIfNull(sfovs);
        if (sfovs.Count < 6 || sfovs.Any(value => !double.IsFinite(value)))
            throw new ArgumentException("View classification requires six finite SFOV components.");
        double combined = sfovs[4] + sfovs[3] / 90.0;
        if (forcePortraitRule || MobileApeiAspectClassifier.GetClosestResolution(sfovs).AspectCode == 8)
            return 2.3 - combined <= .000001;
        return Math.Abs(sfovs[1]) > 65.0 && 1.4 - combined <= .000001;
    }

    // These predicates consume the post-PreDealAnalyzeResult positive attribute indices,
    // not model class labels. Native IsFocus explicitly returns true for an empty vector.
    public static bool IsFocus(IReadOnlyList<int> positiveAttributeIndices)
    {
        ArgumentNullException.ThrowIfNull(positiveAttributeIndices);
        return positiveAttributeIndices.Count == 0 || positiveAttributeIndices.Any(index => index < 5);
    }

    public static bool IsForward(IReadOnlyList<int> positiveAttributeIndices)
    {
        ArgumentNullException.ThrowIfNull(positiveAttributeIndices);
        return positiveAttributeIndices.Contains(7);
    }

    public static MobileApeiViewKind Classify(ApeiModelResult candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (IsAsteroid(candidate.Sfovs)) return MobileApeiViewKind.Asteroid;
        int[] indices = Enumerable.Range(0, candidate.Attrs.Count).Where(index => candidate.Attrs[index] > 0).ToArray();
        if (IsFocus(indices)) return MobileApeiViewKind.Focus;
        return IsForward(indices) ? MobileApeiViewKind.Forward : MobileApeiViewKind.Other;
    }
}
