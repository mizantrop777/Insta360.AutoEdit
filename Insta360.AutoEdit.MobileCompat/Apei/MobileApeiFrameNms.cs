using Insta360.AutoEdit.MobileCompat.ApeiFrontendProtobuf;

namespace Insta360.AutoEdit.MobileCompat.Apei;

public enum MobileApeiNmsSortField { Score = 0, ViewScore = 1, Combined = 4, Geometry = 5 }
public readonly record struct MobileApeiNmsSelectedView(int OriginalIndex, bool NativeFlag128);

/// <summary>
/// Confirmed score/view-score/geometry branches of Android NmsFrameFov, 0x3b2af08.
/// Returns original candidate slots in native selection order; does not mutate apei.pb.
/// </summary>
public static class MobileApeiFrameNms
{
    public static MobileApeiNmsSelectedView[] SelectViews(IReadOnlyList<ApeiModelResult> candidates,
        IReadOnlyList<int> aspectCodes, double suppressionThreshold, double mixingCoefficient,
        MobileApeiNmsSortField sortField, double? geometryScoreThreshold = null,
        IReadOnlyList<bool>? incomingNativeFlags128 = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        if (incomingNativeFlags128 is not null && incomingNativeFlags128.Count != candidates.Count)
            throw new ArgumentException("One incoming native flag is required per candidate.");
        var slots = SelectIndices(candidates, aspectCodes, suppressionThreshold, mixingCoefficient,
            sortField, geometryScoreThreshold);
        return slots.Select(index => new MobileApeiNmsSelectedView(index,
            (incomingNativeFlags128?[index] ?? false) || (sortField switch {
                MobileApeiNmsSortField.Geometry => MobileApeiGeometryRanking.Evaluate(candidates[index], geometryScoreThreshold!.Value).NativeFlag128,
                MobileApeiNmsSortField.Combined => MobileApeiGeometryRanking.EvaluateCombined(candidates[index], geometryScoreThreshold!.Value).NativeFlag128,
                _ => false
            }))).ToArray();
    }

    public static int[] SelectIndices(IReadOnlyList<ApeiModelResult> candidates,
        IReadOnlyList<int> aspectCodes, double suppressionThreshold, double mixingCoefficient,
        MobileApeiNmsSortField sortField, double? geometryScoreThreshold = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(aspectCodes);
        if (aspectCodes.Count != candidates.Count) throw new ArgumentException("One aspect code is required per candidate.");
        if (!Enum.IsDefined(sortField)) throw new NotSupportedException("This native NMS sort branch has not been ported.");
        if (sortField is MobileApeiNmsSortField.Geometry or MobileApeiNmsSortField.Combined &&
            (geometryScoreThreshold is null || !double.IsFinite(geometryScoreThreshold.Value)))
            throw new ArgumentException("Geometry sort requires the native fifth argument (score threshold).");
        if (!double.IsFinite(suppressionThreshold) || !double.IsFinite(mixingCoefficient))
            throw new ArgumentException("NMS coefficients must be finite.");
        double[] scores = new double[candidates.Count];
        double[][] sfovs = new double[candidates.Count][];
        bool[] attribute7 = new bool[candidates.Count];
        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            scores[i] = sortField switch {
                MobileApeiNmsSortField.Score => candidate.Scores,
                MobileApeiNmsSortField.ViewScore => candidate.ViewScores,
                MobileApeiNmsSortField.Combined => MobileApeiGeometryRanking.EvaluateCombined(candidate, geometryScoreThreshold!.Value).Score,
                _ => MobileApeiGeometryRanking.Evaluate(candidate, geometryScoreThreshold!.Value).Score
            };
            sfovs[i] = candidate.Sfovs.ToArray();
            if (!double.IsFinite(scores[i]) || sfovs[i].Length < 6 || sfovs[i].Any(value => !double.IsFinite(value)))
                throw new ArgumentException("Native NMS requires finite scores and six finite SFOV components.");
            // PreDealAnalyzeResult replaces the index vector with indices of positive attrs.
            attribute7[i] = candidate.Attrs.Count > 7 && candidate.Attrs[7] > 0;
        }
        // Native stable ascending sort followed by pop-back: ties select the last slot first.
        var remaining = Enumerable.Range(0, candidates.Count).OrderBy(index => scores[index]).ToList();
        var selected = new List<int>();
        while (remaining.Count != 0)
        {
            int winner = remaining[^1];
            selected.Add(winner);
            remaining.RemoveAt(remaining.Count-1);
            var kept = new List<int>(remaining.Count);
            foreach (int index in remaining)
            {
                double similarity = MobileApeiPanoSimilarity.Compare(sfovs[winner], sfovs[index], false, mixingCoefficient);
                if ((aspectCodes[winner] != 64 && aspectCodes[winner] != aspectCodes[index]) ||
                    attribute7[winner] != attribute7[index]) similarity = 0;
                // ARM branch keeps only threshold-similarity strictly above epsilon.
                if (suppressionThreshold - similarity > .000001) kept.Add(index);
            }
            remaining = kept;
        }
        return selected.ToArray();
    }
}
