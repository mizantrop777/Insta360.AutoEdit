using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public sealed record MobileApeiPositiveAttributes(int[] Indices, double[] Values);

/// <summary>
/// Exact attribute preparation before OneShot selection. This is not a scene planner.
/// Native PreDealAnalyzeResult, 0x3b76094: retain attributes strictly above zero,
/// preserving their original indices and order (0x3b76150..0x3b76184).
/// </summary>
public static class MobileApeiOneShotCandidatePreprocessor
{
    public static MobileApeiPositiveAttributes PrepareAttributes(ApeiModelResult candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        var indices = new List<int>();
        var values = new List<double>();
        for (int index = 0; index < candidate.Attrs.Count; index++)
        {
            double value = candidate.Attrs[index];
            if (value > 0)
            {
                indices.Add(index);
                values.Add(value);
            }
        }
        return new(indices.ToArray(), values.ToArray());
    }
}
